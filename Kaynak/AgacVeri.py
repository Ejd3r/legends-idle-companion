# Kabiliyet ağaçlarının ikon yerlerini ve resimlerini tek dosyaya toplar: outputs/Kaynak/agac.tsv
# Kaynak: kayıtlı wiki sayfaları (work/wiki-20261229/tr/arvores__*.html) ve work/agac-ikon içindeki 86 resim.
# Sıra: WikiVeri.py, DanismanVeri.py, sonra bu. WikiVeri.py kaynaklar.json'u baştan yazar, bu betik resim adreslerini yeniden ekler.
# R  ad  adres  base64   |   N  şampiyon  düğüm  resim  x  y  boy   (N satırları ekrandaki sırayla: yol yol, yukarıdan aşağıya)
import re,html,json,base64,io,sys,collections
from pathlib import Path
from PIL import Image
sys.stdout.reconfigure(encoding='utf8')
K=Path(__file__).resolve().parents[2];IK=K/'work/agac-ikon'
nodes=collections.defaultdict(dict)
for l in open(K/'outputs/Kaynak/danisman.tsv',encoding='utf-8-sig'):
    a=l.rstrip('\n').split('\t')
    if a[0]=='N': nodes[a[1]][a[2]]=(a[5],int(a[6]),a[3])
out=[];used={};size={};eksik=[]
def pic(name):
    if name not in used:
        b=(IK/name).read_bytes();im=Image.open(io.BytesIO(b));size[name]=im.size;used[name]=b
    return size[name]
for key in sorted(nodes):
    t=(K/f'work/wiki-20261229/tr/arvores__{key}.html').read_text(encoding='utf8')
    i=t.index('<div class="arvore">');s=t[i:t.index('id="como-ler"')];seen=[]
    def add(nid,cls,style):
        style=html.unescape(style)
        m=re.search(r'background-image:url\([\'"]?/static/skills/([\w.-]+)[\'"]?\)',style)
        if m:
            name='skills__'+m.group(1);w,h=pic(name);x=y=0;assert w==h and w in(42,64),(name,w,h);box=w
        elif 'background-image' in style:
            # Onaylanan 86 resmin dışında kalan tek ikon (Twitch'in kökü). Resim yoksa uygulama harf çizer.
            m=re.search(r'/static/arvore/([\w.-]+)',style);name='arvore__'+m.group(1);x=y=0;eksik.append((key,nid,m.group(0)))
            if (IK/name).exists(): w,h=pic(name);assert w==h,(name,w,h);box=w
            else: name='';box=0
        else:
            kind=[c for c in cls.split() if c in('talent','ap','ad')];assert len(kind)==1,(key,nid,cls)
            name='arvore__'+{'talent':'talentos'}.get(kind[0],kind[0])+'.png';p=re.search(r'background-position:\s*(-?\d+)(?:px)?\s+(-?\d+)(?:px)?',style);assert p,(key,nid,style)
            x,y=-int(p.group(1)),-int(p.group(2));w,h=pic(name);box=32;assert 0<=x<=w-32 and 0<=y<=h-32 and x%32==0 and y%32==0,(key,nid,x,y,w,h)
        seen.append(nid);out.append(('N',key,nid,name,str(x),str(y),str(box)))
    ramos=s.split('<div class="ramo">')[1:];assert len(ramos)==3
    for w,r in enumerate(ramos):
        for f in r.split('<div class="fileira">')[1:]:
            for m in re.findall(r'<a href="#(\w+)" class="no (\w+)[^"]*".*?<i class="([^"]+)" style="([^"]+)"',f):
                if m[0]!='root' and m[0][0]=='xyz'[w]: add(m[0],m[2],m[3])
    m=re.search(r'<a href="#root"[^>]*>.*?<i class="([^"]+)" style="([^"]+)"',s)
    if m: add('root',m.group(1),m.group(2))
    else: print(key,'kök için sayfada resim yok');add('root','',f'background-image:url(/static/skills/{key}-p.png)')
    assert sorted(seen)==sorted(nodes[key]) and len(seen)==52,(key,len(seen),set(nodes[key])-set(seen))
    rows=[nodes[key][n][1] for n in seen[:-1]];
    for w in range(3): q=[nodes[key][n][1] for n in seen if n[0]=='xyz'[w]];assert q==sorted(q,reverse=True),(key,w,q)
res=[('R',n,'https://wiki.legendsidle.lol/static/'+n.replace('__','/').replace('arvore/','arvore/'),base64.b64encode(b).decode()) for n,b in sorted(used.items())]
yok=sorted(p.name for p in IK.glob('*.png') if p.name not in used)
print('özel resim:',eksik)
print(len(out),'düğüm',len(res),'resim',sum(len(b) for b in used.values()),'bayt','kullanılmayan:',yok)
(K/'outputs/Kaynak/agac.tsv').write_text('\n'.join('\t'.join(r) for r in res+out)+'\n',encoding='utf8',newline='\n')
print((K/'outputs/Kaynak/agac.tsv').stat().st_size)
# Kaynak adresleri veri kaydına eklenir (outputs/Veri/kaynaklar.json). Tekrar çalışınca aynı adres iki kez yazılmaz.
V=K/'outputs/Veri/kaynaklar.json';ham=V.read_text(encoding='utf8');liste=json.loads(ham);var={k['adres'] for k in liste}
yeni=[dict(adres=k['adres'],okundu=k['okundu'].replace(' ','T')+':00+03:00',sha256=k['sha256']) for k in json.load(open(IK/'kaynak.json',encoding='utf8')) if k['adres'] not in var]
if yeni: V.write_text(json.dumps(liste+yeni,ensure_ascii=False,indent=1)+('\n' if ham.endswith('\n') else ''),encoding='utf8',newline='\n')
print('kaynak kaydı',len(liste),'->',len(liste)+len(yeni))
