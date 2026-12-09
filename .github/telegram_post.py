import json, os, sys, urllib.request

token = os.environ.get("TELEGRAM_BOT_TOKEN")
chat_id = os.environ.get("TELEGRAM_CHAT_ID")
if not token or not chat_id:
    print("Telegram secrets are not set - skipping post")
    sys.exit(0)

tag = os.environ["RELEASE_TAG"]
url = os.environ["RELEASE_URL"]
body = os.environ.get("RELEASE_BODY", "")

text = f"🚀 *RPA Recorder {tag}*\n\n{body}\n\n[Завантажити]({url})"
req = urllib.request.Request(
    f"https://api.telegram.org/bot{token}/sendMessage",
    data=json.dumps({"chat_id": chat_id, "text": text, "parse_mode": "Markdown"}).encode(),
    headers={"Content-Type": "application/json"},
)
print(urllib.request.urlopen(req, timeout=20).read().decode())
