"""Loopback QA collector; writes only named Stage3B JSON evidence, never saves/runtime."""
import http.server,json,pathlib,re
ROOT=pathlib.Path(__file__).resolve().parents[2]
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(ROOT),**kw)
 def do_POST(self):
  if self.headers.get('Origin')!='http://127.0.0.1:8002' or self.headers.get('Content-Type')!='application/json':self.send_error(403);return
  name=self.path.removeprefix('/__encounter_result/')
  if not self.path.startswith('/__encounter_result/') or not re.fullmatch(r'(headon|cycles|following|failed-retreat|stream|cancel|source-denied|perf-[012]-[123])',name):self.send_error(404);return
  n=int(self.headers.get('Content-Length',0))
  if n>8_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(n));assert data['caseId']==name
  p=ROOT/'docs/validation/phase-4b-stage3b'/f'{name}.json';p.write_text(json.dumps(data,indent=2)+'\n')
  self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*a):pass
http.server.ThreadingHTTPServer(('127.0.0.1',8002),Handler).serve_forever()
