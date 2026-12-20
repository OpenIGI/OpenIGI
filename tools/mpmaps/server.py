"""Loopback server for the original MP Layout Editor. Run from any directory."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import math
import os
from pathlib import Path
import re
import tempfile
import threading

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
DATA = ROOT / "bin/mpmaps-live"
ASSETS = Path("Assets/multiplayer/igi1")
SOURCE = ROOT / "apps/OpenIGI.Composition" / ASSETS
BUILD = ROOT / "apps/OpenIGI.Desktop/bin/Release/net10.0" / ASSETS
HOST = "127.0.0.1:8790"
LOCK = threading.Lock()
STATIC = re.compile(r"m([1-9]|1[0-4])(?:\.(?:json|png|ground|heights|plan)|\.mesh/(?:mesh\.(?:json|bin)|textures/[0-9]+\.png))")
LAYOUT = re.compile(r"/layout/([1-9]|1[0-4])")


def available():
    return [n for n in range(1, 15) if (DATA / f"m{n}.json").is_file()]


def validate(doc, number):
    def vector(v):
        return isinstance(v, list) and len(v) == 3 and all(type(x) is int for x in v)

    if doc["format"] != 1 or doc["title"] != "igi1" or doc["map"] != str(number):
        raise ValueError("Wrong mission or layout version")
    for key in ("spawns", "points", "bounds", "loadout", "modes"):
        if not isinstance(doc[key], list):
            raise ValueError(f"Invalid {key}")
    for box in doc["bounds"]:
        if not vector(box["min"]) or not vector(box["max"]):
            raise ValueError("Invalid bounds")
    for item in doc["spawns"] + doc["points"]:
        if not vector(item["position"]) or item["team"] not in (-1, 0, 1):
            raise ValueError("Invalid position or team")
    for spawn in doc["spawns"]:
        if not math.isfinite(spawn["yaw"]):
            raise ValueError("Invalid spawn direction")
    for point in doc["points"]:
        if type(point["radius"]) is not int or point["kind"] not in (
                "BuyZone", "BombSite", "Capture", "Flag", "Hostage", "Rescue"):
            raise ValueError("Invalid point")


def save(doc, number):
    validate(doc, number)
    data = (json.dumps(doc, ensure_ascii=False, allow_nan=False, indent=2) + "\n").encode()
    with LOCK:
        for folder in (SOURCE, BUILD):
            path = folder / f"{number}.json"
            folder.mkdir(parents=True, exist_ok=True)
            if path.exists() and path.read_bytes() == data:
                continue
            with tempfile.NamedTemporaryFile(dir=folder, delete=False) as tmp:
                tmp.write(data)
            try:
                os.replace(tmp.name, path)
            finally:
                Path(tmp.name).unlink(missing_ok=True)


class Handler(BaseHTTPRequestHandler):
    def reply(self, body, mime="application/json", status=200):
        self.send_response(status)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.headers.get("Host") != HOST:
            return self.send_error(403)
        route = self.path.partition("?")[0]
        if route in ("/", "/index.html"):
            return self.reply((HERE / "index.html").read_bytes(), "text/html;charset=utf-8")
        if route == "/maps":
            maps = available()
            saved = {n: (SOURCE / f"{n}.json").is_file() for n in maps}
            return self.reply(json.dumps(dict(maps=maps, saved=saved)).encode())
        match = LAYOUT.fullmatch(route)
        if match:
            path = SOURCE / (match[1] + ".json")
        elif route.startswith("/") and STATIC.fullmatch(route[1:]):
            path = DATA / route[1:]
            # The original page requests a PNG. Serve the exporter's native bitmap directly.
            if path.parent == DATA and path.suffix == ".png":
                path = path.with_suffix(".bmp")
        else:
            return self.send_error(404)
        if not path.is_file():
            return self.send_error(404)
        mime = {".png": "image/png", ".bmp": "image/bmp", ".json": "application/json"}
        self.reply(path.read_bytes(), mime.get(path.suffix, "application/octet-stream"))

    def do_POST(self):
        if (self.headers.get("Host") != HOST or self.headers.get("Origin") != "http://" + HOST
                or self.headers.get_content_type() != "application/json"):
            return self.send_error(403)
        match = LAYOUT.fullmatch(self.path)
        if not match or int(match[1]) not in available():
            return self.send_error(404)
        try:
            size = int(self.headers["Content-Length"])
            if not 0 < size <= 1_048_576:
                return self.send_error(413)
            save(json.loads(self.rfile.read(size)), int(match[1]))
        except (ValueError, KeyError, TypeError, RecursionError, OverflowError):
            return self.reply(b"Invalid layout", "text/plain", 400)
        except OSError:
            return self.reply(b"Check the layout files and build folder for write access", "text/plain", 500)
        self.reply(b"{}")


if __name__ == "__main__":
    with ThreadingHTTPServer(("127.0.0.1", 8790), Handler) as server:
        print("MP Layout Editor at http://" + HOST, flush=True)
        server.serve_forever()
