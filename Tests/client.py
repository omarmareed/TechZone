"""Run only against a new, disposable TechZone database. Python 3, standard library."""
import urllib.request as req,urllib.parse as url,ssl,http.cookiejar as jar,re,json,concurrent.futures,urllib.error
base='https://localhost:7284'
class Client:
 def __init__(self,user=None):
  self.net=req.build_opener(req.ProxyHandler({}),req.HTTPCookieProcessor(jar.CookieJar()),req.HTTPSHandler(context=ssl._create_unverified_context()))
  if user:
   self.get('/Account/Login')
   page=self.post('/Account/Login',Email=user+'@techzone.test',Password='Admin!2027' if user=='admin' else 'Shop!2027')
   assert 'Sign out' in page,page[:120]
 def get(self,path,data=None,headers={},expect=200):
  try:r=self.net.open(req.Request(base+path,data,headers),timeout=30)
  except urllib.error.HTTPError as e:r=e
  t=r.read().decode()
  assert r.status==expect,(path,r.status,t[:200])
  match=re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',t)
  if match:self.csrf=match[1]
  return t
 def post(self,path,**values):
  return self.get(path,url.urlencode(dict(values,__RequestVerificationToken=self.csrf)).encode())
 def ask(self,q,fail=False):
  return json.loads(self.get('/AI/Ask',json.dumps(dict(text=q,fail=fail)).encode(),{'Content-Type':'application/json','RequestVerificationToken':self.csrf},503 if fail else 200))
 def checkout(self,buy=''):
  t=self.get('/Cart/Checkout'+buy)
  token=re.search('name="token" value="([^"]+)"',t)
  assert token,t[:100]
  return dict(token=token[1],outcome='success',__RequestVerificationToken=self.csrf)
 def confirm(self,d):return self.get('/Cart/Pay',url.urlencode(d).encode())
