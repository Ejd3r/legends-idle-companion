using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Markup;
using System.Windows.Automation;
using FilePath=System.IO.Path;
namespace Companion {
// Oyun ekranının sentetik karşılığı. Testler oyuna bağlanmaz.
sealed class FakeNode:INode {
 public string Name{get;private set;}public int Role{get;private set;}public bool Selected{get;private set;}readonly INode[] kids;
 public FakeNode(int role,string name,params INode[] kids){Role=role;Name=name;this.kids=kids;}
 public FakeNode On(){Selected=true;return this;}
 public IEnumerable<INode> Kids(){return kids;}
}
partial class Desk : Window {

 static void Verify(string folder){
  var log=new List<string>();
  Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);log.Add("OK  "+name);};
  string part=Environment.GetEnvironmentVariable("LI_PART")??"";
  if(part.StartsWith("yeni")){Verify17(check,folder,part);File.WriteAllLines(FilePath.Combine(folder,"check-ok.txt"),log);return;}
  check(Rules.Items.All(x=>Art(x.Name)!=null),"248 item images");
  check(iconData.Count==434&&iconData.Keys.All(x=>Art(x)!=null),"434 decoded icons");
  check(SetPage.Bundled().All(p=>p.Paths.All(s=>s.Items.All(i=>Art(i.Name)!=null))),"57 sets with icons");
  check(Art("DEMO")==null,"no guessed icon");
  check(RankRow.Base("DEMO SSS+10")=="DEMO"&&RankRow.Base("DEMO D")=="DEMO"&&RankRow.Base("DEMO")=="DEMO","quality suffix");
  var sample=new Reading();
  sample.Rows.Add(new RankRow{Gear=new[]{"DEMO A+7","DEMO B","DEMO2 C"}});
  sample.Rows.Add(new RankRow{Gear=new[]{"DEMO2 D+1","DEMO B","DEMO A"}});
  check(sample.Counts().Count()==2&&sample.Counts().All(k=>k.Value==2),"unique owners");
  check(sample.Rows[0].Signature()==sample.Rows[1].Signature(),"set independent of order");
  check(Rules.Trees.Count==4&&Rules.Trees.All(x=>x.Count==52&&x.Count(n=>n.Feat!="")==18),"208 nodes & 72 gates");
  check(Rules.Zones.Count==18&&Rules.Items.Count==248,"catalog");
  check(Num(Field("1.250,5"),"Türkçe")==1250.5&&Num(Field("1.000"),"Türkçe")==1000,"Turkish numbers");
  check(Rules.Points(1)==2&&Rules.Points(5)==6&&Rules.Points(6)==6&&Rules.Points(7)==7&&Rules.Points(800)==500,"levels");
  for(int h=0;h<4;h++){
   for(int g=0;g<3;g++){
    var p=new Plan{Goal=g,Level=500,Free=500};
    foreach(var n in Rules.Route(h,p)){
     for(int rank=1;rank<=n.Max;rank++){
      p.Ranks[n.Id]=rank;p.Free-=n.Cost(rank)-n.Cost(rank-1);
      if(n.Feat!=""&&rank==1){
       if(Rules.Check(h,p,true)==null)throw new Exception("feat");
       p.Done[n.Id]=true;
      }
      if(Rules.Check(h,p,true)!=null)throw new Exception("route "+n.Name);
     }
    }
    check(p.Free==190,"310p "+Rules.Heroes[h]+" "+Rules.Goals[g]);
    p.Ranks[(g==1?17:0)+(p.Ranks[(g==1?17:0)+8]==0?8:9)]=1;
    check(Rules.Check(h,p,false)!=null,"stance");
    var bad=new Plan{Level=500,Free=0};bad.Ranks[1]=6;bad.Ranks[20]=1;
    check(Rules.Check(h,bad,false)!=null,"separate branches");
   }
  }
  Verify14(check,folder);
  var r=new Run{Minutes=30,X0=100,X1=700,G0=100,G1=600,Cost=50,Kills=25};
  check(r.Xph==1200&&r.Gph==900,"rates");
  r.Cost=null;check(r.Gph==null&&r.Xph==1200,"missing");
  check(Rate(new[]{r,new Run{Minutes=90,X0=0,X1=1200}},a=>a.Experience)==900,"weighted rates");
  check(Math.Abs(Rules.Factor("Saldırı Gücü",5,7,150,150,150)-1.4883)<.00001,"quality");
  check(Math.Abs(Rules.Factor("Saldırı hızı %",5,7,150,150,150)-1.22)<.001,"sqrt");
  check(Rules.Factor("Zırh delme %",5,10,150,150,150)==1.21,"armor penetration");
  check(Math.Abs(Rules.Scale(500)-32.86)<.02&&Math.Abs(Rules.TierFactor(100,20)-.893)<.001,"scale");
  var b=new Book();b.History.Add(new Snapshot{Hero=0,Level=1,Source="DEMO",At=DateTime.Now});
  r.Source="DEMO";b.Hunts.Add(r);string target=FilePath.Combine(folder,"DEMO.xml");b.Save(target);b.Save(target);
  var copy=Book.Read(target);
  check(copy.History.Count==1&&copy.Hunts.Count==1&&copy.Plans.Length==4&&File.Exists(target+".bak"),"roundtrip");
  var w=new Desk(copy,true);
  check(w.catalog.Length==19&&w.catalog.Sum(p=>p.Paths.Length)==57,"19 champions 57 builds");
  foreach(var p in w.catalog){
   w.selected=Array.IndexOf(w.catalog,p);copy.Tab=5;
   for(int k=0;k<3;k++){
    w.route=k;w.Render();w.ContentAsLayout();
    check(w.page.Children.Count>0&&p.Paths[k].Items.Length==7,p.Name+" "+p.Paths[k].Title);
   }
   var invalid=new Offer{Key=p.Paths[0].Items[0].Key,Grade="A",Level=150,Plus=3,Price=0};
   var absent=Analysis.Compute(new Loadout[0],new[]{invalid},"A",150,3);
   check(absent.Cheapest.Count==0,"missing price rejected "+p.Name);
   check(absent.Profiles==0&&absent.Popular==null&&!absent.Value.HasValue,"no feed "+p.Name);
  }
  var original=w.catalog[1];original.Checked=DateTime.UtcNow;
  string cache=FilePath.Combine(folder,"DEMO-sets");
  original.Cache(cache);original.Cache(cache);
  check(SetPage.Bundled()[1].Cached(cache).Checked==original.Checked,"atomic cache");
  File.WriteAllText(FilePath.Combine(cache,original.Key+".tsv"),"DEMO");
  check(SetPage.Bundled()[1].Cached(cache).Checked==DateTime.MinValue,"invalid cache fallback");
  bool rejected=false;try{original.Parse("<html>DEMO</html>");}catch(InvalidDataException){rejected=true;}
  check(rejected,"invalid response fallback");
  var negative=new Run{Minutes=45,G0=100,G1=120,Cost=80};
  check(negative.Gph==-80&&negative.Xph==null,"negative net with missing XP");
  var changed=new Plan{Level=20,Free=9};changed.Ranks[0]=10;changed.Ranks[3]=1;
  check(Rules.Check(0,changed,true)!=null,"root excluded from threshold");
  changed.Ranks[3]=0;
  check(Rules.Check(0,changed,true)!=null,"unassigned point");
  check(Rules.Trees.All(tree=>tree.Where(x=>x.Row==9).All(x=>x.Cost(1)==40&&x.Cost(2)==100)),"apex cost");
  check(Rules.Items.All(item=>item.Stats.All(k=>Rules.Factor(k.Key,3,0,item.BaseLevel,item.BaseLevel,item.BaseLevel)==1)),"catalog identity");
  for(int h=0;h<4;h++)for(int t=0;t<7;t++){
   copy.Hero=h;copy.Tab=t;w.Render();w.ContentAsLayout();
   check(w.page.Children.Count>0,"layout "+h+"/"+t);
  }
  // Yeni ekranların dolu hâli
  w.liveName="Lulu";copy.Tab=6;copy.Hero=1;var lulu=w.catalog.First(p=>p.Name=="Lulu");
  w.lastRead=new Reading{Champion="Lulu",Time=DateTime.Now,Rows=Enumerable.Range(1,15).Select(i=>new RankRow{Rank=i,Player="DEMO"+i,Level=90+i,Power=4000-i,Gear=lulu.Paths[i%3].Items.Select(x=>x.Name+(i%2==0?" A+7":"")).ToArray()}).ToList()};
  w.own.Add(new OwnGear{Champion="Lulu",Time=DateTime.Now,Level=71,Gear=new[]{"Meltem A+5","Hepbuz"}});
  w.rival="DEMO2";
  for(int m=0;m<5;m++){w.listMode=m;w.rankSort=m%4;w.Render(true);w.ContentAsLayout();check(w.page.Children.Count>3,"top 15 view "+m);}
  w.prices.Notes.Add(new PriceNote{Key="k",Name="DEMO",Grade=3,Tier=50,Price=100,At=DateTime.Now});
  copy.Tab=3;w.Render();w.ContentAsLayout();check(w.page.Children.Count>4,"gear with own items and price notes");
  copy.History.Add(new Snapshot{Hero=1,Level=71,Source="DEMO",At=DateTime.Now});copy.Hunts.Add(new Run{Hero=1,Zone=Rules.Zones[3],Minutes=60,X0=0,X1=1000000,G0=0,G1=5000,Cost=0,At=DateTime.Now,Source="DEMO"});
  copy.Tab=2;w.Render();w.ContentAsLayout();check(w.page.Children.Count>4,"farm with forecast");
  if(part=="")Verify17(check,folder,"");
  File.WriteAllLines(FilePath.Combine(folder,"check-ok.txt"),log);
 }

 sealed class TrapNode:INode {
  public bool Opened;readonly string name;public TrapNode(string n){name=n;}
  public string Name{get{return name;}}public int Role{get{return 18;}}public bool Selected{get{return false;}}
  public IEnumerable<INode> Kids(){Opened=true;yield break;}
 }
#if !ARKADAS
 // Tarayıcıyı oyuna bağlanmadan sınayan küçük durum makinesi.
 sealed class PressNode:IPress {
  readonly INode n;readonly Action act;public PressNode(INode node,Action a){n=node;act=a;}
  public string Name{get{return n.Name;}}public int Role{get{return n.Role;}}public bool Selected{get{return n.Selected;}}public IEnumerable<INode> Kids(){return n.Kids();}public void Press(){act();}
 }
 // Belirli derinlikteki pencerenin içini ilk okumadan sonra boşaltır ya da okunurken hata verir.
 sealed class ShakeNode:INode {
  readonly INode n;readonly int depth;readonly Action fail;int times;
  public ShakeNode(INode n,int depth,Action fail){this.n=n;this.depth=depth;this.fail=fail;}
  public string Name{get{return n.Name;}}public int Role{get{return n.Role;}}public bool Selected{get{return n.Selected;}}
  List<INode> kept;
  public IEnumerable<INode> Kids(){
   if(depth==0&&fail!=null)fail();
   if(depth==0)return ++times>1?new INode[0]:n.Kids();
   if(kept==null)kept=n.Kids().Select(k=>(INode)new ShakeNode(k,depth-1,fail)).ToList();
   return kept;
  }
 }
 sealed class FakeGame {
  readonly string champ,mode;readonly string[] names=Enumerable.Range(1,20).Select(i=>"OYUNCU"+i).ToArray();
  public bool HallOpen,PowerTab;public string Filter="Zeri",Player;public int Bad;string shown="Zeri";int stale,badge,page;string card="Ahri";
  public FakeGame(string c,string m){champ=c;mode=m;HallOpen=m=="acik";}
  INode K(int role,string name,Action a,bool on=false){var f=F(role,name);if(on)f.On();return new PressNode(f,a);}
  INode Bait(string name){return K(43,name,()=>Bad++);}
  // "titrek": her ekran değişiminde üç okuma, gerçek oyunda görülen hatalarla bozulur. Bazı basışlar da ilk seferde boşa gider.
  int shake,slip;
  void Move(){if(mode=="titrek")shake=3;}
  public INode Open(){
   if(shake==3){shake--;return new ShakeNode(Tree(),0,()=>{throw new ArgumentException();});}
   if(shake==2){shake--;return new ShakeNode(Tree(),0,()=>{throw new NullReferenceException();});}
   if(shake==1){shake--;return new ShakeNode(Tree(),2,null);}
   return Tree();
  }
  INode Tree(){
   if(stale>0&&--stale==0)shown=Filter;
   var top=new List<INode>{F(20,"Eylem menüsü",Bait("Oyuncu pazarı"),K(43,"Sıralama",()=>HallOpen=true),Bait("Çanta"))};
   if(Player!=null){
    badge++;var cards=mode=="sayfa"&&page==0?new[]{"Ahri","Lux"}:Player=="OYUNCU5"&&mode=="kayip"?new[]{"Ahri"}:new[]{champ,"Zeri"};
    var win=new List<INode>{F(20,"",F(20,"Profil",F(41,"Profil")),K(43,"Geri",()=>{Player=null;card="Ahri";page=0;Move();}),K(43,"Kapat",()=>Bad++)),Heading(Player,opened%2==0),F(60,ScreenParser.Cards,cards.Select(c=>K(37,c+", Seviye 80",()=>{card=c;badge=0;Move();},c==card)).ToArray()),K(43,"Klan profili: DEMO",()=>Bad++),Bait("Arkadaş ekle"),Bait("Sohbet et")};
    if(mode=="sayfa"&&page==0)win.Add(K(43,"Sonraki şampiyonlar",()=>page=1));
    if(badge>1)win.Add(Card(card,"3.000",new[]{"Meltem","Melanet","Hepbuz","Vadiyaran","Habaset","Gölgealev","Sahir Pabuçları"}.Select(g=>badge>4?new[]{g,"A","+","7"}:new[]{g}).ToArray()));
    top.Add(F(18,"Profil",win.ToArray()));
   }else if(HallOpen){
    // "degisim": üçüncü profilden sonra bir oyuncu listeden düşer
    var list=(mode=="degisim"&&opened>2?names.Where(x=>x!="OYUNCU9"):names).ToArray();
    Func<string,INode> person=n=>F(20,"",F(20,"",K(43,"Profil: "+n,()=>{if(mode=="titrek"&&++slip%4==1)throw new System.Runtime.InteropServices.COMException();Player=n;opened++;badge=0;Move();}),F(41,shown)));
    var win=new List<INode>{F(60,"Sekmeler",K(37,"Hesap",()=>Bad++,!PowerTab),K(37,"Güç",()=>PowerTab=true,PowerTab)),K(43,"Kapat",()=>HallOpen=false)};
    if(PowerTab)win.Add(F(38,"Güç",F(20,"",K(45,"Zeri",()=>Bad++,Filter=="Zeri"),K(45,champ,()=>{Filter=champ;stale=3;},Filter==champ)),F(20,"Podyum",list.Take(3).Select(person).ToArray()),F(20,"Sıralama",list.Skip(3).Select(person).ToArray())));
    top.Add(F(18,"Onur salonu",win.ToArray()));
   }
   return F(15,"Legends Idle",F(20,"",top.ToArray()));
  }
  public int opened;
 }
#endif
 static FakeNode F(int role,string name,params INode[] kids){return new FakeNode(role,name,kids);}
 static FakeNode Hall(string champ,string[] names,string shown=null,bool power=true){
  Func<string,INode> person=n=>F(20,"",F(20,"",F(43,"Profil: "+n),F(41,shown??champ),F(41,"Seviye 90")));
  var radio=F(45,champ);radio.On();
  return F(15,"Legends Idle",F(20,"",F(18,"Onur salonu",F(60,"Sıralama",F(37,"Güç")),power?F(38,"Güç",F(20,"",F(45,"Zeri2"),radio),F(20,"Podyum",names.Take(3).Select(person).ToArray()),F(20,"Sıralama",names.Skip(3).Select(person).ToArray())):F(38,"Seviye"))));
 }
 // 29.12.2026'da açık oyundan okunan profil penceresinin yapısı. VIP oyuncuda adın önünde mühür resmi vardır.
 static FakeNode Heading(string player,bool vip){return vip?F(20,"VIP Mührü "+player,F(40,"VIP Mührü"),F(41,player)):F(20,player,F(41,player));}
 static FakeNode Card(string champ,string power,string[][] gear){
  Func<int,int,INode> row=(from,count)=>F(20,"",gear.Skip(from).Take(count).Select(g=>F(43,g[0],new INode[]{F(20,"")}.Concat(g.Skip(1).Select(t=>F(41,t))).ToArray())).ToArray());
  return F(38,champ,F(20,"",F(20,"",F(40,""),F(40,""))),F(20,"",F(41,"Güç"),F(41,""),F(20,"",F(41,power))),row(0,3),row(3,3),row(6,9));
 }
 static FakeNode Person(string player,string champ,int level,string power,string[][] gear,bool vip=false){
  return F(15,"Legends Idle",F(20,"",F(18,"Profil",F(20,"",F(20,"Profil",F(41,"Profil")),F(43,"Geri"),F(43,"Kapat")),Heading(player,vip),F(20,"",F(41,"Unvan")),F(43,"Klan profili: DEMO",F(41,"DEMO")),F(20,"",F(41,"#853")),
   Card(champ,power,gear),F(60,"Baktığın oyuncunun şampiyonları",F(37,"Yone, Seviye 12"),F(37,champ+", Seviye "+level+", odakta").On()),
   F(16,champ,F(20,champ,F(41,champ)),F(41,"Seviye "+level),F(43,"Tüm nitelikler")),F(20,"",F(20,"Seninle karşılaştırma",F(41,"3.017 Güç fazla"))))));
 }
 static void Verify14(Action<bool,string> check,string folder){
  Market.Load();
  // Okuyucu
  var champs=SetPage.Bundled().Select(p=>p.Name).ToArray();var names=Enumerable.Range(1,20).Select(i=>"DEMO"+i).ToArray();
  var v=ScreenParser.Read(Hall("Lulu",names),champs);
  check(v.Board!=null&&v.Board.Champion=="Lulu"&&v.Board.Order.SequenceEqual(names.Take(15)),"reader: top 15 order");
  check(champs.All(c=>ScreenParser.Read(Hall(c,names),champs).Board.Champion==c),"reader: all 19 champions");
  check(ScreenParser.Read(Hall("Lulu",names,"Ahri"),champs).Board==null,"reader: stale list rejected");
  check(ScreenParser.Read(Hall("DEMO",names),champs).Board==null,"reader: unknown filter rejected");
  check(ScreenParser.Read(Hall("Lulu",names,null,false),champs).Board==null,"reader: other tab ignored");
  check(ScreenParser.Read(F(15,"Legends Idle"),champs).Hint.Contains("Onur"),"reader: closed board hint");
  check(ScreenParser.Read(F(15,"Legends Idle"),champs).Step==0&&ScreenParser.Read(Hall("Lulu",names,null,false),champs).Step==1&&v.Step==2,"reader: guide steps");
  var gear=new[]{new[]{"Meltem","A+7"},new[]{"Melanet","B","+3"},new[]{"Hepbuz","◆","D+10"},new[]{"Kandöken'in Laneti"},new[]{"Vadiyaran","A","S"},new[]{"Rabadon'un Şapkası","SSS"},new[]{"Sahir Pabuçları","C+11"}};
  var pr=ScreenParser.Read(Person("DEMO4","Lulu",98,"4.468",gear),champs);
  check(pr.Profile!=null&&pr.ProfileChampion=="Lulu"&&pr.Profile.Level==98&&pr.Profile.Power==4468,"reader: profile level and power");
  check(pr.Profile.Gear.SequenceEqual(new[]{"Meltem A+7","Melanet B+3","Hepbuz D+10","Kandöken'in Laneti","Vadiyaran","Rabadon'un Şapkası SSS","Sahir Pabuçları C"}),"reader: ambiguous quality stays blank");
  check(pr.Profile.Player=="DEMO4"&&pr.ProfileOpen&&ScreenParser.Read(Person("DEMO 4","Lulu",98,"4.468",gear,true),champs).Profile.Player=="DEMO 4","reader: player name from the heading, with and without VIP seal");
  check(ScreenParser.Read(Person("","Lulu",98,"4.468",gear),champs).Profile==null,"reader: unnamed profile rejected");
  check(ScreenParser.Read(Person("DEMO4","Lulu",98,"4.468",gear.Take(6).ToArray()),champs).Profile==null,"reader: six items rejected");
  check(ScreenParser.Read(Person("DEMO4","Lulu",98,"—",gear),champs).Profile==null&&ScreenParser.Read(Person("DEMO4","Lulu",98,"12,5 B",gear),champs).Profile==null,"reader: missing or shortened power rejected");
  check(ScreenParser.Short("1,1 Mn")==1.1e6&&ScreenParser.Short("126,2 B")==126200&&ScreenParser.Short("+52.102")==52102&&ScreenParser.Short("-3.400")==-3400&&ScreenParser.Short("—")==null&&ScreenParser.Short("1.23")==null,"reader: Turkish short numbers");
  Func<string,string,string,INode> slot=(n,q,plus)=>F(20,"",F(40,n),plus==null?F(20,""):F(42,"",F(41,plus)),F(41,q));
  var hud=F(15,"Legends Idle",F(20,"",F(20,"",
   F(16,"Hunt Analyzer: Alacakurtlar · Mavi",F(42,"",F(41,"Alacakurtlar · Mavi"),F(41,"·"),F(41,"1 sa. 23 dk.")),F(41,"XP/sa."),F(20,"",F(41,"1,1 Mn")),F(41,"Altın/sa."),F(20,"",F(41,"126,2 B")),F(41,"Bakiye"),F(20,"",F(41,"-2.102"))),
   F(43,"Ejder Güç 2.594"),F(43,"Kabiliyet ağacı. Harcanacak 2 kabiliyet puanın var."),F(40,"115.931 / 757.743 XP"),F(43,"Profilini gör"),F(20,"",F(41,"71")),
   F(20,"Kuşanılmış eşyalar",slot("Meltem","A","5"),slot("Melanet","B",null),F(43,"Harita"),slot("Tezyürüyüş Çizmeleri","A",null)),
   F(20,"Takım",F(43,"Yone, seviye 45, Alacakurtlar · Mavi · avlanıyor"),F(43,"Lulu, seviye 71, Alacakurtlar · Mavi · avlanıyor")))));
  var o=ScreenParser.Own(hud);
  check(o.Champion=="Lulu"&&o.Level==71&&o.Free==2&&o.Power==2594,"own HUD: champion, level, points, power");
  check(o.Gear.SequenceEqual(new[]{"Meltem A","Melanet B","Tezyürüyüş Çizmeleri A"}),"own HUD: transient counter is not an upgrade");
  check(o.XpNow==115931&&o.XpNeed==Market.Need[71],"own HUD: XP bar matches official level table");
  var hunt=ScreenParser.Hunt(hud);
  check(hunt.Zone=="Alacakurtlar · Mavi"&&hunt.Minutes==83&&hunt.Xph==1.1e6&&hunt.Gph==126200&&hunt.Balance==-2102,"own hunt analyzer");
  check(Rules.Zones.SequenceEqual(Market.Zones.Select(z=>z.Name)),"zone names match");
  var shop=new TrapNode("Pazar");
  ScreenParser.Read(F(15,"Legends Idle",F(20,"",shop)),champs);ScreenParser.Own(F(15,"Legends Idle",F(20,"",shop)));ScreenParser.Hunt(F(15,"Legends Idle",F(20,"",shop)));
  check(!shop.Opened,"market window is never entered");
  // Yükseltme üç ayrı metin olarak gelebilir. Artısız sayı yine yükseltme değildir.
  check(ScreenParser.Suffix(new[]{"A","+","7"})==" A+7"&&ScreenParser.Suffix(new[]{"+","10","SS"})==" SS+10"&&ScreenParser.Suffix(new[]{"B+","6"})==" B+6"&&ScreenParser.Suffix(new[]{"A + 7"})==" A+7","upgrade split into separate texts");
  check(ScreenParser.Suffix(new[]{"A","5"})==" A"&&ScreenParser.Suffix(new[]{"+","7"})==""&&ScreenParser.Suffix(new[]{"A","+","11"})==" A"&&ScreenParser.Suffix(new[]{"A","+"})==" A","bare or invalid counter is still not an upgrade");
  // Site aktarımı
  var sb=new Book();sb.History.Add(new Snapshot{Hero=1,Level=71,Free=2,Power=2965,At=new DateTime(2026,12,28,20,0,0),Source="a\"b\\<",Note=null});sb.Hunts.Add(new Run{Hero=2,Zone="Alt Koridor",At=new DateTime(2026,12,28),Minutes=1.5,G0=10,G1=5});
  var js=SiteExport.Json(new DateTime(2026,12,28,21,0,0),new[]{new Reading{Champion="Lulu",Time=new DateTime(2026,12,28),Rows={new RankRow{Rank=1,Player="DEMO",Level=98,Power=4470,Gear=new[]{"Seraph'ın Şefkati A+7"}}}}},new OwnGear[0],sb);
  check(js.StartsWith("{\"at\":\"2026-12-28T21:00:00\",\"readings\":[{\"c\":\"Lulu\"")&&js.Contains("\"gear\":[\"Seraph'ın Şefkati A+7\"]")&&js.Contains("\"source\":\"a\\\"b\\\\\\u003c\",\"note\":null")&&js.Contains("\"min\":1.5,\"xp\":null,\"gold\":-5,\"cost\":null"),"site export json");
  bool nosite=false;try{SiteExport.Write(FilePath.Combine(FilePath.GetTempPath(),"yok-"+Guid.NewGuid()),"{}");}catch(FileNotFoundException){nosite=true;}check(nosite,"site export needs the site folder");
#if !ARKADAS
  // Tarayıcı
  foreach(var mode in new[]{"normal","acik","sayfa","kayip","degisim","titrek"}){
   var game=new FakeGame("Yone",mode);var got=new List<ScreenView>();
   var sc=new Scanner(game.Open,"Yone",champs,System.Threading.CancellationToken.None,got.Add,s=>{},1,mode=="titrek"?600:120);sc.Run();
   int want=mode=="kayip"||mode=="degisim"?14:15;
   check(sc.Read==want&&sc.Failed.Count==15-want&&got[0].Board.Champion=="Yone"&&got.Skip(1).All(x=>x.ProfileChampion=="Yone"&&x.Profile.Gear[0]=="Meltem A+7")&&got.Skip(1).Select(x=>x.Profile.Player).Distinct().Count()==want,"scan "+mode+": "+want+" profiles");
   check(game.Bad==0&&game.HallOpen==(mode=="acik")&&game.Player==null,"scan "+mode+": only allowed buttons, screen restored");
  }
  // Her basış yeni bir sayımdır: ikinci tarama da 15 profilin hepsini baştan okur ve hepsinin tarihini yeniler.
  var again=new FakeGame("Yone","normal");Reading kept=null;
  for(int press=1;press<=2;press++){
   var time=new DateTime(2026,12,29,12,press,0);var count=new Follower(c=>kept,r=>kept=r);string note;var order=new List<string>();int start=again.opened;bool zero=false;
   new Scanner(again.Open,"Yone",champs,System.Threading.CancellationToken.None,x=>{count.Feed(x,time,out note);count.Feed(x,time,out note);if(x.Board!=null)zero=count.Done()==0;if(x.Profile!=null)order.Add(x.Profile.Player);},s=>{},1,120).Run();
   check(zero&&count.Done()==15&&count.Added==15&&again.opened-start==15&&order.SequenceEqual(kept.Order)&&kept.Rows.Count==15&&kept.Rows.All(x=>x.Seen==time),"scan press "+press+": all 15 counted again from zero");
  }
  var cut=new System.Threading.CancellationTokenSource();var half=new FakeGame("Yone","normal");int seen=0;bool stopped=false;
  try{new Scanner(half.Open,"Yone",champs,cut.Token,x=>{if(++seen==4)cut.Cancel();},s=>{},1,120).Run();}catch(OperationCanceledException){stopped=true;}
  check(stopped&&seen==4,"scan stops at once");
  bool refused=false;try{new Scanner(()=>F(15,"Legends Idle"),"Yone",champs,System.Threading.CancellationToken.None,x=>{},s=>{},1,30).Run();}catch(TimeoutException){refused=true;}
  check(refused,"scan fails cleanly without menu");
  check(!new[]{"Satın al","Teklif ver","Oyuncu pazarı","Sat","İlan ver","Gönder","Yeniden doğ"}.Any(x=>Scanner.Allowed(43,x,"Yone"))&&!Scanner.Allowed(45,"Zeri","Yone")&&!Scanner.Allowed(37,"Seviye","Yone"),"scan allow list");
#endif
  // Set farkı
  var ms=new List<string>();var one=Meta.Total(new[]{"Ebedi Kılıç S+5","DEMO"},150,ms);
  check(one["Saldırı Gücü"]==193&&ms.Single()=="DEMO"&&Meta.Shared(new[]{"a A+7","b"},new[]{"b S","a","c"})==2&&Meta.EvenLevel(71,new[]{"Ebedi Kılıç"})==150,"set totals at equal terms");
  // Takip
  var disk=new Dictionary<string,Reading>();var t0=new DateTime(2026,12,28,12,0,0);string st;
  disk["Lulu"]=new Reading{Champion="Lulu",Time=t0.AddDays(-2),Rows={new RankRow{Rank=1,Player="DEMO2",Level=9,Power=9,Gear=new string[7]},new RankRow{Rank=2,Player="GITTI",Level=9,Power=9,Gear=new string[7]}}};
  int saves=0;var f=new Follower(c=>disk.ContainsKey(c)?disk[c]:null,r=>{disk[r.Champion]=r;saves++;});
  check(!f.Feed(pr,t0,out st)&&!f.Feed(pr,t0,out st)&&saves==0,"follow: profile without board not saved");
  check(!f.Feed(v,t0,out st)&&saves==0,"follow: single sighting not saved");
  check(f.Feed(v,t0,out st)&&disk["Lulu"].Order.Count==15,"follow: steady board accepted");
  check(disk["Lulu"].Rows.Count==1&&disk["Lulu"].Rows[0].Rank==2&&disk["Lulu"].Rows[0].Seen==t0.AddDays(-2),"follow: old row keeps its date and new rank");
  f.Feed(pr,t0,out st);check(f.Feed(pr,t0,out st)&&f.Done()==1&&disk["Lulu"].Rows.Count==2&&disk["Lulu"].Rows[1].Rank==4,"follow: opened profile saved with rank");
  int before=saves;f.Feed(pr,t0,out st);f.Feed(pr,t0,out st);check(saves==before,"follow: unchanged profile not rewritten");
  var stranger=ScreenParser.Read(Person("YABANCI","Lulu",98,"4.468",gear),champs);f.Feed(stranger,t0,out st);f.Feed(stranger,t0,out st);
  check(saves==before&&st.Contains("listesinde yok"),"follow: player outside list ignored");
  var other=ScreenParser.Read(Person("DEMO5","Yone",50,"1.000",gear),champs);f.Feed(other,t0,out st);f.Feed(other,t0,out st);
  check(saves==before&&st.Contains("Lulu kartını"),"follow: wrong champion card ignored");
  check(f.Next()=="DEMO1","follow: next profile");
  var fail=new Follower(c=>null,r=>{throw new IOException("DEMO");});fail.Feed(v,t0,out st);fail.Feed(v,t0,out st);fail.Feed(pr,t0,out st);
  bool threw=false;try{fail.Feed(pr,t0,out st);}catch(IOException){threw=true;}check(threw&&fail.Done()==0,"follow: failed write is not counted");
  // Eski v1.3 kaydı
  string legacy=FilePath.Combine(folder,"eski.xml");
  File.WriteAllText(legacy,"<?xml version=\"1.0\"?><Reading><Champion>Lulu</Champion><Time>2026-12-28T19:55:14+03:00</Time><Rows><RankRow><Rank>1</Rank><Level>98</Level><Power>4468</Power><Player>DEMO</Player><Gear>"+string.Concat(Enumerable.Range(1,7).Select(i=>"<string>E"+i+" A+7</string>"))+"</Gear></RankRow></Rows></Reading>");
  var past=ReadRanks(legacy,"Lulu");check(past!=null&&past.Rows[0].Seen==null&&past.Order.Count==0&&past.Rows[0].Gear.Length==7,"v1.3 reading opens");
  Disk.Write(legacy,disk["Lulu"]);check(ReadRanks(legacy,"Lulu").Order.Count==15&&File.Exists(legacy+".bak"),"new reading roundtrip with backup");
  // İstatistik
  Func<int,string,RankRow> R=(n,g)=>new RankRow{Rank=n,Player="P"+n,Level=n*10,Power=n*100,Gear=g.Split(',')};
  var rows=new List<RankRow>{R(1,"a A+7,b,c,d,e,f,boot1"),R(2,"a B+5,b,c,x,y,z,boot1"),R(3,"a A,b,q,w,r,t,boot2"),R(4,"b,a,c,d,k,l,boot2 S")};
  var use=Meta.Usage(rows);var ua=use.First(x=>x.Name=="a");
  check(ua.Count==4&&ua.Share==100&&ua.TopGrade=="A"&&ua.Refine==6&&ua.Graded==3,"usage share, grade, refine");
  check(use.Where(x=>x.Boots).Select(x=>x.Name).OrderBy(x=>x).SequenceEqual(new[]{"boot1","boot2"}),"boots separated");
  var c2=Meta.Cores(rows,2);check(c2[0].Count==4&&string.Join("",c2[0].Items)=="ab"&&c2.All(c=>c.Count>1&&!c.Items.Any(i=>i.StartsWith("boot"))),"core pairs");
  check(Meta.Cores(rows,3)[0].Count==3&&string.Join("",Meta.Cores(rows,3)[0].Items)=="abc"&&Meta.Cores(rows,4).Single().Count==2,"core triples and quads");
  check(Meta.Median(new[]{5,1,3})==3&&Meta.Median(new[]{4,1,3,2})==2.5,"median");
  foreach(var page in SetPage.Bundled())check(page.Paths.All(p=>{string got=Meta.Path(new RankRow{Gear=p.Items.Select(i=>i.Name).ToArray()},page);return got==null||got==p.Title;}),"path tendency "+page.Name);
  check(Meta.Path(rows[0],SetPage.Bundled()[0])==null,"path unknown without overlap");
  // Resmî fiyat, XP ve bölge tabloları
  bool official;var blade=Market.Vendor["gume-do-infinito"];
  check(Rules.Items.All(i=>Market.Vendor.ContainsKey(i.Key)&&Market.Vendor[i.Key].Tier==i.BaseLevel&&Market.Vendor[i.Key].Name==i.Name),"vendor price for all 248 items");
  check(blade.Get(3,150,out official)==47917&&official&&blade.Get(6,150,out official)==766667&&official&&blade.Get(3,500,out official)==208333&&official,"official vendor prices");
  check(blade.Get(4,500,out official)==499999&&!official&&blade.Get(3,20,out official)==null,"derived price flagged, missing tier empty");
  check(Market.Need.Count==500&&Enumerable.Range(1,499).All(l=>Market.Total[l]+Market.Need[l]==Market.Total[l+1]),"500 level XP table consistent");
  check(Market.XpTo(72,new Snapshot{Level=71,XP=Market.Total[71]+115931})==757743-115931&&Market.XpTo(72,new Snapshot{Level=71})==757743&&Market.XpTo(72,new Snapshot{Level=71,XP=5})==757743,"XP to next level");
  check(Math.Abs(Market.XpKept(105,Market.Zones[3])-.8)<1e-9&&Math.Abs(Market.XpKept(400,Market.Zones[3])-.1)<1e-9&&Market.XpKept(60,Market.Zones[3])==1,"XP falloff");
  check(Market.AfterFee(101)==95&&Market.AfterFee(1000)==950,"5% fee rounded up");
  check(Trust(1,500)=="Zayıf"&&Trust(2,30)=="Orta"&&Trust(3,90)=="Güçlü","farm confidence");
  string pf=FilePath.Combine(folder,"DEMO-fiyat.xml");var pb=new PriceBook();
  pb.Notes.Add(new PriceNote{Key="k",Grade=3,Tier=50,Refine=2,Price=100,At=t0});pb.Notes.Add(new PriceNote{Key="k",Grade=3,Tier=50,Refine=2,Price=120,At=t0.AddDays(1)});pb.Save(pf);pb.Save(pf);
  var back=PriceBook.Read(pf);check(back.Latest("k",3,50,2).Price==120&&back.Latest("k",3,50,3)==null&&back.Latest("k",4,50,2)==null,"price notes match exact variant");
  // Formülün wiki'nin yayımladığı bütün kademe ve kalite hücreleriyle karşılaştırılması
  string table=FilePath.Combine(folder,"resmi-tablo.tsv");
  if(File.Exists(table)){
   int cells=0,exact=0;double worst=0;string who="";
   foreach(var line in File.ReadAllLines(table)){
    var a=line.Split('\t');var g=Rules.Items.First(i=>i.Key==a[0]);bool byGrade=a[2][0]=='G';
    int tier=byGrade?g.BaseLevel:int.Parse(a[2]),grade=byGrade?int.Parse(a[2].Substring(1)):3;
    double want=double.Parse(a[3],CultureInfo.InvariantCulture),round=double.Parse(a[4],CultureInfo.InvariantCulture),got=g.Stats[a[1]]*Rules.Factor(a[1],grade,0,tier,tier,g.BaseLevel);
    double off=Math.Max(0,Math.Abs(got-want)-round)/Math.Max(1,want);cells++;if(off<.01)exact++;if(off>worst){worst=off;who=line;}
   }
   check(exact>=.99*cells,"formula vs official tables: "+exact+"/"+cells+" cells within 1%, worst "+(100*worst).ToString("0.0")+"% "+who.Replace('\t',' '));
  }
 }
 void ContentAsLayout(){
  var el=(FrameworkElement)Content;el.Measure(new Size(1070,800));el.Arrange(new Rect(0,0,1070,800));el.UpdateLayout();
 }

}}
