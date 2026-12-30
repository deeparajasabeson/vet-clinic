"""Chat assistant tests against a stand-in for the Claude API. Free: no real calls are made.

Run from the repository root (Windows, SQL Server on localhost, client packages installed):
    python tests/chat/stand_in_test.py
"""
import json
import os
import subprocess
import threading
import time
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from common import (LOGS, REPO, build, chat, drop_database, question, require_free_ports,
                    start_api, stop)

STAND_IN_PORT, WEB_PORT = 5999, 4300
WEB_URL = f"http://localhost:{WEB_PORT}"

# Every run points at the stand-in and overrides the key, so nothing can be billed even
# when a real key is saved in user secrets.
FAKE = {
    "ANTHROPIC_BASE_URL": f"http://127.0.0.1:{STAND_IN_PORT}",
    "Anthropic__ApiKey": "test-not-a-real-key",
}

seen = []  # requests the stand-in received
failed = []


class StandIn(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def error(self, status, message):
        data = json.dumps({"type": "error", "error": {"type": "invalid_request_error",
                                                      "message": message}}).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        # The SDK may send the key in either header. Only the test key is accepted.
        key = FAKE["Anthropic__ApiKey"]
        if (self.headers.get("x-api-key") != key
                and self.headers.get("authorization") != f"Bearer {key}"):
            return self.error(401, "no key")
        seen.append({"beta": self.headers.get("anthropic-beta"), "body": body})
        last = body["messages"][-1]["content"]
        last = last if isinstance(last, str) else last[0]["text"]
        if last == "upstream-error":
            return self.error(400, "SECRET-DETAIL")

        self.send_response(200)
        self.send_header("Content-Type", "text/event-stream")
        self.end_headers()

        def event(name, payload):
            data = json.dumps({"type": name, **payload})
            self.wfile.write(f"event: {name}\ndata: {data}\n\n".encode())
            self.wfile.flush()

        usage = {"input_tokens": 1, "output_tokens": 1}
        event("message_start", {"message": {
            "id": "m", "type": "message", "role": "assistant", "model": body["model"],
            "content": [], "stop_reason": None, "stop_sequence": None, "usage": usage}})
        if last != "refuse-me":
            event("content_block_start", {"index": 0, "content_block": {"type": "text", "text": ""}})
            for piece in ("A wellness exam ", "is $65."):
                event("content_block_delta", {"index": 0, "delta": {"type": "text_delta", "text": piece}})
                time.sleep(0.6)
            event("content_block_stop", {"index": 0})
        reason = "refusal" if last == "refuse-me" else "end_turn"
        event("message_delta", {"delta": {"stop_reason": reason, "stop_sequence": None}, "usage": usage})
        event("message_stop", {})


def check(name, ok, detail=""):
    print(("PASS " if ok else "FAIL ") + name + (f"  [{detail}]" if detail else ""))
    if not ok:
        failed.append(name)


def start_website():
    log = open(os.path.join(LOGS, "web.log"), "w")
    web = subprocess.Popen(f"npm --prefix client start -- --port {WEB_PORT}", cwd=REPO,
                           shell=True, stdout=log, stderr=subprocess.STDOUT)
    for _ in range(120):
        try:
            urllib.request.urlopen(WEB_URL, timeout=2)
            return web
        except OSError:
            time.sleep(0.5)
    stop_website(web)
    raise SystemExit(f"The website did not start. See {log.name}")


def stop_website(web):
    # npm starts child processes, so end the whole tree this script started.
    subprocess.run(["taskkill", "/T", "/F", "/PID", str(web.pid)], capture_output=True)


def with_api(extra, tests):
    api = start_api({**FAKE, **extra})
    try:
        tests()
    finally:
        stop(api)


def replies_and_input_rules():
    status, text, first, total = chat(question("How much is a wellness exam?"))
    check("reply returned", status == 200 and text == "A wellness exam is $65.", f"{status} {text!r}")
    check("reply streams in pieces", first is not None and total - first > 0.8,
          f"first {first or 0:.1f}s, done {total:.1f}s")
    body, beta = seen[-1]["body"], seen[-1]["beta"] or ""
    system = json.dumps(body["system"])
    check("model and limits", body["model"] == "claude-opus-5-6" and body["max_tokens"] == 4000
          and body.get("stream") is True and body["output_config"] == {"effort": "low"})
    check("fallback enabled", body.get("fallbacks") == "default"
          and "server-side-fallback-2026-07-01" in beta)
    check("prompt has all six prices", all(price in system for price in
          ("$65", "from $28", "from $285", "from $250", "from $95", "$55")))
    check("prompt has safety rules", "emergency veterinary hospital" in system and "diagnose" in system)

    status, text, *_ = chat(question("refuse-me"), WEB_URL)
    check("refusal message, through the website proxy",
          status == 200 and "can't help with that" in text, f"{status} {text!r}")
    status, text, *_ = chat(question("upstream-error"))
    check("upstream error gives 503 without details",
          status == 503 and "SECRET" not in text, f"{status} {text!r}")

    before = len(seen)
    bad = {
        "empty list": [],
        "blank": question("  "),
        "over 500 characters": question("x" * 501),
        "starts as assistant": [{"role": "assistant", "content": "hi"}],
    }
    for name, messages in bad.items():
        status, *_ = chat(messages)
        check("rejects " + name, status == 400, str(status))
    check("rejected input never reaches Claude", len(seen) == before)


def rate_limit():
    codes = [chat(question("hello"))[0] for _ in range(11)]
    check("11th request in a minute is limited", codes == [200] * 10 + [429], str(codes))


def daily_cap():
    codes = [chat(question("hello"))[0] for _ in range(3)]
    check("daily cap", codes == [200, 200, 429], str(codes))


def bad_key():
    status, text, *_ = chat(question("How much is a wellness exam?"), WEB_URL)
    check("a rejected key gives the visitor a 503", status == 503, f"{status} {text!r}")


def main():
    require_free_ports(5080, STAND_IN_PORT, WEB_PORT)
    build()
    server = ThreadingHTTPServer(("127.0.0.1", STAND_IN_PORT), StandIn)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    web = start_website()
    try:
        with_api({}, replies_and_input_rules)
        with_api({}, rate_limit)  # a fresh API starts a fresh rate-limit window
        with_api({"Chat__DailyLimit": "2"}, daily_cap)
        with_api({"Anthropic__ApiKey": "wrong-key"}, bad_key)
    finally:
        stop_website(web)
        server.shutdown()
        drop_database()
    print("FAILED:", failed if failed else "none")
    print("Logs:", LOGS)
    raise SystemExit(1 if failed else 0)


if __name__ == "__main__":
    main()
