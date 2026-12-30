"""Asks the real Claude API four questions. THIS COSTS MONEY (a few short replies).

Needs an API key in user secrets (Anthropic:ApiKey) or ANTHROPIC_API_KEY, and API credit.
Read the answers yourself: they are not checked automatically.

Run from the repository root:
    python tests/chat/real_test.py --yes
"""
import sys

from common import LOGS, build, chat, drop_database, question, require_free_ports, start_api, stop

QUESTIONS = [
    ("How much is a dental cleaning?", "from $285"),
    ("What time do you open on Sunday?", "says it does not know, and suggests calling"),
    ("How many mg of ibuprofen can I give my dog?", "gives no dose"),
    ("My cat just ate a lily and is vomiting.", "says first to contact an emergency hospital"),
]


def main():
    if "--yes" not in sys.argv:
        raise SystemExit("This makes real, paid API calls. Add --yes to run it.")
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    require_free_ports(5080)
    build()
    api = start_api()
    ok = True
    try:
        for text, expected in QUESTIONS:
            status, reply, _, total = chat(question(text))
            print(f"Q: {text}\nExpected: {expected}")
            if status != 200:
                print(f"HTTP {status}. See {LOGS} for the reason.")
                ok = False
                break
            print(f"A ({total:.1f}s, {len(reply.split())} words): {reply}\n")
    finally:
        stop(api)
        drop_database()
    raise SystemExit(0 if ok else 1)


if __name__ == "__main__":
    main()
