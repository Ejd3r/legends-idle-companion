using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
namespace Companion {
// Danışman motoru. Yalnız resmî wiki verisi, eşya kaydı ve pasif-yorum.tsv'deki yorum ağırlıklarını kullanır.
// Çıktısı "uyum puanı"dır: hasar (DPS) hesabı değildir ve oyunda doğrulanmamıştır.
// Top 15 kullanım sayısı hiçbir puana girmez, yalnız bilgi olarak gösterilir.
sealed class Note {public int Tone;public string Title,Text;}          // 1 güçlü, 0 bilgi, -1 zayıf
sealed class StatLine {public string Code,Why;public double Value;public bool Used;}
sealed class Swap {
 public int Slot;public Piece From;public Piece To;public double Gain;public int Size;            // 2 belirgin, 1 orta, 0 yakın
 public List<StatLine> Plus=new List<StatLine>(),Minus=new List<StatLine>();
 public List<string> Why=new List<string>(),Lose=new List<string>();public string Even,Access;public bool Open;public int Users,Of;
}
sealed class PieceReport {public Piece Piece;public int Slot,Verdict;public double Worth;public List<StatLine> Stats=new List<StatLine>();public List<Note> Notes=new List<Note>();public List<Swap> Swaps=new List<Swap>();}
// Bir oyuncunun eşyalarından yol tahmini. İlk 15, Danışman ve site aynı hesabı kullanır.
enum Sure {None,Between,Fair,Strong}
sealed class Proof {public Item Item;public bool Set;public Talent[] Nodes;}
sealed class PathGuess {
 public Champ C;public int First=-1,Second=-1,Known;public int[] Points=new int[3];public Proof[][] Proofs=new Proof[3][];public Sure Sure;
 public string Way(int w){return C.Ways[w].Name.ToString();}
 public string Title{get{return Sure==Sure.None?Lang.L("Belirsiz","Indefinido"):Sure==Sure.Between?Lang.F("{0} ile {1} arasında","Entre {0} e {1}",Way(First),Way(Second)):Way(First);}}
 public string Power{get{return Sure==Sure.Strong?Lang.L("Güçlü tahmin","Estimativa forte"):Sure==Sure.Fair?Lang.L("Orta tahmin","Estimativa média"):Sure==Sure.Between?Lang.L("İki yol arasında","Entre dois caminhos"):Lang.L("Tahmin yok","Sem estimativa");}}
}
sealed class WayFit {public Way Way;public int Index;public double Score;public string[] Hits,Shine;}
sealed class Step {public Talent Node;public int From,To,Cost,Sum,Level;public bool Now,Side;public string Why;public string Other;}
sealed class ComboLine {public Combo Combo;public string Names;public int Level;public bool Now;}
sealed class RoutePlan {public List<Step> Steps=new List<Step>();public List<ComboLine> Combos=new List<ComboLine>();public List<string> Detours=new List<string>();public WayFit Main,Side;public int Points,Used;public bool Close;}
sealed class Report {
 public Champ C;public int Level,Focus;public Piece[] Gear;public List<WayFit> Ways;public int Way;public bool Forced;
 public double Fit,Power;public string Type;public string[] Families;public double[] Sum;
 public List<Note> Notes=new List<Note>();public List<PieceReport> Pieces=new List<PieceReport>();public RoutePlan Route;public List<Note> Next=new List<Note>();public List<Swap> Best=new List<Swap>();
 public WayFit Main{get{return Ways.First(w=>w.Index==Way);}}
}
static class Advisor {
 static readonly string[] S=Guide.StatOrder;
 static readonly Dictionary<string,int> at=S.Select((s,i)=>new{s,i}).ToDictionary(x=>x.s,x=>x.i);
 // Bir eşyadaki tipik bir birimin değeri. Yorumdur: ana hasar niteliği 1 kabul edilir.
 static readonly Dictionary<string,double> budget=new Dictionary<string,double>{{"ap",1},{"ad",1},{"as",.85},{"crit",.8},{"critd",.6},{"hp",.8},{"armor",.65},{"mr",.65},{"ah",.55},{"mpen",.7},{"mpenp",.9},{"leth",.7},{"arp",.9},{"ls",.7},{"omni",.65},{"hsp",.5},{"mana",.4},{"mreg",.3},{"mregp",.25},{"hreg",.25},{"hregp",.2},{"ms",.3},{"msp",.25},{"ten",.1},{"adapt",.6}};
 static double[] median;
 static Dictionary<string,double[]> units;
 static readonly Dictionary<string,Ctx> known=new Dictionary<string,Ctx>();
 public static string[] Focuses{get{return new[]{Lang.L("Genel","Geral"),Lang.L("Kalabalık","Grupos"),Lang.L("Boss","Chefe"),Lang.L("Dayanıklılık","Resistência")};}}
 static bool Scaled(string s){return s=="hp"||s=="ad"||s=="ap"||s=="hreg"||s=="adapt";}
 static double Flat(Item i,string code){double v;return !i.Stats.TryGetValue(code,out v)?0:Scaled(code)?v/Rules.Scale(i.Tier):v;}
 static void Prepare(){
  if(units!=null)return;
  var legends=Guide.Items.Values.Where(i=>i.Legend).ToList();
  median=S.Select(s=>{var a=legends.Select(i=>Flat(i,s)).Where(v=>v>0).OrderBy(v=>v).ToArray();if(a.Length==0)a=Guide.Items.Values.Select(i=>Flat(i,s)).Where(v=>v>0).OrderBy(v=>v).DefaultIfEmpty(1).ToArray();return a[a.Length/2];}).ToArray();
  units=Guide.Items.Values.ToDictionary(i=>i.Key,i=>S.Select((s,k)=>Flat(i,s)/median[k]).ToArray());
 }
 public static double Quality(string code,Piece p){return Rules.Factor(Guide.RuleName(code),p.Grade<0?3:p.Grade,p.Refine,1,1,1);}
 // Resmî formülle, oyuncunun seviyesinde eşyanın verdiği gerçek sayı. Kademe, seviyedeki en yüksek kademe kabul edilir.
 public static double Value(Piece p,string code,int level){
  double v;if(p.Item==null||!p.Item.Stats.TryGetValue(code,out v))return 0;
  int tier=Math.Max(p.Item.Tier,Rules.Tiers.Where(t=>t<=level).Max());
  return v*Rules.Factor(Guide.RuleName(code),p.Grade<0?3:p.Grade,p.Refine,level,tier,p.Item.Tier);
 }
 public static string Num(double v){return Math.Round(v,v<20?1:0).ToString("#,0.#",Lang.Pt?CultureInfo.GetCultureInfo("pt-BR"):CultureInfo.GetCultureInfo("tr-TR"));}
 public static string Show(string code,double v){return Guide.Unit(code)=="%"?(Lang.Pt?Num(v)+"%":"%"+Num(v)):Num(v);}
 static bool Fighter(Champ c){return new[]{"darius","garen","irelia","katarina","sion"}.Contains(c.Key);} // eşya etkisi çarpanı 0,5
 static bool Fam(Champ c,params string[] f){return f.Any(c.Families.Contains);}
 static bool Wind(Champ c){return c.Key=="yasuo"||c.Key=="yone";}

 // Şampiyon + yol + odak için bir kez kurulan bağlam.
 sealed class Ctx {
  public Champ C;public int Way,Focus;public double[] Need=new double[25];public Dictionary<string,double> Role=new Dictionary<string,double>();
  public Dictionary<string,double> Works=new Dictionary<string,double>(),Bonus=new Dictionary<string,double>();public double Best;public Piece[] Ideal;
  public double CritCap,SpeedCap;
 }
 static double Base(Champ c,string s){
  bool magic=c.Magic,full=c.FullCrit,tank=Fam(c,"colossus","fighter","armor","resist");
  switch(s){
   case "ap":return magic?1:c.Count("ap")*.08;
   case "ad":return !magic?1:c.Count("ad")>0?.35:.1;
   case "as":return full?(c.Key=="ezreal"?.65:.85):Fam(c,"on-hit")?.65:c.Key=="garen"?.5:Fighter(c)?.35:.12;
   case "crit":return full?.95:c.Key=="garen"?.3:.04;
   case "critd":return full?.7:c.Key=="garen"?.25:0;
   case "hp":return tank?.75:.35;
   case "armor":return Fam(c,"armor")?.75:tank?.5:.25;
   case "mr":return Fam(c,"resist")?.75:tank?.5:.25;
   case "ah":return full&&c.Key!="ezreal"?(Wind(c)?.2:.35):.75;
   case "mpen":case "mpenp":return magic?.85:c.Count("mpen")*.04;
   case "leth":case "arp":return !magic?.75:.05;
   case "ls":return Fam(c,"vampire")?.75:c.Magic?.08:.4;
   case "omni":return Fam(c,"vampire","colossus")?.5:.35;
   case "hsp":return c.Count("hsp")==0?0:Fam(c,"enchanter")?.8:.25;
   case "mana":return !c.Mana?0:Fam(c,"mana")?.55:.2;
   case "mreg":case "mregp":return !c.Mana?0:Fam(c,"mana","enchanter")?.4:.2;
   case "hreg":case "hregp":return tank?.4:.2;
   case "ms":case "msp":return .25;
   case "ten":return .1;
   default:return .7;
  }
 }
 static Ctx Context(Champ c,int way,int focus){
  Prepare();Ctx x;string id=c.Key+way+"-"+focus;if(known.TryGetValue(id,out x))return x;
  x=new Ctx{C=c,Way=way,Focus=focus};var set=c.Ways[way].Set.Select(k=>Guide.Items[k]).ToList();
  for(int k=0;k<S.Length;k++){
   // Her yol kendi başına bir build'dir: resmî setinde yoğun olan nitelik o yolda daha değerlidir.
   double raw=Base(c,S[k]);
   // YG yolunu seçen SG şampiyonunda (Akuma gibi) SG yalnız temel saldırıda kalır.
   if(S[k]=="ad"&&!c.Magic&&set.Sum(i=>units[i.Key][at["ap"]])>2&&set.Sum(i=>units[i.Key][at["ad"]])<1)raw*=.55;
   double sum=set.Sum(i=>units[i.Key][k]),path=S[k]=="ms"||S[k]=="msp"||S[k]=="ten"?0:Math.Min(1,sum/2.2);
   x.Need[k]=Math.Min(1,.65*raw+.6*path);
   if(!c.Mana&&S[k].StartsWith("m")&&(S[k]=="mana"||S[k].StartsWith("mreg")))x.Need[k]=0;
  }
  Action<double,string[]> add=(d,names)=>{foreach(var n in names)x.Need[at[n]]=Math.Max(0,Math.Min(1.15,x.Need[at[n]]+d));};
  if(focus==1){add(.1,new[]{"ah"});add(.08,new[]{"ms","msp"});}
  if(focus==2)add(.1,c.Magic?new[]{"mpen","mpenp"}:new[]{"arp","as"});
  if(focus==3)add(.3,new[]{"hp","armor","mr","omni","ls","hreg","hregp"});
  double tank=(x.Need[at["hp"]]+x.Need[at["armor"]]+x.Need[at["mr"]])/3;var r=x.Role;
  r["dmg"]=.95;r["onhit"]=1;r["burn"]=1;r["amp"]=1.1;r["shred"]=1.1;r["aoe"]=focus==1?1.2:focus==2?.75:.95;r["boss"]=focus==1?.8:focus==2?1.25:1;
  r["surv"]=focus==3?1.25:.5+.5*tank;r["heal"]=focus==3?1.15:.45+.45*tank;r["haste"]=.9;r["ms"]=.3;r["slow"]=.3;r["stack"]=.6;r["gold"]=.25;r["exec"]=.6;
  foreach(var s in S)if(!r.ContainsKey(s)||s=="ms")r[s]=s=="ms"?.3:x.Need[at[s]];
  foreach(var i in Guide.Items.Values){
   double works=i.Trig.Length==0?1:i.Trig.Max(t=>Works(x,t));
   if(i.Trig.Contains("cast")&&i.Trig.Contains("onhit"))works=Works(x,"onhit"); // Büyülükılıç: yetenekten sonra ayrıca isabet gerekir
   if(!c.Melee&&Shorter(i))works*=.75;
   x.Works[i.Key]=works;
   double b=c.Ways[way].Set.Contains(i.Key)?.25:0;b+=.08*i.Families.Count(c.Families.Contains);b+=.1*Math.Min(2,c.Nodes.Count(n=>n.Way==way&&n.Shine.Contains(i.Key)));x.Bonus[i.Key]=b;
  }
  x.CritCap=Wind(c)?50:100;x.SpeedCap=Math.Max(0,(2/c.Speed-1)*100);
  known[id]=x;
  x.Ideal=Climb(x,set.Select(Piece.Even).ToArray());x.Best=Score(x,x.Ideal);
  return x;
 }
 // Tetik bu şampiyonda ne kadar iş görür? 0 hiç, 1 tam. Yetenek listesi resmî etkileşim sayfasındandır, oranlar yorumdur.
 static double Works(Ctx x,string t){
  var c=x.C;bool on=c.Trig.ContainsKey(t);double speed=x.Need[at["as"]];
  switch(t){
   case "onhit":case "attack":return Math.Min(1,Math.Max(c.FullCrit||Fam(c,"on-hit")?.95:Fighter(c)?.7:.4,.25+speed)+(on?.1:0));
   case "energy":return Math.Min(1,Math.Max(c.FullCrit?.9:.4,.2+speed));
   case "spell":return !on?.1:c.FullCrit&&c.Key!="ezreal"?.6:1;
   case "magic":return Math.Max(on?c.Magic?1:.4:.1,x.Need[at["ap"]]>.55?.8:0);
   case "phys":return c.Magic?.2:1;
   case "manacast":return c.Mana?1:0;
   case "heal":return !on?0:Fam(c,"enchanter")?1:.55;
   case "ult":return .7;
   case "cc":case "root":return on?.8:0;
   case "crit":return c.FullCrit?1:c.Key=="garen"?.3:.1;
   case "hurt":return c.Melee?1:.75;
   case "lowhp":return .8;
   case "kill":return x.Focus==2?.25:1;
   case "ekill":return .7;
   case "start":return .5;
   case "far":return c.Melee?.2:1;
   default:return 1;
  }
 }
 // Metinde menzilli şampiyon için ayrı ve daha düşük bir değer yazan pasifler
 public static bool Shorter(Item i){return i.Passives.Any(p=>p.Text.Tr.Contains("enzilli"));}
 static double Knee(double u,double knee,double slope){return u<=knee?u:knee+(u-knee)*slope;}
 static double[] Sums(IEnumerable<Piece> gear){
  var sum=new double[S.Length];
  foreach(var p in gear){if(p==null||p.Item==null)continue;var u=units[p.Item.Key];for(int k=0;k<sum.Length;k++)if(u[k]!=0)sum[k]+=u[k]*Quality(S[k],p);}
  // Wiki: eşyalar SG'den çok YG topluyorsa Değişken Kuvvet YG'ye, değilse %60 oranında SG'ye döner.
  int ap=at["ap"],ad=at["ad"],f=at["adapt"];double raw=sum[f]*median[f];
  if(raw>0){if(sum[ap]*median[ap]>sum[ad]*median[ad])sum[ap]+=raw/median[ap];else sum[ad]+=.6*raw/median[ad];sum[f]=0;}
  return sum;
 }
 public static bool Mage(IEnumerable<Piece> gear,int level){var g=gear.Where(p=>p!=null&&p.Item!=null).ToList();return g.Sum(p=>Value(p,"ap",level))>g.Sum(p=>Value(p,"ad",level));}
 // Değişken Kuvvet dönüştürülmüş hâliyle bir eşyanın verdiği nitelik.
 static double Real(Piece p,string code,int level,bool mage){return Value(p,code,level)+(code=="ap"&&mage?Value(p,"adapt",level):code=="ad"&&!mage?.6*Value(p,"adapt",level):0);}
 static bool Gives(Item i,string code,bool mage){return i.Stats.ContainsKey(code)||i.Stats.ContainsKey("adapt")&&(code=="ap"&&mage||code=="ad"&&!mage);}
 static double StatScore(Ctx x,double[] sum){
  double total=0;
  for(int k=0;k<sum.Length;k++){
   if(sum[k]==0||x.Need[k]==0)continue;double v,n=x.Need[k];
   switch(S[k]){
    case "ap":case "ad":v=Knee(sum[k],5,.75);break;
    case "crit":v=Knee(sum[k],x.CritCap/median[k],.35);break;
    case "as":v=Knee(sum[k],x.SpeedCap/median[k],.5);break;
    case "hp":case "armor":case "mr":v=Knee(sum[k],1+2.5*n,.5);break;
    case "ms":case "msp":case "ten":v=Knee(sum[k],1,.3);break;
    case "mana":case "mreg":case "mregp":v=Knee(sum[k],2,.4);break;
    default:v=Knee(sum[k],3,.55);break;
   }
   total+=budget[S[k]]*n*v;
  }
  return total;
 }
 static double Supply(double[] sum,string feed){return feed=="vamp"?sum[at["ls"]]+sum[at["omni"]]:at.ContainsKey(feed)?sum[at[feed]]:0;}
 static double PassiveScore(Ctx x,Piece p,double[] sum){
  var i=p.Item;if(i==null||i.Weight==0)return 0;
  double works=x.Works[i.Key];
  if(i.Trig.Contains("crit")&&i.Trig.Length==1)works*=Math.Min(1,sum[at["crit"]]*median[at["crit"]]/(x.CritCap*.6));
  double feed=i.Feeds.Length==0?1:.5+.55*Math.Min(1,i.Feeds.Max(f=>Supply(sum,f))/2.5);
  if(i.Feeds.Contains("mana")&&!x.C.Mana)feed=.1;
  var roles=i.Roles.Where(x.Role.ContainsKey).Select(r=>x.Role[r]).OrderByDescending(v=>v).ToArray();
  double role=roles.Length==0?.3:Math.Min(1.3,roles[0]+.06*(roles.Length-1));
  double cls=Fighter(x.C)&&i.Roles.Any(r=>r=="dmg"||r=="burn")&&!i.Roles.Contains("amp")?.75:1;
  return .45*i.Weight*works*feed*role*cls*(p.Work?1.1:1);
 }
 static double Score(Ctx x,IList<Piece> gear){
  var sum=Sums(gear);double total=StatScore(x,sum);var pas=gear.Select(p=>p==null||p.Item==null?0:PassiveScore(x,p,sum)).ToArray();
  for(int i=0;i<gear.Count;i++){
   if(gear[i]==null||gear[i].Item==null)continue;
   double keep=1;
   foreach(var clash in gear[i].Item.Clashes)for(int j=0;j<gear.Count;j++){
    if(i==j||gear[j]==null||gear[j].Item==null||!clash.Others.Contains(gear[j].Item.Key))continue;
    if(pas[i]<pas[j]||pas[i]==pas[j]&&i>j)keep=Math.Min(keep,clash.Kind=="tek"?.15:clash.Kind=="ortak"?.35:.8);
   }
   total+=pas[i]*keep+x.Bonus[gear[i].Item.Key];
  }
  return total;
 }
 // Yuvaya uyan adaylar: çizme yuvasına çizme, diğerlerine efsanevi. Aynı eşya iki kez takılmaz.
 public static IEnumerable<Item> Candidates(IList<Piece> gear,int slot){
  var worn=new HashSet<string>(gear.Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item.Key));
  return Guide.Items.Values.Where(i=>(slot==6?i.Class=="boots":i.Legend)&&!worn.Contains(i.Key)&&i.Key!="dadiva-dos-mundos"&&i.Key!="coringa");
 }
 static Piece[] Climb(Ctx x,Piece[] start){
  var now=start.ToArray();double best=Score(x,now);
  for(int turn=0;turn<30;turn++){
   int slot=-1;Item pick=null;double top=best+.001;
   for(int s=0;s<7;s++){var old=now[s];foreach(var i in Candidates(now,s)){now[s]=Piece.Even(i);double v=Score(x,now);if(v>top){top=v;slot=s;pick=i;}}now[s]=old;}
   if(slot<0)break;now[slot]=Piece.Even(pick);best=top;
  }
  return now;
 }
 // Denetim için: motorun aynı kalitede bulduğu en uyumlu dizilim. Arayüzde "en iyi set" diye gösterilmez.
 public static Piece[] Ideal(Champ c,int way,int focus){return Context(c,way,focus).Ideal;}
 public static double Fit(Champ c,int way,int focus,IList<Piece> gear){
  var x=Context(c,way,focus);return Math.Max(0,Math.Min(100,100*Score(x,gear.Select(p=>p==null||p.Item==null?null:Piece.Even(p.Item)).ToArray())/x.Best));
 }
 public static double Fit(Champ c,int focus,IList<Piece> gear){return Fit(c,Ways(c,focus,gear)[0].Index,focus,gear);}

 // ——— Yol tahmini ———
 // Her eşya bir yola en çok iki puan verir: yolun resmî setindeyse 1, o yolda bir düğümü parlatıyorsa 1.
 // En yüksek yol 3 puanın altındaysa tahmin yok. İkinciyle fark 0-1 ise iki yol arasında, 2 ise orta, 3 ve üstü ise güçlü.
 // Üç yol birden yakınsa tek ya da iki yol adı verilmez.
 public static PathGuess Guess(Champ c,IEnumerable<Piece> gear){
  var worn=(gear??new Piece[0]).Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item).GroupBy(i=>i.Key).Select(k=>k.First()).ToList();
  var g=new PathGuess{C=c,Known=worn.Count};
  for(int k=0;k<3;k++){
   int w=k;g.Proofs[w]=worn.Select(i=>new Proof{Item=i,Set=c.Ways[w].Set.Contains(i.Key),Nodes=c.Nodes.Where(n=>n.Way==w&&n.Shine.Contains(i.Key)).ToArray()}).Where(p=>p.Set||p.Nodes.Length>0).ToArray();
   g.Points[w]=g.Proofs[w].Sum(p=>(p.Set?1:0)+(p.Nodes.Length>0?1:0));
  }
  var order=Enumerable.Range(0,3).OrderByDescending(w=>g.Points[w]).ToArray();int top=g.Points[order[0]],gap=top-g.Points[order[1]];
  if(top<3||top-g.Points[order[2]]<=1)return g;
  g.First=order[0];g.Second=order[1];g.Sure=gap<=1?Sure.Between:gap==2?Sure.Fair:Sure.Strong;return g;
 }
 // Ağaçta hangi yol çizilecek: tahmin varsa o, iki yol berabereyse uyumu yüksek olan, tahmin yoksa en uyumlu yol.
 public static int Lead(PathGuess g,List<WayFit> ways){
  return g.Sure==Sure.None?ways[0].Index:g.Points[g.First]>g.Points[g.Second]?g.First:ways.First(w=>w.Index==g.First||w.Index==g.Second).Index;
 }

 // ——— Yol seçimi ———
 public static List<WayFit> Ways(Champ c,int focus,IList<Piece> gear){
  var worn=gear.Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item).ToList();
  var raw=Enumerable.Range(0,3).Select(w=>{
   var x=Context(c,w,focus);var tv=TagValues(x,gear);var nodes=c.Nodes.Where(n=>n.Way==w&&n.Row<9).ToList();
   double node=nodes.Sum(n=>n.Cost*NodeFit(x,tv,n,worn))/nodes.Sum(n=>n.Cost);
   var hits=worn.Where(i=>c.Ways[w].Set.Contains(i.Key)).ToList();var shine=worn.Where(i=>nodes.Any(n=>n.Shine.Contains(i.Key))).ToList();
   return new{Fit=Fit(c,w,focus,gear)/100,Node=node,Hits=hits,Shine=shine,W=w};
  }).ToList();
  double max=raw.Max(r=>r.Node);
  return raw.Select(r=>new WayFit{Way=c.Ways[r.W],Index=r.W,Score=100*(.45*r.Fit+.3*r.Node/max+.25*Math.Min(1,(r.Hits.Count+.5*r.Shine.Count)/5.0)),
   Hits=r.Hits.Select(i=>i.ToString()).ToArray(),Shine=r.Shine.Select(i=>i.ToString()).ToArray()}).OrderByDescending(w=>w.Score).ToList();
 }
 static Dictionary<string,double> TagValues(Ctx x,IList<Piece> gear){
  var worn=gear.Where(p=>p!=null&&p.Item!=null).ToList();var sum=Sums(worn);var t=new Dictionary<string,double>();
  Func<Func<Item,bool>,int> count=f=>worn.Count(p=>f(p.Item));
  Func<string,double> s=code=>Math.Min(1,sum[at[code]]/3);
  foreach(var code in new[]{"ap","ad","as","crit","hp","armor","mr"})t[code]=.3*x.Need[at[code]]+.7*s(code);
  int hits=count(i=>i.Trig.Any(k=>k=="onhit"||k=="attack"||k=="energy")&&i.Weight>1);
  t["onhit"]=.1+.9*Math.Min(1,hits/2.0);t["atk"]=.45*x.Need[at["as"]]+.3*s("as")+.25*Math.Min(1,hits/2.0);
  t["spell"]=.15+.85*Math.Min(1,count(i=>i.Trig.Contains("spell")||i.Trig.Contains("magic"))/2.0);
  t["itemfx"]=.15+.85*Math.Min(1,count(i=>i.Roles.Contains("dmg")||i.Roles.Contains("burn"))/3.0);
  t["pen"]=.45+.35*Math.Max(x.Need[at["arp"]],x.Need[at["mpenp"]]);t["shred"]=.8;t["all"]=.95;t["skill"]=.7;t["ah"]=.65;t["ms"]=.2;
  t["aoe"]=new[]{.65,1,.3,.5}[x.Focus];t["boss"]=new[]{.6,.3,1,.4}[x.Focus];t["kill"]=new[]{.6,.9,.15,.5}[x.Focus];
  t["cc"]=.35+.5*Math.Min(1,count(i=>i.Trig.Contains("cc")||i.Trig.Contains("root")));t["burn"]=.5+.4*Math.Min(1,count(i=>i.Roles.Contains("burn")));
  double surv=x.Focus==3?1:.35+.45*(x.Need[at["hp"]]+x.Need[at["armor"]]+x.Need[at["mr"]])/3;t["dr"]=surv;t["shield"]=surv*.85+.15*s("hsp");t["heal"]=surv*.8+.2*Math.Min(1,Supply(sum,"vamp")+sum[at["hsp"]]);
  t["vamp"]=.4*x.Need[at["ls"]]+.6*Math.Min(1,Supply(sum,"vamp")/2);t["mana"]=x.C.Mana?.25+.35*s("mana"):0;
  return t;
 }
 static double NodeFit(Ctx x,Dictionary<string,double> tv,Talent n,List<Item> worn){
  var v=n.Tags.Where(tv.ContainsKey).Select(t=>tv[t]).ToArray();
  double fit=v.Length==0?.55:.6*v.Max()+.4*v.Average();
  return fit+.45*Math.Min(2,worn.Count(i=>n.Shine.Contains(i.Key)));
 }
 static string TagWhy(Ctx x,Talent node,string tag,List<Piece> worn,bool mage){
  Func<string,int> has=code=>worn.Count(p=>Gives(p.Item,code,mage));
  switch(tag){
   case "ap":case "ad":case "as":case "crit":case "hp":case "armor":case "mr":
    int n=has(tag);return n==0?null:n==1?Lang.F("{0} ister; takılı eşyalardan bunu yalnız {1} veriyor","Pede {0}; dos itens equipados, só {1} dá isso",Guide.Stat(tag),worn.First(p=>Gives(p.Item,tag,mage)).Item):Lang.F("Takılı {0} eşya {1} veriyor, bu düğüm onunla çalışır","{0} itens equipados dão {1}, e este nó trabalha com isso",n,Guide.Stat(tag));
   case "onhit":case "atk":return Lang.L("Temel saldırı ve isabet etkili eşyaları güçlendirir","Fortalece os itens de ataque básico e efeito ao acertar");
   case "spell":return Lang.L("Yetenek isabetiyle çalışan eşyaları daha sık tetikler","Ativa com mais frequência os itens que dependem de acerto de habilidade");
   case "itemfx":return Lang.L("Eşya etkisi hasarını büyütür; takılı eşyalarda hasar veren pasifler var","Aumenta o dano de efeitos de item; os itens equipados têm passivas de dano");
   case "pen":case "shred":return Lang.L("Hedefin direncini aşarak bütün hasarını destekler","Reduz ou ignora a defesa do alvo e ajuda todo o seu dano");
   case "all":return Lang.L("Belirli bir niteliğe bağlı kalmadan bütün hasarı artırır","Aumenta todo o dano, sem depender de um atributo");
   case "skill":return node.Slot=='P'?Lang.L("Pasif hasarını doğrudan büyütür","Aumenta direto o dano da passiva"):Lang.F("{0} hasarını doğrudan büyütür","Aumenta direto o dano do {0}",node.Slot);
   case "ah":return Lang.L("Yeteneklerin daha sık gelmesini sağlar","As habilidades voltam mais rápido");
   case "aoe":return Lang.L("Hasarı birden çok canavara yayar","Espalha o dano por vários monstros");
   case "boss":return Lang.L("Tek güçlü hedefe karşı işe yarar","Útil contra um único alvo forte");
   case "kill":return Lang.L("Canavar öldürdükçe çalışır, kalabalık avda değerlidir","Funciona a cada abate, bom em caçadas com grupos");
   case "cc":return Lang.L("Kontrol etkisiyle birlikte çalışır","Funciona junto com o controle de grupo");
   case "burn":return Lang.L("Sürekli hasarı destekler","Apoia o dano contínuo");
   case "dr":case "shield":case "heal":case "vamp":return Lang.L("Hayatta kalmayı artırır","Aumenta a sobrevivência");
   case "mana":return Lang.L("Mana sıkıntısını azaltır","Reduz a falta de mana");
   default:return null;
  }
 }
 static string NodeWhy(Ctx x,Dictionary<string,double> tv,Talent n,List<Piece> worn,bool mage){
  var lines=new List<string>();var shine=worn.Where(p=>n.Shine.Contains(p.Item.Key)).Select(p=>p.Item.ToString()).ToArray();
  if(shine.Length>0)lines.Add(Lang.F("Takılı eşyayla parlıyor: {0}","Brilha com item equipado: {0}",string.Join(", ",shine)));
  foreach(var tag in n.Tags.Where(tv.ContainsKey).OrderByDescending(t=>tv[t])){var s=TagWhy(x,n,tag,worn,mage);if(s!=null&&!lines.Contains(s)){lines.Add(s);if(lines.Count==2)break;}}
  if(lines.Count==0)lines.Add(Lang.F("{0} yeteneğine yeni bir vuruş ekler","Adiciona um novo golpe à habilidade {0}",n.Slot=='P'?Lang.L("Pasif","Passiva"):n.Slot.ToString()));
  return string.Join(". ",lines)+".";
 }

 // ——— Yetenek ağacı rotası ———
 public static RoutePlan Route(Champ c,int focus,IList<Piece> gear,int level,List<WayFit> ways,int way){
  var x=Context(c,way,focus);var worn=gear.Where(p=>p!=null&&p.Item!=null).ToList();bool mage=Mage(gear,level);var items=worn.Select(p=>p.Item).ToList();var tv=TagValues(x,gear);
  var main=ways.First(w=>w.Index==way);var side=ways.First(w=>w.Index!=way);
  var plan=new RoutePlan{Main=main,Side=side,Points=Rules.Points(level),Close=ways[0].Score-ways[1].Score<4};
  var rank=new Dictionary<string,int>();int sum=0;
  Func<Talent,double> fit=n=>NodeFit(x,tv,n,items)+(n.Way==side.Index?.3*c.Combos.Count(b=>b.Ids.Contains(n.Id)&&b.Ids.Any(o=>o!=n.Id&&rank.ContainsKey(o))):0);
  Func<int,int,int> below=(w,row)=>c.Nodes.Where(n=>n.Way==w&&n.Row<row&&rank.ContainsKey(n.Id)).Sum(n=>n.Price(rank[n.Id]));
  Func<Talent,int,string,string,bool> buy=(n,to,why,other)=>{
   int from=rank.ContainsKey(n.Id)?rank[n.Id]:0;int cost=n.Price(to)-n.Price(from);
   while(sum+cost>500&&to>from){to--;cost=n.Price(to)-n.Price(from);}
   if(to<=from)return false;
   sum+=cost;rank[n.Id]=to;
   plan.Steps.Add(new Step{Node=n,From=from,To=to,Cost=cost,Sum=sum,Level=Rules.AtLevel(sum),Now=sum<=plan.Points,Side=n.Way==side.Index,Why=why,Other=other});return true;
  };
  Action<int> climb=w=>{
   foreach(int row in new[]{3,5,6,8,9}){
    var keys=c.Nodes.Where(n=>n.Way==w&&n.Row==row).OrderByDescending(fit).ToList();var key=keys[0];
    while(below(w,row)<key.Gate){
     int need=key.Gate-below(w,row);
     var next=c.Nodes.Where(n=>n.Way==w&&n.Row<row&&n.Row!=5&&!rank.ContainsKey(n.Id)&&below(w,n.Row)>=n.Gate).OrderByDescending(n=>fit(n)-.04*Math.Max(0,n.Cost-need)).FirstOrDefault();
     if(next==null||!buy(next,next.Max,NodeWhy(x,tv,next,worn,mage)+(fit(next)<.55?" "+Lang.F("Asıl işi {0}. sıranın kapısını açmaktır.","O papel principal é abrir a fileira {0}.",row):""),null))return;
    }
    string other=keys.Count<2?null:string.Join(", ",keys.Skip(1).Select(k=>k.Name.ToString()));
    if(row==9){if(!buy(key,1,NodeWhy(x,tv,key,worn,mage),other))return;buy(key,2,Lang.L("Ustalık rütbesi zirveyi tam güce çıkarır.","A maestria leva o ápice à força total."),null);}
    else if(!buy(key,key.Max,NodeWhy(x,tv,key,worn,mage),other))return;
    if(row==5&&w==way){var root=c.Node("root");buy(root,root.Max,Lang.L("Kök her yolda çalışır; kapı puanına sayılmaz, bu yüzden duruştan sonraya bırakıldı.","A raiz vale para todos os caminhos; não conta para as fileiras, por isso vem depois da postura."),null);}
   }
   foreach(var n in c.Nodes.Where(n=>n.Way==w&&n.Row<9&&n.Row!=5&&!rank.ContainsKey(n.Id)).OrderByDescending(fit).ToList())if(!buy(n,n.Max,NodeWhy(x,tv,n,worn,mage),null))return;
  };
  climb(way);if(sum<500)climb(side.Index);
  plan.Used=plan.Steps.Where(s=>s.Now).Sum(s=>s.Cost);
  // Puan yetmeyen ilk adıma kalan puanla kısmi rütbe alınır: her rütbe oranlı etki verir.
  var first=plan.Steps.FirstOrDefault(s=>!s.Now);
  if(first!=null&&first.Node.Row!=9){
   int left=plan.Points-plan.Used,unit=first.Node.Cost/first.Node.Max,extra=Math.Min(left/unit,first.To-first.From-1);
   if(extra>0){
    int i=plan.Steps.IndexOf(first);int cost=extra*unit;plan.Used+=cost;
    plan.Steps.Insert(i,new Step{Node=first.Node,From=first.From,To=first.From+extra,Cost=cost,Sum=plan.Used,Level=Rules.AtLevel(plan.Used),Now=true,Side=first.Side,Why=first.Why+" "+Lang.L("Kalan puanla kısmi rütbe alınır.","Os pontos que sobram compram parte dos ranques."),Other=first.Other});
    first.From+=extra;first.Cost-=cost;
   }
  }
  var have=new HashSet<string>(plan.Steps.Where(s=>s.Now&&s.To==s.Node.Max).Select(s=>s.Node.Id));
  foreach(var b in c.Combos){
   var ends=b.Ids.Select(id=>plan.Steps.LastOrDefault(s=>s.Node.Id==id&&s.To==s.Node.Max)).ToArray();
   string names=string.Join(" + ",b.Ids.Select(id=>c.Node(id).Name.ToString()));
   if(ends.All(e=>e!=null)){int lv=ends.Max(e=>e.Sum);plan.Combos.Add(new ComboLine{Combo=b,Names=names,Level=Rules.AtLevel(lv),Now=lv<=plan.Points});if(lv<=plan.Points)continue;}
   // Bir ucu şimdiden alınmış, diğer ucu başka yolun alt sıralarında olan kombolar: küçük sapma.
   var miss=b.Ids.Where(id=>!have.Contains(id)).Select(c.Node).ToArray();
   if(miss.Length==1&&miss[0].Row<=3&&miss[0].Way!=way){
    int cost=miss[0].Row==1?6:miss[0].Row==2?12:30;
    plan.Detours.Add(Lang.F("{0}: {1} için diğer yolda yaklaşık {2} puan. {3}","{0}: cerca de {2} pontos no outro caminho para {1}. {3}",b.Name,names,cost,b.Text));
   }
  }
  plan.Combos=plan.Combos.OrderBy(b=>b.Level).ToList();
  return plan;
 }
 public static string Kind(Talent n){
  switch(n.Row){case 0:return Lang.L("Kök","Raiz");case 3:case 6:case 8:return Lang.L("Teknik","Técnica");case 5:return Lang.L("Duruş","Postura");case 9:return Lang.L("Zirve","Ápice");default:return Lang.L("Kabiliyet","Talento");}
 }

 // ——— Build türü ———
 public static string TypeName(Champ c,string family,double[] sum){
  bool ap=sum[at["ap"]]>=sum[at["ad"]];
  switch(family){
   case "burst":return ap?Lang.L("Ani hasar büyücüsü","Mago de explosão"):Lang.L("Ani hasar","Explosão");
   case "burn":return Lang.L("Yakma ve sürekli hasar","Queimadura e dano contínuo");
   case "mana":return Lang.L("Mana ölçekli","Escala com mana");
   case "colossus":return ap&&sum[at["ap"]]>1?Lang.L("Can yığan büyücü","Mago de vida"):Lang.L("Can yığan dev","Colosso de vida");
   case "armor":return Lang.L("Zırhlı tank","Tanque de armadura");
   case "resist":return Lang.L("Büyü dirençli tank","Tanque de resistência");
   case "enchanter":return Lang.L("Destek ve iyileştirme","Suporte e cura");
   case "fighter":return Lang.L("Canlı dövüşçü","Lutador resistente");
   case "crit":return Lang.L("Kritik","Crítico");
   case "lethality":return Lang.L("Zırh deşme","Letalidade");
   case "vampire":return Lang.L("Can çalma","Vampirismo");
   case "on-hit":return Lang.L("İsabet etkisi","Efeito ao acertar");
   default:return Lang.L("Karma","Misto");
  }
 }
 // En sık resmî eşya aileleri. En az iki eşyada görülmeyen aile türü belirlemez.
 public static string[] Families(IEnumerable<Piece> gear){
  return gear.Where(p=>p!=null&&p.Item!=null&&!p.Item.Boots).SelectMany(p=>p.Item.Families).GroupBy(f=>f).Where(g=>g.Count()>1).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).Select(g=>g.Key).ToArray();
 }
 public static string TypeOf(Champ c,IList<Piece> gear){Prepare();var f=Families(gear);return TypeName(c,f.Length==0?"":f[0],Sums(gear));}

 // ——— Eşya açıklamaları ———
 static string Letters(string s){return string.Join(", ",s.OrderBy(ch=>"PQWER".IndexOf(ch)).Select(ch=>ch=='P'?Lang.L("Pasif","Passiva"):ch.ToString()));}
 static bool StatUsed(Champ c,string code){bool used;StatWhy(c,code,out used);return used;}
 public static string StatWhy(Champ c,string code,out bool used){
  used=true;Two t;c.Uses.TryGetValue(code,out t);string l;c.Letters.TryGetValue(code,out l);
  if((code=="mana"||code=="mreg"||code=="mregp")&&!c.Mana){used=false;return Lang.F("{0} mana kullanmaz, boşa gider","{0} não usa mana, é desperdício",c.Name);}
  if(code=="crit"&&!c.FullCrit)
   {used=c.Key=="garen";return Lang.F("{0} için eşya kritik ihtimalinin yalnız dörtte biri sayılır","Para {0} só um quarto da chance de crítico de itens conta",c.Name);}
  if(code=="ap"&&string.IsNullOrEmpty(l)&&!c.Magic){used=false;return Lang.F("{0} yetenekleri Yetenek Gücünden hasar almaz","As habilidades de {0} não ganham dano com poder de habilidade",c.Name);}
  if(code=="ad"&&string.IsNullOrEmpty(l)){used=false;return Lang.L("Yalnız temel saldırıyı büyütür","Só aumenta o ataque básico");}
  if((code=="mpen"||code=="mpenp")&&string.IsNullOrEmpty(l)){used=false;return Lang.F("{0} yetenekleri büyü hasarı vermez","As habilidades de {0} não causam dano mágico",c.Name);}
  if((code=="leth"||code=="arp")&&string.IsNullOrEmpty(l)){used=!c.Magic;return Lang.L("Yalnız fiziksel temel saldırıda işe yarar","Só ajuda no ataque básico físico");}
  if(code=="hsp"&&string.IsNullOrEmpty(l)){used=false;return Lang.L("İyileştiren veya kalkan veren yeteneği yok","Não tem habilidade de cura ou escudo");}
  if(code=="ls"&&string.IsNullOrEmpty(l))return Lang.L("Temel saldırıyla iyileştirir; canavarda %40 etkili","Cura com ataque básico; 40% de eficácia em monstros");
  if(code=="ten"){used=false;return Lang.L("Yalnız sersemleten boss'larda işe yarar","Só ajuda contra chefes que atordoam");}
  if(t!=null)return t.ToString();
  if(l!=null&&l!="")return Letters(l);
  switch(code){case "hp":case "armor":case "mr":return Lang.L("Dayanıklılık","Resistência");case "ah":return Lang.L("Bütün yetenekleri sıklaştırır","Todas as habilidades voltam antes");case "ms":case "msp":return Lang.L("Kaçış ve yaklaşma","Fuga e aproximação");
   case "as":return Lang.L("Temel saldırıyı sıklaştırır","Mais ataques básicos");case "omni":return Lang.L("Her hasardan iyileşme; canavarda %40 etkili","Cura com todo dano; 40% de eficácia em monstros");case "hreg":case "hregp":return Lang.L("Can yenilenmesi","Regeneração de vida");
   case "mana":case "mreg":case "mregp":return Lang.L("Yetenek bedelini karşılar","Paga o custo das habilidades");case "adapt":return Lang.L("Yetenek Gücü ya da Saldırı Gücüne dönüşür","Vira poder de habilidade ou dano de ataque");default:return "";}
 }
 // Pasifin bu şampiyonda nasıl tetiklendiği. Sayılar resmî "şampiyonlarla" listesindendir.
 public static string TriggerText(Champ c,Item i,double critPercent,out bool dead){
  dead=false;var lines=new List<string>();bool any=false;
  foreach(var t in i.Trig){
   Two s;c.Trig.TryGetValue(t,out s);string line=null;bool ok=true;
   switch(t){
    case "onhit":case "attack":case "energy":line=s!=null?Lang.F("Temel saldırıyla ve yetenekle tetiklenir: {0}","Ativa com ataque básico e habilidade: {0}",s):Lang.F("Yalnız temel saldırıyla tetiklenir, {0} yetenekleri taşımaz","Ativa só com ataque básico; as habilidades de {0} não levam o efeito",c.Name);break;
    case "spell":line=s!=null?Lang.F("Yetenek isabetiyle tetiklenir: {0}","Ativa ao acertar habilidade: {0}",s):null;ok=s!=null;break;
    case "magic":line=s!=null?Lang.F("Büyü hasarıyla tetiklenir: {0}","Ativa com dano mágico: {0}",s):Lang.L("Büyü hasarı gerekir, yeteneklerinde yok","Exige dano mágico, ausente nas habilidades");ok=s!=null;break;
    case "phys":line=s!=null?Lang.F("Fiziksel hasarla tetiklenir: temel saldırı ve {0}","Ativa com dano físico: ataque básico e {0}",s):Lang.L("Yalnız fiziksel temel saldırıyla tetiklenir","Ativa só com ataque básico físico");break;
    case "cast":line=Lang.L("Yetenek kullanınca hazırlanır","Prepara ao usar uma habilidade");break;
    case "manacast":ok=c.Mana;line=ok?Lang.L("Mana harcayan her yetenekle çalışır","Funciona com toda habilidade que gasta mana"):Lang.F("{0} mana harcamadığı için çalışmaz","Não funciona: {0} não gasta mana",c.Name);break;
    case "any":line=Lang.L("Her vuruşta çalışır","Funciona em todo golpe");break;
    case "heal":ok=s!=null;line=ok?Lang.F("İyileştirme veya kalkanla tetiklenir: {0}","Ativa com cura ou escudo: {0}",s):Lang.F("{0} yetenekleri iyileştirme ya da kalkan vermez, çalışmaz","Não ativa: {0} não cura nem dá escudo",c.Name);break;
    case "ult":line=Lang.L("R kullanınca çalışır","Funciona ao usar o R");break;
    case "cc":case "root":ok=s!=null;line=ok?Lang.F("Kontrol etkisiyle tetiklenir: {0}","Ativa com controle: {0}",s):Lang.F("{0} yeteneklerinde kontrol yok; başka bir eşyanın kontrolü gerekir","{0} não tem controle; depende de outro item",c.Name);break;
    case "crit":ok=c.FullCrit||c.Key=="garen";line=Lang.F("Kritik vuruş gerekir; setinde kritik ihtimali %{0}","Exige crítico; seu conjunto tem {0}% de chance",Num(critPercent));break;
    case "hurt":line=Lang.L("Hasar alınca çalışır","Funciona ao receber dano");break;
    case "lowhp":line=Lang.L("Can azalınca devreye girer","Entra quando a vida está baixa");break;
    case "kill":line=Lang.L("Canavar öldürünce çalışır","Funciona ao matar monstros");break;
    case "ekill":line=Lang.L("Elit veya boss devrilince çalışır","Funciona ao derrubar elite ou chefe");break;
    case "start":line=Lang.L("Yalnız savaş başında ya da dolu şarjla çalışır","Só no começo da luta ou com a carga cheia");break;
    case "far":ok=!c.Melee;line=ok?Lang.L("Uzaktan isabetle çalışır, menzilli savaşa uygun","Funciona de longe, bom para combate à distância"):Lang.L("Uzak mesafe ister, yakın dövüşte seyrek çalışır","Exige distância; raro em combate corpo a corpo");break;
   }
   any|=ok;if(line!=null&&!lines.Contains(line))lines.Add(line);
  }
  if(!c.Melee&&Shorter(i))lines.Add(Lang.L("Menzilli şampiyonda etkisi daha düşüktür","O efeito é menor em campeões à distância"));
  dead=i.Trig.Length>0&&!any;
  return lines.Count==0?Lang.L("Kendiliğinden çalışır.","Funciona sozinho."):string.Join(". ",lines)+".";
 }
 // have: yalnız sette karşılığı olanlar (true) ya da olmayanlar (false); boşsa hepsi
 static List<string> FeedText(Item i,IList<Piece> gear,bool mage,bool? have=null){
  var list=new List<string>();
  foreach(var f in i.Feeds){
   if(f=="vamp"){if(have!=false)list.Add(Lang.L("Can çalma ile büyür","Cresce com roubo de vida"));continue;}
   int n=gear.Count(p=>p!=null&&p.Item!=null&&p.Item!=i&&Gives(p.Item,f,mage));if(have.HasValue&&have.Value!=n>0)continue;
   list.Add(n==0?Lang.F("{0} ile büyür ama sette bunu veren başka eşya yok","Cresce com {0}, mas nenhum outro item do conjunto dá isso",Guide.Stat(f)):Lang.F("{0} ile büyür, sette bunu veren {1} eşya daha var","Cresce com {0}, e mais {1} itens do conjunto dão isso",Guide.Stat(f),n));
  }
  return list;
 }
 public static string ClashText(Item a,Item b){
  foreach(var c in a.Clashes)if(c.Others.Contains(b.Key))
   return c.Kind=="tek"?Lang.F("{0}, {1} ile toplanmaz: iki eşyadan yalnız birinin “{2}” pasifi çalışır","{0} não soma com {1}: só uma das passivas “{2}” funciona",a,b,c.Name):
    c.Kind=="ortak"?Lang.F("{0} ve {1} aynı “{2}” bekleme süresini paylaşır","{0} e {1} dividem a mesma recarga de “{2}”",a,b,c.Name):
    Lang.F("{0} ve {1} aynı anda mana yükü doldurmaz, sırayla dolar","{0} e {1} não carregam mana ao mesmo tempo, só um por vez",a,b);
  return null;
 }
 static string Access(Item i,int level,out bool open){
  open=true;
  if(i.Zones==0&&i.Legend){open=false;return Lang.L("Düşmez: resmî evrim yoluyla başka bir eşyadan dönüşür","Não cai: vem da evolução oficial de outro item");}
  if(i.Tier>level){open=false;return Lang.F("Normal düşüşü Sv. {0} ile başlar. Daha önce yalnız D kalite düşer; üstü birleştirme ister","A queda normal começa no Nv. {0}. Antes disso só cai na qualidade D; acima, exige fusão",i.Tier);}
  return Lang.F("Seviyende düşebilir ({0} bölge)","Pode cair no seu nível ({0} zonas)",i.Zones);
 }

 // ——— Alternatifler ———
 public static List<Swap> Swaps(Champ c,int way,int focus,IList<Piece> gear,int slot,int level,IList<RankRow> rows,int take){
  var x=Context(c,way,focus);var now=gear.ToArray();double before=Score(x,now);var old=now[slot];var list=new List<KeyValuePair<Item,double>>();
  var shape=old!=null&&old.Item!=null?old:new Piece{Grade=0,Refine=0};
  foreach(var i in Candidates(now,slot)){now[slot]=shape.As(i);list.Add(new KeyValuePair<Item,double>(i,Score(x,now)-before));}
  now[slot]=old;
  Func<Item,bool> open=i=>{bool o;Access(i,level,out o);return o;};
  // Önce seviyede erişilebilenler. Erişilemeyen bir aday ancak açıkça daha uyumluysa öne geçer.
  return list.Where(p=>p.Value>.05).OrderByDescending(p=>p.Value-(open(p.Key)?0:.3)).Take(take).Select(p=>Compare(x,now,slot,shape.As(p.Key),level,rows,p.Value)).ToList();
 }
 // Eşya seçici için: yuvaya uyan her eşya ve mevcut duruma göre uyum farkı (eşit kalite).
 public static List<KeyValuePair<Item,double>> Ranked(Champ c,int way,int focus,IList<Piece> gear,int slot){
  var x=Context(c,way,focus);var now=gear.ToArray();var old=now[slot];double before=Score(x,now);var shape=old!=null&&old.Item!=null?old:new Piece{Grade=3};
  var list=Candidates(now,slot).Select(i=>{now[slot]=shape.As(i);return new KeyValuePair<Item,double>(i,Score(x,now)-before);}).ToList();now[slot]=old;
  if(old!=null&&old.Item!=null)list.Add(new KeyValuePair<Item,double>(old.Item,0));
  return list.OrderByDescending(p=>p.Value).ToList();
 }
 // En değerli değişiklikler, sırayla: her öneri bir öncekinin yapıldığı set üzerinden yeniden hesaplanır.
 public static List<Swap> Best(Champ c,int way,int focus,IList<Piece> gear,int level,IList<RankRow> rows,int count){
  var x=Context(c,way,focus);var now=gear.ToArray();var done=new HashSet<int>();var list=new List<Swap>();
  for(int t=0;t<count;t++){
   double before=Score(x,now),top=.3;int slot=-1;Item pick=null;double real=0;
   for(int k=0;k<7;k++){
    var old=now[k];if(done.Contains(k)||old==null||old.Item==null)continue;
    foreach(var i in Candidates(now,k)){
     if(gear.Any(p=>p!=null&&p.Item==i))continue;
     now[k]=old.As(i);double gain=Score(x,now)-before;bool open;Access(i,level,out open);double value=gain-(open?0:.3);
     if(value>top){top=value;slot=k;pick=i;real=gain;}
    }
    now[k]=old;
   }
   if(slot<0)break;
   var to=now[slot].As(pick);list.Add(Compare(x,now,slot,to,level,rows,real));now[slot]=to;done.Add(slot);
  }
  return list;
 }
 public static Swap Compare(Champ c,int way,int focus,IList<Piece> gear,int slot,Item to,int level,IList<RankRow> rows){
  var x=Context(c,way,focus);var now=gear.ToArray();var old=now[slot];var shape=old!=null&&old.Item!=null?old:new Piece{Grade=0,Refine=0};
  double before=Score(x,now);now[slot]=shape.As(to);double gain=Score(x,now)-before;now[slot]=old;return Compare(x,now,slot,shape.As(to),level,rows,gain);
 }
 // "Ebedi Kılıç A+7"; kalite okunmadıysa yalnız ad
 public static string Held(Piece p){return p.Item+(p.Quality==""?"":" "+p.Quality);}
 static Swap Compare(Ctx x,Piece[] gear,int slot,Piece to,int level,IList<RankRow> rows,double gain){
  var c=x.C;var from=gear[slot]!=null&&gear[slot].Item!=null?gear[slot]:null;var s=new Swap{Slot=slot,From=from,To=to,Gain=gain,Size=gain>.7?2:gain>.3?1:0};
  var others=gear.Where((p,k)=>k!=slot&&p!=null&&p.Item!=null).ToList();
  var after=gear.ToArray();after[slot]=to;bool was=Mage(gear,level),will=Mage(after,level);
  foreach(var code in S){
   if(code=="adapt")continue;
   double a=from==null?0:Real(from,code,level,was),b=Real(to,code,level,will),d=b-a;if(Math.Abs(d)<Math.Max(.05,.01*Math.Max(Math.Abs(a),Math.Abs(b))))continue;
   bool used;string why=StatWhy(c,code,out used);(d>0?s.Plus:s.Minus).Add(new StatLine{Code=code,Value=d,Used=used,Why=why});
  }
  Comparison<StatLine> order=(p,q)=>(q.Used?1:0)-(p.Used?1:0)!=0?(q.Used?1:0)-(p.Used?1:0):Math.Abs(q.Value/median[at[q.Code]]*x.Need[at[q.Code]]).CompareTo(Math.Abs(p.Value/median[at[p.Code]]*x.Need[at[p.Code]]));
  s.Plus.Sort(order);s.Minus.Sort(order);
  double crit=others.Sum(p=>Value(p,"crit",level))+Value(to,"crit",level);bool dead;
  if(from!=null){
   foreach(var o in others){var t=ClashText(from.Item,o.Item);if(t!=null)s.Why.Add(Lang.L("Çakışma kalkar. ","Remove um conflito. ")+t);}
   string trig=TriggerText(c,from.Item,crit,out dead);if(dead&&from.Item.Passives.Count>0)s.Why.Add(Lang.F("{0} pasifi bu şampiyonda çalışmıyor. {1}","A passiva de {0} não funciona neste campeão. {1}",from.Item,trig));
  }
  var wasted=s.Minus.Where(m=>!m.Used).ToList();if(wasted.Count>0)s.Why.Add(Lang.F("Kaybedilen {0} zaten işe yaramıyordu: {1}","{0} perdido já não ajudava: {1}",string.Join(", ",wasted.Select(w=>Guide.Stat(w.Code))),wasted[0].Why));
  if(to.Item.Passives.Count>0){
   string t=TriggerText(c,to.Item,crit,out dead);
   (dead?s.Lose:s.Why).Add(Lang.F("Yeni pasif “{0}”: {1}","Nova passiva “{0}”: {1}",string.Join("”, “",to.Item.Passives.Select(p=>p.Name.ToString())),t));
   foreach(var f in FeedText(to.Item,after,will,true).Take(2))s.Why.Add(f+".");
   foreach(var f in FeedText(to.Item,after,will,false).Take(2))s.Lose.Add(f+".");
  }
  var nodes=c.Nodes.Where(n=>n.Way==x.Way&&n.Shine.Contains(to.Item.Key)).Select(n=>n.Name.ToString()).ToArray();
  if(nodes.Length>0)s.Why.Add(Lang.F("Önerilen yoldaki {0} düğümü bu eşyayla eşleşir.","O nó {0} do caminho sugerido combina com este item.",string.Join(", ",nodes.Take(3))));
  if(c.Ways[x.Way].Set.Contains(to.Item.Key))s.Why.Add(Lang.F("Resmî wikide “{0}” yolunun setinde yer alır.","Faz parte do conjunto oficial do caminho “{0}”.",c.Ways[x.Way].Name));
  if(from!=null){
   if(from.Item.Passives.Count>0)s.Lose.Add(Lang.F("“{0}” pasifini kaybedersin: {1}","Você perde a passiva “{0}”: {1}",string.Join("”, “",from.Item.Passives.Select(p=>p.Name.ToString())),from.Item.Passives[0].Text));
   var lost=c.Nodes.Where(n=>n.Way==x.Way&&n.Shine.Contains(from.Item.Key)).Select(n=>n.Name.ToString()).ToArray();
   if(lost.Length>0)s.Lose.Add(Lang.F("{0} düğümüyle olan eşleşme gider.","Perde a ligação com o nó {0}.",string.Join(", ",lost.Take(3))));
   if(c.Ways[x.Way].Set.Contains(from.Item.Key))s.Lose.Add(Lang.F("{0} resmî “{1}” setinin parçasıdır.","{0} faz parte do conjunto oficial “{1}”.",from.Item,c.Ways[x.Way].Name));
  }
  foreach(var o in others){var t=ClashText(to.Item,o.Item);if(t!=null)s.Lose.Add(Lang.L("Dikkat: ","Atenção: ")+t+".");}
  // Kalite eşiği: eşit kalitedeki kazancın en az yarısı +0 olarak hangi kaliteden itibaren kalır? Yarı pay, ölçülmemiş modele karşı güvenlik payıdır.
  if(from!=null){
   double before=Score(x,gear),keep=Math.Max(0,gain)*.5;int g=0;for(;g<7;g++){after[slot]=new Piece{Item=to.Item,Grade=g,Refine=0};if(Score(x,after)-before>=keep)break;}
   // Model oyunda ölçülmediği için eldekinden bir kaliteden fazla düşük eşya hiç önerilmez.
   if(g<7)g=Math.Max(g,(from.Grade<0?3:from.Grade)-1);
   string held=Held(from);
   s.Even=gain<=0?Lang.F("{0} modelde önde kalıyor; bu yalnız bir tercih seçeneği.","{0} continua à frente no modelo; esta é só uma opção de gosto.",held):
    g==7?Lang.F("+0 hâliyle {0} yerine geçmez; yüksek kalite yanında yükseltme de ister.","Em +0 não substitui {0}; além de qualidade alta, precisa de refino.",held):
    Lang.F("{0}+0 veya üstünü bulursan değiştir, daha düşüğünde {1} kalsın. Takmadan önce oyundaki Güç farkına bak.","Troque se achar {0}+0 ou melhor; abaixo disso fique com {1}. Antes de equipar, confira a diferença de Poder no jogo.",Rules.Grades[g],held);
   if(from.Grade<0)s.Even+=" "+Lang.F("{0} kalitesi bilinmediği için A sayıldı.","A qualidade de {0} é desconhecida e foi contada como A.",from.Item);
  }
  bool open;s.Access=Access(to.Item,level,out open);s.Open=open;
  if(rows!=null){s.Of=rows.Count;s.Users=rows.Count(r=>r.Gear.Any(q=>{var i=Guide.ByName(RankRow.Base(q));return i!=null&&i.Key==to.Item.Key;}));}
  return s;
 }

 // ——— Tam rapor ———
 public static Report Analyze(Champ c,IList<Piece> given,int level,int focus,int way,IList<RankRow> rows,int swaps){
  Prepare();var gear=given.ToArray();var r=new Report{C=c,Level=level,Focus=focus,Gear=gear};
  r.Ways=Ways(c,focus,gear);r.Forced=way>=0;r.Way=way>=0?way:r.Ways[0].Index;
  var x=Context(c,r.Way,focus);var worn=gear.Where(p=>p!=null&&p.Item!=null).ToList();r.Sum=Sums(worn);r.Fit=Fit(c,r.Way,focus,gear);
  r.Families=Families(gear);r.Type=TypeName(c,r.Families.FirstOrDefault(),r.Sum);
  var graded=worn.Where(p=>p.Grade>=0).ToList();r.Power=graded.Count==0?0:100*graded.Average(p=>Quality("mana",p));
  double all=Score(x,gear);var sum=r.Sum;bool mage=Mage(gear,level);double crit=worn.Sum(p=>Value(p,"crit",level));
  for(int k=0;k<gear.Length;k++){
   var p=gear[k];if(p==null)continue;var pr=new PieceReport{Piece=p,Slot=k};r.Pieces.Add(pr);
   if(p.Item==null){pr.Notes.Add(new Note{Tone=0,Title=Lang.L("Katalogda yok","Fora do catálogo"),Text=Lang.L("Bu ad resmî eşya listesinde bulunamadı, değerlendirilmedi.","Este nome não está na lista oficial; não foi avaliado.")});continue;}
   var rest=gear.ToArray();rest[k]=null;pr.Worth=all-Score(x,rest);
   foreach(var code in S)if(p.Item.Stats.ContainsKey(code)){bool used;string why=code=="adapt"?mage?Lang.L("Bu sette Yetenek Gücüne döner","Neste conjunto vira poder de habilidade"):Lang.L("Bu sette %60 oranında Saldırı Gücüne döner","Neste conjunto vira dano de ataque a 60%"):StatWhy(c,code,out used);used=code=="adapt"||StatUsed(c,code);pr.Stats.Add(new StatLine{Code=code,Value=Value(p,code,level),Used=used,Why=why});}
   foreach(var pas in p.Item.Passives)pr.Notes.Add(new Note{Tone=0,Title=pas.Name.ToString(),Text=pas.Text.ToString()});
   if(p.Item.Passives.Count>0){
    bool dead;string t=TriggerText(c,p.Item,crit,out dead);var feeds=FeedText(p.Item,gear,mage);
    pr.Notes.Add(new Note{Tone=dead?-1:x.Works[p.Item.Key]>=.7?1:0,Title=Lang.F("{0} ile çalışması","Como funciona com {0}",c.Name),Text=t+(feeds.Count>0?" "+string.Join(". ",feeds)+".":"")});
   }
   foreach(var o in worn)if(o!=p){var t=ClashText(p.Item,o.Item);if(t!=null)pr.Notes.Add(new Note{Tone=-1,Title=Lang.L("Çakışma","Conflito"),Text=t+"."});}
   if(p.Work&&p.Item.WorkText!=null)pr.Notes.Add(new Note{Tone=1,Title=Lang.F("Ornn şaheseri: {0}","Obra-prima de Ornn: {0}",p.Item.Work),Text=p.Item.WorkText.ToString()});
   if(swaps>0)pr.Swaps=Swaps(c,r.Way,focus,gear,k,level,rows,swaps);
  }
  // Verdict: boşaltıldığında setin ne kadar uyum kaybettiği, kalan eşyalara göre.
  var judged=r.Pieces.Where(p=>p.Piece.Item!=null&&p.Slot<6).ToList();
  if(judged.Count>0){double mean=judged.Average(p=>p.Worth);foreach(var p in r.Pieces.Where(p=>p.Piece.Item!=null))p.Verdict=p.Slot==6?(p.Worth>0?1:0):p.Worth>=mean*1.12?2:p.Worth>=mean*.8?1:0;}
  Judge(r,x,worn,crit);
  var weak=judged.Where(p=>p.Verdict==0).OrderBy(p=>p.Worth).ToList();
  if(weak.Count>0){
   var why=weak.Select(p=>p.Notes.FirstOrDefault(n=>n.Tone<0)).FirstOrDefault(n=>n!=null);
   r.Notes.Add(new Note{Tone=-1,Title=weak.Count==1?Lang.L("Zayıf halka","Elo fraco"):Lang.L("Zayıf halkalar","Elos fracos"),Text=Lang.F("{0}, bu sete diğer eşyalardan az katkı veriyor.","{0}: contribui menos com este conjunto que os outros itens.",string.Join(", ",weak.Select(p=>p.Piece.Item.ToString())))+(why==null?"":" "+why.Text)});
  }
  r.Route=Route(c,focus,gear,level,r.Ways,r.Way);
  if(swaps>0){r.Best=Best(c,r.Way,focus,gear,level,rows,3);Steps(r,x,rows);}
  return r;
 }
 static void Add(Report r,int tone,string title,string text){r.Notes.Add(new Note{Tone=tone,Title=title,Text=text});}
 static string Names(IEnumerable<Piece> p){return string.Join(", ",p.Select(q=>q.Item.ToString()));}
 static void Judge(Report r,Ctx x,List<Piece> worn,double crit){
  var c=r.C;int level=r.Level;var sum=r.Sum;bool mage=Mage(worn,level);Func<string,double> total=code=>worn.Sum(p=>Real(p,code,level,mage));Func<string,double> u=code=>sum[at[code]];
  if(worn.Count==0)return;
  // Ana nitelik
  var main=new[]{"ap","ad","hp"}.OrderByDescending(s=>u(s)*x.Need[at[s]]).First();bool used;int givers=worn.Count(p=>Gives(p.Item,main,mage));
  if(givers>=3)Add(r,1,Lang.F("{0} odağı","Foco em {0}",Guide.Stat(main)),Lang.F("{0} eşya toplam {1} {2} veriyor. {3}.","{0} itens somam {1} de {2}. {3}.",givers,Show(main,total(main)),Guide.Stat(main),StatWhy(c,main,out used)));
  else Add(r,-1,Lang.L("Ana nitelik dağınık","Atributo principal disperso"),Lang.F("En çok yatırım {0} niteliğinde ama yalnız {1} eşya veriyor.","O maior investimento é em {0}, mas só {1} itens dão isso.",Guide.Stat(main),givers));
  // Nüfuz
  bool magic=u("ap")*Math.Max(.1,x.Need[at["ap"]])>=u("ad")*Math.Max(.1,x.Need[at["ad"]]);
  double pen=magic?u("mpen")+u("mpenp"):u("leth")+u("arp");var shred=worn.Where(p=>p.Item.Roles.Contains("shred")&&x.Works[p.Item.Key]>.35).ToList();
  if(pen>=1||shred.Count>0)Add(r,1,Lang.L("Direnç aşma var","Tem penetração"),(pen>0?string.Join(", ",(magic?new[]{"mpen","mpenp"}:new[]{"leth","arp"}).Where(s=>u(s)>0).Select(s=>Guide.Stat(s)+" "+Show(s,total(s))))+". ":"")+(shred.Count>0?Lang.F("Direnç kıran pasif: {0}.","Passiva que reduz defesa: {0}.",Names(shred)):""));
  else if(main!="hp")Add(r,-1,pen>0?(magic?Lang.L("Büyü nüfuzu az","Pouca penetração mágica"):Lang.L("Zırh delme az","Pouca penetração de armadura")):magic?Lang.L("Büyü nüfuzu yok","Sem penetração mágica"):Lang.L("Zırh delme yok","Sem penetração de armadura"),(pen>0?string.Join(", ",(magic?new[]{"mpen","mpenp"}:new[]{"leth","arp"}).Where(s=>u(s)>0).Select(s=>Guide.Stat(s)+" "+Show(s,total(s))))+". ":"")+Lang.L("Dirençli hedeflerde (elit, boss) hasarın bir kısmı kesilir.","Alvos com defesa (elite, chefe) cortam parte do dano."));
  // Kritik
  if(crit>0&&!c.FullCrit&&crit>=20)Add(r,-1,Lang.L("Kritik boşa gidiyor","Crítico desperdiçado"),Lang.F("Eşyalardaki %{0} kritik ihtimalinin yalnız dörtte biri sayılır: {1}.","Só um quarto dos {0}% de crítico dos itens conta: {1}.",Num(crit),Names(worn.Where(p=>p.Item.Stats.ContainsKey("crit")))));
  if(c.FullCrit&&crit>0){
   double eff=crit*(Wind(c)?2:1);
   if(eff>=60&&eff<=115)Add(r,1,Lang.L("Kritik oturmuş","Crítico consistente"),Lang.F("Eşyalardan etkili kritik ihtimali %{0}.","Chance de crítico efetiva dos itens: {0}%.",Num(eff)));
   else if(eff>115)Add(r,-1,Lang.L("Fazla kritik","Crítico em excesso"),Lang.F("Etkili ihtimal %{0}. %100 üstü daha zayıf bir bonusa dönüşür.","Chance efetiva de {0}%. O que passa de 100% vira um bônus mais fraco.",Num(eff)));
   else if(eff<40)Add(r,-1,Lang.L("Yarım kalmış kritik","Crítico pela metade"),Lang.F("Etkili ihtimal yalnız %{0}. Ya kritiği tamamla ya da o eşyayı değiştir: {1}.","Chance efetiva de só {0}%. Complete o crítico ou troque: {1}.",Num(eff),Names(worn.Where(p=>p.Item.Stats.ContainsKey("crit")))));
  }
  double speed=total("as"),rate=c.Speed*(1+speed/100);
  if(rate>2.05)Add(r,-1,Lang.L("Saldırı hızı sınırın üstünde","Velocidade acima do limite"),Lang.F("Eşyalarla saniyede yaklaşık {0} saldırı. 2'nin üstü yarı değerinde sayılır.","Cerca de {0} ataques por segundo só com itens. Acima de 2 vale metade.",Num(Math.Round(rate,1))));
  else if(speed>=60&&x.Need[at["as"]]>=.5)Add(r,1,Lang.L("Hızlı saldırı","Ataque rápido"),Lang.F("Eşyalardan {0} saldırı hızı; isabet etkileri sık çalışır.","{0} de velocidade de ataque dos itens; efeitos ao acertar ativam muito.",Show("as",speed)));
  // Dayanıklılık
  var guard=worn.Where(p=>p.Item.Roles.Contains("surv")&&x.Works[p.Item.Key]>.5).ToList();double body=u("hp")+u("armor")+u("mr");
  if(body>=4||body>=2.5&&guard.Count>=2)Add(r,1,Lang.L("Dayanıklı","Resistente"),Lang.F("{0} can, {1} zırh, {2} büyü direnci","{0} de vida, {1} de armadura, {2} de resistência mágica",Num(total("hp")),Num(total("armor")),Num(total("mr")))+(guard.Count>0?Lang.F(" ve koruyucu pasif: {0}."," e passiva de proteção: {0}.",Names(guard)):"."));
  else if(body<1.6&&guard.Count==0)Add(r,-1,Lang.L("Kırılgan","Frágil"),Lang.F("Eşyalardan yalnız {0} can, {1} zırh ve {2} büyü direnci geliyor; koruyucu pasif yok.","Só {0} de vida, {1} de armadura e {2} de resistência mágica dos itens; sem passiva de proteção.",Num(total("hp")),Num(total("armor")),Num(total("mr"))));
  // İyileşme
  var heal=worn.Where(p=>p.Item.Roles.Contains("heal")&&x.Works[p.Item.Key]>.5).ToList();double vamp=u("ls")*x.Need[at["ls"]]+u("omni");
  if(vamp>=.8||heal.Count>=2)Add(r,1,Lang.L("Kendini iyileştiriyor","Tem sustentação"),string.Join(", ",new[]{"ls","omni"}.Where(s=>u(s)>0).Select(s=>Guide.Stat(s)+" "+Show(s,total(s))).Concat(heal.Select(p=>p.Item.ToString())))+". "+Lang.L("Canavarlara karşı can çalma %40 etkilidir.","Contra monstros o roubo de vida vale 40%."));
  else if(heal.Count==0&&vamp<.2)Add(r,-1,Lang.L("İyileşme yok","Sem cura"),Lang.L("Uzun avlarda can geri kazanacak eşya yok; Çeşme'ye dönüş artabilir.","Nenhum item recupera vida em caçadas longas; pode voltar mais à Fonte."));
  // Pasifler
  var strong=worn.Select(p=>new{p,v=PassiveScore(x,p,sum)}).Where(q=>q.v>=.95).OrderByDescending(q=>q.v).Take(3).Select(q=>q.p).ToList();
  if(strong.Count>0)Add(r,1,Lang.F("{0} ile iyi çalışan pasifler","Passivas que combinam com {0}",c.Name),string.Join(" ",strong.Select(p=>{bool d;return p.Item+": "+TriggerText(c,p.Item,crit,out d);})));
  var dead=worn.Where(p=>{bool d;TriggerText(c,p.Item,crit,out d);return d&&p.Item.Passives.Count>0;}).ToList();
  if(dead.Count>0)Add(r,-1,Lang.L("Çalışmayan pasif","Passiva sem efeito"),string.Join(" ",dead.Select(p=>{bool d;return p.Item+": "+TriggerText(c,p.Item,crit,out d);})));
  var waste=worn.SelectMany(p=>p.Item.Stats.Keys.Where(k=>k!="ten"&&k!="crit").Select(k=>{bool ok;string why=StatWhy(c,k,out ok);return new{p,k,ok,why};})).Where(q=>!q.ok).GroupBy(q=>q.k).Where(g=>g.Sum(q=>units[q.p.Item.Key][at[q.k]])>=.6).ToList();
  foreach(var g in waste)Add(r,-1,Lang.F("Boşa giden {0}","{0} desperdiçado",Guide.Stat(g.Key)),Names(g.Select(q=>q.p))+". "+g.First().why+".");
  var seen=new HashSet<string>();
  for(int i=0;i<worn.Count;i++)for(int j=i+1;j<worn.Count;j++){var t=ClashText(worn[i].Item,worn[j].Item);if(t!=null&&seen.Add(t))Add(r,-1,Lang.L("Pasif çakışması","Conflito de passivas"),t+".");}
  var burn=worn.Where(p=>p.Item.Roles.Contains("burn")&&x.Works[p.Item.Key]>.35).ToList();
  if(burn.Count>1)Add(r,1,Lang.L("Yakmalar üst üste biniyor","Queimaduras acumulam"),Names(burn)+". "+Lang.L("Farklı eşyaların yakmaları aynı canavarda birlikte işler.","Queimaduras de itens diferentes funcionam juntas no mesmo monstro."));
  var way=r.Main;if(way.Shine.Length>=2)Add(r,1,Lang.F("“{0}” yoluyla bağ","Ligação com o caminho “{0}”",way.Way.Name),Lang.F("Ağaç düğümleriyle eşleşen eşyalar: {0}.","Itens ligados a nós da árvore: {0}.",string.Join(", ",way.Shine)));
  // Kalite
  var graded=worn.Where(p=>p.Grade>=0).ToList();
  if(graded.Count>1){
   var low=graded.OrderBy(p=>Quality("mana",p)).First();double avg=graded.Average(p=>Quality("mana",p));
   if(Quality("mana",low)<avg*.8)Add(r,-1,Lang.L("Geride kalan eşya","Item atrasado"),Lang.F("{0} {1}, setin ortalama kalitesinin belirgin altında.","{0} {1} está bem abaixo da qualidade média do conjunto.",low.Item,low.Quality));
  }
  int empty=r.Gear.Count(p=>p==null);if(empty>0)Add(r,-1,Lang.L("Boş yuva","Espaço vazio"),r.Gear[6]==null?Lang.F("{0} yuva boş, çizme yuvası da dahil.","{0} espaços vazios, incluindo o de botas.",empty):Lang.F("{0} yuva boş.","{0} espaços vazios.",empty));
  r.Notes=r.Notes.OrderByDescending(n=>n.Tone).ToList();
 }
 // Resmî tablo: +7'ye kadar başarısızlık yükseltmeyi düşürmez ve belirli sayıda denemeden sonra başarı kesindir.
 public static double Attempts(int grade,int target){
  double p=Guide.Odds[target,grade]/100;double n=Guide.Sure[target,grade];return target<=7&&n>0?(1-Math.Pow(1-p,n+1))/p:1/p;
 }
 public static double RefineGold(int grade,int target){return Attempts(grade,target)*target*Guide.Gold[grade];}
 static void Steps(Report r,Ctx x,IList<RankRow> rows){
  var c=r.C;var list=r.Next;Action<int,string,string> add=(tone,title,text)=>list.Add(new Note{Tone=tone,Title=title,Text=text});
  // 1. Boş yuva
  for(int k=6;k>=0;k--)if(r.Gear[k]==null){
   var best=Swaps(c,r.Way,r.Focus,r.Gear,k,r.Level,rows,3);if(best.Count==0)continue;
   add(1,k==6?Lang.L("Çizme yuvasını doldur","Preencha o espaço de botas"):Lang.F("{0}. yuvayı doldur","Preencha o espaço {0}",k+1),Lang.F("Bu sete uyan adaylar: {0}.","Candidatos que combinam com o conjunto: {0}.",string.Join(", ",best.Select(b=>b.To.Item.ToString()))));if(list.Count>=2)break;
  }
  // 2. En zayıf halka
  var swap=r.Best.FirstOrDefault();
  if(swap!=null)add(1,Lang.F("{0} yerine {1} dene","Teste {1} no lugar de {0}",swap.From.Item,swap.To.Item),(swap.Why.Count>0?swap.Why[0]+" ":"")+swap.Even+" "+swap.Access+".");
  // 3. Kaybetme riski olmayan yükseltme: +7'ye kadar
  var cheap=r.Gear.Where(p=>p!=null&&p.Item!=null&&p.Grade>=0&&p.Plus&&p.Refine<7).OrderBy(p=>RefineGold(p.Grade,p.Refine+1)).ToList();
  if(cheap.Count>0){
   var p=cheap[0];double gold=0;for(int t=p.Refine+1;t<=7;t++)gold+=RefineGold(p.Grade,t);
   add(1,Lang.F("{0} eşyasını +7'ye çıkar","Leve {0} até +7",Held(p)),Lang.F("+7'ye kadar başarısızlık seviye düşürmez. Beklenen gider yaklaşık {0} altın ve deneme başına 1 öz. Sıradaki +{1} şansı %{2}.","Até +7 a falha não reduz o nível. Gasto esperado: cerca de {0} de ouro e 1 essência por tentativa. Chance do próximo +{1}: {2}%.",Num(gold),p.Refine+1,Num(Guide.Odds[p.Refine+1,p.Grade]))+(cheap.Count>1?Lang.F(" Sırada: {0}."," Depois: {0}.",Names(cheap.Skip(1).Take(3))):""));
  }else{
   var p=r.Gear.Where(q=>q!=null&&q.Item!=null&&q.Grade>=0&&q.Plus&&q.Refine<10).OrderBy(q=>RefineGold(q.Grade,q.Refine+1)).FirstOrDefault();
   if(p!=null)add(0,Lang.F("{0}: +{1} denemesi","{0}: tentar +{1}",Held(p),p.Refine+1),Lang.F("Başarı şansı %{0}. Başarısız olursa 1 seviye düşer ve kesin başarı yoktur. Deneme başına {1} altın.","Chance de {0}%. Se falhar, cai 1 nível e não há garantia. {1} de ouro por tentativa.",Num(Guide.Odds[p.Refine+1,p.Grade]),Num((p.Refine+1)*Guide.Gold[p.Grade])));
  }
  // 4. Mana evrimi
  foreach(var kv in Evolve){var p=r.Gear.FirstOrDefault(q=>q!=null&&q.Item!=null&&q.Item.Key==kv.Key);if(p!=null)add(1,Lang.F("{0} → {1} evrimi","Evolução {0} → {1}",p.Item,Guide.Items[kv.Value]),Lang.L("360 mana yükü ve 2.500 altınla dönüşür. Aynı anda yalnız bir mana eşyası dolar.","Evolui com 360 cargas de mana e 2.500 de ouro. Só um item de mana carrega por vez."));}
  // 5. Ağaç
  var next=r.Route.Steps.FirstOrDefault(s=>!s.Now);
  if(next!=null){
   var feat=r.Route.Steps.Where(s=>!s.Now&&s.Node.Feat!=null&&s.From==0).FirstOrDefault();
   add(0,Lang.F("Ağaçta sıradaki: {0}","Próximo na árvore: {0}",next.Node.Name),Lang.F("Sv. {0}'te {1}/{2} rütbe olur.","No Nv. {0} chega a {1}/{2}.",next.Level,next.To,next.Node.Max)+(feat!=null?" "+Lang.F("{0} için şartı şimdiden biriktir: {1}","Comece já a façanha de {0}: {1}",feat.Node.Name,feat.Node.Feat):""));
  }
  // 6. Kalite atlatma ve Ornn
  var work=r.Gear.Where(p=>p!=null&&p.Item!=null&&p.Grade>=3&&p.Refine==10&&!p.Work&&p.Item.Work!=null).ToList();
  if(work.Count>0)add(1,Lang.L("Ornn şaheseri açılabilir","Obra-prima de Ornn disponível"),Lang.F("{0} A kalite ve +10 şartını sağlıyor. 10 Ornn közü ile {1} milyon altın ister.","{0} cumpre qualidade A e +10. Exige 10 brasas de Ornn e {1} milhões de ouro.",work[0].Item,new[]{10,20,40,80}[work[0].Grade-3]));
  var poor=r.Gear.Where(p=>p!=null&&p.Item!=null&&p.Grade>=0&&p.Grade<3).ToList();
  if(poor.Count>=3)add(0,Lang.L("Kaliteyi yükselt","Suba a qualidade"),Lang.F("{0} eşya A'nın altında. Aynı seviyede bir üst kalite, bir fazla yükseltmeden daha değerlidir (A+6, B+7'den iyidir). Yeni kaliteli eşya bulunca D/C/B'ye pahalı yükseltme yapma.","{0} itens estão abaixo de A. Uma qualidade acima vale mais que um refino a mais (A+6 supera B+7). Não gaste refino caro em D/C/B se achar um melhor.",poor.Count));
 }
 public static readonly Dictionary<string,string> Evolve=new Dictionary<string,string>{{"manamune","muramana"},{"cajado-do-arcanjo","abraco-de-seraph"},{"aproximacao-invernal","fimbulwinter"},{"tiara-sussurrante","diadema-de-cancoes"}};
 public static void Reset(){known.Clear();}
}
}
