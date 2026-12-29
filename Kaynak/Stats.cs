using System;
using System.Linq;
using System.Collections.Generic;
namespace Companion {
// Yalnızca hesap. Arayüz veya oyun erişimi yok.
sealed class ItemUse {
 public string Name;public int Count,Total;public int[] Owners;public bool Boots;
 public string TopGrade;public int Graded;public double? Refine;
 public double Share{get{return Total==0?0:100.0*Count/Total;}}
}
sealed class Core {public string[] Items;public int Count;public int[] Owners;}
sealed class PathVote {public string Title;public int Count;public int[] Owners;}
static class Meta {
 // Kayıtta çizme her zaman yedinci yuvadadır.
 public static List<ItemUse> Usage(IList<RankRow> rows){
  return rows.SelectMany(r=>r.Gear.Select((g,i)=>new{Row=r,Raw=g,Name=RankRow.Base(g),Boots=i==6})).GroupBy(x=>x.Name).Select(g=>{
   var grades=g.Select(x=>RankRow.Grade(x.Raw)).Where(x=>x!="").ToList();
   var plus=g.Select(x=>RankRow.Refine(x.Raw)).Where(x=>x.HasValue).Select(x=>(double)x.Value).ToList();
   var owners=g.Select(x=>x.Row.Rank).Distinct().OrderBy(x=>x).ToArray();
   return new ItemUse{Name=g.Key,Count=owners.Length,Total=rows.Count,Owners=owners,Boots=g.Any(x=>x.Boots),Graded=grades.Count,
    TopGrade=grades.GroupBy(x=>x).OrderByDescending(x=>x.Count()).ThenByDescending(x=>Array.IndexOf(Rules.Grades,x.Key)).Select(x=>x.Key).FirstOrDefault(),
    Refine=plus.Count==0?(double?)null:plus.Average()};
  }).OrderByDescending(x=>x.Count).ThenBy(x=>x.Name,StringComparer.Ordinal).ToList();
 }
 static IEnumerable<string[]> Combos(string[] a,int size,int from=0){
  if(size==0){yield return new string[0];yield break;}
  for(int i=from;i<=a.Length-size;i++)foreach(var rest in Combos(a,size-1,i+1))yield return new[]{a[i]}.Concat(rest).ToArray();
 }
 // Çizme hariç, birlikte en sık görülen eşya grupları. En az iki oyuncuda ortak olmalı.
 public static List<Core> Cores(IList<RankRow> rows,int size){
  return rows.SelectMany(r=>Combos(r.Gear.Take(6).Select(RankRow.Base).Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray(),size).Select(c=>new{Row=r.Rank,Items=c}))
   .GroupBy(x=>string.Join("|",x.Items)).Where(g=>g.Count()>1)
   .Select(g=>new Core{Items=g.First().Items,Count=g.Count(),Owners=g.Select(x=>x.Row).OrderBy(x=>x).ToArray()})
   .OrderByDescending(c=>c.Count).ThenBy(c=>c.Owners.Sum()).ThenBy(c=>string.Join("|",c.Items),StringComparer.Ordinal).ToList();
 }
 // Oyuncunun eşyalarını wiki yollarıyla karşılaştırır. En az iki ortak eşya ve tek birinci gerekir.
 public static string Path(RankRow r,SetPage page){
  var mine=new HashSet<string>(r.Gear.Take(6).Select(RankRow.Base));
  var hits=page.Paths.Select(p=>new{p.Title,N=p.Items.Count(i=>mine.Contains(i.Name))}).OrderByDescending(x=>x.N).ToList();
  return hits[0].N<2||hits[0].N==hits[1].N?null:hits[0].Title;
 }
 public static List<PathVote> Paths(IList<RankRow> rows,SetPage page){
  var votes=rows.Select(r=>new{r.Rank,Path=Path(r,page)}).ToList();
  return page.Paths.Select(p=>p.Title).Concat(new string[]{null}).Select(t=>{
   var who=votes.Where(v=>v.Path==t).Select(v=>v.Rank).OrderBy(x=>x).ToArray();
   return new PathVote{Title=t,Count=who.Length,Owners=who};}).ToList();
 }
 // Boş değil: iki sette de bulunan yalın eşya adı sayısı.
 public static int Shared(IEnumerable<string> a,IEnumerable<string> b){return a.Select(RankRow.Base).Distinct().Intersect(b.Select(RankRow.Base)).Count();}
 public static int EvenLevel(int level,IEnumerable<string> names){return names.Select(n=>Rules.Items.FirstOrDefault(i=>i.Name==RankRow.Base(n))).Where(i=>i!=null).Select(i=>i.BaseLevel).Concat(new[]{level}).Max();}
 // Eşit koşul: her eşya A +0, aynı seviye, o seviyede var olan en yüksek kademe. Katalogda olmayanlar missing'e yazılır.
 public static Dictionary<string,double> Total(IEnumerable<string> gear,int level,List<string> missing){
  var sum=new Dictionary<string,double>();
  foreach(var raw in gear){
   var item=Rules.Items.FirstOrDefault(i=>i.Name==RankRow.Base(raw));
   if(item==null){missing.Add(RankRow.Base(raw));continue;}
   VendorPrice v;int tier=Market.Vendor.TryGetValue(item.Key,out v)?v.TierA.Keys.Where(t=>t<=level).DefaultIfEmpty(item.BaseLevel).Max():item.BaseLevel;
   tier=Math.Max(tier,item.BaseLevel);
   foreach(var s in item.Stats){double old;sum.TryGetValue(s.Key,out old);sum[s.Key]=old+s.Value*Rules.Factor(s.Key,3,0,level,tier,item.BaseLevel);}
  }
  return sum;
 }
 public static double Median(IEnumerable<int> values){
  var a=values.OrderBy(x=>x).ToArray();return a.Length==0?0:a.Length%2==1?a[a.Length/2]:(a[a.Length/2-1]+a[a.Length/2])/2.0;
 }
}
// Senin açtığın ekranları kayda dönüştürür. İki ardışık okuma aynı değilse kaydetmez.
sealed class Follower {
 readonly Func<string,Reading> load;readonly Action<Reading> save;
 readonly Dictionary<string,Reading> open=new Dictionary<string,Reading>();
 readonly HashSet<string> fresh=new HashSet<string>();
 string last="",stored="";
 public string Champion;public int Added;
 public Follower(Func<string,Reading> load,Action<Reading> save){this.load=load;this.save=save;}
 public Reading Current{get{return Champion!=null&&open.ContainsKey(Champion)?open[Champion]:null;}}
 public bool Fresh(string player){return Champion!=null&&fresh.Contains(Champion+"|"+player);}
 public string Next(){var r=Current;return r==null?null:r.Order.FirstOrDefault(p=>!Fresh(p));}
 public int Done(){var r=Current;return r==null?0:r.Order.Count(Fresh);}
 // Kayıt değiştiyse true döner. Kayıt yazılamazsa hafızadaki durum da değişmez ve hata çağırana gider.
 public bool Feed(ScreenView v,DateTime now,out string status){
  string key=v.Key();bool steady=key==last;last=key;status=v.Hint??"Okunuyor…";
  if(v.Profile==null&&v.Board==null)return false;
  if(!steady||key==stored){status=Guide(v);return false;}
  if(v.Board!=null){
   var b=v.Board;Reading old;
   if(!open.TryGetValue(b.Champion,out old))old=load(b.Champion);
   if(old!=null&&open.ContainsKey(b.Champion)&&old.Order.SequenceEqual(b.Order)){Champion=b.Champion;stored=key;status=Guide(v);return false;}
   var next=new Reading{Champion=b.Champion,Time=now,Order=b.Order.ToList()};
   if(old!=null)foreach(var row in old.Rows){
    int at=Array.IndexOf(b.Order,row.Player);
    if(at>=0)next.Rows.Add(Copy(row,at+1,row.Seen??old.Time));
   }
   next.Rows=next.Rows.OrderBy(x=>x.Rank).ToList();
   if(next.Rows.Count>0)save(next);
   open[b.Champion]=next;Champion=b.Champion;stored=key;status=Guide(v);return true;
  }
  Reading r;string champ=v.ProfileChampion;int rank;
  if(!open.TryGetValue(champ,out r)||(rank=r.Order.IndexOf(v.Profile.Player))<0){status=Guide(v);return false;}
  var updated=new Reading{Champion=champ,Time=now,Order=r.Order.ToList(),Rows=r.Rows.Where(x=>x.Player!=v.Profile.Player).ToList()};
  updated.Rows.Add(Copy(v.Profile,rank+1,now));updated.Rows=updated.Rows.OrderBy(x=>x.Rank).ToList();
  save(updated);open[champ]=updated;Champion=champ;stored=key;fresh.Add(champ+"|"+v.Profile.Player);Added++;status=Guide(v);return true;
 }
 static RankRow Copy(RankRow r,int rank,DateTime seen){return new RankRow{Rank=rank,Player=r.Player,Level=r.Level,Power=r.Power,Gear=r.Gear,Seen=seen};}
 string Guide(ScreenView v){
  var r=Current;
  if(r==null)return v.Profile!=null?"Önce Onur salonunda Güç sıralamasını ve şampiyonu aç.":"Sıralama okunuyor…";
  if(v.Profile!=null&&v.ProfileChampion!=Champion&&r.Order.Contains(v.Profile.Player))return v.Profile.Player+" profilinde "+Champion+" kartını seç.";
  if(v.Profile!=null&&!r.Order.Contains(v.Profile.Player))return v.Profile.Player+" açık "+Champion+" listesinde yok, kaydedilmedi.";
  string next=Next();
  return Champion+"   ·   "+Done()+"/"+r.Order.Count+" güncel"+(next==null?"   ·   Liste tamam":"   ·   Sıradaki profil  #"+(r.Order.IndexOf(next)+1)+" "+next);
 }
}
}
