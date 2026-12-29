# Site verisini masaüstü uygulamasının kaynak tablolarından üretir. Oyuncu verisi içermez.
# Kullanım: python SiteVeri.py
# Yayın paketi: python SiteVeri.py --paket  (Site-Yayin klasörünü yazar; İlk 15 oyuncu adları olmadan girer, kendi kayıtların girmez)
# Pillow gerekir (pip install pillow).
import base64,io,json,re
from PIL import Image
from pathlib import Path
K=Path(__file__).resolve().parent;S=K.parent/'Site'
def tsv(n):return [l.split('\t') for l in (K/n).read_text('utf-8-sig').splitlines() if l and not l.startswith('#')]
num=lambda s:None if s=='' else float(s) if '.' in s else int(s)
items={};trees=[];champs={};zones=[];levels=[]
for a in tsv('wiki.tsv'):
    if a[0]=='C':trees.append(dict(key=a[1],order=a[2],branches=a[3:6],nodes=[]))
    elif a[0]=='N':trees[-1]['nodes'].append([a[2],int(a[3]),int(a[4]),int(a[5]),a[6] if len(a)>6 else ''])
    elif a[0]=='I':items[a[1]]=dict(n=a[2],l=int(a[3]),s={k:num(v) for k,v in (x.split('=') for x in a[4:])})
for a in tsv('market.tsv'):
    if a[0]=='L':levels.append([num(a[2]),num(a[3])])
    elif a[0]=='B':zones.append([a[1],int(a[2]),int(a[3]),int(a[4]),a[5]])
    elif a[0]=='P':
        i=items.setdefault(a[1],dict(n=a[2]));i['p']=dict(t=int(a[3]),b=[num(x) for x in a[4:11]],a={int(x.split(':')[0]):num(x.split(':')[1]) for x in a[11].split(';') if x})
for a in tsv('sets.tsv'):
    c=champs.setdefault(a[0],dict(key=a[0],name=a[1],paths=[]));keys=[]
    for x in a[3:]:
        k,n=x.split('=');items.setdefault(k,dict(n=n));keys.append(k)
    c['paths'].append([a[2],keys])
icons={a[0]:(a[1],a[2]) for a in tsv('icons.tsv')};n=0
draw=[i for i in items.values() if i['n'] in icons]
sheet=Image.new('RGBA',(512,32*((len(draw)+15)//16)))
for n,i in enumerate(draw):
    im=Image.open(io.BytesIO(base64.b64decode(icons[i['n']][1]))).convert('RGBA');assert im.size==(32,32),i['n']
    sheet.paste(im,(n%16*32,n//16*32));i['i']=n
sheet.save(S/'esyalar.png',optimize=True);n=len(draw)
why=re.search(r'Why=\{(.*?)\n \};',(K/'Model.cs').read_text('utf-8-sig'),re.S).group(1)
why=[re.findall(r'"([^"]*)"',l) for l in why.strip().splitlines()]
assert len(champs)==19 and len(trees)==4 and all(len(t['nodes'])==52 for t in trees) and len(levels)==500 and [len(w) for w in why]==[3]*4 and all(len(p[1])==7 for c in champs.values() for p in c['paths'])
data=dict(date='28.12.2026',champs=sorted(champs.values(),key=lambda c:c['name']),items=items,trees=trees,why=why,zones=zones,levels=levels)
(S/'veri.js').write_text('// SiteVeri.py üretir. Kaynak: wiki.legendsidle.lol\nvar VERI='+json.dumps(data,ensure_ascii=False,separators=(',',':'))+';\n','utf8',newline='\n')
print(len(items),'eşya',n,'görsel',(S/'veri.js').stat().st_size//1024,'KB')
import sys
if '--paket' in sys.argv:
    import shutil
    Y=K.parent/'Site-Yayin'
    if Y.exists():shutil.rmtree(Y)
    shutil.copytree(S,Y,ignore=shutil.ignore_patterns('yerel'))
    h=(Y/'index.html').read_text('utf8');t='<script src="yerel/kayitlarim.js"></script>';assert h.count(t)==1
    names=set();src=S/'yerel/kayitlarim.js'
    if src.exists():
        x=src.read_text('utf-8-sig');d=json.loads(x[x.index('{'):x.rindex('}')+1]);out=[]
        for q in d['readings']:
            names|={w['player'] for w in q['rows']}
            out.append(dict(c=q['c'],time=q['time']+'+03:00',rows=[dict(rank=w['rank'],player=str(w['rank'])+'. oyuncu',level=w['level'],power=w['power'],seen=w['seen']+'+03:00',gear=w['gear']) for w in q['rows']]))
        if out:
            pay=dict(shared=True,at=max(q['time'] for q in out),readings=out,own=[],history=[],hunts=[],plans=[])
            (Y/'ilk15.js').write_text('// İsimsiz İlk 15. SiteVeri.py --paket üretir.\nvar PAYLAS='+json.dumps(pay,ensure_ascii=False,separators=(',',':'))+';\n','utf8',newline='\n')
            print('İlk 15:',', '.join(q['c'] for q in out))
    (Y/'index.html').write_text(h.replace(t,'<script src="ilk15.js"></script>' if (Y/'ilk15.js').exists() else ''),'utf8',newline='\n')
    for f in Y.rglob('*'):
        if f.suffix in ('.js','.html','.css'):
            x=f.read_text('utf8');assert 'YEREL={' not in x and not any('"'+n+'"' in x for n in names),f
    print('Paket hazır:',Y,sum(f.is_file() for f in Y.rglob('*')),'dosya')
