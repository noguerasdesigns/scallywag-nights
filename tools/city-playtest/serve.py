"""Loopback-only, save-isolated browser QA evidence receiver."""
import http.server,json,re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*args,**kwargs):super().__init__(*args,directory=str(ROOT),**kwargs)
 def do_POST(self):
  match=re.fullmatch(r'/__city_playtest/(deck|street|police)',self.path)
  if not match or self.headers.get('Origin')!='http://127.0.0.1:8013':self.send_error(403);return
  n=int(self.headers.get('Content-Length',0))
  if not 0<n<8_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(n));(ROOT/'docs/validation/city-playtest'/f'{match[1]}.json').write_text(json.dumps(data,indent=2)+'\n');self.send_response(200);self.end_headers()
 def log_message(self,*args):pass
class Server(http.server.ThreadingHTTPServer):request_queue_size=64
Server(('127.0.0.1',8013),Handler).serve_forever()
