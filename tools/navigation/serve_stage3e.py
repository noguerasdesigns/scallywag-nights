"""Loopback-only actor-free preparation inspector and bounded evidence collector."""
import http.server,pathlib,json
ROOT=pathlib.Path(__file__).resolve().parents[2];D=ROOT/'docs/validation/phase-4b-stage3e'
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(ROOT),**kw)
 def do_POST(self):
  if self.path!='/__stage3e/physical' or self.headers.get('Origin')!='http://127.0.0.1:8005' or self.headers.get('Content-Type')!='application/json':self.send_error(403);return
  size=int(self.headers.get('Content-Length',0))
  if not 0<size<5_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(size));assert data['completed'] and len(data['rows'])==2
  target=D/'physical.json';temp=target.with_suffix('.tmp');temp.write_text(json.dumps(data,indent=2)+'\n');temp.replace(target)
  self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*args):pass
class Server(http.server.ThreadingHTTPServer):request_queue_size=64
try:Server(('127.0.0.1',8005),Handler).serve_forever()
except KeyboardInterrupt:pass
