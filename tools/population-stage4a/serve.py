"""Loopback-only production-pilot QA, frozen baseline bytes, bounded evidence export."""
import http.server,pathlib,json,subprocess,re
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage4a';old={p:subprocess.check_output(['git','show','3e7c7c4:'+p],cwd=R) for p in ['index.html','config/pedestrian-admissions.json']}
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(R),**kw)
 def do_GET(self):
  path={'/__baseline/index.html':'index.html','/__baseline/registry.json':'config/pedestrian-admissions.json'}.get(self.path)
  if path:
   b=old[path];self.send_response(200);self.send_header('Content-Type','text/html' if path.endswith('.html') else 'application/json');self.send_header('Content-Length',str(len(b)));self.end_headers();self.wfile.write(b)
  else:super().do_GET()
 def do_POST(self):
  m=re.fullmatch(r'/__4a/(functional|performance)/([a-zA-Z0-9-]+)',self.path)
  if not m or self.headers.get('Origin')!='http://127.0.0.1:8006' or self.headers.get('Content-Type')!='application/json':self.send_error(403);return
  size=int(self.headers.get('Content-Length',0))
  if not 0<size<32_000_000:self.send_error(413);return
  data=json.loads(self.rfile.read(size));assert data['caseId']==m[2]
  folder=D/m[1];folder.mkdir(parents=True,exist_ok=True);p=folder/(m[2]+'.json');tmp=p.with_suffix('.tmp');tmp.write_text(json.dumps(data,separators=(',',':'))+'\n');tmp.replace(p);self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*args):pass
class Server(http.server.ThreadingHTTPServer):request_queue_size=64
try:Server(('127.0.0.1',8006),Handler).serve_forever()
except KeyboardInterrupt:pass
