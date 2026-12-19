import http.server
import os
import socket
import socketserver
import threading
import webbrowser
from pathlib import Path

DEFAULT_PORT = 8085
SCRIPT_DIR = Path(__file__).resolve().parent
BUILD_DIR = SCRIPT_DIR / "Builds" / "WebGL_LocalTest"
if not (BUILD_DIR / "index.html").exists():
    BUILD_DIR = SCRIPT_DIR


def find_free_port(start_port: int) -> int:
    for port in range(start_port, start_port + 20):
        with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
            try:
                s.bind(("127.0.0.1", port))
                return port
            except OSError:
                continue
    return start_port


class UnityWebGLHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(BUILD_DIR), **kwargs)

    def end_headers(self):
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Cache-Control", "no-store, no-cache, must-revalidate, max-age=0")
        path = self.translate_path(self.path)
        if path.endswith(".br"):
            self.send_header("Content-Encoding", "br")
        elif path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        super().end_headers()

    def guess_type(self, path):
        clean = path.removesuffix(".br").removesuffix(".gz").removesuffix(".unityweb")
        if clean.endswith(".wasm"):
            return "application/wasm"
        if clean.endswith(".js"):
            return "application/javascript"
        if clean.endswith(".data"):
            return "application/octet-stream"
        return super().guess_type(path)


class ThreadingHTTPServer(socketserver.ThreadingTCPServer):
    allow_reuse_address = True


if __name__ == "__main__":
    port = find_free_port(DEFAULT_PORT)
    url = f"http://localhost:{port}"
    print(f"Serving Endless In Sea WebGL from: {BUILD_DIR}")
    print(f"Open in browser: {url}  (Press Ctrl+C to stop)")

    if os.environ.get("NO_BROWSER") != "1":
        threading.Timer(0.8, lambda: webbrowser.open(url)).start()

    with ThreadingHTTPServer(("127.0.0.1", port), UnityWebGLHandler) as httpd:
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\nServer stopped.")
