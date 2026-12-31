import threading, http.server, json
from client import Client
class Endpoint(http.server.BaseHTTPRequestHandler):
 def do_POST(self):
  assert self.headers['Authorization']=='Bearer local-check'
  body=json.loads(self.rfile.read(int(self.headers['Content-Length'])))
  q=json.loads(body['messages'][1]['content'])
  assert 'catalog' in q
  data={'intent':'recommend','ids':[99999,13,1,2,6,6,10,11],'price':'7.00'}
  if q['question']=='none':data['ids']=[13,99999]
  if q['question']=='compare':data={'intent':'compare','ids':[1,2]}
  if q['question']=='battery':data={'intent':'detail','ids':[1],'feature':'unlisted battery'}
  self.send_response(200)
  self.end_headers()
  self.wfile.write(json.dumps({'choices':[{'message':{'content':json.dumps(data)}}]}).encode())
server=http.server.HTTPServer(('127.0.0.1',8271),Endpoint)
threading.Thread(target=server.serve_forever,daemon=True).start()
c=Client()
c.get('/')
for text,ids in [('Laptop under $800 with 16 GB RAM',[6,10]),('none',[]),('compare',[1,2]),('battery',[1]),('all',[1,2,6])]:
 r=c.ask(text)
 print(text,r['message'],flush=True)
 assert [p['id'] for p in r['products']]==ids,r
 if text=='battery':assert r['products'][0]['unavailable']
 assert all(p['price']!='$7.00' for p in r['products'])
print('PASS API contract, stock, budget, invalid IDs, deduplication, missing features and cap')
assert not c.ask('Laptop with 512 GB RAM')['products']
assert not c.ask('Samsung laptop under $800')['products']
assert [p['id'] for p in c.ask('Laptop between $690 and $700')['products']]==[6]
print('PASS RAM versus storage, brand mismatch and budget range')
