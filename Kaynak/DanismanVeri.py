# -*- coding: utf-8 -*-
"""Veri/*.json -> danisman.tsv (EXE'ye gömülür) ve Veri/etiketler.json

Etiketler resmî Türkçe metinden kuralla çıkarılır. Yanlış anlaşılan birkaç metin DUZELT içinde elle düzeltildi.
Etiketler sayı içermez; motor yalnız "bu etki neyden beslenir, ne verir" sorusuna cevap ararken kullanır.
"""
import re, os, sys, json

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.normpath(os.path.join(HERE, '..', 'Veri'))
J = lambda n: json.load(open(os.path.join(DATA, n), encoding='utf8'))

STAT = {('Health', 0): 'hp', ('Ability_haste', 0): 'ah', ('Attack_damage', 0): 'ad', ('Ability_power', 0): 'ap', ('Armor', 0): 'armor',
        ('Attack_speed', 1): 'as', ('Movement_speed', 1): 'msp', ('Movement_speed', 0): 'ms', ('Magic_resistance', 0): 'mr',
        ('Critical_strike_chance', 1): 'crit', ('Mana', 0): 'mana', ('Mana_regeneration', 1): 'mregp', ('Mana_regeneration', 0): 'mreg',
        ('Armor_penetration', 0): 'leth', ('Armor_penetration', 1): 'arp', ('Health_regeneration', 1): 'hregp', ('Health_regeneration', 0): 'hreg',
        ('Heal_and_shield_power', 1): 'hsp', ('Omnivamp', 1): 'omni', ('Tenacity', 1): 'ten', ('Magic_penetration', 0): 'mpen',
        ('Magic_penetration', 1): 'mpenp', ('Life_steal', 1): 'ls', ('Critical_strike_damage', 1): 'critd'}

# Hedefin canından söz eden parçalar "kendi canın" sayılmasın.
FOE = re.compile(r"(?:hedefin|kurbanın|canavarın|düşmanın|rakibin|saldırganın|boss'?a|bossa|elitin)\s+(?:geçerli |mevcut |azami |kayıp |eksik )*can\w*|kendi azami canlarının|azami canının %|mevcut canın(?:ın)? %|Hedefin canı|[Cc]anı %\d+[^.;]{0,24}(?:altında|üzerinde|altındaki)|eksik canda", re.U)
SHRED = r"Zırhı(?:nı)? ve Büyü direncini|zırh(?:ını)? ve büyü direnci(?:ni)? (?:azalt|düşür)|büyü direncini[^.]{0,40}(?:azalt|düşür|kaybe)|zırhını[^.]{0,30}azalt|büyü direncini kaybeder"

NODE = [
 ('ap', r'\bYG\b|Yetenek Gücü'), ('ad', r'\bSG\b|\bAD\b|Saldırı Gücü'), ('as', r'[Ss]aldırı hızı'), ('atk', r'[Tt]emel saldırı|Saldırı menzili|sonraki saldırı|Bir saldırı'),
 ('onhit', r'isabet etkileri'), ('spell', r'yetenek isabeti sayıl'), ('itemfx', r'Eşya etki|eşyanın etkisi|Eşyalarınki'), ('crit', r'[Kk]ritik'),
 ('hp', r'[Aa]zami can|[İi]lave can|kayıp canın|eksik can'), ('armor', r'(?<!Büyü )Zırh'), ('mr', r'[Bb]üyü direnc'), ('pen', r'nüfuz|Zırh delme|zırh deşme'),
 ('heal', r'iyileş|İyileş'), ('vamp', r'an çalma'), ('shield', r'[Kk]alkan'), ('dr', r'Alınan hasar|hiçbir hasar geçmez'),
 ('burn', r'yakar|[Ss]üregelen|[Zz]ehir|kanat|içinde %\d+[^.;]{0,14}(?:YG|SG)[^.;]{0,24}hasarı'), ('cc', r'yavaşlat|sersem|sabitle|havaya|büyüler|Yavaşla'),
 ('kill', r'öldürünce'), ('boss', r'elit ya da boss'), ('aoe', r'çevresinde|çevrende|en yakın \d|yakınındaki|çizgide|yelpaze|mermi daha|merkeze çeker'),
 ('ah', r'bekleme süresi [^.;]{0,24}(?:düşer|azalır|−)|Yetenek hızı|\b[QWER] hızı|bekleme sürelerini'), ('mana', r'\b[Mm]ana'), ('ms', r'[Hh]areket hızı'),
 ('all', r'(?:Tüm|Toplam|toplam|tüm) hasar \+|verilen hasar|senden %[\d,]+ daha fazla hasar'), ('skill', r'\b[QWER] ile hasar|Yeteneklerle hasar'), ('shred', SHRED + r'|azaltır, en fazla \d+ yük'),
]
ITEM = [
 ('ap', r'Yetenek Güc'), ('ad', r'Saldırı Gücü(?:nün|ne|nü)? |ilave saldırı hasarı|Saldırı Gücü için'), ('as', r'saldırı hızı'), ('crit', r'[Kk]ritik'),
 ('hp', r'[Aa]zami canın %|[İi]lave can|azami canın|gelen canın'), ('armor', r'ilave zırh|Zırhı %|zırh ve büyü direnci %|200 zırh'), ('mr', r'büyü direnci kazan|200 büyü direnci'),
 ('mana', r'[Mm]ana'), ('leth', r'zırh deşme'), ('hsp', r'iyileştirme ve kalkan'),
 ('surv', r'[Kk]alkan(?! gücü)[^.]{0,40}(?:kazan|ver|sağla|dönüş)|büyü kalkanı|durağanlığa|temel canın %|daha az (?:hasar|fiziksel|büyü)|hasar almaz|engeller|erteler|hasarını[^.]{0,40}azalt|daha yavaş saldırır|darbesini|tekniklerinin hasarını'),
 ('sustain', r'iyileş|[Cc]an yenile|can çalma|can geri kazan|canı artırır|can olarak|can kazandırır'), ('aoe', r'çevre|komşu|seke|koni|yarıçap|alan (?:yarat|içinde)|alanda|dalga|düşmanlara|diğer canavarlara|yelpaze|1400 menzil'),
 ('boss', r"[Ee]lit"), ('amp', r"daha fazla (?:büyü )?hasar|fazla hasar|hasarı(?:nı)? [^.]{0,30}%\d+ (?:artır|artar)|%30 artırır|ilave hasar kazan|hasar kazanırsın|kritik vuruş hasarı kazan"),
 ('burn', r"yakar|Yanan|yangın|kanama bırak|salgın bırak|her 0,(?:5|25) sn\.'de"), ('shred', SHRED + r'|büyü direncini'), ('slow', r'yavaşlat|hareket hızını %'), ('ms', r'hareket hızı (?:kazan|ver)|hızlı yürür'),
 ('haste', r'yetenek hızı|bekleme süre\w+ [^.]{0,30}(?:azalt|hızlı)|kalan süresi'), ('stack', r'Avda her|biriktirdikleri|İhtişam|av boyunca'), ('gold', r'altın kazan'), ('exec', r'infaz'), ('proc', r'büyü hasarı (?:ekler|ver)|fiziksel hasar (?:ekler|ver)|gerçek hasar (?:ekler|ver)|ilave (?:büyü|fiziksel|gerçek) hasar|büyü hasarlı|büyü hasarı alır|hasar verir'),
]
# Tetik başlığı -> kısa kod
TRIGGER = [('İsabet etkilerini taşıyan', 'onhit'), ('Yalnızca ana vuruşta', 'onhit'), ('Saldırı vuruşunda', 'onhit'), ('Temel saldırı sayılır', 'attack'), ('Yalnızca temel saldırının', 'attack'),
           ('Bir yetenek hasar verdiğinde', 'spell'), ('Yalnızca büyü ya da gerçek', 'magic'), ('Yalnızca şampiyonun büyü', 'magic'), ('Yalnızca fiziksel', 'phys'),
           ('Kimseye isabet etmese', 'cast'), ('Mana harcayan', 'manacast'), ('Her vuruşta', 'any'), ('Her hasarda', 'any'), ('Her hedefte', 'any'),
           ('Bir yetenek ya da pasif iyileştir', 'heal'), ('Yürüyüşte', 'energy'), ('R kullan', 'ult'), ('Yalnızca R', 'ult'), ('Bir yetenek bir canavarı kontrol', 'cc'), ('Yetenek hasar vermeyip', 'cc'),
           ('Yalnızca sabitlerken', 'root'), ('Sabitleyince', 'root'), ('Kritik olabilirler', 'crit')]
FEEDS = ('ap', 'ad', 'as', 'crit', 'hp', 'armor', 'mr', 'mana', 'leth', 'hsp')
ROLES = {'surv': 'surv', 'sustain': 'heal', 'aoe': 'aoe', 'boss': 'boss', 'amp': 'amp', 'burn': 'burn', 'shred': 'shred', 'slow': 'slow', 'ms': 'ms',
         'haste': 'haste', 'stack': 'stack', 'gold': 'gold', 'exec': 'exec', 'proc': 'dmg'}


def groups(rows):
    """Tetik satırlarını [(kod, {şampiyon: metin})] yapar. Kod başlığı izleyen kim listesi o koda aittir."""
    out = []
    for x in rows:
        c = trig(x['baslik'])
        if x.get('not') and not x['kim']:
            continue
        if c is None or x['baslik'].startswith('Mana kullanmayan'):
            if out:
                out[-1][1].update(x['kim'])
        else:
            out.append((c, dict(x['kim'])))
    return out


def tags(text, rules):
    t = FOE.sub(' ', text)
    out = [k for k, r in rules if re.search(r, t)]
    if rules is NODE and 'shred' in out:   # "Zırhı ve Büyü direncini azaltır" zırh vermez
        rest = re.sub(SHRED, ' ', t)
        out = [k for k in out if k not in ('armor', 'mr') or re.search(dict(NODE)[k], rest)]
    return out


def trig(title):
    for a, b in TRIGGER:
        if title.startswith(a):
            return b
    return None if title.startswith('Tüm şampiyonların') else '?' + title


def clean(x):
    return re.sub(r'[\t\r\n]+', ' ', x or '').strip()


def line(*a):
    return '\t'.join(clean(str(x)) if x is not None else '' for x in a)


def main():
    sys.stdout.reconfigure(encoding='utf8')
    trees, champs, items, sources = J('agaclar.json'), J('sampiyonlar.json'), J('esyalar.json'), [k for k in J('kaynaklar.json') if '/static/' not in k['adres']]  # ağaç resimleri sayfa sayılmaz
    seen = {s['adres']: s['okundu'] for s in sources}
    out, dump = [], {'dugumler': {}, 'esyalar': {}}
    dates = sorted(x[:10] for x in seen.values())
    out.append(line('V', dates[0], dates[-1], len(seen)))
    uses, trigs = {}, {}
    for v in items.values():
        for lang in ('tr', 'pt'):
            for (h, x), st in zip(v['nitelik_etkilesim'][lang].items(), v['nitelik_etkilesim']['tr']):
                for c, t in x['kim'].items():
                    uses.setdefault((c, st), {})[lang] = t
        for p in v['pasifler']:
            pt = {}
            for a, b in zip(p['tr']['tetik'], p['pt']['tetik']):
                for c, t in a['kim'].items():
                    pt[(c, t)] = b['kim'].get(c, '')
            for code, kim in groups(p['tr']['tetik']):
                if code[0] == '?':
                    print('bilinmeyen tetik', code, v['ad']['tr'])
                for c, t in kim.items():
                    trigs.setdefault((code, c), (t, pt.get((c, t), '')))
    notes = {}
    for l in open(os.path.join(HERE, 'pasif-yorum.tsv'), encoding='utf8'):
        if l.strip() and l[0] != '#':
            a = l.rstrip('\n').split('|')
            notes[a[0]] = a[1:]
    for key, c in champs.items():
        t = trees[key]
        info, pt = c['bilgi']['tr'], c['bilgi']['pt']
        order = re.findall(r'([QWER]) seviye (\d+)', t['acilis']['tr'])
        lvl = {r[0]: r[1:] for r in c['seviye_tablosu'][1:]}
        aspd = lvl.get('Saldırı hızı', [''])
        out.append(line('C', key, c['ad'], ','.join(c['aileler']), ''.join(x for x, _ in order), info.get('Rol'), pt.get('Função'), info.get('Saldırı türü'), pt.get('Tipo de ataque'),
                        info.get('Kaynak'), pt.get('Recurso'), c['ozet']['tr'], c['ozet']['pt'], aspd[5] if len(aspd) > 5 else '', '|'.join(c['av']['tr']), '|'.join(c['av']['pt']), '|'.join(c['ipucu']['tr']), '|'.join(c['ipucu']['pt'])))
        for k, s in c['yetenekler'].items():
            f = lambda z: '|'.join('%s: %s' % (a, b) for a, b in list(z['bilgi'].items()) + z['degerler'])
            out.append(line('S', key, k, s['tr']['ad'], s['pt']['ad'], s['tr']['aciklama'], s['pt']['aciklama'], f(s['tr']), f(s['pt'])))
        for (cc, st), v in uses.items():
            if cc == key:
                # Şu dizide adı geçen yetenekler: "Q, W ve E: hasar; W: kalkan" -> QWE
                dmg = ''.join(sorted({x for seg in v['tr'].split(';') if 'hasar' in seg or ':' not in seg for x in re.findall(r'\b[PQWER]\b', seg.split(':')[0])}))
                out.append(line('U', key, st, dmg, v['tr'], v.get('pt', '')))
        for (code, cc), v in trigs.items():
            if cc == key:
                out.append(line('T', key, code, v[0], v[1]))
        for y in t['yollar']:
            out.append(line('Y', key, y['id'], y['ad']['tr'], y['ad']['pt'], y['tarz']['tr'], y['tarz']['pt'], ','.join(y['set'])))
        for n in t['dugumler']:
            text = ' '.join(n['etki']['tr'])
            g = tags(text, NODE)
            dump['dugumler']['%s/%s' % (key, n['id'])] = {'ad': n['ad']['tr'], 'etiket': g}
            out.append(line('N', key, n['id'], n['ad']['tr'], n['ad']['pt'], 'P' if n['yetenek']['tr'] == 'Pasif' else n['yetenek']['tr'], n['sira'], n['kapi'], n['rutbe'], n['puan'],
                            ' '.join(n['etki']['tr']), ' '.join(n['etki']['pt']), n['sart']['tr'], n['sart']['pt'], ','.join(n['parlar']), ','.join(g)))
        for k in t['kombolar']:
            out.append(line('B', key, k['id'], k['ad']['tr'], k['ad']['pt'], ','.join(k['dugumler']), k['etki']['tr'], k['etki']['pt'], ','.join(tags(k['etki']['tr'], NODE))))
    for key, v in items.items():
        if not v['nitelikler']:
            continue
        stats = []
        for s in v['nitelikler']:
            code = 'adapt' if s['ad']['tr'] == 'Değişken Kuvvet' else STAT[(s['kod'], int(s['yuzde']))]
            stats.append('%s=%g' % (code, s['deger']['A']))
        orn, auto, codes = v['ornn'], set(), []
        for p in v['pasifler']:
            auto |= set(tags(p['tr']['metin'], ITEM))
            codes += [c for c, _ in groups(p['tr']['tetik']) if c not in codes]
        note = notes.get(v['ad']['tr'])
        if note:
            for c in codes:
                if c not in note[0].split(',') and not (c, note[0]) in ():
                    dump.setdefault('tetik_farki', []).append([v['ad']['tr'], c, note[0]])
        else:
            note = [','.join(codes), ','.join(x for x in FEEDS if x in auto), ','.join(sorted({ROLES[x] for x in auto if x in ROLES})), '1' if v['pasifler'] else '0']
        out.append(line('I', key, v['ad']['tr'], v['ad']['pt'], v['sinif'], v['kademe'], ','.join(v['aileler']), ' '.join(stats), v['dustugu_bolge'],
                        orn['tr']['ad'] if orn['tr'] else '', orn['pt']['ad'] if orn['pt'] else '', ' '.join(orn['tr']['etki']) if orn['tr'] else '', ' '.join(orn['pt']['etki']) if orn['pt'] else '', *note))
        dump['esyalar'][v['ad']['tr']] = {'tetik': note[0], 'neyle_buyur': note[1], 'ne_verir': note[2], 'etki': int(note[3]), 'elle': v['ad']['tr'] in notes}
        for p in v['pasifler']:
            a, b = p['tr'], p['pt']
            # Ölçek dipnotu her pasifte aynı; okumayı zorlaştırdığı için gömülü metinden çıkarılır, JSON'da durur.
            cut = lambda z: re.sub(r'\s*(?:Hesap seviye ölçeğinden önce yapılır:|A conta vem antes da escala|A conta é feita antes da escala)[^.]*\.', '', z)
            out.append(line('P', key, a['ad'], b['ad'], cut(a['metin']), cut(b['metin']), '|'.join(a['esya']), '|'.join(b['esya']), ','.join(a['esya_id'])))
    # Birbiriyle toplanmayan pasifler: wiki cümlesinde adı geçen eşyalar.
    byname = sorted(((v['ad']['tr'], k) for k, v in items.items() if v['nitelikler']), key=lambda x: -len(x[0]))
    for key, v in items.items():
        for p in v['pasifler']:
            for x in p['tr']['esya'] + p['tr']['not']:
                kind = 'tek' if 'toplanmaz' in x else 'ortak' if 'Bekleme süresini' in x and 'paylaşır' in x else 'akis' if 'yalnızca bir Mana Akışı' in x else None
                if not kind:
                    continue
                left, ids = x, []
                for name, other in byname:
                    if name in left and other != key:
                        ids.append(other)
                        left = left.replace(name, '§')
                out.append(line('X', key, p['tr']['ad'], p['pt']['ad'], kind, ','.join(sorted(ids))))
    system = J('sistem.json')
    num = lambda z: z.replace('%', '').replace('.', '').replace(',', '.').replace('+', '')
    for r in system['yukseltme_ihtimali'][1:]:
        out.append(line('R', 'sans', *[num(x) for x in r]))
    for r in system['kesin_deneme'][1:]:
        out.append(line('R', 'kesin', *[num(x) for x in r]))
    out.append(line('R', 'altin', *[num(x) for x in system['yukseltme_altini'][1][1:]]))
    with open(os.path.join(HERE, 'danisman.tsv'), 'w', encoding='utf8', newline='\n') as f:
        f.write('\n'.join(out) + '\n')
    with open(os.path.join(DATA, 'etiketler.json'), 'w', encoding='utf8') as f:
        json.dump(dump, f, ensure_ascii=False, indent=1)
    for x in dump.get('tetik_farki', []):
        print('tetik farkı', x)
    print(len(out), 'satır', os.path.getsize(os.path.join(HERE, 'danisman.tsv')), 'bayt')


if __name__ == '__main__':
    main()
