"""Use disposable, empty store and loopback-only SMTP settings from Tests/README.md."""
from client import Client, concurrent, url, json
import socketserver, threading, time
received=[]
class Mailbox(socketserver.StreamRequestHandler):
 def handle(self):
  self.wfile.write(b'220 test ready\r\n')
  for line in self.rfile:
   if line.startswith(b'DATA'):
    self.wfile.write(b'354 send\r\n')
    received.append(b''.join(iter(self.rfile.readline,b'.\r\n')))
   elif line.startswith(b'QUIT'):
    self.wfile.write(b'221 bye\r\n');return
   self.wfile.write(b'250 ok\r\n')
server=socketserver.ThreadingTCPServer(('127.0.0.1',8422),Mailbox)
server.daemon_threads=True
threading.Thread(target=server.serve_forever,daemon=True).start()
def request(c,path,expected=200,**vals):
 return c.get(path,url.urlencode(dict(vals,__RequestVerificationToken=c.csrf)).encode(),expect=expected)
def picks(c):
 import re
 html=c.get('/')
 assert 'id="picks"' not in html
 return [int(x) for x in re.findall(r'data-recommendation="(\d+)"',html)]
a,b,m=map(Client,['omar','maya','admin'])
assert not picks(a)
ar=a.ask('لابتوب أقل من 800 دولار مع 16 جيجا رام')
he=a.ask('מחשב נייד עד 800 דולר עם 16 גיגה זיכרון')
assert ar['lang']=='ar' and he['lang']=='he'
for answer in [ar,he]:
 assert {p['id'] for p in answer['products']}=={6,10},answer
assert len(json.loads(a.get('/AI/History')))==2 and not json.loads(b.get('/AI/History'))
assert len(json.loads(Client('omar').get('/AI/History')))==2
request(a,'/AI/Clear')
assert not json.loads(a.get('/AI/History'))
print('PASS Arabic, Hebrew, persistent private history and deletion')
request(b,'/Shop/Rate',403,id=1,rating=4,comment='not a buyer')
a.post('/Cart/Add',id=1,quantity=2)
a.post('/Cart/Add',id=10,quantity=1)
t=a.checkout()
assert 'Order #1' in a.confirm(t)
assert 'Confirmed' in a.get('/Cart/Inbox') and 'Confirmed' not in b.get('/Cart/Inbox')
assert 'Local preview' in a.get('/Cart/Inbox')
assert 'Review' in a.get('/Shop/Details/1')
assert 'up to 500' in a.post('/Shop/Rate',id=1,rating=6,comment='wrong')
a.post('/Shop/Rate',id=1,rating=4,comment='Nice display')
a.post('/Shop/Rate',id=1,rating=5,comment='Sharp screen')
page=b.get('/Shop/Details/1')
assert 'Sharp screen' in page and 'Nice display' not in page
products=picks(a)
assert products and all(p in [6,9,11] for p in products),products
assert not picks(b) and not picks(m) and not picks(Client())
assert 'data-recommendation' not in a.get('/?q=iphone')
assert 'data-recommendation' not in a.get('/?stock=true')
assert not json.loads(a.get('/AI/History'))
print('PASS verified reviews, edit, rating limits, private recommendations, local notifications')
request(b,'/Cart/Cancel',404,id=1)
m.post('/Admin/Status',id=1,status='Processing')
with concurrent.futures.ThreadPoolExecutor(2) as pool:
 results=list(pool.map(lambda c:c.post('/Cart/Cancel',id=1),[a,Client('omar')]))
assert '7 units in stock' in a.get('/Shop/Details/1')
assert '1 units in stock' in a.get('/Shop/Details/10')
assert 'Sharp screen' not in a.get('/Shop/Details/1')
assert 'Cancelled' in a.confirm(t)
assert 'Cancelled' in a.get('/Cart/Inbox') and 'Processing' in a.get('/Cart/Inbox')
assert not picks(a)
assert 'stay closed' in m.post('/Admin/Status',id=1,status='Delivered')
a.confirm(a.checkout('?buy=10'))
m.post('/Admin/Status',id=2,status='Shipped')
assert 'Only pending' in a.post('/Cart/Cancel',id=2)
assert 'Out of stock' in a.get('/Shop/Details/10')
print('PASS concurrent cancellation, inventory, review and order restrictions')
c=Client()
c.get('/Account/Register')
c.post('/Account/Register',FullName='Lara Noor',Email='lara@example.org',Password='Demo!2027')
ticket=c.checkout('?buy=2')
c.confirm(ticket);c.confirm(ticket)
for _ in range(15):
 if 'Sent to SMTP' in c.get('/Cart/Inbox'):break
 time.sleep(1)
assert len(received)==1 and b'lara@example.org' in received[0],len(received)
print('PASS one SMTP confirmation to loopback receiver after repeated payment')

assert picks(c) and 2 not in picks(c)
assert all(i in [8,22,23,24,26,27,28,29,30] for i in picks(c))
print('PASS homepage iPhone recommendations and exclusions')
