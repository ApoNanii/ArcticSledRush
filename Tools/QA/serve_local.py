import os
import json
import urllib.parse
from http.server import HTTPServer, SimpleHTTPRequestHandler

DEPLOY_DIR = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Deploy"
LOCAL_SCORES = [
    {"pseudo": "FrostKing", "score": 9850, "distance": 1620},
    {"pseudo": "NoelTurbo", "score": 7420, "distance": 1240},
    {"pseudo": "GlissePro", "score": 5100, "distance": 890},
]


class ArcticHandler(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=DEPLOY_DIR, **kwargs)

    def end_headers(self):
        if self.path.endswith(".br"):
            self.send_header("Content-Encoding", "br")
        elif self.path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Access-Control-Allow-Origin", "*")
        super().end_headers()

    def guess_type(self, path):
        if path.endswith(".wasm.br") or path.endswith(".wasm"):
            return "application/wasm"
        if path.endswith(".js.br") or path.endswith(".js"):
            return "application/javascript"
        if path.endswith(".data.br") or path.endswith(".data"):
            return "application/octet-stream"
        return super().guess_type(path)

    def do_GET(self):
        parsed = urllib.parse.urlparse(self.path)
        if parsed.path == "/api/leaderboard":
            qs = urllib.parse.parse_qs(parsed.query)
            period = qs.get("period", ["all"])[0]
            pseudo = qs.get("pseudo", [""])[0].lower()
            ranked = sorted(LOCAL_SCORES, key=lambda x: -x["score"])
            top = [{"rank": i + 1, **e} for i, e in enumerate(ranked[:50])]
            prank = next((e["rank"] for e in top if e["pseudo"].lower() == pseudo), -1)
            body = json.dumps({"ok": True, "period": period, "total": len(ranked), "top": top, "playerRank": prank}).encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        super().do_GET()

    def do_POST(self):
        if self.path == "/api/score":
            length = int(self.headers.get("Content-Length", "0"))
            raw = self.rfile.read(length)
            try:
                data = json.loads(raw.decode("utf-8"))
                entry = {
                    "pseudo": str(data.get("pseudo", "Pingouin"))[:20],
                    "score": int(data.get("score", 0)),
                    "distance": int(data.get("distance", 0)),
                }
                LOCAL_SCORES.append(entry)
                body = json.dumps({"ok": True, "entry": entry}).encode("utf-8")
                self.send_response(200)
            except Exception as exc:
                body = json.dumps({"ok": False, "error": str(exc)}).encode("utf-8")
                self.send_response(400)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        self.send_response(404)
        self.end_headers()


if __name__ == "__main__":
    port = 8080
    print(f"Serving Arctic Sled Rush at http://localhost:{port} from {DEPLOY_DIR}")
    HTTPServer(("127.0.0.1", port), ArcticHandler).serve_forever()
