# Wikide bulunamayan, çelişen ya da yorumla doldurulan bilgilerin listesi. Çalıştır: python EksikVeri.py
import json,os,sys
sys.stdout.reconfigure(encoding='utf8')
V=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Veri')
def L(f):
    with open(os.path.join(V,f+'.json'),encoding='utf8') as h:return json.load(h)
e,s,g=L('esyalar'),L('sampiyonlar'),L('etiketler')
u='https://wiki.legendsidle.lol/tr/'
giy={k:v for k,v in e.items() if v['sinif'] not in('junk','consumable')}
tetiksiz=sorted(v['ad']['tr'] for v in giy.values() if v['pasifler'] and not any((p.get('tr') or {}).get('tetik') for p in v['pasifler']))
elle=sorted(k for k,v in g['esyalar'].items() if v['elle'])
evrim=sorted({b if isinstance(b,str) else json.dumps(b,ensure_ascii=False) for v in giy.values() for b in v['evrim']})
niteliksiz=sorted(v['ad']['tr'] for v in giy.values() if not v['nitelikler'])
r=[
 dict(tur='eksik',baslik='Hasar hesabı (DPS)',aciklama='Wiki tam bir hasar formülü vermiyor ve oyunda ölçüm yapılmadı. Uygulama yüzde hasar artışı söylemez.',kaynak=[u+'sistemas/atributos']),
 dict(tur='eksik',baslik='Oyuncuların yetenek dağılımı',aciklama='Oyun başka oyuncunun ağacını göstermiyor. Bütün rotalar öneridir.',kaynak=[]),
 dict(tur='eksik',baslik='Pasif ve Ornn şaheseri sayılarının üst kademeleri',aciklama='Wiki bu sayıları eşyanın ilk kademesi için yazıyor; üst kademe değeri metinde yoksa bilinmiyor.',kaynak=[u+'itens/criafendas']),
 dict(tur='eksik',baslik='Wikide tetik listesi olmayan pasifler',adet=len(tetiksiz),aciklama='Bu eşyaların sayfası, pasifi hangi yeteneğin tetiklediğini liste olarak vermiyor. Tetik, pasif metninden okundu.',liste=tetiksiz,kaynak=[u+'itens']),
 dict(tur='eksik',baslik='Top 15 kayıtlarında kademe, mücevher ve büyü yuvası',aciklama='Kayıtlarda yok. Kademe için seviyenin izin verdiği en yüksek kademe varsayılır; mücevher ve büyü yuvası hesaba girmez.',kaynak=[]),
 dict(tur='eksik',baslik='Okunmayan kalite ve yükseltme',aciklama='Kayıtta kalite okunmadıysa A, yükseltme okunmadıysa +0 sayılır.',kaynak=[]),
 dict(tur='celiski',baslik='İlk puan sıfırlama bedeli',aciklama='Yetenek ağaçları sayfası ilk sıfırlamanın 500.000 altın olduğunu, Nitelikler sayfası ücretsiz olduğunu yazıyor.',kaynak=[u+'sistemas/arvores',u+'sistemas/atributos']),
 dict(tur='celiski',baslik='Tetik listesi ile pasif metni uyuşmayan eşyalar',adet=len(g['tetik_farki']),aciklama='Sıra: eşya, listedeki tetik, metindeki tetik.',liste=g['tetik_farki'],kaynak=[u+'itens']),
 dict(tur='yorum',baslik='Elle verilen pasif ağırlıkları',adet=len(elle),aciklama='0–3 arası etki, resmî metin okunarak elle verildi (Kaynak/pasif-yorum.tsv). Oyunda ölçülmedi.',liste=elle,kaynak=[]),
 dict(tur='yorum',baslik='Uyum puanındaki ağırlıklar',aciklama='Nitelik, pasif, düğüm ve resmî set payları bizim yorumumuzdur. Resmî sete dahil eşya küçük bir artı alır. Top 15 kullanımı puana girmez.',kaynak=[]),
 dict(tur='kapsam',baslik='Niteliği olmayan eşya',adet=len(niteliksiz),aciklama='Öneri listesine alınmadı.',liste=niteliksiz,kaynak=[u+'itens']),
]
json.dump(dict(hazirlandi='2026-12-29',maddeler=r),open(os.path.join(V,'eksikler.json'),'w',encoding='utf8'),ensure_ascii=False,indent=1)
ad=dict(eksik='Eksik',celiski='Çelişki',yorum='Yorum',kapsam='Kapsam dışı')
o=['# Eksik, çelişen ve yoruma dayanan bilgiler','','Resmî wiki 29.12.2026 tarihinde okundu. Burada yazanlar tahminle doldurulmadı.','']
for x in r:
    o+=['## '+ad[x['tur']]+': '+x['baslik']+(' ('+str(x['adet'])+')' if 'adet' in x else ''),'',x['aciklama']]
    if x.get('liste'):o+=['','; '.join(y if isinstance(y,str) else ' → '.join(y) for y in x['liste'])]
    if x['kaynak']:o+=['','Kaynak: '+', '.join(x['kaynak'])]
    o+=['']
open(os.path.join(V,'EKSİKLER.md'),'w',encoding='utf8').write('\n'.join(o))
print([(x['baslik'],x.get('adet')) for x in r]);print(niteliksiz,tetiksiz[:6])
