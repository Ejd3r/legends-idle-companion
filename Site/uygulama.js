(function(){
'use strict';
// PAYLAS: yayın paketindeki isimsiz İlk 15 (SiteVeri.py --paket).
var L=window.YEREL||window.PAYLAS||{at:null,readings:[],own:[],history:[],hunts:[],plans:[]};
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
var askBox=document.getElementById('onay');
function ask(text,yes,run){$('p',askBox).textContent=text;var b=$('[data-evet]',askBox);b.textContent=yes;b.onclick=function(){askBox.close();run();};$('[data-vazgec]',askBox).onclick=function(){askBox.close();};askBox.showModal();}
var toast;function say(t){var b=$('#bildirim');b.textContent=t;b.classList.add('on');clearTimeout(toast);toast=setTimeout(function(){b.classList.remove('on');},2200);}
function copy(t){var ok=function(){say('Kopyalandı');};if(navigator.clipboard&&window.isSecureContext)navigator.clipboard.writeText(t).then(ok,function(){say('Kopyalanamadı');});else say('Tarayıcı kopyalamaya izin vermedi');}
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
 var planned=D.trees.some(function(t){return t.key===key;});
 main.innerHTML='<div class="head"><div><p class="small"><a href="#setler">Wiki setleri</a></p><h1>'+esc(c.name)+'</h1></div><div class="row">'+(planned?'<a class="btn primary" href="#build-'+key+'">Build planı yap</a>':'')+'<a class="btn" href="'+W+'arvores/'+key+'" target="_blank" rel="noopener">Wiki sayfası</a></div></div>'+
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

/* Build planı */
function blank(){return {level:1,goal:0,ranks:Array(52).fill(0),done:Array(52).fill(false)};}
function build(key){
 var h=D.trees.findIndex(function(t){return t.key===key;});if(h<0)h=Math.max(0,D.trees.findIndex(function(t){return t.key===load('build','');}));
 var tree=D.trees[h];key=tree.key;save('build',key);
 var p=load('plan.'+key,null);if(!p||!Array.isArray(p.ranks)||p.ranks.length!==52||!Array.isArray(p.done)||p.done.length!==52||!(p.level>=1&&p.level<=500)||!H.GOALS[p.goal])p=blank();
 var open=p.goal===1?1:0;
 main.innerHTML='<div class="head"><div><h1>Build planı</h1><p class="sub">Oyundaki K ekranına bakarak rütbeleri gir, sıradaki adımı gör</p></div></div><section class="box"><div class="fields"><label>Şampiyon<select id="sam">'+opts(D.trees.map(function(t){return [t.key,champ(t.key).name];}),key)+'</select></label><label>Seviye<input id="sv" inputmode="numeric" value="'+p.level+'"></label><label>Hedef<select id="hed">'+opts(H.GOALS.map(function(g,i){return [i,g];}),p.goal)+'</select></label></div><p id="durum" style="margin-top:12px"></p></section><div id="rota"></div><section class="box"><div class="row between"><h2>Rütbe dağılımı</h2><div class="row">'+(L.plans.some(function(x){return x.c===champ(key).name;})?'<button id="al">Uygulamadaki planı al</button>':'')+'<button id="sil">Dağılımı sıfırla</button></div></div><div id="kok"></div><div class="tabs" id="sekme" style="margin-top:12px"></div><div class="tree" id="agac"></div></section>';
 function can(i,d){var q={level:p.level,goal:p.goal,ranks:p.ranks.slice(),done:p.done};q.ranks[i]+=d;return q.ranks[i]>=0&&q.ranks[i]<=tree.nodes[i][2]&&H.check(tree,q)===null;}
 function node(i){
  var x=tree.nodes[i],r=p.ranks[i],bad=H.check(tree,p)!==null;
  return '<div class="node'+(r?' has':'')+'"><div><b>'+esc(x[0])+'</b><p class="small sub">'+(i?'Sıra '+x[1]+', ':'Kök, ')+(x[1]===9?'40 + 60':x[3])+' puan'+(H.GATES[x[1]]?', eşik '+H.GATES[x[1]]:'')+(x[1]===5||x[1]===9?', tek seçim':'')+'</p></div><div class="step"><button data-f="m'+i+'" data-d="-1" data-i="'+i+'" aria-label="'+esc(x[0])+' rütbesini azalt"'+(r>0&&(bad||can(i,-1))?'':' disabled')+'>−</button><span class="num">'+r+' / '+x[2]+'</span><button data-f="p'+i+'" data-d="1" data-i="'+i+'" aria-label="'+esc(x[0])+' rütbesini artır"'+(can(i,1)?'':' disabled')+'>+</button></div>'+(x[4]?'<label class="check"><input type="checkbox" data-f="c'+i+'" data-c="'+i+'"'+(p.done[i]?' checked':'')+'><span>Tamamladım: '+esc(x[4])+'</span></label>':'')+'</div>';
 }
 function all(){
  if(!save('plan.'+key,p))say('Tarayıcı kaydetmeye izin vermedi');
  var spent=H.used(tree,p.ranks),free=H.points(p.level)-spent,err=H.check(tree,p);
  $('#durum').innerHTML='<b class="'+(err?'gold':'mint')+'">'+(err?esc(err):free+' puan boşta')+'</b> <span class="sub">'+spent+' / '+H.points(p.level)+' harcandı. Yetenek açılışları: '+tree.order.split('').map(function(c,i){return c+' '+[1,2,3,6][i];}).join(', ')+'</span>';
  draw($('#kok'),node(0));
  draw($('#sekme'),tree.branches.map(function(b,i){return '<button data-f="s'+i+'" aria-pressed="'+(open===i)+'">'+esc(b)+'</button>';}).join(''));
  $('#sekme').querySelectorAll('button').forEach(function(b,i){b.onclick=function(){open=i;all();};});
  draw($('#agac'),tree.branches.map(function(b,i){var rows='';for(var k=1;k<=17;k++)rows+=node(17*i+k);var s=0;for(k=1;k<=17;k++)s+=H.cost(tree.nodes[17*i+k],p.ranks[17*i+k]);return '<section class="'+(open===i?'on':'')+'"><h2 style="margin:10px 0">'+esc(b)+' <span class="sub small">'+s+' puan</span></h2>'+rows+'</section>';}).join(''));
  main.querySelectorAll('[data-d]').forEach(function(b){b.onclick=function(){p.ranks[+b.dataset.i]+=+b.dataset.d;all();};});
  main.querySelectorAll('[data-c]').forEach(function(b){b.onchange=function(){p.done[+b.dataset.c]=b.checked;all();};});
  path(free,err);
 }
 function path(free,err){
  var r=H.route(h,tree,p),b=p.goal===1?1:0,sim=p.ranks.slice(),start=H.used(tree,p.ranks),first=true;
  var pickd=H.route(h,tree,{goal:p.goal,ranks:Array(52).fill(0)}),alt=r.some(function(x,i){return x!==pickd[i];});
  var name=function(row){return tree.nodes[r.find(function(i){return tree.nodes[i][1]===row;})][0];};
  var next='',rows=r.map(function(i){
   var x=tree.nodes[i],k=p.ranks[i],full=k===x[2],c=H.cost(x,x[2])-H.cost(x,k),sp=H.used(tree,sim),l=H.atLevel(sp+c),st='Tamamlandı',cl='sub';
   if(!full){
    if(first){first=false;var one=H.cost(x,k+1)-H.cost(x,k),need=x[4]&&!p.done[i],ok=!need&&one<=free&&!err&&can(i,1);st=ok?'Sıradaki adım':need?'Av şartı bekliyor':one>free?(one-free)+' puan eksik':'Dağılımı düzelt';cl=ok?'mint':'gold';
     next='<div class="row between" style="margin-top:12px"><div><b class="'+cl+'">'+esc(x[0])+', '+(k+1)+'. rütbe: '+one+' puan</b><p class="small sub">'+st+(need?': '+esc(x[4]):'')+'</p></div>'+(ok?'<button class="primary" data-f="ileri" id="ileri" data-n="'+i+'">+1 rütbe</button>':'')+'</div>';
    }else{st=l<0?'Tavanı aşar':sp+c<=start+free?'Puanın yetiyor':'Seviye '+l;cl=l<0?'pink':'sub';}
   }
   sim[i]=x[2];
   return '<tr><td>'+esc(x[0])+(x[4]?'<br><span class="small '+(p.done[i]?'mint':'gold')+'">'+esc(x[4])+'</span>':'')+'</td><td>'+k+' / '+x[2]+'</td><td>'+c+'</td><td class="'+cl+'">'+st+'</td></tr>';
  }).join('');
  draw($('#rota'),'<section class="box"><h2>'+H.GOALS[p.goal]+' rotası: '+esc(tree.branches[b])+', '+esc(name(5))+', '+esc(name(9))+'</h2><p class="sub">'+esc(alt?'Seçtiğin duruş veya zirve korunuyor. Varsayılan öneriden farklı.':D.why[h][p.goal])+'</p>'+(next||'<p class="mint" style="margin-top:12px">Bu yol ve kök tamamlandı.</p>')+'<details style="margin-top:12px"><summary>Tüm adımlar</summary><div class="scroll"><table><thead><tr><th>Kabiliyet</th><th>Rütbe</th><th>Kalan puan</th><th>Durum</th></tr></thead><tbody>'+rows+'</tbody></table></div><p class="small sub" style="margin-top:8px">Öneridir, en yüksek hasar veya en hızlı yol garantisi yoktur. Seviyeler önceki adımların bittiğini varsayar.</p></details></section>');
  var det=$('#rota details');det.open=load('adim',false);det.ontoggle=function(){save('adim',det.open);};
  var go=$('#ileri');if(go)go.onclick=function(){p.ranks[+go.dataset.n]++;all();};
 }
 $('#sam').onchange=function(e){location.hash='#build-'+e.target.value;};
 $('#sv').oninput=function(e){var l=lev(e.target.value);if(l){p.level=l;all();}else $('#durum').innerHTML='<b class="gold">1 ile 500 arasında bir seviye yaz.</b>';};
 $('#hed').onchange=function(e){p.goal=+e.target.value;open=p.goal===1?1:0;all();};
 if($('#al'))$('#al').onclick=function(){ask('Buradaki dağılımın yerine uygulamadaki plan gelsin mi?','Planı al',function(){var a=L.plans.find(function(x){return x.c===champ(key).name;});save('plan.'+key,{level:Math.min(500,a.level),goal:a.goal,ranks:a.ranks.slice(),done:a.done.slice()});build(key);say('Plan alındı');});};
 $('#sil').onclick=function(){ask(champ(key).name+' dağılımı sıfırlansın mı?','Sıfırla',function(){p.ranks=Array(52).fill(0);p.done=Array(52).fill(false);all();});};
 all();
}

/* Farm */
function farm(){
 var key=load('sam','lulu');if(!champ(key))key=D.champs[0].key;
 var runs=load('farm.av',[]);if(!Array.isArray(runs))runs=[];
 var me=load('farm.ben',{});
 main.innerHTML='<div class="head"><div><h1>Farm kıyası</h1><p class="sub">Av raporundaki değerleri gir, bölgeleri saatlik verimle karşılaştır</p></div><label>Şampiyon<select id="sam">'+opts(D.champs.map(function(c){return [c.key,c.name];}),key)+'</select></label></div>'+
 '<form class="box stack" id="form"><h2>Av ekle</h2><div class="fields"><label>Bölge<select name="zone">'+opts(D.zones.map(function(z){return [z[0],z[0]];}),load('farm.bolge',''))+'</select></label><label>Süre, dakika<input name="min" inputmode="decimal" required></label><label>Kazanılan XP<input name="xp" inputmode="decimal"></label><label>Kazanılan altın<input name="gold" inputmode="decimal"></label><label>İksir gideri<input name="cost" inputmode="decimal"></label><label>Öldürme<input name="kill" inputmode="decimal"></label></div><p class="small sub">İksir kullanmadıysan 0 yaz. Boş bırakırsan net altın hesaplanmaz. Nokta binlik, virgül ondalık ayırır.</p><div class="row"><button class="primary">Avı kaydet</button><span class="gold" id="hata" role="alert"></span></div></form>'+
 '<section class="box"><div class="row between"><h2>Bölgeler</h2><select id="olcut" aria-label="Sıralama ölçütü" style="width:auto">'+opts([['xp','XP / saat'],['net','Net altın / saat']],load('farm.olcut','xp'))+'</select></div><div id="ozet"></div></section>'+
 '<section class="box"><div class="row between"><div class="row">'+tag(false)+'<h2>Sıradaki hedefler</h2></div><div class="row"><label>Seviyen<input id="sv" inputmode="numeric" style="width:96px"></label><label>Toplam XP, isteğe bağlı<input id="txp" inputmode="numeric" style="width:170px"></label></div></div><div id="hedefler"></div></section><section class="box"><h2>Av geçmişi</h2><div id="gecmis"></div></section>';
 var my=me[key]||{};$('#sv').value=my.level||'';$('#txp').value=my.xp==null?'':n(my.xp,0);
 function net(r){return r.gold==null||r.cost==null?null:r.gold-r.cost;}
 function span(x){return x<1?Math.max(1,Math.ceil(x*60))+' dk':x<48?n(x)+' saat':n(x/24)+' gün';}
 function show(){
  var by=$('#olcut').value,mine=runs.filter(function(r){return r.c===key;}).concat(L.hunts.filter(function(r){return r.c===champ(key).name;}).map(function(r){r.app=true;return r;})).sort(function(a,b){return new Date(a.at)-new Date(b.at);}),lvl=lev($('#sv').value),get=by==='xp'?function(r){return r.xp;}:net;
  var g=D.zones.map(function(z){var a=mine.filter(function(r){return r.zone===z[0];}),v=a.filter(function(r){return get(r)!=null;});return {z:z,a:a,xp:H.rate(a,function(r){return r.xp;}),net:H.rate(a,net),kill:H.rate(a,function(r){return r.kill;}),main:H.rate(a,get),t:H.trust(v.length,v.reduce(function(s,r){return s+r.min;},0))};}).filter(function(x){return x.a.length;}).sort(function(a,b){return (b.main==null?-Infinity:b.main)-(a.main==null?-Infinity:a.main);});
  var max=g.length&&g[0].main>0?g[0].main:0;
  $('#ozet').innerHTML=g.length?'<div class="scroll"><table><thead><tr><th>Bölge</th><th>XP / saat</th><th>Net altın / saat</th><th>Leş / saat</th><th>Güven</th></tr></thead><tbody>'+g.map(function(x,i){return '<tr><td><b>'+esc(x.z[0])+'</b><br><span class="small sub">'+x.a.length+' av, '+n(x.a.reduce(function(s,r){return s+r.min;},0))+' dk'+(lvl>x.z[2]?', <span class="gold">seviyen tavanın üstünde, XP’nin yalnız %'+n(100*H.xpKept(lvl,x.z[2]))+' kadarı kalır</span>':'')+'</span><div class="bar'+(i===0&&g.length>1?' best':'')+'"><i style="width:'+(max&&x.main>0?100*x.main/max:0)+'%"></i></div></td><td>'+n(x.xp,0)+'</td><td class="'+(x.net<0?'pink':'')+'">'+n(x.net,0)+'</td><td>'+n(x.kill,0)+'</td><td class="'+(x.t==='Güçlü'?'mint':x.t==='Orta'?'blue':'gold')+'">'+x.t+'</td></tr>';}).join('')+'</tbody></table></div>'+(g.length<2?'<p class="gold" style="margin-top:10px">Kıyas için ikinci bir bölgeden av ekle.</p>':''):'<p class="sub" style="margin-top:8px">'+esc(champ(key).name)+' için henüz av yok. İlk avını yukarıdan ekle.</p>';
  goals(mine,lvl);
  $('#gecmis').innerHTML=mine.length?'<div class="scroll"><table><thead><tr><th>Av</th><th>XP</th><th>Net altın</th><th></th></tr></thead><tbody>'+mine.slice().reverse().map(function(r){return '<tr><td>'+esc(r.zone)+'<br><span class="small sub">'+new Date(r.at).toLocaleString('tr-TR',{dateStyle:'short',timeStyle:'short'})+', '+n(r.min)+' dk</span></td><td>'+n(r.xp,0)+'</td><td>'+n(net(r),0)+'</td><td>'+(r.app?'<span class="sub small">Uygulamadan</span>':'<button data-del="'+esc(r.at)+'" aria-label="'+esc(r.zone)+' avını sil">Sil</button>')+'</td></tr>';}).join('')+'</tbody></table></div>':'<p class="sub">Kayıtlar yalnız bu tarayıcıda saklanır.</p>';
  $('#gecmis').querySelectorAll('[data-del]').forEach(function(b){b.onclick=function(){ask('Bu av silinsin mi?','Sil',function(){runs=runs.filter(function(r){return String(r.at)!==b.dataset.del;});save('farm.av',runs);show();});};});
 }
 function goals(mine,l){
  var box=$('#hedefler'),raw=$('#txp').value,xp=num(raw);
  if(!l){box.innerHTML='<p class="sub">Seviyeni yazınca kalan XP ve uygun bölgeler görünür.</p>';return;}
  if(raw.trim()&&!(xp>=0)){box.innerHTML='<p class="gold">Toplam XP sayı olmalı.</p>';return;}
  me[key]={level:l,xp:xp};save('farm.ben',me);
  var best=D.zones.map(function(z){return {n:z[0],high:z[2],r:H.rate(mine.filter(function(r){return r.zone===z[0];}),function(r){return r.xp;})};}).filter(function(z){return z.r>0&&l<=z.high;}).sort(function(a,b){return b.r-a.r;})[0];
  var nz=D.zones.find(function(z){return z[3]>l;}),list=[];if(l<500)list.push(['Seviye '+(l+1),l+1]);if(nz&&nz[3]>l+1)list.push([nz[0]+' açılır (Sv. '+nz[3]+')',nz[3]]);
  var fits=xp!=null&&xp>=D.levels[l-1][1]&&xp<D.levels[l-1][1]+D.levels[l-1][0],open=D.zones.filter(function(z){return l>=z[3]&&l<=z[2];});
  box.innerHTML='<div class="scroll"><table><tbody>'+list.map(function(g){var x=H.xpTo(D.levels,g[1],l,xp);return '<tr><td>'+esc(g[0])+'</td><td class="blue">'+n(x,0)+' XP kaldı</td><td class="gold">'+(best?'yaklaşık '+span(x/best.r):'Hız ölçümü yok')+'</td></tr>';}).join('')+'</tbody></table></div><p class="small sub" style="margin:10px 0">'+(best?'Süre, '+esc(best.n)+' bölgesindeki hızın sabit kalırsa geçerlidir. ':'')+(fits?'':(xp!=null?'Toplam XP bu seviyeyle uyuşmuyor, ':'Toplam XP yazılmadı, ')+'seviyenin başı varsayıldı.')+'</p><p class="row">'+tag(true)+' Seviyene uygun bölgeler: '+(open.map(function(z){return esc(z[0])+' ('+z[1]+'–'+z[2]+')';}).join(', ')||'yok')+'</p>';
 }
 $('#sam').onchange=function(e){save('sam',e.target.value);farm();$('#sam').focus();};
 $('#olcut').onchange=function(e){save('farm.olcut',e.target.value);show();};$('#sv').oninput=show;$('#txp').oninput=show;
 $('#form').onsubmit=function(e){
  e.preventDefault();var f=e.target,r={c:key,zone:f.zone.value,at:Date.now()},bad='';
  [['min','Süre'],['xp','XP'],['gold','Altın'],['cost','İksir gideri'],['kill','Öldürme']].forEach(function(x){var v=num(f[x[0]].value);if(v!==null&&!(v>=0))bad=bad||x[1]+' geçerli bir sayı değil.';r[x[0]]=v;});
  if(!bad&&!(r.min>0))bad='Süre sıfırdan büyük olmalı.';
  if(!bad&&r.xp==null&&r.gold==null&&r.kill==null)bad='XP, altın veya öldürmeden en az birini gir.';
  $('#hata').textContent=bad;if(bad)return;
  runs.push(r);if(!save('farm.av',runs)){runs.pop();$('#hata').textContent='Tarayıcı kaydetmeye izin vermedi.';return;}
  save('farm.bolge',r.zone);['min','xp','gold','cost','kill'].forEach(function(k){f[k].value='';});show();say('Av kaydedildi');
 };
 show();
}

/* Ortak */
var NAMES={};ALL.forEach(function(i){NAMES[i.n]=i;});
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
  var v=H.votes(rows,c.paths.map(function(p){return [p[0],p[1].map(function(q){return D.items[q].n;})];}));
  return '<section class="box"><div class="row">'+tag(false)+'<h2>Eşyalara göre yetenek yolu eğilimi</h2></div><p class="sub" style="margin:8px 0">Oyun başka oyuncuların kabiliyet puanlarını göstermez. Altı eşya, wiki’nin üç yol için önerdiği setlerle karşılaştırılır.</p>'+v.map(function(x){var s=100*x.count/rows.length;return '<div class="use path"><b class="nm '+(x.title?'':'sub')+'">'+esc(x.title||'Belirsiz')+'</b>'+bar(s,x.title?'est':'low')+'<b class="num pc">%'+n(s,0)+'</b><span class="sub num">'+x.count+' / '+rows.length+'</span><span class="sub small rk">'+ranks(x.owners)+'</span></div>';}).join('')+'<p class="small sub" style="margin:10px 0">Bir yola saymak için en az iki ortak eşya ve tek bir birinci gerekir.</p><a class="btn" href="#sampiyon-'+key+'">Wiki setlerini aç</a></section>';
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

/* Gelişim */
var redraw=null;
function growth(){
 var key=current(),c=champ(key),mine=load('gelisim',[]);if(!Array.isArray(mine))mine=[];
 main.innerHTML='<div class="head"><div><h1>Gelişim <span class="sub">/</span> '+esc(c.name)+'</h1><p class="sub" id="son"></p></div>'+champSelect(key)+'</div><div class="sum wide"><section class="box"><div class="row between"><h2>Gelişim grafiği</h2><div class="row"><select id="olcut" aria-label="Ölçüt" style="width:auto">'+opts([['level','Seviye'],['xp','Toplam XP'],['power','Güç']],load('gelisim.olcut','level'))+'</select><select id="sure" aria-label="Süre" style="width:auto">'+opts([[0,'Tüm zamanlar'],[7,'Son 7 gün'],[30,'Son 30 gün']],load('gelisim.sure',0))+'</select></div></div><div id="grafik"></div><p class="mint small" id="ozet"></p></section><section class="box stack" id="oneri"></section></div>'+
 '<section class="box"><details id="ekle"><summary><b id="ektext">Kayıt ekle</b></summary><form id="form" class="stack" style="margin-top:12px"><div class="fields"><label>Seviye<input name="level" inputmode="numeric" required></label><label>Boş puan<input name="free" inputmode="numeric"></label><label>Toplam XP<input name="xp" inputmode="numeric"></label><label>Güç<input name="power" inputmode="numeric"></label><label>Tarih ve saat<input name="at" type="datetime-local" required></label></div><label>Not<input name="note" maxlength="240"></label><p class="small sub">Yalnız seviye zorunlu. Bilmediğini boş bırak.</p><div class="row"><button class="primary">Kaydet</button><span class="gold" role="alert" id="hata"></span></div></form></details></section><section class="box"><h2 id="baslik"></h2><div id="gecmis"></div></section>';
 var f=$('#form'),edit=null;
 function now(d){d=d?new Date(d):new Date();return new Date(d-d.getTimezoneOffset()*6e4).toISOString().slice(0,16);}
 f.at.value=now();
 function show(){
  var all=mine.filter(function(x){return x.c===key;}).concat(L.history.filter(function(x){return x.c===c.name;}).map(function(x){return Object.assign({app:true},x);})).sort(function(a,b){return new Date(a.at)-new Date(b.at);});
  var last=all[all.length-1],prev=all[all.length-2],days=+$('#sure').value,m=$('#olcut').value,list=all.filter(function(x){return !days||new Date(x.at)>=Date.now()-days*864e5;}),pts=list.filter(function(x){return x[m]!=null;});
  $('#son').textContent=last?'Son kayıt '+stamp(last.at):'İlk ölçümünle kişisel geçmişini oluştur.';
  $('#ozet').textContent=!pts.length?'Seçilen ölçüt için kayıt ekle.':pts.length===1?'Değişim için ikinci bir kayıt ekle.':pts.length+' ölçüm, değişim '+signed(pts[pts.length-1][m]-pts[0][m]);
  redraw=function(){var g=$('#grafik');if(g)g.innerHTML=chart(pts,m,g.clientWidth);};redraw();
  var tips=[];
  if(!last)tips=['Oyunda gördüğün seviye ve boş puanı gir.','Değişimi görmek için farklı tarihlerden iki kayıt ekle.'];
  else{
   tips.push(last.free>0?n(last.free)+' boş puan için build planını kontrol et.':last.free==null?'Boş puanı K ekranından kaydet.':last.level<500?'Sonraki puan seviye '+(last.level===5?7:last.level+1)+' ile gelir.':'Puan tavanındasın.');
   var z=D.zones.find(function(q){return q[3]>last.level;});if(z)tips.push('Sıradaki bölge: '+z[0]+' (Sv. '+z[3]+').');
   if(prev&&prev.power>last.power&&last.power!=null)tips.push('Güç düştü. Son ekipman değişimini karşılaştır.');
  }
  $('#oneri').innerHTML='<p class="small mint">Sıradaki adım</p><h2>'+(last?'Seviye '+last.level+(last.power!=null?', '+n(last.power)+' Güç':''):'Şampiyonunu kaydet')+'</h2>'+tips.map(function(t){return '<p class="sub">'+esc(t)+'</p>';}).join('')+(D.trees.some(function(t){return t.key===key;})?'<a class="btn" href="#build-'+key+'">Build planına git</a>':'');
  $('#baslik').textContent='Kayıt geçmişi ('+list.length+')';
  $('#gecmis').innerHTML=list.length?'<div class="scroll"><table><thead><tr><th>Tarih</th><th>Seviye</th><th>XP</th><th>Güç</th><th>Boş puan</th><th></th></tr></thead><tbody>'+list.slice().reverse().map(function(x){return '<tr><td>'+stamp(x.at)+(x.note?'<br><span class="small sub">'+esc(x.note)+'</span>':'')+'</td><td>'+x.level+'</td><td>'+n(x.xp)+'</td><td>'+n(x.power)+'</td><td>'+n(x.free)+'</td><td>'+(x.app?'<span class="small sub">Uygulamadan</span>':'<button data-duz="'+x.id+'">Düzenle</button> <button data-sil="'+x.id+'">Sil</button>')+'</td></tr>';}).join('')+'</tbody></table></div>':'<p class="sub">Bu aralıkta kayıt yok. Her şampiyonun geçmişi ayrı tutulur.</p>';
  main.querySelectorAll('[data-sil]').forEach(function(b){b.onclick=function(){ask('Bu kayıt silinsin mi?','Sil',function(){mine=mine.filter(function(x){return String(x.id)!==b.dataset.sil;});save('gelisim',mine);if(String(edit)===b.dataset.sil)reset();show();});};});
  main.querySelectorAll('[data-duz]').forEach(function(b){b.onclick=function(){var x=mine.find(function(q){return String(q.id)===b.dataset.duz;});edit=x.id;['level','free','xp','power'].forEach(function(k){f[k].value=x[k]==null?'':n(x[k]);});f.at.value=now(x.at);f.note.value=x.note||'';$('#ektext').textContent='Kaydı düzenle';$('#ekle').open=true;f.level.focus();};});
 }
 function reset(){edit=null;f.reset();f.at.value=now();$('#ektext').textContent='Kayıt ekle';}
 f.onsubmit=function(e){
  e.preventDefault();var x={id:edit||Date.now(),c:key,level:lev(f.level.value),at:new Date(f.at.value).toISOString(),note:f.note.value.trim()},bad=x.level?'':'Seviye 1 ile 500 arasında olmalı.';
  [['free','Boş puan'],['xp','XP'],['power','Güç']].forEach(function(k){var v=num(f[k[0]].value);if(v!==null&&!(v>=0&&Number.isInteger(v)))bad=bad||k[1]+' geçerli bir sayı değil.';x[k[0]]=v;});
  if(!bad&&x.free>H.points(x.level))bad='Bu seviyede en fazla '+H.points(x.level)+' puan var.';
  $('#hata').textContent=bad;if(bad)return;
  var next=mine.filter(function(q){return q.id!==x.id;}).concat([x]);if(!save('gelisim',next)){$('#hata').textContent='Tarayıcı kaydetmeye izin vermedi.';return;}
  mine=next;reset();show();say('Kayıt eklendi');
 };
 $('#sam').onchange=function(e){save('sam',e.target.value);growth();$('#sam').focus();};
 $('#olcut').onchange=function(e){save('gelisim.olcut',e.target.value);show();};$('#sure').onchange=function(e){save('gelisim.sure',+e.target.value);show();};
 show();
}
function chart(pts,m,w){
 w=Math.max(260,w);var h=190,v=pts.map(function(p){return p[m];}),lo=Math.min.apply(null,v),hi=Math.max.apply(null,v);
 if(!pts.length)return '<p class="sub" style="padding:70px 0;text-align:center">Bu aralıkta ölçüm yok</p>';
 if(lo===hi){hi++;lo=Math.max(0,lo-1);}
 var L0=n(hi,0).length*7+16,t0=+new Date(pts[0].at),dt=new Date(pts[pts.length-1].at)-t0,lines='',day=function(t){return new Date(t).toLocaleDateString('tr-TR',{day:'numeric',month:'short'});};
 for(var i=0;i<4;i++){var y=16+44*i;lines+='<line x1="'+L0+'" x2="'+w+'" y1="'+y+'" y2="'+y+'" stroke="#27354C"/><text x="'+(L0-8)+'" y="'+(y+4)+'" text-anchor="end">'+n(hi-(hi-lo)*i/3,hi-lo<3?1:0)+'</text>';}
 var xy=pts.map(function(p,i){return [L0+10+(w-L0-20)*(dt?(new Date(p.at)-t0)/dt:(i+1)/(pts.length+1)),16+132*(hi-p[m])/(hi-lo)];});
 return '<svg class="chart" width="'+w+'" height="'+h+'" role="img" aria-label="'+pts.length+' ölçümlük gelişim grafiği">'+lines+'<polyline points="'+xy.map(function(p){return p.join(',');}).join(' ')+'" fill="none" stroke="#8FAFFF" stroke-width="2.5"/>'+xy.map(function(p,i){return '<circle cx="'+p[0]+'" cy="'+p[1]+'" r="4.5" fill="#8FAFFF" stroke="#141E2F" stroke-width="2"><title>'+stamp(pts[i].at)+', '+n(v[i])+'</title></circle>';}).join('')+'<text x="'+L0+'" y="'+(h-8)+'">'+day(pts[0].at)+'</text>'+(pts.length>1&&day(pts[0].at)!==day(pts[pts.length-1].at)?'<text x="'+w+'" y="'+(h-8)+'" text-anchor="end">'+day(pts[pts.length-1].at)+'</text>':'')+'</svg>';
}
window.addEventListener('resize',function(){if(redraw)redraw();});
if(!L.at)$('nav a[href="#ilk15"]').remove(); // Kayıtsız (yayınlanan) kopyada İlk 15 gösterilmez.
$('#kayit-tarihi').textContent=L.at?(L.shared?'İlk 15 kaydı: ':'Uygulama kaydı: ')+ago(L.at):'';

function about(){
 main.innerHTML='<div class="head"><h1>Kaynaklar ve sınırlar</h1></div><section class="box stack"><h2>Veri nereden geliyor?</h2><p>Setler, eşya nitelikleri, satıcı fiyatları, seviye ve bölge tabloları <a href="'+W+'" target="_blank" rel="noopener">Legends Idle wiki</a> sayfalarından '+D.date+' tarihinde alındı. Kendiliğinden yenilenmez.</p><p class="row">'+tag(true)+' Wiki tablosunda doğrudan yazan değer</p><p class="row">'+tag(false)+' Resmî formülle hesaplanan değer</p></section><section class="box stack"><h2>Neler yok?</h2><p>Oyuncu pazarı fiyatları yer almaz. '+(L.shared?'İlk 15 listesi oyunda okunduğu andaki hâlidir, kendiliğinden yenilenmez. Oyuncu adları gizlendi.':L.at?'İlk 15 oyuncuları yalnız kendi bilgisayarındaki uygulama kaydından görünür.':'')+'</p><p>Muramana, Son Kış ve Seraph’ın Şefkati gibi bazı eşyaların A +0 niteliği wiki’de doğrulanamadı. Set toplamlarında sayılmaz, adıyla belirtilir.</p></section><section class="box stack"><h2>Kayıtların</h2><p>Seviye, build ve farm kayıtların yalnız bu tarayıcıda durur. Tarayıcı verisini silersen onlar da silinir.</p>'+(L.at&&!L.shared?'<p>İlk 15, kendi setin ve uygulamadaki gelişim, av ve plan kayıtların masaüstü uygulamasındaki <b>Siteyi aç</b> düğmesiyle gelir. Site oyunu kendisi okuyamaz.</p>':'')+'</section>';
}
function go(first){
 if(location.hash==='#sayfa'&&first!==true){main.focus();return;}
 var m=/^#\/?([a-z0-9]*)(?:[-\/](.+))?/.exec(location.hash)||[],a=[m[1]||'',m[2]];if(dlg.open)dlg.close();redraw=null;rival='';
 ({esyalar:items,build:build,farm:farm,kaynaklar:about,sampiyon:champion,setler:home,gelisim:growth,ilk15:L.at?top15:home}[a[0]]||(L.readings.length?top15:home))(a[1]);
 var here=a[0]==='sampiyon'||(a[0]==='ilk15'&&!L.at)?'setler':a[0]||(L.readings.length?'ilk15':'setler');document.querySelectorAll('nav a').forEach(function(x){if(x.getAttribute('href')==='#'+here){x.setAttribute('aria-current','page');x.parentNode.scrollLeft=x.offsetLeft-x.parentNode.offsetLeft-60;}else x.removeAttribute('aria-current');});
 var h=$('h1',main);document.title=(h?h.textContent+' | ':'')+'Legends Idle Companion';
 if(first!==true){window.scrollTo(0,0);main.focus({preventScroll:true});}
}
window.addEventListener('hashchange',go);
var hot=window.claude&&window.claude.hot;
function boot(d){
 if(d&&d.h&&location.hash!==d.h)history.replaceState(null,'',d.h);
 go(true);
 if(d&&d.v){var f=document.getElementById(d.f);if(f)d.v.forEach(function(v,i){if(f.elements[i]&&f.elements[i].type!=='submit')f.elements[i].value=v;});}
}
if(hot&&hot.snapshot)hot.snapshot(function(){var f=$('#form')||$('#setim');return {h:location.hash,f:f?f.id:'',v:f?Array.from(f.elements).map(function(e){return e.value||'';}):null};});
if(hot&&hot.ready)hot.ready(boot);else boot(hot&&hot.data);
})();
