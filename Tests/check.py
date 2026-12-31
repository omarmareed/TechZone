from client import Client, concurrent
g=Client()
assert g.get('/').count('class="card"')==30
assert 'Sign in' in g.get('/Cart/Checkout?buy=1')
assert 'Lenovo Yoga 920' in g.get('/?q=yog')
assert 'Lenovo Yoga 920' not in g.get('/?min=850')
assert g.ask('Laptop under $800 with 16 GB RAM')['products']
assert len(g.ask('Compare iPhone 13 Pro and Galaxy S10')['products'])==2
assert g.ask('hello',True)['message']
assert 'TechZone' in g.get('/')
print('PASS catalog, filters, assistant, API failure and guest checkout')
a,b,admin=map(Client,['omar','maya','admin'])
assert 'Access denied' in a.get('/Admin',expect=403)
assert 'Store dashboard' in admin.get('/Admin')
assert 'Edit product' in admin.get('/Admin/Edit/1')
assert 'added to your bag' in a.post('/Cart/Add',id=1,quantity=2)
t=a.checkout()
assert 'declined' in a.confirm(dict(t,outcome='fail'))
assert '7 units in stock' in a.get('/Shop/Details/1')
with concurrent.futures.ThreadPoolExecutor(2) as pool:
 results=list(pool.map(a.confirm,[t,t]))
assert all('Order #1' in x for x in results)
assert '5 units in stock' in a.get('/Shop/Details/1')
assert a.get('/Cart/Orders').count('Order #')==1
b.get('/Cart/Orders/1',expect=404)
assert 'Order status updated' in admin.post('/Admin/Status',id=1,status='Shipped')
assert 'Shipped' in a.get('/Cart/Orders')
print('PASS authentication, failed payment, concurrent duplicate submission, order privacy and shipping')
clients=[a,b]
tickets=[c.checkout('?buy=10') for c in clients]
with concurrent.futures.ThreadPoolExecutor(2) as pool:
 results=list(pool.map(lambda pair:pair[0].confirm(pair[1]),zip(clients,tickets)))
assert sum('Order #2' in x for x in results)==1
assert 'Out of stock' in b.get('/Shop/Details/10')
assert 'Previous orders are preserved' in admin.post('/Admin/Remove',id=1)
assert 'MacBook Pro' in a.get('/Cart/Orders')
assert g.get('/').count('class="card"')==29
print('PASS simultaneous last-unit purchase, historical orders and removal')
