# -*- coding: utf-8 -*-
"""Resmî wiki sayfalarını (yerel kopya) yapılandırılmış veriye çevirir.

Girdi : work/wiki-20261229/{tr,pt}/*.html ve dizin.json (adres, okunma zamanı, özet)
Çıktı : outputs/Veri/agaclar.json, sampiyonlar.json, esyalar.json, kaynaklar.json
Kullanım: python WikiVeri.py [agac] [sampiyon] [esya] [kaynak]   (boşsa hepsi, ayrı süreçlerde)
Sayfada bulunamayan alan boş bırakılır ve Veri/eksikler.json içine yazılır. Tahmin yapılmaz.
"""
import re, os, sys, json, html, glob
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
WIKI = os.path.normpath(os.path.join(HERE, '..', '..', 'work', 'wiki-20261229'))
OUT = os.path.normpath(os.path.join(HERE, '..', 'Veri'))
GRADES = ['D', 'C', 'B', 'A', 'S', 'SS', 'SSS']
LANGS = ('tr', 'pt')


def plain(s):
    """Etiketsiz tek satır metin."""
    s = re.sub(r'<br\s*/?>', '; ', s)
    s = re.sub(r'</(p|li|div|h\d|dt|dd|tr)>', ' ', s)
    return re.sub(r'\s+', ' ', html.unescape(re.sub(r'<[^>]+>', '', s))).strip()


def load(lang, name):
    path = os.path.join(WIKI, lang, name + '.html')
    if not os.path.exists(path):
        return None
    s = open(path, encoding='utf8').read()
    m = re.search(r'<main id="texto">(.*?)</main>', s, re.S)
    return m.group(1) if m else s


def section(s, ident):
    """<h2 id=ident> başlığından sonraki <h2>'ye kadar."""
    m = re.search(r'<h2 id="%s"[^>]*>.*?</h2>(.*?)(?=<h2 |\Z)' % re.escape(ident), s, re.S)
    return m.group(1) if m else ''


def number(s):
    """'%5,2' -> 5.2 , '1.031' -> 1031 , '14 B' / '14 mil' -> 14000. Okunamazsa None."""
    t = plain(s).replace('\u2212', '-').replace('\xa0', ' ')
    m = re.search(r'(-?\d[\d.]*)(?:,(\d+))?\s*(B|Mn|mil|mi)?\b', t)
    if not m:
        return None
    v = float(m.group(1).replace('.', '') + '.' + (m.group(2) or '0'))
    return round(v * {'B': 1e3, 'mil': 1e3, 'Mn': 1e6, 'mi': 1e6}.get(m.group(3), 1), 4)


def table(s):
    """İlk tablonun hücreleri: [[başlıklar], [satır], ...]"""
    m = re.search(r'<table[^>]*>(.*?)</table>', s, re.S)
    return [[plain(c) for c in re.findall(r'<t[hd][^>]*>(.*?)</t[hd]>', tr, re.S)] for tr in re.findall(r'<tr[^>]*>(.*?)</tr>', m.group(1), re.S)] if m else []


# ---------------------------------------------------------------- ağaçlar
def tree(key):
    miss, langs = [], {}
    for lang in LANGS:
        s = load(lang, 'arvores__' + key)
        if s is None:
            miss.append('%s ağaç sayfası (%s) yok' % (key, lang))
            continue
        d = {'yollar': [], 'dugum': {}, 'kombo': {}}
        order = re.search(r'(Yetenekler kendiliğinden açılır|As habilidades)[^<]*', s)
        d['acilis'] = plain(order.group(0)) if order else None
        for part in re.findall(r'(<h2 id="[^"]+"[^>]*>.*?)(?=<h2 |\Z)', s, re.S):
            hid, title = re.match(r'<h2 id="([^"]+)"[^>]*>(.*?)</h2>', part, re.S).groups()
            if hid == 'combinacoes':
                for cid, body in re.findall(r'<li id="([^"]+)">(.*?)</li>', part, re.S):
                    d['kombo'][cid] = {'ad': plain(re.search(r'<strong[^>]*>(.*?)</strong>', body, re.S).group(1)),
                                       'dugumler': re.findall(r'href="#([a-z0-9]+)"', body),
                                       'etki': plain(body.split('):', 1)[1]) if '):' in body else None}
                continue
            if 'class="talentos"' not in part:
                continue
            if hid != 'raiz':
                head = re.findall(r'<p>(.*?)</p>', part.split('<div class="tab">')[0], re.S)
                d['yollar'].append({'id': hid, 'ad': plain(title), 'tarz': plain(head[0]) if head else None,
                                    'set': re.findall(r'href="/(?:tr/)?itens/([a-z0-9-]+)"', head[1]) if len(head) > 1 else []})
            row, gate = 0, 0
            for tr in re.findall(r'<tr[^>]*>.*?</tr>', part, re.S):
                g = re.search(r'<th class="grupo"[^>]*>(.*?)</th>', tr, re.S)
                if g:
                    nums = re.findall(r'\d+', plain(g.group(1)))
                    row = int(nums[0]) if nums else 0
                    gate = int(nums[1]) if len(nums) > 1 else 0
                    continue
                nid = re.match(r'<tr id="([^"]+)"', tr)
                if not nid:
                    continue
                cells = re.findall(r'<td>(.*?)</td>', tr, re.S)
                small = plain(re.search(r'<small>(.*?)</small>', cells[0], re.S).group(1))
                skill = plain(re.search(r'<span class="de-que">(.*?)</span>', cells[0], re.S).group(1))
                nums = [int(x) for x in re.findall(r'\d+', small[len(skill):])]
                feat = re.search(r'<p class="facanha">(.*?)</p>', cells[1], re.S)
                shine = re.search(r'<small>(.*?)</small>', cells[1], re.S)
                effects = [plain(p) for p in re.findall(r'<p>(.*?)</p>', cells[1], re.S)]
                d['dugum'][nid.group(1)] = {
                    'ad': plain(re.search(r'<b>(.*?)</b>', cells[0], re.S).group(1)), 'yetenek': skill, 'sira': row, 'kapi': gate,
                    'rutbe': nums[0], 'puan': sum(nums[1:]), 'adimlar': nums[1:] if len(nums) > 2 else None,
                    'etki': effects, 'sart': re.sub(r'^[^:]+:\s*', '', plain(feat.group(1))) if feat else None,
                    'parlar': re.findall(r'/itens/([a-z0-9-]+)"', shine.group(1)) if shine else []}
        langs[lang] = d
    if 'tr' not in langs or 'pt' not in langs:
        return key, None, miss
    a, b = langs['tr'], langs['pt']
    if list(a['dugum']) != list(b['dugum']):
        miss.append(key + ': TR ve PT düğüm listesi farklı')
    nodes = []
    for nid, n in a['dugum'].items():
        p = b['dugum'].get(nid)
        if p is None:
            miss.append('%s/%s PT karşılığı yok' % (key, nid))
            p = {'ad': None, 'yetenek': n['yetenek'], 'etki': [], 'sart': None}
        elif (p['puan'], p['rutbe'], p['kapi'], p['parlar']) != (n['puan'], n['rutbe'], n['kapi'], n['parlar']):
            miss.append('%s/%s TR ve PT sayıları farklı' % (key, nid))
        if not n['etki']:
            miss.append('%s/%s etkisi yok' % (key, nid))
        nodes.append({'id': nid, 'ad': {'tr': n['ad'], 'pt': p['ad']}, 'yetenek': {'tr': n['yetenek'], 'pt': p['yetenek']},
                      'sira': n['sira'], 'kapi': n['kapi'], 'rutbe': n['rutbe'], 'puan': n['puan'], 'adimlar': n['adimlar'],
                      'etki': {'tr': n['etki'], 'pt': p['etki']}, 'sart': {'tr': n['sart'], 'pt': p['sart']}, 'parlar': n['parlar']})
    return key, {'kaynak': {'tr': 'https://wiki.legendsidle.lol/tr/arvores/' + key, 'pt': 'https://wiki.legendsidle.lol/arvores/' + key},
                 'acilis': {'tr': a['acilis'], 'pt': b['acilis']},
                 'yollar': [{'id': x['id'], 'ad': {'tr': x['ad'], 'pt': y['ad']}, 'tarz': {'tr': x['tarz'], 'pt': y['tarz']}, 'set': x['set']}
                            for x, y in zip(a['yollar'], b['yollar'])],
                 'dugumler': nodes,
                 'kombolar': [{'id': k, 'ad': {'tr': v['ad'], 'pt': b['kombo'].get(k, {}).get('ad')}, 'dugumler': v['dugumler'],
                               'etki': {'tr': v['etki'], 'pt': b['kombo'].get(k, {}).get('etki')}} for k, v in a['kombo'].items()]}, miss


# ---------------------------------------------------------------- şampiyonlar
def skills(s):
    out = {}
    for block in re.findall(r'<section class="golpe">(.*?)</section>', s, re.S):
        h = re.search(r'<h3 id="([pqwer])"[^>]*>(.*?)</h3>', block, re.S)
        if not h:
            continue
        info = {plain(k): plain(v) for k, v in re.findall(r'<dt>(.*?)</dt><dd>(.*?)</dd>', re.search(r'<dl class="dados-golpe">(.*?)</dl>', block, re.S).group(1), re.S)} \
            if '<dl class="dados-golpe">' in block else {}
        body = re.search(r'<div class="corpo-golpe">(.*?)(?=<details|<div class="tab"|\Z)', block, re.S)
        eff = re.search(r'<dl class="efeitos-golpe">(.*?)</dl>', block, re.S)
        table = []
        t = re.search(r'<table class="por-zona">(.*?)</table>', block, re.S)
        if t:
            group = ''
            for tr in re.findall(r'<tr>(.*?)</tr>', t.group(1), re.S):
                g = re.search(r'<th class="grupo"[^>]*>(.*?)</th>', tr, re.S)
                if g:
                    group = plain(g.group(1))
                    continue
                tds = [plain(x) for x in re.findall(r'<td[^>]*>(.*?)</td>', tr, re.S)]
                if len(tds) > 1:
                    table.append([group, tds[0]] + tds[1:])
        out[h.group(1).upper()] = {'ad': plain(h.group(2)).split('·', 1)[-1].strip(), 'bilgi': info,
                                   'aciklama': ' '.join(plain(p) for p in re.findall(r'<p>(.*?)</p>', body.group(1), re.S)) if body else '',
                                   'degerler': [[plain(k), plain(v)] for k, v in re.findall(r'<dt>(.*?)</dt><dd>(.*?)</dd>', eff.group(1), re.S)] if eff else [],
                                   'tablo': table}
    return out


def champion(key):
    miss, langs = [], {}
    for lang in LANGS:
        s = load(lang, 'campeoes__' + key)
        if s is None:
            miss.append('%s şampiyon sayfası (%s) yok' % (key, lang))
            continue
        info = re.search(r'<table class="info k-champion">(.*?)</table>', s, re.S).group(1)
        rows = [(plain(k), v) for k, v in re.findall(r'<tr><th>(.*?)</th><td>(.*?)</td></tr>', info, re.S)]
        langs[lang] = {'ad': plain(re.search(r'<h1>(.*?)</h1>', s, re.S).group(1)), 'ozet': plain(re.search(r'<p class="sobre">(.*?)</p>', s, re.S).group(1)),
                       'bilgi': {k: plain(v) for k, v in rows}, 'aile': re.findall(r'#familia-([a-z-]+)"', info),
                       'av': [plain(x) for x in re.findall(r'<(?:p|li)>(.*?)</(?:p|li)>', section(s, 'como-caca'), re.S)],
                       'ipucu': [plain(x) for x in re.findall(r'<(?:p|li)>(.*?)</(?:p|li)>', section(s, 'dicas'), re.S)], 'yetenek': skills(s),
                       'seviye': table(section(s, 'atributos-por-nivel'))}
    if len(langs) < 2:
        return key, None, miss
    a, b = langs['tr'], langs['pt']
    for k in 'PQWER':
        if k not in a['yetenek'] or k not in b['yetenek']:
            miss.append('%s %s yeteneği okunamadı' % (key, k))
        elif not a['yetenek'][k]['aciklama']:
            miss.append('%s %s açıklaması yok' % (key, k))
    return key, {'kaynak': {'tr': 'https://wiki.legendsidle.lol/tr/campeoes/' + key, 'pt': 'https://wiki.legendsidle.lol/campeoes/' + key},
                 'ad': a['ad'], 'aileler': a['aile'], 'ozet': {'tr': a['ozet'], 'pt': b['ozet']}, 'bilgi': {'tr': a['bilgi'], 'pt': b['bilgi']},
                 'seviye_tablosu': a['seviye'],
                 'av': {'tr': a['av'], 'pt': b['av']}, 'ipucu': {'tr': a['ipucu'], 'pt': b['ipucu']},
                 'yetenekler': {k: {'tr': a['yetenek'].get(k), 'pt': b['yetenek'].get(k)} for k in 'PQWER'}}, miss


# ---------------------------------------------------------------- eşyalar
def who(block):
    """'Kimler' listeleri: şampiyon -> metin."""
    return {k: plain(t) for k, t in re.findall(r'<li>.*?campeoes/([a-z-]+)">[^<]*</a><span>(.*?)</span></div></li>', block, re.S)}


def triggers(block):
    """Pasifin hangi vuruşta çalıştığı: [{baslik, kim}]. Başlık ':' ile biten paragraftır, içinde bağlantı olabilir."""
    out, last = [], None
    for tag, body in re.findall(r'<(p|ul)[^>]*>(.*?)</\1>', block, re.S):
        if tag == 'p':
            t = plain(body)
            last = {'baslik': t.rstrip(':'), 'kim': {}} if t.endswith(':') else {'baslik': t, 'kim': {}, 'not': True}
            out.append(last)
        elif last is not None:
            last['kim'].update(who(body))
    return out


def item(key):
    miss, langs = [], {}
    for lang in LANGS:
        s = load(lang, 'itens__' + key)
        if s is None:
            miss.append('%s eşya sayfası (%s) yok' % (key, lang))
            continue
        info = re.search(r'<table class="info[^"]*">(.*?)</table>', s, re.S)
        d = {'ad': plain(re.search(r'<h1>(.*?)</h1>', s, re.S).group(1)), 'ozet': plain(re.search(r'<p class="sobre">(.*?)</p>', s, re.S).group(1)) if 'class="sobre"' in s else ''}
        art = re.search(r'<td class="arte".*?</td>', info.group(1), re.S) if info else None
        d['tur'] = plain(art.group(0)).split('·')[0].strip() if art else ''
        d['sinif'] = re.search(r'class="info k-([a-z-]+)', s).group(1) if re.search(r'class="info k-([a-z-]+)', s) else ''
        d['resim'] = re.search(r'/static/itens/([^"]+)\.png', art.group(0)).group(1) if art and '/static/itens/' in art.group(0) else None
        d['aile'] = re.findall(r'#familia-([a-z-]+)"', art.group(0)) if art else []
        head = plain(re.search(r'<th class="grupo" colspan="2">(.*?)</th>', info.group(1), re.S).group(1)) if info and 'grupo' in info.group(1) else ''
        nums = re.findall(r'\d+', head)
        d['kademe'] = int(nums[-1]) if nums and '(' in head else None
        sec = section(s, 'atributos-por-qualidade')
        t = re.search(r'<table class="por-zona letras">(.*?)</table>', sec, re.S)
        d['nitelik'] = []
        if t:
            cols = [plain(x) for x in re.findall(r'<th class="n">(.*?)</th>', t.group(1), re.S)]
            for tr in re.findall(r'<tr>(<td>.*?)</tr>', t.group(1), re.S):
                tds = re.findall(r'<td[^>]*>(.*?)</td>', tr, re.S)
                icon = re.search(r'/static/stats/([A-Za-z_]+)\.png', tds[0])
                d['nitelik'].append({'kod': icon.group(1) if icon else None, 'ad': plain(tds[0]), 'yuzde': '%' in plain(tds[-1]),
                                     'deger': {c: number(v) for c, v in zip(cols, tds[1:])}})
        d['etkilesim'] = {}
        inter = re.search(r'<div class="interacoes">(.*?)</details>', sec, re.S)
        if inter:
            for h, body in re.findall(r'<h3>(.*?)</h3>(.*?)(?=<h3>|\Z)', inter.group(1), re.S):
                d['etkilesim'][plain(h)] = {'kim': who(body), 'not': [plain(p) for p in re.findall(r'<p>(.*?)</p>', body, re.S)]}
        d['pasif'] = []
        for block in re.findall(r'<section class="golpe">(.*?)</section>', section(s, 'passivas'), re.S):
            name = re.search(r'<h3>(.*?)</h3>', block, re.S)
            body = re.search(r'<div class="corpo-golpe">(.*?)(?=<details|\Z)', block, re.S)
            mech = re.search(r'<div class="interacoes">(.*?)</details>', block, re.S)
            m = mech.group(1) if mech else ''
            parts = dict((plain(h), b) for h, b in re.findall(r'<h4>(.*?)</h4>(.*?)(?=<h4>|\Z)', m, re.S))
            hs = list(parts)
            champs = next((parts[h] for h in hs if re.search(r'Şampiyonlarla|Com (?:os )?campe', h)), '')
            others = next((parts[h] for h in hs if re.search(r'Diğer eşyalarla|Com outros itens', h)), '')
            if champs and not triggers(champs):
                miss.append('%s: tetik okunamadı (%s)' % (key, lang))
            notes = next((parts[h] for h in hs if re.search(r'^Notlar$|^Notas$|^Observa', h)), '')
            d['pasif'].append({'ad': plain(name.group(1)) if name else '', 'metin': plain(body.group(1)) if body else '',
                               'tetik': triggers(champs), 'esya': [plain(x) for x in re.findall(r'<(?:p|li)>(.*?)</(?:p|li)>', others, re.S)],
                               'esya_id': sorted(set(re.findall(r'/itens/([a-z0-9-]+)"', others))),
                               'not': [plain(x) for x in re.findall(r'<(?:p|li)>(.*?)</(?:p|li)>', notes, re.S)]})
        orn = section(s, 'obra-do-ornn')
        name = re.search(r'<p>[^<]*<b>(.*?)</b>', orn)
        body = re.search(r'</p><ul>(.*?)</ul>', orn, re.S)
        if orn and not (name and body):
            miss.append('%s: Ornn şaheseri okunamadı (%s)' % (key, lang))
        d['ornn'] = {'ad': plain(name.group(1)), 'etki': [plain(x) for x in re.findall(r'<li>(.*?)</li>', body.group(1), re.S)]} if name and body else None
        d['bolge'] = len(re.findall(r'/zonas/', section(s, 'como-conseguir').split('</table>')[0])) if 'como-conseguir' in s else 0
        d['evrim'] = sorted(set(re.findall(r'/itens/([a-z0-9-]+)"', section(s, 'evolucao'))))
        langs[lang] = d
    if len(langs) < 2:
        return key, None, miss
    a, b = langs['tr'], langs['pt']
    if len(a['nitelik']) != len(b['nitelik']) or len(a['pasif']) != len(b['pasif']):
        miss.append(key + ': TR ve PT sayfası farklı yapıda')
    stats = [{'kod': x['kod'], 'ad': {'tr': x['ad'], 'pt': y['ad']}, 'yuzde': x['yuzde'], 'deger': x['deger']} for x, y in zip(a['nitelik'], b['nitelik'])]
    for x, y in zip(a['nitelik'], b['nitelik']):
        if x['deger'] != y['deger']:
            miss.append('%s: %s TR ve PT değeri farklı' % (key, x['ad']))
    return key, {'kaynak': {'tr': 'https://wiki.legendsidle.lol/tr/itens/' + key, 'pt': 'https://wiki.legendsidle.lol/itens/' + key},
                 'ad': {'tr': a['ad'], 'pt': b['ad']}, 'tur': {'tr': a['tur'], 'pt': b['tur']}, 'sinif': a['sinif'], 'resim': a['resim'],
                 'aileler': a['aile'], 'kademe': a['kademe'], 'nitelikler': stats,
                 'nitelik_etkilesim': {'tr': a['etkilesim'], 'pt': b['etkilesim']},
                 'pasifler': [{'tr': x, 'pt': y} for x, y in zip(a['pasif'], b['pasif'])],
                 'ornn': {'tr': a['ornn'], 'pt': b['ornn']}, 'dustugu_bolge': a['bolge'], 'evrim': a['evrim']}, miss


def system():
    """Kalite, yükseltme ve ağaç kuralları. Sayılar sayfadaki tablolardan aynen alınır."""
    craft, grade, trees = load('tr', 'sistemas__craft'), load('tr', 'sistemas__qualidade'), load('tr', 'sistemas__arvores')
    base = 'https://wiki.legendsidle.lol/tr/sistemas/'
    out = {'kaynaklar': [base + 'craft', base + 'qualidade', base + 'arvores', base + 'atributos', 'https://wiki.legendsidle.lol/tr/formulas/interacoes']}
    names = {'Her denemenin ihtimali': 'yukseltme_ihtimali', 'Her denemenin altını': 'yukseltme_altini', 'Kesin deneme': 'kesin_deneme',
             'Yükseltme kazancı': 'yukseltme_kazanci', 'Birleştirme ihtimali': 'birlestirme_ihtimali', 'Kademe atlatmak için altın': 'kademe_altini'}
    for title, key in names.items():
        m = re.search(r'<h3[^>]*>%s</h3>(.*?)(?=<h[23]|\Z)' % re.escape(title), craft, re.S)
        out[key] = table(m.group(1)) if m else None
    out['kalite'] = table(section(grade, 'letras') or grade)
    out['agac_metni'] = [plain(x) for x in re.findall(r'<(?:p|li)>(.*?)</(?:p|li)>', trees, re.S)]
    inter = load('tr', 'formulas__interacoes')
    out['etkilesim'] = {}
    for hid, title, body in re.findall(r'<h2 id="([^"]+)"[^>]*>(.*?)</h2>(.*?)(?=<h2 |\Z)', inter, re.S):
        out['etkilesim'][hid] = {'baslik': plain(title), 'kim': who(body), 'metin': [plain(p) for p in re.findall(r'<p>(.*?)</p>', body, re.S)]}
    return out


def save(name, data):
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name), 'w', encoding='utf8') as f:
        json.dump(data, f, ensure_ascii=False, indent=1)


def keys(prefix):
    return sorted(os.path.basename(f)[len(prefix) + 2:-5] for f in glob.glob(os.path.join(WIKI, 'tr', prefix + '__*.html')))


JOBS = {'agac': ('arvores', tree, 'agaclar.json'), 'sampiyon': ('campeoes', champion, 'sampiyonlar.json'), 'esya': ('itens', item, 'esyalar.json')}


def main(what):
    missing = {}
    with ProcessPoolExecutor(max_workers=max(1, min(6, (os.cpu_count() or 2) - 2))) as pool:
        for w in what:
            if w not in JOBS:
                continue
            prefix, fn, name = JOBS[w]
            data, miss = {}, []
            for key, value, m in pool.map(fn, keys(prefix), chunksize=8):
                miss += m
                if value:
                    data[key] = value
            save(name, data)
            missing[w] = miss
            print(w, len(data), 'kayıt,', len(miss), 'uyarı')
    if 'sistem' in what:
        save('sistem.json', system())
        print('sistem tamam')
    if 'kaynak' in what:
        idx = json.load(open(os.path.join(WIKI, 'dizin.json'), encoding='utf8'))
        save('kaynaklar.json', [{'adres': v['url'], 'okundu': v['okundu'], 'sha256': v['sha256']} for v in idx.values()])
        print('kaynak', len(idx))
    save('ayristirma-uyarilari.json', missing)
    for w, m in missing.items():
        for line in m[:25]:
            print('  ', w, line)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf8')
    main(sys.argv[1:] or ['agac', 'sampiyon', 'esya', 'sistem', 'kaynak'])
