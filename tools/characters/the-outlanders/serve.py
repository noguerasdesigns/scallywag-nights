import http.server,pathlib,json,re
R=pathlib.Path(__file__).resolve().parents[3]
class Handler(http.server.SimpleHTTPRequestHandler):
 def __init__(self,*a,**kw):super().__init__(*a,directory=str(R),**kw)
 def do_POST(self):
  m=re.fullmatch(r'/__outlanders/(physical|gameplay)',self.path)
  if not m or self.headers.get('Origin')!='http://127.0.0.1:8011':self.send_error(403);return
  n=int(self.headers.get('Content-Length',0))
  if not 0<n<16000000:self.send_error(413);return
  data=json.loads(self.rfile.read(n));(R/'docs/validation/the-outlanders'/f'{m[1]}.json').write_text(json.dumps(data,indent=2)+'\n');self.send_response(200);self.end_headers();self.wfile.write(b'OK')
 def log_message(self,*args):pass
class Server(http.server.ThreadingHTTPServer):request_queue_size=64
Server(('127.0.0.1',8011),Handler).serve_forever()
