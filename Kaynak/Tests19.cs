using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using FilePath=System.IO.Path;
namespace Companion {
// v1.8: yol tahmini, ikonlu yetenek ağacı ve kaldırılan sekmelerin kayıtları.
partial class Desk {
 static Piece[] Gear19(params string[] keys){return keys.Select(k=>k==null?null:new Piece{Item=Guide.Items[k],Grade=3}).ToArray();}
 static IEnumerable<T> All19<T>(DependencyObject o) where T:DependencyObject{var hit=o as T;if(hit!=null)yield return hit;foreach(var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>())foreach(var x in All19<T>(k))yield return x;}
 static Button Named19(DependencyObject o,string name){return All19<Button>(o).Single(b=>AutomationProperties.GetName(b)==name);}
 static void Press19(Button b){b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));}
 // Yerleşimden sonra kesilen yazılar.
 static string[] Cut19(DependencyObject o){
  return All19<TextBlock>(o).Where(t=>t.Text!=""&&t.ActualWidth>0).Select(t=>{
   var c=LayoutInformation.GetLayoutClip(t);if(c==null)return null;
   // Yuvarlama payı dışında kalan kesilme: yazının tamamı aynı genişlikte ölçülür.
   var full=new TextBlock{Text=t.Text,FontSize=t.FontSize,FontWeight=t.FontWeight,FontFamily=t.FontFamily,TextWrapping=t.TextWrapping};full.Measure(new Size(t.TextWrapping==TextWrapping.NoWrap?double.PositiveInfinity:c.Bounds.Width+1,double.PositiveInfinity));
   return full.DesiredSize.Height>c.Bounds.Height+1.5||full.DesiredSize.Width>c.Bounds.Width+1.5?t.Text+" ["+full.DesiredSize+" > "+c.Bounds.Size+"]":null;
  }).Where(x=>x!=null).ToArray();
 }

 static void Engine19(Action<bool,string> check,string folder){Art19(check);Guess19(check,folder);Board19(check);Kept19(check,folder);Engine20(check);}

 // 19 ağacın hepsinde düğüm ve ikon sayısı
 static void Art19(Action<bool,string> check){
  int icons=0,nodes=0;var none=new List<string>();var form=new[]{3,1,2,1,3,2,1,2,2};
  foreach(var c in Guide.Champs){
   var order=TreeArt.Order(c);nodes+=order.Count;
   if(order.Count!=52||order.Distinct().Count()!=52||c.Nodes.Except(order).Any())throw new Exception("tree order "+c.Name);
   for(int w=0;w<3;w++)if(!order.Where(n=>n.Way==w).GroupBy(n=>n.Row).Select(g=>g.Count()).SequenceEqual(form)||!order.Where(n=>n.Way==w).Select(n=>n.Row).SequenceEqual(order.Where(n=>n.Way==w).Select(n=>n.Row).OrderByDescending(r=>r)))throw new Exception("tree shape "+c.Name+" "+w);
   if(order.Count(n=>n.Way<0)!=1)throw new Exception("tree root "+c.Name);
   foreach(var n in order){
    var a=TreeArt.Icon(c.Key,n.Id,false);var d=TreeArt.Icon(c.Key,n.Id,true);if(a==null){none.Add(c.Key+" "+n.Id);continue;}
    if(a.PixelWidth!=a.PixelHeight||a.PixelWidth!=32&&a.PixelWidth!=42&&a.PixelWidth!=64||d.PixelWidth!=a.PixelWidth)throw new Exception("icon size "+c.Name+" "+n.Id);
    var p=new byte[a.PixelWidth*a.PixelHeight*4];a.CopyPixels(p,a.PixelWidth*4,0);int seen=0;for(int i=0;i<p.Length;i+=4)if(p[i+3]>0&&p[i]+p[i+1]+p[i+2]>30)seen++;if(seen<20)throw new Exception("icon empty "+c.Name+" "+n.Id);
    var q=new byte[p.Length];d.CopyPixels(q,a.PixelWidth*4,0);for(int i=0;i<q.Length;i+=4)if(q[i]!=q[i+1]||q[i]!=q[i+2]||q[i+3]!=p[i+3])throw new Exception("dim icon has colour "+c.Name+" "+n.Id);
    icons++;
   }
  }
  check(nodes==988&&TreeArt.Sheets>=86,"trees: 19 x 52 nodes in game order from "+TreeArt.Sheets+" pictures");
  check(icons+none.Count==988&&(none.Count==0||none.SequenceEqual(new[]{"twitch root"})),"trees: "+icons+" icons, only Twitch's root may fall back to a letter");
  check(Guide.Champs.All(c=>c.Nodes.All(n=>n.Max==(n.Row==0?10:new[]{0,6,6,3,5,3,3,5,3,2}[n.Row]))||c.Nodes.All(n=>n.Max>0)),"trees: every node has a rank limit");
  check(TreeArt.Icon("yok","x1",false)==null&&TreeArt.Order(new Champ{Key="yok",Nodes=new List<Talent>{new Talent{Id="root",Way=-1},new Talent{Id="x2",Way=0,Row=1},new Talent{Id="x1",Way=0,Row=1}}}).Select(n=>n.Id).SequenceEqual(new[]{"root","x1","x2"}),"trees: unknown champion has no icon and a stable order");
 }

 static void Guess19(Action<bool,string> check,string folder){
  var mirror=new List<string>();
  int strong=0,known=0;
  foreach(var c in Guide.Champs)for(int w=0;w<3;w++){
   var g=Advisor.Guess(c,Gear19(c.Ways[w].Set));if(g.Sure==Sure.Strong&&g.First==w)strong++;
   // Puan her eşya için elle yeniden sayılır.
   for(int k=0;k<3;k++){int sum=0;foreach(var key in c.Ways[w].Set.Distinct()){if(Array.IndexOf(c.Ways[k].Set,key)>=0)sum++;bool any=false;foreach(var n in c.Nodes)if(n.Way==k&&Array.IndexOf(n.Shine,key)>=0)any=true;if(any)sum++;}if(sum!=g.Points[k])throw new Exception("guess points "+c.Name+" "+w+" "+k);}
   known+=g.Known;
  }
  check(strong==57&&known==399,"guess: 57/57 official sets give their own way, strongly");
  // Berabere, yakın, orta ve üç yollu durumlar gerçek kataloğdan aranır.
  int tie=0,close=0,fair=0,three=0;var rnd=new Random(7);
  foreach(var c in Guide.Champs){
   var pool=c.Ways.SelectMany(w=>w.Set).Distinct().ToArray();
   for(int t=0;t<400;t++){
    var keys=pool.OrderBy(x=>rnd.Next()).Take(7).ToArray();var gear=Gear19(keys);var g=Advisor.Guess(c,gear);var p=g.Points.OrderByDescending(x=>x).ToArray();
    var want=p[0]<3||p[0]-p[2]<=1?Sure.None:p[0]-p[1]<=1?Sure.Between:p[0]-p[1]==2?Sure.Fair:Sure.Strong;
    if(g.Sure!=want)throw new Exception("guess strength "+c.Name+" "+string.Join(",",p));
    var flip=Advisor.Guess(c,gear.Reverse().Concat(gear));if(flip.Sure!=g.Sure||!flip.Points.SequenceEqual(g.Points)||flip.First!=g.First||flip.Second!=g.Second)throw new Exception("guess depends on order "+c.Name);
    if(t<60)mirror.Add("[\""+c.Key+"\",["+string.Join(",",gear.Select((x,i)=>"\""+(i%2==0&&x.Item.Work!=null?x.Item.Work.Tr+" S+10":x.Item.Name.Tr+(i%3==0?" A+7":""))+"\""))+"],"+(int)g.Sure+","+g.First+","+g.Second+",["+string.Join(",",g.Points)+"],"+g.Proofs.Sum(p2=>p2.Sum(q=>q.Nodes.Length))+"]");
    var ways=Advisor.Ways(c,t%4,gear);int lead=Advisor.Lead(g,ways);
    if(want==Sure.None){if(p[0]-p[2]<=1&&p[0]>=3)three++;if(g.First!=-1||lead!=ways[0].Index||g.Title!="Belirsiz")throw new Exception("guess none "+c.Name);}
    else if(want==Sure.Between){if(p[0]==p[1]){tie++;if(lead!=g.First&&lead!=g.Second)throw new Exception("tie lead");}else{close++;if(lead!=g.First)throw new Exception("close lead");}if(!g.Title.Contains(g.Way(g.First))||!g.Title.Contains(g.Way(g.Second))||!g.Title.EndsWith(" arasında"))throw new Exception("tie title "+g.Title);}
    else{if(lead!=g.First||g.Title!=g.Way(g.First))throw new Exception("guess lead");if(want==Sure.Fair)fair++;}
   }
  }
  File.WriteAllText(FilePath.Combine(folder,"yol-ref.js"),"var YOL=["+string.Join(",\n",mirror)+"];"); // Site aynı sonucu vermeli: work/site-test/test3.html
  check(tie>20&&close>100&&fair>100&&three>20,"guess: ties "+tie+", close "+close+", fair "+fair+", three-way "+three+" named honestly, in any item order");
  // Eşyası okunamayan oyuncu
  var zeri=Guide.Champ("Zeri");
  foreach(var gear in new[]{new Piece[7],new Piece[0],null,new[]{Piece.Parse("DEMO A"),Piece.Parse(""),Piece.Parse(null)}}){var g=Advisor.Guess(zeri,gear);if(g.Sure!=Sure.None||g.Known!=0||g.Proofs.Any(p=>p.Length>0))throw new Exception("guess without items");}
  check(true,"guess: unread items give no estimate");
  var ornn=Guide.Champs.SelectMany(c=>c.Ways.Select((w,i)=>new{c,i,w})).First(x=>x.w.Set.Any(k=>Guide.Items[k].Work!=null));
  var plain=ornn.w.Set.Select(k=>Piece.Parse(Guide.Items[k].Name.Tr+" A+5")).ToArray();var work=ornn.w.Set.Select(k=>Piece.Parse((Guide.Items[k].Work??Guide.Items[k].Name).Tr+" A+10")).ToArray();
  check(Advisor.Guess(ornn.c,plain).Points.SequenceEqual(Advisor.Guess(ornn.c,work).Points),"guess: masterwork name counts as the same item");
 }

 static void Board19(Action<bool,string> check){
  int boards=0;
  foreach(var c in Guide.Champs)for(int w=0;w<3;w++)foreach(int level in new[]{1,6,40,95,150,310,500}){
   var gear=Gear19(c.Ways[w].Set);var plan=Advisor.Route(c,0,gear,level,Advisor.Ways(c,0,gear),w);var marks=Marks(plan);
   var ids=new List<string>();foreach(var s in plan.Steps)if(!ids.Contains(s.Node.Id))ids.Add(s.Node.Id);
   if(!marks.OrderBy(k=>k.Value.Order).Select(k=>k.Key).SequenceEqual(ids)||!marks.Values.Select(k=>k.Order).OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,ids.Count)))throw new Exception("mark order "+c.Name);
   int paid=marks.Where(k=>k.Value.Now).Sum(k=>c.Node(k.Key).Price(k.Value.Rank));
   if(paid!=plan.Used||Enumerable.Range(-1,4).Sum(k=>WaySpent(plan,k))!=plan.Used)throw new Exception("mark points "+c.Name+" "+level+" "+paid+" "+plan.Used);
   if(marks.Values.Count(k=>k.Next)!=(plan.Steps.All(s=>s.Now)?0:1)||marks.Any(k=>k.Value.Rank>c.Node(k.Key).Max))throw new Exception("mark next "+c.Name);
   boards++;
  }
  check(boards==399,"board: order, ranks and spent points match the route in 399 cases");
  check(Rules.Points(95)==95&&Guide.Champ("Zeri").Nodes.Where(n=>n.Way==0&&n.Row==7).All(n=>n.Gate==100)&&Guide.Champ("Zeri").Node("root").Gate==0,"level 95 has 95 points and the next gate is 100, as on the game screen");
 }

 // Kaldırılan üç sekmenin verisi okunup geri yazılınca aynı kalır.
 static void Kept19(Action<bool,string> check,string folder){
  var now=new DateTime(2026,12,28,21,30,0);var old=new Book{SetsIntroduced=true,RankIntroduced=true,Hero=2};
  old.History.Add(new Snapshot{Hero=1,Level=71,Free=2,Power=1900,XP=5000,Source="Elle giriş",Note="DEMO",At=now});old.Hunts.Add(new Run{Hero=3,Zone=Rules.Zones[2],Minutes=60,X0=1,X1=1000000,G0=5,G1=9000,Cost=12,Kills=100,Source="Elle giriş",At=now});
  old.Plans[2].Level=95;old.Plans[2].Ranks[7]=3;old.Plans[2].Done[4]=true;old.Plans[2].Goal=2;
  for(int tab=0;tab<3;tab++){
   old.Tab=tab;string f=FilePath.Combine(folder,"DEMO-eski-"+tab+".xml");Disk.Write(f,old);string was=File.ReadAllText(f);
   var back=Book.Read(f);var w=new Desk(back,true);w.Render();w.ContentAsLayout();if(back.Tab!=7)throw new Exception("old tab "+tab);
   foreach(int t in TabOrder){back.Tab=t;w.Render();w.ContentAsLayout();}
   back.Tab=tab;Disk.Write(f,back);if(File.ReadAllText(f)!=was)throw new Exception("old records changed "+tab);
  }
  check(true,"old records: growth, hunt and plan data unchanged after opening and saving, old tabs open the Advisor");
 }

 static void Screens19(Action<bool,string> check,Desk w,Book book,string tag,string shots,Func<string,Reading> load){
  bool pt=tag=="pt";string estimate=pt?"ESTIMATIVA":"TAHMİN",wait=pt?"a seguir":"sırada";var now=DateTime.Now;
  // Her şampiyonda dört oyuncu: resmî set, karışık, tek yola uzak ve okunamayan.
  int trees=0,clicks=0;
  foreach(var c in Guide.Champs){
   Func<int,string,string[],RankRow> man=(rank,name,gear)=>new RankRow{Rank=rank,Player=name,Level=95+rank*9,Power=9000-rank,Seen=now,Gear=gear};
   var real=c.Ways[1].Set.Select(k=>Guide.Items[k].Name.Tr+" A+7").ToArray();var mix=c.Ways[0].Set.Take(3).Concat(c.Ways[2].Set.Skip(3)).Select(k=>Guide.Items[k].Name.Tr+" B").ToArray();
   var list=new List<RankRow>{man(1,"DEMO1",real),man(2,"DEMO2",mix),man(3,"DEMO3",new[]{"DEMO A","","","","","",""}),man(4,"DEMO4",c.Ways[2].Set.Select(k=>Guide.Items[k].Name.Tr).ToArray())};
   book.Tab=6;w.listMode=2;w.liveName=c.Name;w.lastRead=new Reading{Champion=c.Name,Time=now,Rows=list,Order=list.Select(r=>r.Player).ToList()};w.pathPlayer="";w.Render();w.ContentAsLayout();
   var said=Texts(w.page).ToList();var guesses=list.Select(r=>Advisor.Guess(c,Pieces(r.Gear))).ToList();
   if(guesses.Any(g=>!said.Contains(g.Title)||!said.Contains(g.Power)))throw new Exception("path list "+c.Name);
   // Danışman'daki Top 15 analizi aynı yolu söyler.
   for(int i=0;i<list.Count;i++){
    var r=list[i];var gear=Pieces(r.Gear);
    book.Tab=6;Press19(Named19(w.page,(pt?"Abrir árvore: ":"Ağacı aç: ")+r.Player));w.ContentAsLayout();var t=Texts(w.page).ToList();
    var ways=Advisor.Ways(c,w.rankFocus,gear);int lead=Advisor.Lead(guesses[i],ways);var plan=Advisor.Route(c,w.rankFocus,gear,r.Level,ways,lead);
    if(!t.Contains(estimate)||!t.Contains(guesses[i].Power)||!t.Any(x=>x.Contains("#"+r.Rank+"  "+r.Player))||plan.Steps.Where(s=>!s.Now).Take(1).Any(s=>s.From==0)&&!t.Contains(wait))throw new Exception("tree page "+c.Name+" "+r.Player);
    if(i!=2&&w.page.Children.OfType<DependencyObject>().SkipWhile(x=>!Texts(x).Any(y=>y.Contains("#"+r.Rank+"  "+r.Player))).SelectMany(Texts).Contains("◇"))throw new Exception("tree page icon "+c.Name);
    foreach(var p in guesses[i].Sure==Sure.None?new Proof[0]:guesses[i].Proofs[guesses[i].First].Where(p=>p.Nodes.Length>0))if(!t.Contains(p.Item.ToString())||!t.Contains(string.Join(", ",p.Nodes.Select(n=>n.Name.ToString()))))throw new Exception("proof "+c.Name+" "+p.Item);
    foreach(var s in plan.Steps.Where(s=>s.Now).GroupBy(s=>s.Node.Id))if(!t.Contains(s.Last().To+"/"+s.Last().Node.Max))throw new Exception("rank badge "+c.Name);
    var cut=Cut19(w.page);if(cut.Length>0)throw new Exception("cut text "+c.Name+": "+string.Join(" | ",cut));
    if(i==0){
     var knobs=All19<Button>(w.page).ToList();int hits=0;
     foreach(var n in c.Nodes){var b=knobs.Where(k=>{var name=AutomationProperties.GetName(k);return name==n.Name.ToString()||name.StartsWith(n.Name+", ");}).ToList();if(b.Count==0)throw new Exception("node button "+c.Name+" "+n.Id);foreach(var k in b){Press19(k);if(w.treeNode==c.Key+"|"+n.Id)hits++;}var card=Texts(w.page).ToList();if(!card.Contains(n.Text.ToString())||!card.Contains(pt?"Pontos sugeridos":"Önerilen puan")||!card.Any(x=>x==(pt?"Por que é sugerido":"Neden öneriliyor")||x==(pt?"Por que não é sugerido":"Neden önerilmiyor")))throw new Exception("node card "+c.Name+" "+n.Id);clicks++;}
     if(hits<52)throw new Exception("node select "+c.Name+" "+hits);w.treeNode="";
     if(c.Name=="Zeri"||c.Name=="Twitch")w.Shot(FilePath.Combine(shots,tag+"-oyuncu-"+c.Key+".png"));
     int other=(lead+1)%3;Press19(Named19(w.page,Lang.F("Yol: {0}","Caminho: {0}",c.Ways[other].Name)));if(w.pathWay!=other||!Texts(w.page).Any(x=>x.StartsWith(pt?"Você está vendo":"Tahmin edilen yol değil")))throw new Exception("other way "+c.Name);
     Press19(Named19(w.page,pt?"Voltar à estimativa":"Tahmine dön"));if(w.pathWay!=-1)throw new Exception("back to estimate "+c.Name);
    }
    else if(c.Name=="Zeri"||c.Name=="Yone")w.Shot(FilePath.Combine(shots,tag+"-oyuncu-"+c.Key+"-"+r.Rank+".png"));
    trees++;w.pathPlayer="";w.Render();
   }
   // Oyuncudan Danışman'a geçince aynı yol açılır.
   w.testReading=w.lastRead;w.pathPlayer="DEMO2";w.Render();Press19(Named19(w.page,pt?"Abrir os passos no Conselheiro":"Adımları Danışman’da aç"));w.ContentAsLayout();
   {var a=Texts(w.page).ToList();if(book.Tab!=7||w.coachTab!=2||!a.Contains(guesses[1].Power)||!a.Any(x=>x.Contains("#2 DEMO2")))throw new Exception("advisor tree "+c.Name);var cut=Cut19(w.page);if(cut.Length>0)throw new Exception("cut text advisor "+c.Name+": "+string.Join(" | ",cut));}
   w.coachTab=1;w.openPlayer="";w.Render();w.ContentAsLayout();{var a=Texts(w.page).ToList();if(guesses.Any(g=>!a.Any(x=>x.Contains(g.Title))))throw new Exception("advisor list differs "+c.Name);}
   w.treeFrom=-1;w.testReading=null;w.pathPlayer="";
  }
  check(trees==76&&clicks==988,"tree pages "+tag+": 19 champions, 4 players each, "+clicks+" nodes opened, same way on both screens, no cut text");
  // Ağacı eksik şampiyon
  book.Tab=6;w.listMode=2;w.liveName="Yeni Şampiyon";w.PathView(w.lastRead.Rows,null);check(Texts(w.page).Any(t=>t.Contains("Yeni Şampiyon")&&(t.Contains("ağaç bilgisi yok")||t.Contains("Sem dados"))),"champion without a tree is said openly "+tag);
  check(!HasTree(null)&&!HasTree(new Champ{Key="x",Nodes=new List<Talent>()})&&Guide.Champs.All(HasTree),"incomplete tree is recognised "+tag);
  w.liveName="Lulu";w.listMode=0;

  Support20(check,w,book,tag,shots);
  // Üst çubuk en dar pencerede de sığar.
  foreach(bool follow in new[]{false,true}){w.following=follow;w.Render();var el=(FrameworkElement)w.Content;el.Measure(new Size(917,480));el.Arrange(new Rect(0,0,917,480));el.UpdateLayout();var cut=Cut19(w.header);if(cut.Length>0)throw new Exception("header cut "+string.Join(" | ",cut));}
  w.following=false;w.Render();check(true,"header fits the narrowest window "+tag);
 }
}}
