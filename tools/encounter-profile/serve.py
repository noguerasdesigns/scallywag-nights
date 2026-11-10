"""Loopback-only profiling evidence collector; no production/Stage3B writes."""
import http.server,json,pathlib,re
ROOT=pathlib.Path(__file__).resolve().parents[2]
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(ROOT),**kw)
 def do_POST(self):
  if self.headers.get('Origin')!='http://127.0.0.1:8003' or self.headers.get('Content-Type')!='application/json':self.send_error(403);return
  m=re.fullmatch(r'/__profile/((?:trace-(?:0|a|b|2)|coarse-2)-[123])',self.path)
  if not m:self.send_error(404);return
  n=int(self.headers.get('Content-Length',0))
  if not 0<n<32_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(n));assert data['caseId']==m[1]
  p=ROOT/'docs/validation/phase-4b-stage3c'/f'{m[1]}.json';tmp=p.with_suffix('.tmp');tmp.write_text(json.dumps(data,separators=(',',':'))+'\n');tmp.replace(p)
  self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*a):pass
try:http.server.ThreadingHTTPServer(('127.0.0.1',8003),Handler).serve_forever()
except KeyboardInterrupt:pass
