(function(){
'use strict';
// PAYLAS: yayın paketindeki isimsiz İlk 15 (SiteVeri.py --paket).
var DESTEK=VERI.invite;
var L=window.YEREL||window.PAYLAS||{at:null,readings:[],own:[]};
var D=VERI,H=Hesap,W='https://wiki.legendsidle.lol/tr/',main=document.getElementById('sayfa'),dlg=document.getElementById('esya');
function $(s,r){return (r||document).querySelector(s);}
function esc(s){return String(s).replace(/[&<>"']/g,function(c){return '&#'+c.charCodeAt(0)+';';});}
function n(x,d){return x==null?'—':Number(x).toLocaleString('tr-TR',{maximumFractionDigits:d==null?1:d});}
function signed(x){return x===0?'0':(x>0?'+':'−')+n(Math.abs(x));}
function fold(s){return s.toLocaleLowerCase('tr').normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/ı/g,'i');}
// Nokta binlik, virgül ondalık ayırıcıdır.
function num(s){s=String(s).trim();if(!s)return null;if(!/^-?\d+([.]\d{3})*(,\d+)?$/.test(s))return NaN;return Number(s.replace(/[.]/g,'').replace(',','.'));}
function lev(s){var v=num(s);return v!=null&&Number.isInteger(v)&&v>=1&&v<=500?v:null;}
function pic(it,size){var k=size/32;return it.i==null?'<span class="sub">◇</span>':'<i class="pic" style="width:'+size+'px;height:'+size+'px;background-size:'+512*k+'px auto;background-position:-'+(it.i%16)*size+'px -'+Math.floor(it.i/16)*size+'px"></i>';}
function tag(official){return official?'<span class="tag">RESMÎ</span>':'<span class="tag est">TAHMİN</span>';}
function opts(list,sel){return list.map(function(o){var v=o[0],t=o[1];return '<option value="'+esc(v)+'"'+(String(v)===String(sel)?' selected':'')+'>'+esc(t)+'</option>';}).join('');}
function load(k,def){try{var v=JSON.parse(localStorage.getItem('lic.'+k));return v==null?def:v;}catch(e){return def;}}
function save(k,v){try{localStorage.setItem('lic.'+k,JSON.stringify(v));return true;}catch(e){return false;}}
var toast;function say(t){var b=$('#bildirim');b.textContent=t;b.classList.add('on');clearTimeout(toast);toast=setTimeout(function(){b.classList.remove('on');},2200);}
function copy(t,tell){tell=tell||say;var ok=function(){tell('Kopyalandı');};if(navigator.clipboard&&window.isSecureContext)navigator.clipboard.writeText(t).then(ok,function(){tell('Kopyalanamadı');});else tell('Tarayıcı kopyalamaya izin vermedi');}
function champ(k){return D.champs.find(function(c){return c.key===k;});}
// Yeniden çizimde odağı korur.
function draw(box,html){var a=document.activeElement,f=a&&box.contains(a)?a.getAttribute('data-f'):null;box.innerHTML=html;if(f){var b=box.querySelector('[data-f="'+f+'"]');if(b&&b.disabled)b=b.parentNode.querySelector('button:not(:disabled)');if(b)b.focus();}}
var ALL=Object.keys(D.items).map(function(k){var i=D.items[k];i.k=k;return i;}).sort(function(a,b){return a.n.localeCompare(b.n,'tr');});
var KNOWN=ALL.filter(function(i){return i.s;});

/* Şampiyonlar */
function home(){
 main.innerHTML='<div class="head"><div><h1>Wiki setleri</h1><p class="sub">Her şampiyonun üç yolu ve wiki’nin önerdiği yedi eşya</p></div><input class="search" id="ara" type="search" placeholder="Şampiyon veya eşya ara" aria-label="Şampiyon veya eşya ara"></div><ul class="champs" id="liste"></ul>';
 function list(){
  var q=fold($('#ara').value.trim());
  var hits=D.champs.filter(function(c){return !q||fold(c.name).indexOf(q)>=0||c.paths.some(function(p){return p[1].some(function(k){return fold(D.items[k].n).indexOf(q)>=0;});});});
  $('#liste').innerHTML=hits.map(function(c){return '<li><a href="#sampiyon-'+c.key+'"><h2>'+esc(c.name)+'</h2>'+c.paths.map(function(p){return '<span class="mini"><span>'+esc(p[0])+'</span><span>'+p[1].map(function(k){return pic(D.items[k],24);}).join('')+'</span></span>';}).join('')+'</a></li>';}).join('')||'<li class="sub">Bu aramayla eşleşen şampiyon veya set eşyası yok.</li>';
 }
 $('#ara').oninput=list;list();
}
function champion(key){
 var c=champ(key);if(!c)return home();
 var uses={};c.paths.forEach(function(p){p[1].forEach(function(k){uses[k]=(uses[k]||0)+1;});});
 main.innerHTML='<div class="head"><div><p class="small"><a href="#setler">Wiki setleri</a></p><h1>'+esc(c.name)+'</h1></div><div class="row">'+'<a class="btn" href="'+W+'arvores/'+key+'" target="_blank" rel="noopener">Wiki sayfası</a></div></div>'+
 c.paths.map(function(p,i){return '<section class="box"><div class="row between"><h2>'+esc(p[0])+'</h2><button data-copy="'+i+'">Seti kopyala</button></div><div class="set">'+p[1].map(function(k){var it=D.items[k];return '<button data-item="'+k+'">'+pic(it,40)+'<span>'+esc(it.n)+'</span>'+(uses[k]>1?'<small>'+uses[k]+' yolda ortak</small>':'')+'</button>';}).join('')+'</div></section>';}).join('')+
 '<section class="box"><div class="row between"><div class="row">'+tag(false)+'<h2>Yolların toplam nitelikleri</h2></div><label>Seviye<input id="sv" inputmode="numeric" value="'+load('seviye',150)+'" style="width:96px"></label></div><div id="toplam"></div></section>';
 main.querySelectorAll('[data-copy]').forEach(function(b){b.onclick=function(){var p=c.paths[b.dataset.copy];copy(c.name+' / '+p[0]+': '+p[1].map(function(k){return D.items[k].n;}).join(', '));};});
 function sums(){
  var l=lev($('#sv').value),box=$('#toplam');if(!l){box.innerHTML='<p class="gold">1 ile 500 arasında bir seviye yaz.</p>';return;}save('seviye',l);
  var t=c.paths.map(function(p){return H.total(p[1].map(function(k){return D.items[k];}),l);}),keys=[];
  t.forEach(function(x){Object.keys(x.sum).forEach(function(k){if(k!=='Uyarlanabilir güç'&&keys.indexOf(k)<0)keys.push(k);});});keys.sort(function(a,b){return a.localeCompare(b,'tr');});
  var miss=[];t.forEach(function(x){x.missing.forEach(function(m){if(miss.indexOf(m)<0)miss.push(m);});});
  var low=c.paths.some(function(p){return p[1].some(function(k){return D.items[k].l>l;});});
  box.innerHTML='<div class="scroll"><table><thead><tr><th>Nitelik</th>'+c.paths.map(function(p){return '<th>'+esc(p[0])+'</th>';}).join('')+'</tr></thead><tbody>'+keys.map(function(k){var v=t.map(function(x){return x.sum[k]||0;}),max=Math.max.apply(null,v);return '<tr><td>'+esc(k)+'</td>'+v.map(function(x){return '<td'+(x===max&&v.some(function(y){return y!==max;})?' class="mint"':'')+'>'+(x?n(x):'—')+'</td>';}).join('')+'</tr>';}).join('')+'</tbody></table></div><p class="small sub" style="margin-top:10px">Tüm eşyalar A +0 kabul edilir. Pasifler ve kabiliyetler dahil değildir.'+(miss.length?' Nitelik verisi olmadığı için sayılmayanlar: '+esc(miss.join(', '))+'.':'')+(low?' <span class="gold">Bazı eşyalar bu seviyede henüz kuşanılamaz.</span>':'')+'</p>';
 }
 $('#sv').oninput=sums;sums();
}

/* Eşya penceresi */
function showItem(k){
 var it=D.items[k],seen=[];
 D.champs.forEach(function(c){var p=c.paths.filter(function(x){return x[1].indexOf(k)>=0;});if(p.length)seen.push('<a href="#sampiyon-'+c.key+'">'+esc(c.name)+'</a> <span class="sub">('+esc(p.map(function(x){return x[0];}).join(', '))+')</span>');});
 dlg.innerHTML='<div class="stack"><div class="row between"><div class="row">'+pic(it,48)+'<div><h2 id="esya-ad">'+esc(it.n)+'</h2><p class="sub small">'+(it.s?'A +0, seviye '+it.l:'Nitelik verisi yok')+'</p></div></div><button data-close>Kapat</button></div>'+
 (it.s?'<table><tbody>'+Object.keys(it.s).map(function(s){return '<tr><td>'+esc(s)+'</td><td>'+n(it.s[s])+'</td></tr>';}).join('')+'</tbody></table>':'')+
 (it.p?'<h2>Satıcıya satış, kademe '+it.p.t+'</h2><div class="scroll"><table><thead><tr>'+H.GRADES.map(function(g){return '<th style="text-align:right">'+g+'</th>';}).join('')+'</tr></thead><tbody><tr>'+it.p.b.map(function(v){return '<td style="text-align:right">'+n(v)+'</td>';}).join('')+'</tr></tbody></table></div><p class="sub small">Resmî satıcı fiyatı. Oyuncu pazarı fiyatı değildir.</p>':'')+
 '<h2>Wiki setlerinde</h2><p>'+(seen.join(', ')||'<span class="sub">Hiçbir wiki setinde yok.</span>')+'</p>'+
 '<div class="row">'+(it.s?'<button data-put="0">A tarafına koy</button><button data-put="1">B tarafına koy</button>':'')+'<a class="btn" href="'+W+'itens/'+k+'" target="_blank" rel="noopener">Wiki sayfası</a></div></div>';
 dlg.querySelectorAll('[data-put]').forEach(function(b){b.onclick=function(){put(+b.dataset.put,k);dlg.close();if(location.hash==='#esyalar')items();else location.hash='#esyalar';};});
 $('[data-close]',dlg).onclick=function(){dlg.close();};dlg.showModal();
}
dlg.addEventListener('click',function(e){if(e.target===dlg||e.target.closest('a[href^="#"]'))dlg.close();});
main.addEventListener('click',function(e){var b=e.target.closest('[data-item]');if(b)showItem(b.dataset.item);});

/* Eşya kıyası */
function fresh(k){return {k:k,g:3,r:0,t:D.items[k].l};}
var pair=load('kiyas',null);
if(!Array.isArray(pair)||pair.length!==2||pair.some(function(o){return !o||!D.items[o.k]||!D.items[o.k].s||H.tiers(D.items[o.k]).indexOf(o.t)<0||!H.GRADES[o.g]||!(o.r>=0&&o.r<=10);}))pair=[fresh('capuz-da-morte-de-rabadon'),fresh('eco-de-luden')];
function put(i,k){pair[i]=fresh(k);save('kiyas',pair);}
var side=0;
function items(){
 var stats=[];KNOWN.forEach(function(i){Object.keys(i.s).forEach(function(s){if(stats.indexOf(s)<0)stats.push(s);});});stats.sort(function(a,b){return a.localeCompare(b,'tr');});
 main.innerHTML='<div class="head"><div><h1>Eşya kıyası</h1><p class="sub">İki eşyayı seviye, kalite, kademe ve yükseltmeyle karşılaştır</p></div><div class="row"><label>Seviye<input id="sv" inputmode="numeric" value="'+load('seviye',150)+'" style="width:96px"></label><button id="takas" style="align-self:end">A ⇄ B</button></div></div><div class="two" id="taraf"></div><div id="fark" style="margin-top:14px"></div>'+
 '<section class="box"><div class="row between"><h2>Eşya seç</h2><div class="row"><div class="row" id="hedef"></div><input class="search dar" id="ara" type="search" placeholder="Eşya ara" aria-label="Eşya ara"><select id="nit" aria-label="Niteliğe göre süz" style="width:auto">'+opts([['','Tüm nitelikler']].concat(stats.map(function(s){return [s,s];})),'')+'</select></div></div><ul class="items" id="liste"></ul></section>';
 function sides(){
  draw($('#taraf'),pair.map(function(o,i){var it=D.items[o.k],c=i?'mint':'blue';return '<section class="box stack side"><div class="row between"><div class="row">'+pic(it,40)+'<div><p class="small '+c+'">'+(i?'B, aday':'A, mevcut')+'</p><h2>'+esc(it.n)+'</h2></div></div><button data-item="'+o.k+'" data-f="i'+i+'">Ayrıntı</button></div><div class="fields"><label>Kalite<select data-f="g'+i+'" data-s="'+i+'g">'+opts(H.GRADES.map(function(g,j){return [j,g];}),o.g)+'</select></label><label>Kademe<select data-f="t'+i+'" data-s="'+i+'t">'+opts(H.tiers(it).map(function(t){return [t,t];}),o.t)+'</select></label><label>Yükseltme<select data-f="r'+i+'" data-s="'+i+'r">'+opts([0,1,2,3,4,5,6,7,8,9,10].map(function(r){return [r,'+'+r];}),o.r)+'</select></label></div></section>';}).join(''));
  main.querySelectorAll('[data-s]').forEach(function(s){s.onchange=function(){pair[+s.dataset.s[0]][s.dataset.s[1]]=+s.value;save('kiyas',pair);diff();};});
  draw($('#hedef'),['A','B'].map(function(x,i){return '<button data-f="h'+i+'" aria-pressed="'+(side===i)+'"'+(side===i?' style="border-color:var(--mint);color:var(--mint)"':'')+'>'+x+' tarafına</button>';}).join(''));
  $('#hedef').querySelectorAll('button').forEach(function(b,i){b.onclick=function(){side=i;sides();};});diff();
 }
 function diff(){
  var l=lev($('#sv').value),box=$('#fark');
  if(!l){box.innerHTML='<p class="box gold">1 ile 500 arasında bir seviye yaz.</p>';return;}save('seviye',l);
  if(pair.some(function(o){return o.t>l;})){box.innerHTML='<p class="box gold">Seçili kademe bu seviyede kuşanılamaz. Kademeyi düşür veya seviyeyi artır.</p>';return;}
  var it=pair.map(function(o){return D.items[o.k];}),v=pair.map(function(o,i){return H.values(it[i],o.g,o.r,l,o.t);});
  var official=pair.every(function(o,i){return o.g===3&&o.r===0&&o.t===it[i].l&&l===o.t;}),keys=Object.keys(v[0]);Object.keys(v[1]).forEach(function(k){if(keys.indexOf(k)<0)keys.push(k);});
  var adapt=keys.indexOf('Uyarlanabilir güç')>=0,sell=pair.map(function(o,i){return H.vendor(it[i],o.g,o.t);});
  box.innerHTML='<section class="box"><div class="row">'+tag(official)+'<h2>A’dan B’ye ne değişir?</h2></div><div class="scroll"><table><thead><tr><th>Nitelik</th><th>A</th><th>B</th><th>Fark</th></tr></thead><tbody>'+keys.filter(function(k){return k!=='Uyarlanabilir güç';}).map(function(k){var a=v[0][k]||0,b=v[1][k]||0,d=Math.round((b-a)*10)/10;return '<tr><td>'+esc(k)+'</td><td>'+n(a)+'</td><td>'+n(b)+'</td><td class="'+(d>0?'mint':d<0?'pink':'sub')+'"><b>'+signed(d)+'</b>'+(/%$/.test(k)?' puan':'')+'</td></tr>';}).join('')+
  '<tr><td>Satıcıya satış (yükseltmesiz) '+tag(sell.every(function(s){return !s||s.official;}))+'</td>'+sell.map(function(s){return '<td>'+(s?n(s.v):'—')+'</td>';}).join('')+'<td class="sub">'+(sell[0]&&sell[1]?signed(sell[1].v-sell[0].v):'—')+'</td></tr></tbody></table></div><p class="small sub" style="margin-top:10px">Pasifler, setler ve şampiyon dönüşümleri dahil değildir. Oyundaki Güç veya hasar hesaplanmaz.'+(adapt?' Uyarlanabilir güç dönüşümü doğrulanmadığı için gösterilmez.':'')+'</p></section>';
 }
 function list(){
  var q=fold($('#ara').value.trim()),s=$('#nit').value,hit=KNOWN.filter(function(i){return (!q||fold(i.n).indexOf(q)>=0)&&(!s||i.s[s]!=null);});
  if(s)hit.sort(function(a,b){return b.s[s]-a.s[s];});
  $('#liste').innerHTML=hit.map(function(i){return '<li><button data-pick="'+i.k+'">'+pic(i,32)+'<span>'+esc(i.n)+'<small>'+(s?esc(s)+' '+n(i.s[s])+', ':'')+'Sv. '+i.l+'</small></span></button></li>';}).join('')||'<li class="sub">Eşleşen eşya yok.</li>';
  $('#liste').querySelectorAll('[data-pick]').forEach(function(b){b.onclick=function(){put(side,b.dataset.pick);sides();say(D.items[b.dataset.pick].n+' '+(side?'B':'A')+' tarafına kondu');};});
 }
 $('#sv').oninput=diff;$('#ara').oninput=list;$('#nit').onchange=list;$('#takas').onclick=function(){pair.reverse();save('kiyas',pair);sides();};
 sides();list();
}

/* Ortak */
var NAMES={};ALL.forEach(function(i){NAMES[i.n]=i;});
// Ornn şaheserlerinin adı da aynı eşyadır.
function keyOf(x){return D.work[x]||(NAMES[x]?NAMES[x].k:null);}
function byName(x){return NAMES[x]||{n:x};}
function ago(t){var m=(Date.now()-new Date(t))/6e4;return m<2?'az önce':m<60?Math.floor(m)+' dk önce':m<1440?Math.floor(m/60)+' sa önce':Math.floor(m/1440)+' gün önce';}
function stamp(t){return new Date(t).toLocaleString('tr-TR',{dateStyle:'short',timeStyle:'short'});}
function real(t){return '<span class="tag real">'+(t||'GERÇEK')+'</span>';}
function ranks(a){return a.map(function(x){return '#'+x;}).join(' ');}
function bar(p,c){return '<div class="bar '+(c||'')+'"><i style="width:'+Math.max(0,Math.min(100,p))+'%"></i></div>';}
function tone(p){return p>=50?'best':p>=30?'':'low';}
function seg(names,on,attr){return '<div class="seg">'+names.map(function(x,i){return '<button data-f="'+attr+i+'" data-'+attr+'="'+i+'" aria-pressed="'+(on===i)+'">'+esc(x)+'</button>';}).join('')+'</div>';}
function champSelect(key){return '<label>Şampiyon<select id="sam">'+opts(D.champs.map(function(c){return [c.key,c.name];}),key)+'</select></label>';}
function current(){var k=load('sam','lulu');return champ(k)?k:'lulu';}
function suffix(g){return g.slice(H.base(g).length).trim();}
function quality(s){return '<span class="q '+(s[0]==='S'?'gold':s[0]==='A'?'violet':s?'blue':'sub')+'">'+(s||'—')+'</span>';}
function mySet(key){var a=L.own.find(function(o){return o.c===champ(key).name;}),b=load('set.'+key,null);if(b&&(!Array.isArray(b.gear)||b.gear.length!==7))b=null;if(!a)return b;return b&&new Date(b.time)>new Date(a.time)?b:a;}

/* İlk 15 */
var rival='';
function top15(k){
 var key=champ(k)?k:current(),c=champ(key),data=L.readings.find(function(r){return r.c===c.name;}),mode=load('ilk15.gorunum',0),size=load('ilk15.grup',3),order=load('ilk15.sira',0);save('sam',key);
 main.innerHTML='<div class="head"><div><h1>İlk 15 <span class="sub">/</span> '+esc(c.name)+'</h1><p class="sub">Güç sıralaması, ekipman ve seninle karşılaştırma</p></div>'+champSelect(key)+'</div><div id="ic"></div>';
 $('#sam').onchange=function(e){location.hash='#ilk15-'+e.target.value;};
 var box=$('#ic');
 if(!data){
  var have=L.readings.map(function(r){var x=D.champs.find(function(q){return q.name===r.c;});return x?'<a href="#ilk15-'+x.key+'">'+esc(x.name)+'</a>':'';}).filter(Boolean);
  box.innerHTML='<section class="box stack"><h2>'+esc(c.name)+' için kayıtlı profil yok</h2><p class="sub">'+(L.shared?'Bu şampiyonun ilk 15’i henüz okunup siteye eklenmedi.':'Masaüstü uygulamasında bu şampiyonun profillerini okut, sonra <b>Siteyi aç</b>’a bas. Liste burada görünür.')+'</p>'+(have.length?'<p>Kaydı olanlar: '+have.join(', ')+'</p>':'')+'</section>';editor(key,box);return;
 }
 var rows=data.rows,use=H.usage(rows);
 function render(){
  var mine=mySet(key),seen=rows.map(function(r){return +new Date(r.seen);}),lo=Math.min.apply(null,seen),hi=Math.max.apply(null,seen);
  var six=use.filter(function(u){return !u.boots;}).slice(0,6).concat(use.filter(function(u){return u.boots;}).slice(0,1));
  draw(box,'<div class="sum"><section class="box"><div class="row">'+real()+'<h2>En çok kullanılan altı eşya ve çizme</h2></div><div class="set">'+six.map(function(u){return itemButton(u.name,'<small class="'+(u.share>=50?'mint':u.share>=30?'blue':'sub')+'">%'+n(u.share,0)+'</small>');}).join('')+'</div><p class="small sub" style="margin-top:10px">Tek tek en sık görülen eşyalar. Bir oyuncunun birebir seti olmayabilir.</p></section><section class="box med"><div><p class="small sub">Medyan seviye</p><b class="blue">'+n(H.median(rows.map(function(r){return r.level;})))+'</b></div><div><p class="small sub">Medyan Güç</p><b class="mint">'+n(H.median(rows.map(function(r){return r.power;})))+'</b></div><p class="small sub">'+rows.length+' profil, '+(hi-lo<36e5?ago(hi):ago(hi)+' ile '+ago(lo)+' arası')+'</p></section></div>'+(rows.length<15?'<p class="gold" style="margin-bottom:14px">Oranlar yalnız okunan '+rows.length+' profile göre. İlk 15’in tamamını temsil etmez.</p>':'')+seg(['Eşya kullanımı','Ortak dizilimler','Yol eğilimi',rows.length+'’li karşılaştırma','Benim setim'],mode,'mod')+'<div id="gor">'+[viewUse,viewCores,viewPaths,viewRows,viewOwn][mode](mine)+'</div>');
  on('mod',function(i){mode=i;save('ilk15.gorunum',i);});on('grup',function(i){size=i+2;save('ilk15.grup',size);});on('sira',function(i){order=i;save('ilk15.sira',i);});
  box.querySelectorAll('[data-rakip]').forEach(function(b){b.onclick=function(){rival=rival===b.dataset.rakip?'':b.dataset.rakip;render();};});
  box.querySelectorAll('[data-kiyas]').forEach(function(b){b.onclick=function(){put(1,b.dataset.kiyas);location.hash='#esyalar';};});
  if(mode===4)editor(key,$('#gor'),render);
 }
 function on(a,f){box.querySelectorAll('[data-'+a+']').forEach(function(b){b.onclick=function(){f(+b.dataset[a]);render();};});}
 function viewUse(){return [false,true].map(function(b){return '<section class="box"><h2>'+(b?'Çizmeler':'Eşyalar')+'</h2>'+use.filter(function(u){return u.boots===b;}).map(function(u){return '<div class="use"><span class="row nm">'+pic(byName(u.name),32)+'<b>'+esc(u.name)+'</b></span>'+bar(u.share,tone(u.share))+'<b class="num pc">%'+n(u.share,0)+'</b><span class="sub num">'+u.count+' / '+rows.length+'</span><span class="gold num" title="'+u.graded+' / '+u.count+' oyuncuda kalite okunabildi">'+(u.top?u.top+(u.refine!=null?' +'+n(u.refine):''):'—')+'</span><span class="sub small rk">'+ranks(u.owners)+'</span></div>';}).join('')+'</section>';}).join('')+'<p class="small sub">Kalite, en sık görülen kalite ve okunabilen yükseltmelerin ortalamasıdır. Sıklık en yüksek hasarı garanti etmez.</p>';}
 function viewCores(){
  var g={},cs=H.cores(rows,size);rows.forEach(function(r){var s=H.signature(r);(g[s]=g[s]||[]).push(r);});
  var full=Object.keys(g).map(function(k){return g[k];}).filter(function(x){return x.length>1;}).sort(function(a,b){return b.length-a.length;});
  return '<section class="box"><h2>Birebir aynı yedi eşya</h2>'+(full.map(function(x){return '<div class="line"><b class="mint">'+x.length+' / '+rows.length+'</b> <span class="sub">'+x.map(function(r){return '#'+r.rank+' '+esc(r.player);}).join(', ')+'</span><div class="chips">'+x[0].gear.map(function(q){return chip(H.base(q));}).join('')+'</div></div>';}).join('')||'<p class="sub" style="margin-top:8px">Okunan '+rows.length+' oyuncunun seti birbirinden farklı.</p>')+'</section><section class="box"><div class="row between"><h2>Birlikte kullanılan eşyalar</h2>'+seg(['2 eşya','3 eşya','4 eşya'],size-2,'grup')+'</div>'+(cs.slice(0,12).map(function(x){return '<div class="line core"><div class="chips">'+x.items.map(chip).join('')+'</div><b class="mint num">'+x.count+' / '+rows.length+'</b><span class="sub small">'+ranks(x.owners)+'</span></div>';}).join('')||'<p class="sub" style="margin-top:10px">En az iki oyuncuda ortak '+size+' eşyalık grup yok.</p>')+'<p class="small sub" style="margin-top:10px">'+(cs.length>12?'En sık 12 grup gösteriliyor, toplam '+cs.length+' grup var. ':'')+'Çizme, kalite ve yuva sırası dikkate alınmaz.</p></section>';
 }
 function viewPaths(){
  var tone=['way0','way1','way2'],power=['Tahmin yok','İki yol arasında','Orta tahmin','Güçlü tahmin'],pc=['sub','gold','blue','mint'];
  var all=rows.map(function(r){return {r:r,g:H.guess(r.gear,c,keyOf)};}),name=function(w){return c.paths[w][0];};
  var title=function(g){return g.sure===0?'Belirsiz':g.sure===1?name(g.first)+' ile '+name(g.second)+' arasında':name(g.first);};
  var line=function(t,cl,a){var s=100*a.length/rows.length;return '<div class="use path"><b class="nm '+cl+'">'+esc(t)+'</b>'+bar(s,cl==='sub'?'low':'est')+'<b class="num pc">%'+n(s,0)+'</b><span class="sub num">'+a.length+' / '+rows.length+'</span><span class="sub small rk">'+ranks(a.map(function(x){return x.r.rank;}))+'</span></div>';};
  return '<section class="box"><div class="row">'+tag(false)+'<h2>Eşyalara göre yetenek yolu eğilimi</h2></div><p class="sub" style="margin:8px 0">Oyun başka oyuncuların kabiliyet puanlarını göstermez. Yol, takılı eşyalardan tahmin edilir: eşya yolun resmî setindeyse 1, o yolda bir düğümü parlatıyorsa 1 puan.</p>'+
   [0,1,2].map(function(w){return line(name(w),tone[w],all.filter(function(x){return x.g.sure>1&&x.g.first===w;}));}).join('')+line('İki yol arasında','gold',all.filter(function(x){return x.g.sure===1;}))+line('Belirsiz','sub',all.filter(function(x){return x.g.sure===0;}))+
   '<p style="margin-top:12px"><a class="btn" href="#sampiyon-'+key+'">Wiki setlerini aç</a></p></section>'+
   all.map(function(x){
    var g=x.g,ws=g.sure===0?[]:g.sure===1?[g.first,g.second]:[g.first];
    return '<section class="box guess"><div class="row between"><b><span class="'+(x.r.rank<4?'gold':'sub')+'">#'+x.r.rank+'</span> '+esc(x.r.player)+'</b><span class="row"><b>'+esc(title(g))+'</b><b class="small '+pc[g.sure]+'">'+power[g.sure]+'</b></span></div>'+
     ws.map(function(w){var lit=g.proofs[w].filter(function(q){return q.nodes.length;}),set=g.proofs[w].filter(function(q){return !q.nodes.length;});return (g.sure===1?'<p class="'+tone[w]+'"><b>'+esc(name(w))+'</b></p>':'')+lit.map(function(q){return '<p class="lit">'+pic(D.items[q.key],24)+'<span><b>'+esc(D.items[q.key].n)+'</b> <span class="sub">parlatıyor: '+esc(q.nodes.join(', '))+'</span></span></p>';}).join('')+(set.length?'<p class="small sub">Yolun resmî setinden: '+esc(set.map(function(q){return D.items[q.key].n;}).join(', '))+'</p>':'');}).join('')+
     '<p class="small sub">Eşya kanıtı: '+[0,1,2].sort(function(a,b){return g.points[b]-g.points[a]||a-b;}).map(function(w){return esc(name(w))+' '+g.points[w];}).join(', ')+'</p></section>';
   }).join('')+'<p class="small sub">Oyuncunun ağacı masaüstü uygulamasında İlk 15, Yol eğilimi bölümünde ikonlu açılır.</p>';
 }
 function viewRows(mine){
  var have=mine?mine.gear.map(H.base):[],max=Math.max.apply(null,rows.map(function(r){return r.power;})),sh=function(r){return mine?H.shared(mine.gear,r.gear):0;};
  var list=rows.slice().sort(function(a,b){return (order===1?b.power-a.power:order===2?b.level-a.level:order===3?sh(b)-sh(a):0)||a.rank-b.rank;});
  return '<section class="box"><div class="row between"><h2>İlk '+rows.length+' yan yana</h2>'+seg(['Sıra','Güç','Seviye','Bana benzerlik'],order,'sira')+'</div><p class="small sub" style="margin-top:8px">'+(mine?'Senin setin: Sv. '+mine.level+', '+ago(mine.time)+'. Yeşil çerçeveli eşyalar sende de var.':'Kendi setini Benim setim’den gir, ortak eşyalar ve fark görünsün.')+'</p></section>'+list.map(function(r){
   var open=mine&&rival===r.player;
   return '<section class="box pl'+(open?' on':'')+'"><div class="plr"><b class="rank '+(r.rank<4?'gold':'sub')+'">#'+r.rank+'</b><div class="who"><b>'+esc(r.player)+'</b><p class="small sub">Sv. '+r.level+', '+ago(r.seen)+'</p></div><div class="pw"><b class="blue num">'+n(r.power)+' Güç</b>'+bar(100*r.power/max)+'</div><div class="gear">'+r.gear.map(function(g){var b=H.base(g),both=have.indexOf(b)>=0;return '<span class="'+(both?'both':'')+'" title="'+esc(g)+(both?', sende de var':'')+'">'+pic(byName(b),32)+quality(suffix(g))+'</span>';}).join('')+'</div>'+(mine?'<span class="small sh '+(sh(r)>2?'mint':'sub')+'">'+sh(r)+' / 7 ortak</span><button data-f="k'+r.rank+'" data-rakip="'+esc(r.player)+'" aria-expanded="'+!!open+'">'+(open?'Kapat':'Kıyasla')+'</button>':'')+'</div>'+(open?versus(mine,r):'')+'</section>';
  }).join('')+'<p class="small sub">Okunamayan kalite — ile gösterilir, tahmin edilmez.</p>';
 }
 function versus(mine,r){
  var only=function(a,b){b=b.map(H.base);return a.filter(function(x){return b.indexOf(H.base(x))<0;});};
  var side=function(t,cl,a){return '<div><b class="small '+cl+'">'+esc(t)+'</b><div class="chips col">'+(a.map(chip).join('')||'<span class="sub">—</span>')+'</div></div>';};
  var all=mine.gear.concat(r.gear).map(function(g){return byName(H.base(g));}),l=Math.max.apply(null,[mine.level].concat(all.filter(function(i){return i.s;}).map(function(i){return i.l;})));
  var a=H.total(mine.gear.map(function(g){return byName(H.base(g));}),l),b=H.total(r.gear.map(function(g){return byName(H.base(g));}),l),ks=Object.keys(a.sum);Object.keys(b.sum).forEach(function(k){if(ks.indexOf(k)<0)ks.push(k);});
  var miss=a.missing.concat(b.missing).filter(function(x,i,q){return q.indexOf(x)===i;});
  return '<div class="two" style="margin-top:14px">'+side('Yalnız sende','blue',only(mine.gear,r.gear))+side('Yalnız '+r.player+(L.shared?'da':' oyuncusunda'),'mint',only(r.gear,mine.gear))+'</div><div class="row" style="margin-top:16px">'+tag(false)+'<b>Eşit koşulda set farkı, hepsi A +0, Sv. '+l+'</b></div><div class="scroll"><table><thead><tr><th>Nitelik</th><th>Sen</th><th>'+esc(r.player)+'</th><th>Fark</th></tr></thead><tbody>'+ks.sort(function(x,y){return x.localeCompare(y,'tr');}).map(function(k){var x=a.sum[k]||0,y=b.sum[k]||0,d=Math.round((y-x)*10)/10;return d?'<tr><td>'+esc(k)+'</td><td>'+n(x)+'</td><td>'+n(y)+'</td><td class="'+(d>0?'mint':'pink')+'"><b>'+signed(d)+'</b></td></tr>':'';}).join('')+'</tbody></table></div><p class="small sub" style="margin-top:8px">Eşya seçimini kıyaslar. Gerçek kalite, yükseltme, pasif ve yetenekler dahil değildir.'+(miss.length?' Nitelik verisi olmayanlar sayılmadı: '+esc(miss.join(', '))+'.':'')+'</p>';
 }
 function viewOwn(mine){
  if(!mine)return '';
  var have=mine.gear.map(H.base),lack=use.filter(function(u){return !u.boots&&have.indexOf(u.name)<0;}).slice(0,6);
  return '<section class="box"><div class="row">'+real(mine.c?'GERÇEK':'NOTUN')+'<h2>Kuşandıkların ve ilk '+rows.length+'</h2></div><p class="small sub" style="margin:6px 0">Sv. '+mine.level+', '+stamp(mine.time)+(mine.c?' tarihinde oyundan okundu':' tarihinde elle girildi')+'</p>'+mine.gear.map(function(g){var u=use.find(function(x){return x.name===H.base(g);}),s=u?u.share:0;return '<div class="use own"><span class="row nm">'+pic(byName(H.base(g)),32)+'<b>'+esc(H.base(g))+'</b></span>'+bar(s,s>=30?'best':s?'':'low')+'<b class="gold pc">'+(suffix(g)||'—')+'</b><span class="num">'+(u?u.count+' / '+rows.length+' oyuncu':'Kullanan yok')+'</span></div>';}).join('')+'</section><section class="box"><h2>Sende olmayan yaygın eşyalar</h2>'+lack.map(function(u){var i=byName(u.name);return '<div class="use own"><span class="row nm">'+pic(i,32)+'<b>'+esc(u.name)+'</b></span>'+bar(u.share,'best')+'<span class="num">'+u.count+' / '+rows.length+'</span>'+(i.s?'<button data-kiyas="'+i.k+'">Kıyasla</button>':'<span class="sub small">Nitelik yok</span>')+'</div>';}).join('')+'<p class="small sub" style="margin-top:10px">Yaygın olması senin için daha iyi olduğunu kanıtlamaz.</p></section>';
 }
 render();
}
function chip(g){var b=H.base(g);return '<span class="chip">'+pic(byName(b),32)+'<span>'+esc(g)+'</span></span>';}
function itemButton(name,extra){var i=byName(name);return '<'+(i.k?'button data-item="'+i.k+'"':'div')+'>'+pic(i,40)+'<span>'+esc(name)+'</span>'+(extra||'')+'</'+(i.k?'button':'div')+'>';}
function editor(key,box,done){
 var m=mySet(key),g=m?m.gear:Array(7).fill('');
 box.insertAdjacentHTML('beforeend','<section class="box"><details'+(m?'':' open')+'><summary><b>Setini elle gir</b></summary><form id="setim" class="stack" style="margin-top:12px"><datalist id="adlar">'+ALL.map(function(i){return '<option value="'+esc(i.n)+'">';}).join('')+'</datalist><label style="width:120px">Seviye<input name="lv" inputmode="numeric" value="'+(m?m.level:'')+'"></label>'+g.map(function(x,i){return '<div class="slot"><input list="adlar" name="e'+i+'" aria-label="'+(i===6?'Çizme':(i+1)+'. eşya')+'" placeholder="'+(i===6?'Çizme':(i+1)+'. eşya')+'" value="'+esc(H.base(x))+'"><select name="k'+i+'" aria-label="Kalite '+(i+1)+'">'+opts([['','Kalite']].concat(H.GRADES.map(function(q){return [q,q];})),H.grade(x))+'</select><select name="y'+i+'" aria-label="Yükseltme '+(i+1)+'">'+opts([['','+']].concat([1,2,3,4,5,6,7,8,9,10].map(function(q){return [q,'+'+q];})),H.refine(x)||'')+'</select></div>';}).join('')+'<div class="row"><button class="primary">Seti kaydet</button>'+(load('set.'+key,null)?'<button type="button" id="setsil">Elle girileni sil</button>':'')+'<span class="gold" role="alert" id="sethata"></span></div></form></details></section>');
 var f=$('#setim');
 f.onsubmit=function(e){
  e.preventDefault();var l=lev(f.lv.value),out=[],bad=l?'':'Seviye 1 ile 500 arasında olmalı.';
  for(var i=0;i<7;i++){var nm=f['e'+i].value.trim(),q=f['k'+i].value,y=f['y'+i].value;if(!NAMES[nm])bad=bad||(i===6?'Çizme':(i+1)+'. eşya')+' listede yok.';if(y&&!q)bad=bad||'Yükseltme için kaliteyi de seç.';out.push(nm+(q?' '+q+(y?'+'+y:''):''));}
  if(!bad&&out.map(H.base).some(function(x,i,a){return a.indexOf(x)!==i;}))bad='Aynı eşya iki kez girilmiş.';
  $('#sethata').textContent=bad;if(bad)return;
  if(!save('set.'+key,{time:new Date().toISOString(),level:l,gear:out})){$('#sethata').textContent='Tarayıcı kaydetmeye izin vermedi.';return;}
  say('Set kaydedildi');if(done)done();else top15(key);
 };
 if($('#setsil'))$('#setsil').onclick=function(){localStorage.removeItem('lic.set.'+key);say('Elle girilen set silindi');if(done)done();else top15(key);};
}

if(!L.at)$('nav a[href="#ilk15"]').remove(); // Kayıtsız (yayınlanan) kopyada İlk 15 gösterilmez.
$('#kayit-tarihi').textContent=L.at?(L.shared?'İlk 15 kaydı: ':'Uygulama kaydı: ')+ago(L.at):'';

function about(){
 main.innerHTML='<div class="head"><h1>Kaynaklar ve sınırlar</h1></div><section class="box stack"><h2>Veri nereden geliyor?</h2><p>Setler, eşya nitelikleri, satıcı fiyatları, seviye ve bölge tabloları <a href="'+W+'" target="_blank" rel="noopener">Legends Idle wiki</a> sayfalarından '+D.date+' tarihinde alındı. Kendiliğinden yenilenmez.</p><p class="row">'+tag(true)+' Wiki tablosunda doğrudan yazan değer</p><p class="row">'+tag(false)+' Resmî formülle hesaplanan değer</p></section><section class="box stack"><h2>Neler yok?</h2><p>Oyuncu pazarı fiyatları yer almaz. '+(L.shared?'İlk 15 listesi oyunda okunduğu andaki hâlidir, kendiliğinden yenilenmez. Oyuncu adları gizlendi.':L.at?'İlk 15 oyuncuları yalnız kendi bilgisayarındaki uygulama kaydından görünür.':'')+'</p><p>Muramana, Son Kış ve Seraph’ın Şefkati gibi bazı eşyaların A +0 niteliği wiki’de doğrulanamadı. Set toplamlarında sayılmaz, adıyla belirtilir.</p></section><section class="box stack"><h2>Kayıtların</h2><p>Elle girdiğin set ve eşya kıyası yalnız bu tarayıcıda durur. Tarayıcı verisini silersen onlar da silinir.</p>'+(L.at&&!L.shared?'<p>İlk 15 ve kendi setin masaüstü uygulamasındaki <b>Siteyi aç</b> düğmesiyle gelir. Site oyunu kendisi okuyamaz.</p>':'')+'</section>';
}
function go(first){
 if(location.hash==='#sayfa'&&first!==true){main.focus();return;}
 var m=/^#\/?([a-z0-9]*)(?:[-\/](.+))?/.exec(location.hash)||[],a=[m[1]||'',m[2]];if(dlg.open)dlg.close();rival='';
 var pages={esyalar:items,kaynaklar:about,sampiyon:champion,setler:home,ilk15:L.at?top15:home};
 if(!pages.hasOwnProperty(a[0]))a=['']; // Kaldırılan #build, #farm ve #gelisim adresleri ana sayfayı açar.
 (pages[a[0]]||(L.readings.length?top15:home))(a[1]);
 var here=a[0]==='sampiyon'||(a[0]==='ilk15'&&!L.at)?'setler':a[0]||(L.readings.length?'ilk15':'setler');document.querySelectorAll('nav a').forEach(function(x){if(x.getAttribute('href')==='#'+here){x.setAttribute('aria-current','page');x.parentNode.scrollLeft=x.offsetLeft-x.parentNode.offsetLeft-60;}else x.removeAttribute('aria-current');});
 var h=$('h1',main);document.title=(h?h.textContent+' | ':'')+'Legends Idle Companion';
 if(first!==true){window.scrollTo(0,0);main.focus({preventScroll:true});}
}
window.addEventListener('hashchange',go);
/* Destek ol: yalnız düğmeye basınca açılır. Kod ve bağlantı veri.js'ten gelir. */
var give=$('#destek');give.querySelectorAll('[data-kod]').forEach(function(x){x.textContent=DESTEK.code;});$('[data-link]',give).textContent=DESTEK.link;$('#destek-git').href=DESTEK.link;
$('#destek-ac').onclick=function(){$('[data-not]',give).textContent='';$('[data-adimlar]',give).hidden=true;give.showModal();};$('[data-kapat]',give).onclick=function(){give.close();};
give.addEventListener('click',function(e){if(e.target===give)give.close();});
function told(t){$('[data-not]',give).textContent=t;}
$('#destek-adim').onclick=function(){$('[data-adimlar]',give).hidden=false;copy(DESTEK.code,told);};$('[data-al]',give).onclick=function(){copy(DESTEK.link,told);};
var hot=window.claude&&window.claude.hot;
function boot(d){
 if(d&&d.h&&location.hash!==d.h)history.replaceState(null,'',d.h);
 go(true);
 if(d&&d.v){var f=document.getElementById(d.f);if(f)d.v.forEach(function(v,i){if(f.elements[i]&&f.elements[i].type!=='submit')f.elements[i].value=v;});}
}
if(hot&&hot.snapshot)hot.snapshot(function(){var f=$('#form')||$('#setim');return {h:location.hash,f:f?f.id:'',v:f?Array.from(f.elements).map(function(e){return e.value||'';}):null};});
if(hot&&hot.ready)hot.ready(boot);else boot(hot&&hot.data);
})();
