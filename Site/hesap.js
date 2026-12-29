// Masaüstü uygulamasındaki Market.cs, Stats.cs ve Advisor.cs ile aynı hesaplar. Ekrana dokunmaz.
var Hesap=(function(){
'use strict';
var GRADES=['D','C','B','A','S','SS','SSS'];
var Q=[.73,.82,.91,1,1.1,1.21,1.34],R=[0,.02,.04,.07,.10,.14,.18,.23,.29,.36,.45];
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
// Yol tahmini, Advisor.Guess ile aynı. c: şampiyon {paths:[[ad,[eşya]]], glow:[{eşya:[düğüm adı]}]}, keyOf: ad -> eşya anahtarı.
// Eşya yolun resmî setindeyse 1, o yolda düğüm parlatıyorsa 1 puan. sure: 0 belirsiz, 1 iki yol arasında, 2 orta, 3 güçlü.
function guess(gear,c,keyOf){
 var worn=uniq(gear.map(function(g){return keyOf(base(g||''));}).filter(Boolean));
 var g={known:worn.length,sure:0,first:-1,second:-1,proofs:c.paths.map(function(p,w){return worn.map(function(k){return {key:k,set:p[1].indexOf(k)>=0,nodes:c.glow[w][k]||[]};}).filter(function(x){return x.set||x.nodes.length;});})};
 g.points=g.proofs.map(function(a){return a.reduce(function(s,x){return s+(x.set?1:0)+(x.nodes.length?1:0);},0);});
 var o=[0,1,2].sort(function(a,b){return g.points[b]-g.points[a]||a-b;}),top=g.points[o[0]],gap=top-g.points[o[1]];
 if(top<3||top-g.points[o[2]]<=1)return g;
 g.first=o[0];g.second=o[1];g.sure=gap<=1?1:gap===2?2:3;return g;
}
function shared(a,b){b=b.map(base);return uniq(a.map(base)).filter(function(x){return b.indexOf(x)>=0;}).length;}
function signature(r){return r.gear.map(base).sort(ord).join('|');}
function median(a){a=a.slice().sort(asc);var n=a.length;return !n?0:n%2?a[(n-1)/2]:(a[n/2-1]+a[n/2])/2;}
return {base:base,grade:grade,refine:refine,usage:usage,cores:cores,guess:guess,shared:shared,signature:signature,median:median,GRADES:GRADES,factor:factor,tierFactor:tierFactor,values:values,tiers:tiers,vendor:vendor,total:total};
})();
