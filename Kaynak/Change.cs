using System;
using System.Linq;
using System.Collections.Generic;
namespace Companion {
// İki kayıt gününü karşılaştırır. Yalnız hesap: arayüz, dosya veya oyun erişimi yok.
// Kural: okunmamış bilgi değişiklik değildir. Yalnız iki günde de gerçekten okunan oyuncular karşılaştırılır.
sealed class DayList {
 public DateTime Day,OrderAt;
 // O günkü sıralama. Boşsa sıralama kaydı yoktur, giren ve çıkan söylenemez.
 public List<string> Order=new List<string>();
 // O gün profili gerçekten okunan oyuncular. Önceki günden taşınan satırlar kendi gününe yazılır.
 public Dictionary<string,RankRow> Rows=new Dictionary<string,RankRow>(StringComparer.Ordinal);
 public Dictionary<string,DateTime> At=new Dictionary<string,DateTime>(StringComparer.Ordinal);
 public bool Listed{get{return Order.Count>0;}}
 public bool Full{get{return Order.Count==15&&Order.All(Rows.ContainsKey);}}
 public int Rank(string player){return Order.IndexOf(player)+1;}
 public bool Has(string player){return Order.Contains(player)||Rows.ContainsKey(player);}
 public IEnumerable<string> Members{get{return Order.Concat(Rows.Keys.Where(p=>!Order.Contains(p)).OrderBy(p=>p,StringComparer.Ordinal));}}
}
sealed class Upgrade {public string Item,From,To;public bool Work;}
sealed class Move {
 public string Player;public RankRow A,B;public int RankA,RankB;
 public List<string> Out=new List<string>(),In=new List<string>();public List<Upgrade> Up=new List<Upgrade>();
 public bool Changed{get{return Out.Count+In.Count>0;}}
}
sealed class ItemShift {public string Name;public int Before,After,Got,Lost;public int? AllBefore,AllAfter;public bool Boots;}
sealed class Flow {public string From,To;public string[] Players;public bool Evolved;}
sealed class Change {
 public DayList A,B;public List<Move> Both=new List<Move>();public List<ItemShift> Items=new List<ItemShift>();public List<Flow> Flows=new List<Flow>();
 // Sıralaması bilinmeyen günde null kalır.
 public string[] Entered,Left;public string[] Unread=new string[0];
}
static class Changes {
 // Ornn şaheseri aynı eşyanın üst hâlidir, eşya değişikliği sayılmaz.
 public static string Same(string raw){var name=RankRow.Base(raw);var i=Guide.ByName(name);return i==null?name:i.Name.Tr;}
 static bool Boots(string name){var i=Guide.ByName(name);return i!=null&&i.Boots;}
 static bool Readable(RankRow r){return r!=null&&!string.IsNullOrEmpty(r.Player)&&r.Gear!=null&&r.Gear.Length==7&&r.Gear.All(g=>!string.IsNullOrWhiteSpace(g));}
 public static List<DayList> Days(IEnumerable<Reading> files){
  var days=new Dictionary<DateTime,DayList>();
  Func<DateTime,DayList> get=t=>{DayList d;if(!days.TryGetValue(t.Date,out d))days[t.Date]=d=new DayList{Day=t.Date};return d;};
  foreach(var f in files){
   // İlk sürümler sıralamayı ayrı yazmadı. 15 satırın hepsi varsa satırlar sıralamanın kendisidir.
   var order=f.Order!=null&&f.Order.Count>0?f.Order.ToList():f.Rows.Count==15&&f.Rows.All(r=>!r.Seen.HasValue)?f.Rows.OrderBy(r=>r.Rank).Select(r=>r.Player).ToList():null;
   if(order!=null){var d=get(f.Time);if(!d.Listed||f.Time>d.OrderAt){d.Order=order;d.OrderAt=f.Time;}}
   foreach(var r in f.Rows.Where(Readable)){
    var at=r.Seen??f.Time;var d=get(at);DateTime old;
    if(!d.At.TryGetValue(r.Player,out old)||at>old){d.At[r.Player]=at;d.Rows[r.Player]=r;}
   }
  }
  return days.Values.Where(d=>d.Rows.Count>0).OrderBy(d=>d.Day).ToList();
 }
 static List<string> Minus(IEnumerable<string> a,IEnumerable<string> b){var rest=b.ToList();return a.Where(x=>!rest.Remove(x)).ToList();}
 // Kalite iki tarafta da okunduysa yazılır. Yükseltme iki tarafta da okunmadıysa hiç söylenmez.
 public static Upgrade Quality(string a,string b){
  string ga=RankRow.Grade(a),gb=RankRow.Grade(b);int? pa=RankRow.Refine(a),pb=RankRow.Refine(b);bool plus=pa.HasValue&&pb.HasValue;
  string na=RankRow.Base(a),nb=RankRow.Base(b);
  if(na!=nb)return Same(a)==Same(b)&&Guide.ByName(nb).Name.Tr!=nb?new Upgrade{Item=Same(a),From=na,To=nb,Work=true}:null;
  if(ga==""||gb==""||ga==gb&&(!plus||pa==pb))return null;
  return new Upgrade{Item=Same(a),From=ga+(plus?"+"+pa:""),To=gb+(plus?"+"+pb:"")};
 }
 public static Change Compare(DayList a,DayList b){
  var c=new Change{A=a,B=b};
  foreach(var p in b.Members.Where(p=>a.Rows.ContainsKey(p)&&b.Rows.ContainsKey(p))){
   var m=new Move{Player=p,A=a.Rows[p],B=b.Rows[p],RankA=a.Rank(p),RankB=b.Rank(p)};
   var x=m.A.Gear.Select(Same).ToList();var y=m.B.Gear.Select(Same).ToList();
   m.Out=Minus(x,y);m.In=Minus(y,x);
   foreach(var name in x.Where(n=>x.Count(k=>k==n)==1&&y.Count(k=>k==n)==1)){var u=Quality(m.A.Gear[x.IndexOf(name)],m.B.Gear[y.IndexOf(name)]);if(u!=null)m.Up.Add(u);}
   c.Both.Add(m);
  }
  c.Unread=b.Members.Where(p=>a.Has(p)&&!(a.Rows.ContainsKey(p)&&b.Rows.ContainsKey(p))).ToArray();
  if(a.Listed&&b.Listed){c.Entered=b.Members.Where(p=>!a.Has(p)).ToArray();c.Left=a.Members.Where(p=>!b.Has(p)).ToArray();}
  Func<DayList,string,int> all=(d,n)=>d.Order.Count(p=>d.Rows[p].Gear.Any(g=>Same(g)==n));
  foreach(var name in c.Both.SelectMany(m=>m.Out.Concat(m.In)).Distinct()){
   var s=new ItemShift{Name=name,Boots=Boots(name),Got=c.Both.Count(m=>m.In.Contains(name)),Lost=c.Both.Count(m=>m.Out.Contains(name)),
    Before=c.Both.Count(m=>m.A.Gear.Any(g=>Same(g)==name)),After=c.Both.Count(m=>m.B.Gear.Any(g=>Same(g)==name))};
   if(a.Full&&b.Full){s.AllBefore=all(a,name);s.AllAfter=all(b,name);}
   c.Items.Add(s);
  }
  c.Items=c.Items.OrderByDescending(s=>s.After-s.Before).ThenByDescending(s=>s.Got+s.Lost).ThenBy(s=>s.Name,StringComparer.Ordinal).ToList();
  c.Flows=Pair(c.Both);return c;
 }
 // Bir oyuncu birkaç eşyayı birden değiştirdiyse hangisinin yerine hangisi geldi, oyunda yazmaz.
 // Önce en çok oyuncuda görülen geçiş sayılır. Bırakılan ve alınan her eşya oyuncu başına bir kez kullanılır.
 static List<Flow> Pair(List<Move> moves){
  var left=moves.Where(m=>m.Out.Count>0&&m.In.Count>0).Select(m=>new{m.Player,Out=m.Out.ToList(),In=m.In.ToList()}).ToList();var list=new List<Flow>();
  while(true){
   var best=left.SelectMany(m=>m.Out.Distinct().SelectMany(o=>m.In.Distinct().Where(i=>Boots(o)==Boots(i)).Select(i=>new{o,i,m})))
    .GroupBy(x=>x.o+"|"+x.i).OrderByDescending(g=>g.Count()).ThenByDescending(g=>Evolves(g.First().o,g.First().i)).ThenBy(g=>g.Key,StringComparer.Ordinal).FirstOrDefault();
   if(best==null)return list.OrderByDescending(f=>f.Players.Length).ToList();
   var one=best.First();list.Add(new Flow{From=one.o,To=one.i,Players=best.Select(x=>x.m.Player).ToArray(),Evolved=Evolves(one.o,one.i)});
   foreach(var x in best.ToList()){x.m.Out.Remove(x.o);x.m.In.Remove(x.i);}
  }
 }
 static bool Evolves(string from,string to){Item a=Guide.ByName(from),b=Guide.ByName(to);string next;return a!=null&&b!=null&&Advisor.Evolve.TryGetValue(a.Key,out next)&&next==b.Key;}
}
}
