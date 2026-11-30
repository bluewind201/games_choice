"""dec2.py <tool-result.txt> name0 [name1..] : pull every data:image URI found (any wrapper) -> .webp + .jpg"""
import json,re,base64,sys
from PIL import Image
f,names=sys.argv[1],sys.argv[2:]
t=''.join(x.get('text','') for x in json.load(open(f)))
for n,m in zip(names,re.finditer(r'data:image/\w+;base64,([A-Za-z0-9+/=]+)',t)):
    open(n+'.webp','wb').write(base64.b64decode(m.group(1))); Image.open(n+'.webp').convert('RGB').save(n+'.jpg',quality=88); print(n)
