"""Optional manual integration check against a running localhost store with AI configured.
No customer login, payment, data changes or API key in this script. It creates a guest chat.
Run on the initial catalog. Sends two product questions to your configured service.
"""
from client import Client
shop=Client()
home=shop.get('/')
if 'Offline catalog search' in home:
    raise SystemExit('Offline mode. Configure AI in User Secrets and restart the MVC server.')
result=shop.ask('Laptop under $800 with 16 GB RAM')
assert result['mode']=='AI' and 1<=len(result['products'])<=3, result
for p in result['products']:
    assert p['stock']>0 and float(p['price'].strip('$').replace(',',''))<800, p
    assert '16 GB RAM' in p['specifications'], p
print('PASS configured AI endpoint and catalog matches')
comparison=shop.ask('Compare iPhone 13 Pro and Galaxy S10')
assert {p['name'] for p in comparison['products']}=={'iPhone 13 Pro','Galaxy S10'}, comparison
print('PASS comparison')
assert shop.ask('Show laptops',True)['message']
assert 'Explore products' in shop.get('/')
print('PASS simulated 503 and continued browsing')
