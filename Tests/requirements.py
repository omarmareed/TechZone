"""Fresh isolated store, offline chat. Use the same settings as check.py."""
from client import Client
from datetime import datetime, timedelta
import re
g=Client()
a=Client("omar")
m=Client("admin")
base=dict(Name="Nova Notebook",Description="Portable computer",ImageUrl="/images/78.webp",Specifications="8 GB RAM; 128 GB SSD",Stock=4,Price="700",CategoryId=1)
def save(**kw):
    return m.post("/Admin/Save",**(base|kw))
today=datetime.now().replace(hour=0,minute=0,second=0,microsecond=0)
def date(n):return (today+timedelta(days=n)).isoformat()
assert 'validation-summary-errors' in save(Price=-1)
assert 'validation-summary-errors' in save(Stock=-1)
assert 'at most seven days' in save(Discount=40,Starts=date(0),Ends=date(8))
assert 'Product saved' in save(Discount=10,Starts=date(0),Ends=date(7))
assert g.get('/').count('class="card"')==31
details=g.get('/Shop/Details/31')
assert '<del>$700.00</del>' in details and '$630.00' in details
assert 'Nova Notebook' in g.get('/?q=nova&stock=true&sale=true&min=600&max=650')
assert 'Nova Notebook' not in g.get('/?q=nova&max=629')
assert 'Nova Notebook' not in g.get('/?category=2')
assert g.get('/?q=portable').count('Nova Notebook')>0
print('PASS product creation, count, validation, seven-day limit, category, price, discount and availability filters')
def edit(**kw):
    assert 'Product saved' in save(Id=31,originalStock=4,**kw)
a.post('/Cart/Add',id=31,quantity=2)
t=a.checkout()
edit(Price='725')
assert 'changed' in a.confirm(t)
t=a.checkout()
edit(IsHidden=True)
assert 'unavailable' in a.confirm(t)
assert 'Nova Notebook' not in g.get('/')
assert not g.ask("Nova Notebook")['products']
edit()
t=a.checkout()
edit(Stock=1)
assert 'Only 1' in a.confirm(t)
assert 'No orders yet' in a.get('/Cart/Orders')
assert '1 units in stock' in g.get('/Shop/Details/31')
print('PASS price, visibility and inventory revalidation at checkout')
assert a.confirm(a.checkout('?buy=2&quantity=2')).count('Order #1')==1
assert 'Nova Notebook' in a.get('/Cart')
assert '10 units in stock' in g.get('/Shop/Details/2')
def sorted_ids(mode):
    return re.findall(r'class="photo" href="/Shop/Details/(\d+)"',g.get('/?sort='+mode))
assert sorted_ids('popular')[0]=='2'
assert sorted_ids('low')[0]==sorted_ids('high')[-1]
assert 'Previous orders' in m.post('/Admin/Remove',id=31)
assert g.get('/').count('class="card"')==30
print('PASS Buy Now isolation, quantity, price and popularity ordering, deletion')
