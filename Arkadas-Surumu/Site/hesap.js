// Masaüstü uygulamasındaki Model.cs ve Market.cs ile aynı hesaplar. Ekrana dokunmaz.
var Hesap=(function(){
'use strict';
var GRADES=['D','C','B','A','S','SS','SSS'],GOALS=['Farm','Dayanıklılık','Boss'];
var GATES=[0,0,6,14,30,45,70,100,140,190],Q=[.73,.82,.91,1,1.1,1.21,1.34],R=[0,.02,.04,.07,.10,.14,.18,.23,.29,.36,.45];
var ROOT_STATS=['Saldırı hızı','Kritik vuruş ihtimali','Can çalma','Hareket hızı','Sıvışma','Her şeyden can çalma','İyileştirme ve kalkan gücü'];
var LEVEL_STATS=['Can','Saldırı Gücü','Yetenek Gücü','Can her 5 sn.'],SELL=[.2,.4,.6,1,2.4,6,16];
function even(x){var f=Math.floor(x),d=x-f;return d<.5?f:d>.5?f+1:f%2===0?f:f+1;} // C# Math.Round
function scale(l){return l<=1000?Math.pow(1621,Math.pow((l-1)/999,1.08)):1621*Math.pow(1+Math.log(1621)*1.08*(l-1000)/(999*1.5),1.5);}
function tierFactor(l,t){var end=t===1?20:t===20?50:t+50;return 1/(1+.12*Math.max(0,l-end)/50);}
function factor(stat,g,r,l,t,ref){
 var full=Q[g]*(1+R[r]);
 if(stat==='Zırh delme %')return Q[g];
 if(ROOT_STATS.indexOf(stat.replace(' %',''))>=0)return Math.sqrt(full);
 if(LEVEL_STATS.indexOf(stat)>=0)return full*scale(l)/scale(ref)*tierFactor(l,t);
 return full;
}
function values(item,g,r,l,t){var o={};Object.keys(item.s||{}).forEach(function(k){o[k]=item.s[k]*factor(k,g,r,l,t,item.l);});return o;}
function tiers(item){return item.p?Object.keys(item.p.a).map(Number).filter(function(t){return t>=(item.l||1);}):[item.l||1];}
function vendor(item,g,t){
 if(!item.p)return null;
 if(t===item.p.t)return item.p.b[g]==null?null:{v:item.p.b[g],official:true};
 var a=item.p.a[t];if(a==null)return null;
 return g===3?{v:a,official:true}:{v:even(a*SELL[g]),official:false};
}
// Eşit koşulda set toplamı: A +0, seviyede var olan en yüksek kademe
function total(items,level){
 var sum={},missing=[];
 items.forEach(function(it){
  if(!it.s){missing.push(it.n);return;}
  var t=Math.max.apply(null,[it.l].concat(tiers(it).filter(function(x){return x<=level;}))),v=values(it,3,0,level,t);
  Object.keys(v).forEach(function(k){sum[k]=(sum[k]||0)+v[k];});
 });
 return {sum:sum,missing:missing};
}
// Kabiliyet ağacı. Düğüm: [ad, sıra, en yüksek rütbe, birim puan, av şartı]
function points(l){return Math.min(500,l+(l<6?1:0));}
function atLevel(p){return p>500?-1:p<=6?Math.max(1,p-1):p;}
function branch(i){return i===0?-1:Math.floor((i-1)/17);}
function cost(n,r){return r===2&&n[1]===9?100:n[3]*r;}
function used(tree,ranks){return tree.nodes.reduce(function(s,n,i){return s+cost(n,ranks[i]);},0);}
function lower(tree,ranks,i){return tree.nodes.reduce(function(s,n,j){return s+(branch(j)===branch(i)&&n[1]<tree.nodes[i][1]?cost(n,ranks[j]):0);},0);}
function check(tree,p){
 for(var i=0;i<tree.nodes.length;i++){
  var n=tree.nodes[i],r=p.ranks[i],gate=GATES[n[1]];
  if(r<0||r>n[2])return n[0]+' • Geçersiz rütbe.';
  if(r===0)continue;
  if(lower(tree,p.ranks,i)<gate)return n[0]+' için aynı yolun alt sıralarında '+gate+' puan gerekli.';
  if(n[4]&&!p.done[i])return n[0]+' • Av şartını doğrula.';
  if((n[1]===5||n[1]===9)&&tree.nodes.some(function(m,j){return j!==i&&m[1]===n[1]&&branch(j)===branch(i)&&p.ranks[j]>0;}))return n[0]+' • Aynı yolda yalnız bir duruş ve bir zirve seçilebilir.';
 }
 return used(tree,p.ranks)>points(p.level)?'Toplam bütçeyi aşıyorsun. Boş puanı veya rütbeleri düzelt.':null;
}
function route(h,tree,p){
 var g=p.goal,b=g===1?1:0;
 var stance=[[9,10,8],[9,9,8],[9,8,8],[9,9,8]][h][g],apex=[[17,17,16],[16,17,15],[16,16,15],[16,15,17]][h][g];
 var first=(g===1&&(h===0||h===2))||(g===0&&h===2)||(g===2&&h===3)?2:1;
 var third=(g===1&&h!==1&&h!==3)||(g===0&&h===3)||(g===2&&h===0)?4:3;
 var sixth=(g===0&&h===2)||(g===1&&h===3)||(g===2&&h===1)?7:6;
 var late=g===0||(g===1&&h!==0)?13:12;
 return [first,3-first,third,7-third,5,sixth,13-sixth,stance,11,late,25-late,14,apex].map(function(k){
  var i=17*b+k,row=tree.nodes[i][1];
  if(row===5||row===9)for(var j=0;j<tree.nodes.length;j++)if(branch(j)===b&&tree.nodes[j][1]===row&&p.ranks[j]>0)return j;
  return i;
 }).concat([0]);
}
// Farm
function rate(runs,get){var a=runs.filter(function(r){return get(r)!=null;});return a.length?a.reduce(function(s,r){return s+get(r);},0)*60/a.reduce(function(s,r){return s+r.min;},0):null;}
function trust(n,min){return n>=3&&min>=90?'Güçlü':n>=2&&min>=30?'Orta':'Zayıf';}
function xpKept(level,high){return Math.max(.1,1-.02*Math.max(0,level-high));}
function xpTo(levels,target,level,xp){
 if(!levels[target-1]||!levels[level-1])return null;
 var start=levels[level-1][1],have=xp!=null&&xp>=start&&xp<start+levels[level-1][0]?xp:start;
 return Math.max(0,levels[target-1][1]-have);
}
// İlk 15 hesapları. Stats.cs ile aynı: satır {rank,level,power,gear:[7 metin]}, yedinci eşya çizmedir.
var END=/ (SSS|SS|[SABCD])(?:\+(\d{1,2}))?$/;
function base(x){return x.replace(END,'');}
function grade(x){var m=END.exec(x);return m?m[1]:'';}
function refine(x){var m=END.exec(x);return m&&m[2]!=null?+m[2]:null;}
function uniq(a){return a.filter(function(x,i){return a.indexOf(x)===i;});}
function ord(a,b){return a<b?-1:a>b?1:0;}
function asc(a,b){return a-b;}
function add(a,b){return a+b;}
function usage(rows){
 var map={},keys=[];
 rows.forEach(function(r){r.gear.forEach(function(g,i){var n=base(g);if(!map[n]){map[n]={name:n,o:[],g:[],p:[],boots:false};keys.push(n);}var u=map[n];u.o.push(r.rank);if(i===6)u.boots=true;if(grade(g))u.g.push(grade(g));if(refine(g)!=null)u.p.push(refine(g));});});
 return keys.map(function(k){
  var u=map[k],owners=uniq(u.o).sort(asc),c={},top=null;u.g.forEach(function(g){c[g]=(c[g]||0)+1;});
  Object.keys(c).forEach(function(g){if(top===null||c[g]>c[top]||(c[g]===c[top]&&GRADES.indexOf(g)>GRADES.indexOf(top)))top=g;});
  return {name:k,count:owners.length,share:100*owners.length/rows.length,owners:owners,boots:u.boots,top:top,graded:u.g.length,refine:u.p.length?u.p.reduce(add,0)/u.p.length:null};
 }).sort(function(a,b){return b.count-a.count||ord(a.name,b.name);});
}
function combos(a,k,from){if(k===0)return [[]];var out=[];for(var i=from||0;i<=a.length-k;i++)combos(a,k-1,i+1).forEach(function(c){out.push([a[i]].concat(c));});return out;}
function cores(rows,size){
 var map={};
 rows.forEach(function(r){combos(uniq(r.gear.slice(0,6).map(base)).sort(ord),size).forEach(function(c){var k=c.join('|');(map[k]=map[k]||{key:k,items:c,owners:[]}).owners.push(r.rank);});});
 return Object.keys(map).map(function(k){return map[k];}).filter(function(c){return c.owners.length>1;}).map(function(c){c.owners.sort(asc);c.count=c.owners.length;return c;})
  .sort(function(a,b){return b.count-a.count||a.owners.reduce(add,0)-b.owners.reduce(add,0)||ord(a.key,b.key);});
}
// paths: [[başlık,[eşya adı]]]. En az iki ortak eşya ve tek birinci gerekir.
function pathOf(r,paths){
 var mine=uniq(r.gear.slice(0,6).map(base)),h=paths.map(function(p){return [p[0],p[1].filter(function(n){return mine.indexOf(n)>=0;}).length];}).sort(function(a,b){return b[1]-a[1];});
 return h[0][1]<2||h[0][1]===h[1][1]?null:h[0][0];
}
function votes(rows,paths){return paths.map(function(p){return p[0];}).concat([null]).map(function(t){var o=rows.filter(function(r){return pathOf(r,paths)===t;}).map(function(r){return r.rank;}).sort(asc);return {title:t,count:o.length,owners:o};});}
function shared(a,b){b=b.map(base);return uniq(a.map(base)).filter(function(x){return b.indexOf(x)>=0;}).length;}
function signature(r){return r.gear.map(base).sort(ord).join('|');}
function median(a){a=a.slice().sort(asc);var n=a.length;return !n?0:n%2?a[(n-1)/2]:(a[n/2-1]+a[n/2])/2;}
return {base:base,grade:grade,refine:refine,usage:usage,cores:cores,pathOf:pathOf,votes:votes,shared:shared,signature:signature,median:median,GRADES:GRADES,GOALS:GOALS,GATES:GATES,factor:factor,tierFactor:tierFactor,values:values,tiers:tiers,vendor:vendor,total:total,points:points,atLevel:atLevel,branch:branch,cost:cost,used:used,lower:lower,check:check,route:route,rate:rate,trust:trust,xpKept:xpKept,xpTo:xpTo};
})();
