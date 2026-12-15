"""Serves the built site on this computer only."""
import functools, http.server, pathlib, sys
root = pathlib.Path(__file__).resolve().parent / 'build' / 'site'
class H(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map, '.wasm': 'application/wasm', '.js': 'text/javascript', '.mjs': 'text/javascript'}
    def end_headers(self):
        self.send_header('Cache-Control', 'no-cache')
        super().end_headers()
    def log_message(self, *a): pass
port = int(sys.argv[1]) if len(sys.argv) > 1 else 8120
http.server.ThreadingHTTPServer(('127.0.0.1', port), functools.partial(H, directory=str(root))).serve_forever()
