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
items={};champs={}
for a in tsv('wiki.tsv'):
    if a[0]=='I':items[a[1]]=dict(n=a[2],l=int(a[3]),s={k:num(v) for k,v in (x.split('=') for x in a[4:])})
for a in tsv('market.tsv'):
    if a[0]=='P':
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
# Yol tahmini için hangi eşyanın hangi yolda hangi düğümü parlattığı ve Ornn şaheserlerinin adları (uygulamadaki danisman.tsv).
work={}
for a in tsv('danisman.tsv'):
    if a[0]=='I':
        items.setdefault(a[1],dict(n=a[2]))
        if a[9]:work[a[9]]=a[1]
    elif a[0]=='N' and a[2]!='root':
        glow=champs[a[1]].setdefault('glow',[{},{},{}])['xyz'.index(a[2][0])]
        for k in filter(None,a[14].split(',')):glow.setdefault(k,[]).append(a[3])
# Davet kodu ve bağlantı yalnız Support.cs'te yazılıdır.
c=(K/'Support.cs').read_text('utf-8-sig');code=re.search(r'string Code="(\w+)"',c).group(1);link=re.search(r'string Link="([^"]+)"\+Code;',c).group(1)+code
assert len(champs)==19 and all(len(p[1])==7 for c in champs.values() for p in c['paths']) and all(len(c['glow'])==3 and all(c['glow']) for c in champs.values()) and link.startswith('https://legendsidle.lol/')
data=dict(date='28.12.2026',invite=dict(code=code,link=link),champs=sorted(champs.values(),key=lambda c:c['name']),items=items,work=work)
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
            pay=dict(shared=True,at=max(q['time'] for q in out),readings=out,own=[])
            (Y/'ilk15.js').write_text('// İsimsiz İlk 15. SiteVeri.py --paket üretir.\nvar PAYLAS='+json.dumps(pay,ensure_ascii=False,separators=(',',':'))+';\n','utf8',newline='\n')
            print('İlk 15:',', '.join(q['c'] for q in out))
    (Y/'index.html').write_text(h.replace(t,'<script src="ilk15.js"></script>' if (Y/'ilk15.js').exists() else ''),'utf8',newline='\n')
    for f in Y.rglob('*'):
        if f.suffix in ('.js','.html','.css'):
            x=f.read_text('utf8');assert 'YEREL={' not in x and not any('"'+n+'"' in x for n in names),f
    print('Paket hazır:',Y,sum(f.is_file() for f in Y.rglob('*')),'dosya')
