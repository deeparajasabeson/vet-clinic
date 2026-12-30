"""Shared helpers: run the API against a throwaway database and call the chat endpoint."""
import json
import os
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.request

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
API_DIR = os.path.join(REPO, "api")
API_URL = "http://localhost:5080"
LOGS = tempfile.mkdtemp(prefix="vetclinic-chat-test-")
DB_ENV = {
    "ASPNETCORE_ENVIRONMENT": "Development",
    "ConnectionStrings__Clinic": "Server=localhost;Database=VetClinicDb_ChatTest;"
                                 "Trusted_Connection=True;TrustServerCertificate=True",
}


def require_free_ports(*ports):
    """Stops early, so a test never talks to some other program by mistake."""
    for port in ports:
        with socket.socket() as s:
            s.settimeout(1)
            if s.connect_ex(("localhost", port)) == 0:
                raise SystemExit(f"Port {port} is in use. Stop what is using it and run again.")


def build():
    subprocess.run(["dotnet", "build", API_DIR, "-v", "q", "--nologo"], check=True)


def start_api(extra=None):
    env = {**os.environ, **DB_ENV, "ASPNETCORE_URLS": API_URL, **(extra or {})}
    log = open(os.path.join(LOGS, "api.log"), "a")
    process = subprocess.Popen(["dotnet", "bin/Debug/net10.0/VetClinic.Api.dll"], cwd=API_DIR,
                               env=env, stdout=log, stderr=subprocess.STDOUT)
    for _ in range(120):
        if process.poll() is not None:
            break
        try:
            urllib.request.urlopen(API_URL + "/api/services", timeout=2)
            return process
        except OSError:
            time.sleep(0.5)
    process.kill()
    raise SystemExit(f"The API did not start. See {log.name}")


def stop(process):
    process.terminate()
    process.wait(30)


def drop_database():
    env = {**os.environ, **DB_ENV}
    subprocess.run(["dotnet", "tool", "restore"], cwd=API_DIR, env=env, capture_output=True)
    result = subprocess.run(["dotnet", "ef", "database", "drop", "--force", "--no-build"],
                            cwd=API_DIR, env=env, capture_output=True, text=True)
    if result.returncode:
        print("Could not drop the VetClinicDb_ChatTest database:\n" + result.stdout + result.stderr)


def question(text):
    return [{"role": "user", "content": text}]


def chat(messages, base=API_URL):
    """Returns (status, reply, seconds to first piece, total seconds)."""
    request = urllib.request.Request(base + "/api/chat", json.dumps({"messages": messages}).encode(),
                                     {"Content-Type": "application/json"})
    start = time.time()
    try:
        with urllib.request.urlopen(request, timeout=90) as response:
            first, body = None, b""
            while piece := response.read1(4096):
                first = first or time.time() - start
                body += piece
            return response.status, body.decode(), first, time.time() - start
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode(), None, time.time() - start
