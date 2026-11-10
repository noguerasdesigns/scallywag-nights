"""Focused loopback QA collector; never overwrites historical evidence or browser saves."""
import http.server,json,pathlib,re
ROOT=pathlib.Path(__file__).resolve().parents[2];DATA=ROOT/'docs/validation/phase-4b-stage3d'
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(ROOT),**kw)
 def do_POST(self):
  if self.headers.get('Origin')!='http://127.0.0.1:8004' or self.headers.get('Content-Type')!='application/json':self.send_error(403);return
  perf=re.fullmatch(r'/__profile/((before|after)-(trace-(0|a|b|2)|coarse-2)-[123])',self.path)
  functional=re.fullmatch(r'/__encounter_result/(headon|following|failed-retreat|stream|cancel|source-denied|cycles)',self.path)
  if not perf and not functional:self.send_error(404);return
  size=int(self.headers.get('Content-Length',0))
  if not 0<size<32_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(size));name=(perf or functional)[1];assert data['caseId']==name
  p=DATA/('performance' if perf else 'functional')/(name+'.json');tmp=p.with_suffix('.tmp');tmp.write_text(json.dumps(data,separators=(',',':'))+'\n');tmp.replace(p)
  self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*a):pass
class Server(http.server.ThreadingHTTPServer):request_queue_size=64
try:Server(('127.0.0.1',8004),Handler).serve_forever()
except KeyboardInterrupt:pass
