using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Runtime.InteropServices;
using FilePath=System.IO.Path;
namespace Companion {
partial class Desk : Window {
 System.Threading.CancellationTokenSource stopFollow;
 Follower follower;
 string liveName="",notice="";
 bool following;
 int listMode,coreSize=3,rankSort;
 bool scanning;string rival="";
 static string RankDir{get{return FilePath.Combine(FilePath.GetDirectoryName(file),"Ilk15");}}
 static string OwnFile{get{return FilePath.Combine(FilePath.GetDirectoryName(file),"ekipman.xml");}}
 static string ScanFile(string name){return FilePath.Combine(RankDir,SetPage.Bundled().First(p=>p.Name==name).Key+".xml");}
 Reading lastRead;
 List<OwnGear> own=new List<OwnGear>();
 static void StoreReading(Reading data){
  var path=ScanFile(data.Champion);
  // Günün ilk değişikliğinden önceki kayıt arşivde kalır.
  if(File.Exists(path)){
   var at=File.GetLastWriteTime(path);var dir=FilePath.Combine(RankDir,"Arsiv");
   var keep=FilePath.Combine(dir,FilePath.GetFileNameWithoutExtension(path)+"-"+at.ToString("yyyyMMdd")+".xml");
   if(!File.Exists(keep)){Directory.CreateDirectory(dir);File.Copy(path,keep);}
  }
  Disk.Write(path,data);
 }
 static Reading LoadReading(string name){
  try{return ReadRanks(ScanFile(name),name);}catch(Exception){return null;}
 }
 static Reading ReadRanks(string path,string name){
  if(!File.Exists(path))return null;
  using(var r=System.Xml.XmlReader.Create(path,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null})){
   var data=(Reading)new System.Xml.Serialization.XmlSerializer(typeof(Reading)).Deserialize(r);
   return data.Champion==name&&data.Rows.Count<=15&&data.Rows.All(x=>x.Gear!=null&&x.Gear.Length==7)?data:null;
  }
 }
 TextBlock liveStatus,followBadge;
 readonly TextBlock[] steps=new TextBlock[3];int liveStep;
 static readonly string[] StepText={"Oyunda R ile Onur salonunu aç","Güç sekmesine geç, şampiyonu seç","Oyuncu profillerini tek tek aç"};
 void ShowSteps(){
  for(int i=0;i<3;i++)if(steps[i]!=null){steps[i].Text=(i<liveStep?"✓  ":(i+1)+"  ")+Lang.Of(StepText[i]);steps[i].Foreground=B(i<liveStep?Mint:i==liveStep?Gold:Sub);}
 }
 void ScanStatus(string text){
  notice=text;
  if(Tab==6&&liveStatus!=null)liveStatus.Text=Lang.Of(text);
 }
 // Salt okuma döngüsü. Oyuna hiçbir girdi göndermez, yalnız senin açtığın ekrana bakar.
 async void Follow(){
  if(following||testing)return;
  following=true;stopFollow=new System.Threading.CancellationTokenSource();var token=stopFollow.Token;
  follower=new Follower(LoadReading,StoreReading);var names=catalog.Select(c=>c.Name).ToArray();
  liveStep=0;notice="Oyunda Onur salonunu aç (R).";Render();
  while(!token.IsCancellationRequested){
   string text;bool changed=false;
   try{
    var view=await System.Threading.Tasks.Task.Run(()=>ScreenParser.Read(GameScreen.Open(),names));
    if(token.IsCancellationRequested)break;
    changed=follower.Feed(view,DateTime.Now,out text);
    if(liveStep!=view.Step){liveStep=view.Step;if(Tab==6)ShowSteps();}
   }catch(InvalidOperationException ex){text=ex.Message;}
   catch(IOException ex){text="Kayıt yazılamadı. "+ex.Message;}
   catch(UnauthorizedAccessException ex){text="Kayıt yazılamadı. "+ex.Message;}
   catch(Exception ex){text=NodeTools.Moving(ex)?"Ekran yenileniyor…":"Ekran okunamadı. "+ex.Message;}
   if(changed||(follower.Champion!=null&&follower.Champion!=liveName)){
    liveName=follower.Champion;lastRead=follower.Current;notice=text;
    if(Tab==6)Render(true);
   }else ScanStatus(text);
   try{await System.Threading.Tasks.Task.Delay(300,token);}catch(OperationCanceledException){break;}
  }
  following=false;stopFollow.Dispose();stopFollow=null;
  notice="Takip kapalı   ·   "+follower.Added+" profil güncellendi";
  if(IsVisible)Render(true);
 }
#if !ARKADAS
 // Kullanıcı başlatır. Yalnız Scan.cs'teki izin listesindeki menülere basar.
 async void AutoScan(){
  if(following||testing)return;
  following=scanning=true;stopFollow=new System.Threading.CancellationTokenSource();
  follower=new Follower(LoadReading,StoreReading);var names=catalog.Select(c=>c.Name).ToArray();var timer=System.Diagnostics.Stopwatch.StartNew();
  notice="Bağlanıyor…";Render();
  Action<ScreenView> found=v=>Dispatcher.Invoke(new Action(()=>{
   string s;follower.Feed(v,DateTime.Now,out s);follower.Feed(v,DateTime.Now,out s);
   lastRead=follower.Current;if(Tab==6)Render(true);
  }));
  var scan=new Scanner(GameScreen.Open,liveName,names,stopFollow.Token,found,s=>Dispatcher.BeginInvoke(new Action(()=>{if(scanning)ScanStatus(s);})));
  string problem=null;
  try{await System.Threading.Tasks.Task.Run(()=>scan.Run());}
  catch(OperationCanceledException){problem="Tarama durduruldu";}
  catch(Exception ex){problem=ex.Message;}
  following=scanning=false;stopFollow.Dispose();stopFollow=null;
  notice=(problem??(scan.Failed.Count==0?"Tamamlandı":"Bazı profiller okunamadı"))+"   ·   "+scan.Read+" profil   ·   "+timer.Elapsed.TotalSeconds.ToString("0.0")+" sn"+(scan.Failed.Count>0?"   ·   Okunamayan: "+string.Join(", ",scan.Failed):"");
  if(IsVisible)Render(true);
 }
#endif
 // Kendi HUD'undan tek seferlik okuma. Sonuç forma yazılır, kaydetmek sana kalır.
 bool reading;
 async void FromScreen<X>(Func<INode,X> read,Action<X> use) where X:class {
  if(reading)return;
  reading=true;System.Windows.Input.Mouse.OverrideCursor=System.Windows.Input.Cursors.Wait;
  try{
   var got=await System.Threading.Tasks.Task.Run(()=>{
    for(int i=0;;i++)try{return read(GameScreen.Open());}catch(Exception ex){if(!NodeTools.Moving(ex))throw;if(i==3)throw new Exception("Oyun ekranı okunamadı. Tekrar dene.");System.Threading.Thread.Sleep(200);}
   });
   Ready();use(got);
  }catch(Exception ex){Ready();MessageBox.Show(ex.Message,"Legends Idle Companion",MessageBoxButton.OK,MessageBoxImage.Information);}
 }
 void Ready(){reading=false;System.Windows.Input.Mouse.OverrideCursor=null;}
 void SameHero(string found){
  if(found!=null&&found!=Rules.Heroes[H])throw new Exception("Oyunda "+found+" açık, uygulamada "+Rules.Heroes[H]+" seçili. Aynı şampiyonu seç.");
 }
 void ReadOwn(string expected,Action<OwnGear> done){
  FromScreen(ScreenParser.Own,o=>{
   if(o.Gear==null||o.Gear.Length==0)throw new Exception("Kuşanılmış eşyalar ekranda bulunamadı. Oyunda av ekranı görünür olmalı.");
   if(o.Champion==null&&MessageBox.Show("Ekrandaki şampiyonun adı doğrulanamadı. Bu ekipman "+expected+" için mi?","Ekipman",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   if(o.Champion!=null&&o.Champion!=expected)throw new Exception("Oyunda "+o.Champion+" açık, uygulamada "+expected+" seçili. Aynı şampiyonu seç.");
   var g=new OwnGear{Champion=expected,Time=DateTime.Now,Level=o.Level,Gear=o.Gear};
   var next=own.Where(x=>x.Champion!=expected).Concat(new[]{g}).ToList();
   if(!testing)Disk.Write(OwnFile,next);
   own=next;done(g);
  });
 }
 static string Age(DateTime at){
  var t=DateTime.Now-at;
  return t.TotalMinutes<2?"az önce":t.TotalHours<1?(int)t.TotalMinutes+" dk önce":t.TotalDays<1?(int)t.TotalHours+" sa önce":(int)t.TotalDays+" gün önce";
 }
 static FrameworkElement Bar(double percent,string color,int height=8){
  percent=Math.Max(0,Math.Min(100,percent));
  var g=new Grid{Height=height,VerticalAlignment=VerticalAlignment.Center};
  g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(percent,GridUnitType.Star)});
  g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100-percent,GridUnitType.Star)});
  var back=new Border{Background=B("#0E1624"),CornerRadius=new CornerRadius(height/2.0)};Grid.SetColumnSpan(back,2);g.Children.Add(back);
  g.Children.Add(new Border{Background=B(color),CornerRadius=new CornerRadius(height/2.0)});
  return g;
 }
 // Verinin nereden geldiğini her yerde aynı renkle gösterir.
 static Border Badge(string kind){
  string c=kind=="GERÇEK"?Mint:kind=="RESMÎ"?Blue:kind=="TAHMİN"?Gold:"#D0AEFF";
  return new Border{Child=T(kind,11,c,true),BorderBrush=B(c),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(6,1,6,1),Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
 }
 static StackPanel Tagged(string kind,string text){return Row(Badge(kind),T(text,13,Sub));}
 static string Ranks(IEnumerable<int> ranks){return string.Join("  ",ranks.Select(r=>"#"+r));}
 static UniformGrid Segments(string[] names,int current,Action<int> pick){
  var nav=new UniformGrid{Rows=1};
  for(int j=0;j<names.Length;j++){int k=j;var b=Btn(names[j],()=>pick(k),j==current);b.Margin=new Thickness(0,0,j==names.Length-1?0:6,0);b.Padding=new Thickness(6,8,6,8);nav.Children.Add(b);}
  return nav;
 }
#if ARKADAS
 const string LiveHelp="İlk 15’i okut’a bas, sonra oyunda oyuncuların profillerini aç.",LiveNote="Profilleri sen açarsın, uygulama okuyup kaydeder. Oyunda hiçbir yere tıklamaz. Pazar okunmaz.";
#else
 const string LiveHelp="Şampiyonu seç ve İlk 15’i tara’ya bas. Oyun penceresi açık olmalı.",LiveNote="Otomatik tarama oyunda tıklar ve geliştirici onayı bekliyor. Elle takip oyunda tıklamaz. Pazar okunmaz.";
#endif
 void Live(){
  if(liveName=="")liveName=Rules.Heroes[H];
  if(lastRead==null||lastRead.Champion!=liveName)lastRead=testing?null:following&&follower.Champion==liveName?follower.Current:LoadReading(liveName);
  var select=Pick(catalog.Select(p=>p.Name).ToArray(),Array.FindIndex(catalog,p=>p.Name==liveName));
  select.Width=185;select.IsEnabled=!following;
  select.SelectionChanged+=(s,e)=>{if(select.SelectedIndex<0||following)return;liveName=catalog[select.SelectedIndex].Name;lastRead=null;notice="";Render();};
  var acts=Row(select,Gap());
  if(following)acts.Children.Add(Btn(scanning?"Taramayı durdur":"Takibi durdur",()=>stopFollow.Cancel()));
#if ARKADAS
  else acts.Children.Add(Btn("İlk 15’i okut",Follow,true));
#else
  else{acts.Children.Add(Btn("Elle takip",Follow));acts.Children.Add(Gap(8));acts.Children.Add(Btn("İlk 15’i tara",AutoScan,true));}
#endif
  TitleRow("İlk 15   /   "+liveName,"Güç sıralaması, ekipman ve seninle karşılaştırma",acts);
  liveStatus=T(notice==""?LiveHelp:notice,14,following?Gold:Ink,true);
  var guide=new UniformGrid{Rows=1,Margin=new Thickness(0,10,0,8)};
  for(int i=0;i<3;i++){steps[i]=T("",13,Sub,true);guide.Children.Add(new Border{Child=steps[i],Background=B(Bg),CornerRadius=new CornerRadius(7),Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,0,i==2?0:8,0)});}
  if(!following)liveStep=0;ShowSteps();
  var about=T(scanning?"Yalnız sıralama ve profil menüleri açılıyor. Bitene kadar oyun menülerini kullanma.":following?"Elle takipte uygulama oyunda hiçbir yere tıklamaz.":LiveNote,12,Sub);about.Margin=new Thickness(0,following&&!scanning?0:6,0,0);
  page.Children.Add(Box(following&&!scanning?V(liveStatus,guide,about):V(liveStatus,about),12,"#142939",12,"#265062"));
  var order=lastRead==null?new List<string>():lastRead.Order;
  if(following&&lastRead!=null&&order.Count>0){
   var chips=new WrapPanel();
   for(int i=0;i<order.Count;i++){
    bool ok=follower.Fresh(order[i]);bool old=lastRead.Rows.Any(r=>r.Player==order[i]);
    chips.Children.Add(new Border{Child=Raw((ok?"✓ ":"")+"#"+(i+1)+" "+order[i],12,ok?Mint:old?Sub:Gold,ok),Background=B(ok?"#153337":Bg),BorderBrush=B(ok?"#295551":Edge),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(7),Padding=new Thickness(8,4,8,4),Margin=new Thickness(0,0,6,6)});
   }
   page.Children.Add(Box(V(Cols("150 *",T(follower.Done()+" / "+order.Count+" güncel",14,Ink,true),Bar(100.0*follower.Done()/order.Count,Mint)),Gap(8),chips),12));
  }
  if(lastRead==null||lastRead.Rows.Count==0){
   page.Children.Add(Box(V(Section(liveName+" için kayıtlı profil yok"),Hint("Okunan her profil hemen kaydedilir. Yarıda kesilse de okunanlar kalır."),Hint("Bu arada resmî önerilere Wiki setleri sekmesinden bakabilirsin."))));
   return;
  }
  var rows=lastRead.Rows.OrderBy(x=>x.Rank).ToList();var usage=Meta.Usage(rows);var wiki=catalog.First(c=>c.Name==liveName);
  Summary(rows,usage);
  string[] modes={"Eşya kullanımı","Ortak dizilimler","Yol eğilimi",rows.Count+"’li karşılaştırma","Benim setim"};
  page.Children.Add(Segments(modes,listMode,k=>{listMode=k;Render(true);}));page.Children.Add(Gap());
  switch(listMode){case 0:UsageView(rows,usage);break;case 1:CoreView(rows);break;case 2:PathView(rows,wiki);break;case 3:ProfileView(rows,wiki);break;case 4:OwnView(rows,usage);break;}
 }
 void Summary(List<RankRow> rows,List<ItemUse> usage){
  DateTime oldest=rows.Min(r=>r.Seen??lastRead.Time),newest=rows.Max(r=>r.Seen??lastRead.Time);
  var build=new UniformGrid{Rows=1};
  foreach(var u in usage.Where(x=>!x.Boots).Take(6).Concat(usage.Where(x=>x.Boots).Take(1))){
   var pic=Picture(u.Name,40);pic.HorizontalAlignment=HorizontalAlignment.Center;
   var name=T(u.Name,12,Ink,true);name.TextAlignment=TextAlignment.Center;name.Height=34;var pct=T("%"+u.Share.ToString("0"),14,u.Share>=50?Mint:u.Share>=30?Blue:Sub,true);pct.TextAlignment=TextAlignment.Center;
   var cell=V(pic,Gap(5),name,pct);cell.ToolTip=Lang.Of(u.Name+"   "+u.Count+" / "+u.Total+" oyuncu");cell.Margin=new Thickness(3,0,3,0);build.Children.Add(cell);
  }
  var info=V(T("Medyan seviye",12,Sub),T(N(Meta.Median(rows.Select(r=>r.Level))),19,Blue,true,7),T("Medyan Güç",12,Sub),T(N(Meta.Median(rows.Select(r=>r.Power))),19,Mint,true,7),T(rows.Count+" profil  ·  "+(newest-oldest<TimeSpan.FromHours(1)?Age(newest):Age(newest)+" – "+Age(oldest)),12,Sub));
  page.Children.Add(Cols("* 12 190",Box(V(Row(Badge("GERÇEK"),T("En çok kullanılan altı eşya ve çizme",15,Ink,true)),Gap(10),build,T("Tek tek en sık görülen eşyaların listesidir. Bir oyuncunun birebir seti olmayabilir.",12,Sub)),14),Gap(),Box(info,14)));
  if(rows.Count<15)page.Children.Add(T("Oranlar yalnız okunan "+rows.Count+" profile göredir. İlk 15'in tamamını temsil etmez.",13,Gold,true,8));
 }
 void UsageView(List<RankRow> rows,List<ItemUse> usage){
  foreach(var boots in new[]{false,true}){
   string widths="230 * 62 78 104 190";var box=V(Section(boots?"Çizmeler":"Eşyalar"),Cols(widths,T("",12,Sub),T("Kullanım",12,Sub),T("",12,Sub),T("Oyuncu",12,Sub),T("Kalite · ort. +",12,Sub),T("Sıralama",12,Sub)));
   foreach(var u in usage.Where(x=>x.Boots==boots)){
    string quality=u.TopGrade==null?"—":u.TopGrade+(u.Refine.HasValue?"  ·  +"+u.Refine.Value.ToString("0.#"):"");
    var q=T(quality,13,Gold,true);q.ToolTip=Lang.Of(u.Graded+" / "+u.Count+" oyuncuda kalite okunabildi");
    var line=Cols(widths,IconLabel(u.Name,28,Ink,14),Bar(u.Share,u.Share>=50?Mint:u.Share>=30?Blue:"#5B7396"),T("%"+u.Share.ToString("0"),15,Ink,true),T(u.Count+" / "+u.Total,13,Sub),q,T(Ranks(u.Owners),12,Sub));
    ((FrameworkElement)line.Children[2]).Margin=new Thickness(10,0,0,0);line.Margin=new Thickness(0,5,0,5);box.Children.Add(line);
   }
   page.Children.Add(Box(box,14));
  }
  page.Children.Add(Hint("Her eşya oyuncu başına bir kez sayılır. Kalite sütunu en sık görülen kalite ve okunabilen yükseltmelerin ortalamasıdır. Sıklık en yüksek hasarı garanti etmez."));
 }
 void CoreView(List<RankRow> rows){
  var full=rows.GroupBy(r=>r.Signature()).Where(g=>g.Count()>1).OrderByDescending(g=>g.Count()).ToList();
  var box=V(Section("Birebir aynı yedi eşya"));
  if(full.Count==0)box.Children.Add(Hint("Okunan "+rows.Count+" oyuncunun seti birbirinden farklı. Aşağıdaki çekirdekler ortak kısmı gösterir."));
  foreach(var g in full)box.Children.Add(Box(V(T(g.Count()+" / "+rows.Count+"   ·   "+string.Join(", ",g.Select(x=>"#"+x.Rank+" "+x.Player)),14,Mint,true,5),GearList(g.First().Gear.Select(RankRow.Base))),11,Bg,6));
  page.Children.Add(Box(box,14));
  var cores=Meta.Cores(rows,coreSize);
  var list=V(Cols("* 330",T("Birlikte kullanılan çekirdekler",18,Ink,true),Segments(new[]{"2 eşya","3 eşya","4 eşya"},coreSize-2,k=>{coreSize=k+2;Render(true);})),Gap());
  if(cores.Count==0)list.Children.Add(Hint("En az iki oyuncuda ortak "+coreSize+" eşyalık grup yok. Daha küçük grubu dene."));
  foreach(var c in cores.Take(12)){
   var icons=new UniformGrid{Rows=1};foreach(var i in c.Items)icons.Children.Add(IconLabel(i,28,Ink,13));
   list.Children.Add(Box(Cols("* 74 150",icons,T(c.Count+" / "+rows.Count,15,Mint,true),T(Ranks(c.Owners),12,Sub)),9,Bg,6));
  }
  if(cores.Count>12)list.Children.Add(Hint("En sık 12 grup gösteriliyor. Toplam "+cores.Count+" grup var."));
  list.Children.Add(Hint("Çizme, kalite, yükseltme ve yuva sırası çekirdekleri ayırmaz."));
  page.Children.Add(Box(list,14));
 }
 void PathView(List<RankRow> rows,SetPage wiki){
  var box=V(Row(Badge("TAHMİN"),T("Eşyalara göre yetenek yolu eğilimi",18,Ink,true)),Gap(8),
   Hint("Oyun, başka oyuncuların kabiliyet puanlarını göstermez. Burada her oyuncunun altı eşyası, resmî wiki'nin üç yol için önerdiği setlerle karşılaştırılır. Gerçek puan dağılımı farklı olabilir."));
  foreach(var v in Meta.Paths(rows,wiki)){
   double share=100.0*v.Count/rows.Count;
   box.Children.Add(Box(Cols("190 * 150 190",T(v.Title??"Belirsiz",15,v.Title==null?Sub:Ink,true),Bar(share,v.Title==null?"#5B7396":Gold),T("   "+v.Count+" / "+rows.Count+"   ·   %"+share.ToString("0"),14,Ink,true),T(Ranks(v.Owners),12,Sub)),11,Bg,6));
  }
  box.Children.Add(Hint("Bir yola saymak için en az iki ortak eşya ve tek bir birinci gerekir. Diğerleri Belirsiz kalır."));
  box.Children.Add(Row(Btn("Wiki setlerini aç",()=>{selected=Array.IndexOf(catalog,wiki);route=0;book.Tab=5;Render();})));
  page.Children.Add(Box(box,14));
 }
 static readonly string[] Sorts={"Sıralama","Güç","Seviye","Bana benzerlik"};
 void ProfileView(List<RankRow> rows,SetPage wiki){
  var mine=own.FirstOrDefault(o=>o.Champion==liveName);
  Func<RankRow,int> shared=r=>mine==null?0:Meta.Shared(mine.Gear,r.Gear);
  var head=V(Cols("* 500",T("İlk "+rows.Count+" yan yana",18,Ink,true),Segments(Sorts,rankSort,k=>{rankSort=k;Render(true);})),Gap(8));
  if(mine==null)head.Children.Add(Cols("* a",T("Kendi setini okut, her oyuncuyla ortak eşya sayısı ve nitelik farkı görünsün.",13,Sub),Btn("Ekrandan oku",()=>ReadOwn(liveName,g=>Render(true)))));
  else head.Children.Add(Tagged("GERÇEK","Senin setin   ·   Sv. "+mine.Level+"   ·   "+Age(mine.Time)+"   ·   Parlak eşyalar sende de var"));
  page.Children.Add(Box(head,14));
  var sorted=rankSort==1?rows.OrderByDescending(r=>r.Power):rankSort==2?rows.OrderByDescending(r=>r.Level):rankSort==3?rows.OrderByDescending(shared):rows.OrderBy(r=>r.Rank);
  int top=rows.Max(r=>r.Power);var have=new HashSet<string>(mine==null?new string[0]:mine.Gear.Select(RankRow.Base));
  foreach(var row in sorted.ThenBy(r=>r.Rank)){
   var r=row;var who=V(Raw(r.Player,14,Ink,true,2),T("Sv. "+r.Level+"   ·   "+Age(r.Seen??lastRead.Time),12,Sub));who.VerticalAlignment=VerticalAlignment.Center;
   var power=V(T(N(r.Power)+" Güç",14,Blue,true,4),Bar(100.0*r.Power/top,Blue,5));power.VerticalAlignment=VerticalAlignment.Center;power.Margin=new Thickness(0,0,14,0);
   var items=new UniformGrid{Rows=1};
   foreach(var g in r.Gear){
    string name=RankRow.Base(g),suffix=g.Substring(name.Length).Trim();bool both=have.Contains(name);
    var pic=Picture(name,30);pic.HorizontalAlignment=HorizontalAlignment.Center;var q=T(suffix==""?"—":suffix,11,suffix.StartsWith("S")?Gold:suffix.StartsWith("A")?"#D0AEFF":suffix==""?Sub:Blue,true);q.TextAlignment=TextAlignment.Center;
    items.Children.Add(new Border{Child=V(pic,q),ToolTip=Lang.Of(g+(both?"   ·   sende de var":"")),Padding=new Thickness(2,3,2,2),Margin=new Thickness(1,0,1,0),CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),BorderBrush=B(both?Mint:"#00000000"),Background=B(both?"#153337":"#00000000")});
   }
   FrameworkElement act=T("",12,Sub);
   if(mine!=null){var b=Btn(rival==r.Player?"Kapat":"Kıyasla",()=>{rival=rival==r.Player?"":r.Player;Render(true);});b.Padding=new Thickness(9,5,9,5);act=b;}
   var line=Cols("40 158 128 * 74 88",T("#"+r.Rank,16,r.Rank<=3?Gold:Sub,true),who,power,items,T(mine==null?"":"  "+shared(r)+" / 7 ortak",12,shared(r)>2?Mint:Sub,true),act);
   var body=V(line);if(mine!=null&&rival==r.Player)Versus(body,mine,r);
   page.Children.Add(Box(body,11,PanelBg,6,rival==r.Player&&mine!=null?"#295551":Edge));
  }
  page.Children.Add(Hint("Okunamayan kalite — ile gösterilir, tahmin edilmez."));
 }
 void Versus(StackPanel body,OwnGear mine,RankRow r){
  Func<string[],string[],IEnumerable<string>> only=(a,b)=>a.Where(x=>!b.Select(RankRow.Base).Contains(RankRow.Base(x)));
  Func<string,string,IEnumerable<string>,FrameworkElement> side=(title,color,items)=>{
   var v=V(T(title,13,color,true,6));foreach(var g in items){var x=IconText(RankRow.Base(g),g,24,Ink,13);x.Margin=new Thickness(0,0,0,5);v.Children.Add(x);}
   if(v.Children.Count==1)v.Children.Add(T("—",13,Sub));return Box(v,11,Bg,0);
  };
  body.Children.Add(Gap(10));body.Children.Add(Cols("* 10 *",side("Yalnız sende",Blue,only(mine.Gear,r.Gear)),Gap(),side("Yalnız "+r.Player+" oyuncusunda",Mint,only(r.Gear,mine.Gear))));
  int level=Meta.EvenLevel(mine.Level,mine.Gear.Concat(r.Gear));var missing=new List<string>();
  var a1=Meta.Total(mine.Gear,level,missing);var b1=Meta.Total(r.Gear,level,missing);
  var table=V(Row(Badge("TAHMİN"),T("Eşit koşulda set farkı   ·   Hepsi A +0, Sv. "+level,14,Ink,true)),Gap(6));
  foreach(var key in a1.Keys.Union(b1.Keys).OrderBy(k=>k)){
   double x,y;a1.TryGetValue(key,out x);b1.TryGetValue(key,out y);double d=Math.Round(y-x,1);if(d==0)continue;
   table.Children.Add(Cols("* 120 120 140",T(key,13),T(N(Math.Round(x,1)),13),T(N(Math.Round(y,1)),13),T(D(d),13,d>0?Mint:Pink,true)));
  }
  table.Children.Add(Gap(5));table.Children.Add(T("Sütunlar: sen, "+r.Player+", fark. Eşya seçimini kıyaslar. Gerçek kalite, yükseltme, pasif ve yetenekler dahil değildir."+(missing.Count>0?" Katalogda olmayanlar sayılmadı: "+string.Join(", ",missing.Distinct())+".":""),12,Sub));
  body.Children.Add(Gap(10));body.Children.Add(Box(table,11,Bg,0));
 }
 void OwnView(List<RankRow> rows,List<ItemUse> usage){
  var mine=own.FirstOrDefault(o=>o.Champion==liveName);
  var box=V(Cols("* a",T("Kuşandıkların ve ilk 15",18,Ink,true),Btn("Ekrandan oku",()=>ReadOwn(liveName,g=>Render(true)),mine==null)),Gap(8));
  if(mine==null){box.Children.Add(Hint("Oyunda "+liveName+" odaktayken Ekrandan oku'ya bas. Yalnız kendi HUD'undaki kuşanılmış eşyalar okunur."));page.Children.Add(Box(box,14));return;}
  box.Children.Add(Tagged("GERÇEK","Sv. "+mine.Level+"   ·   "+Stamp(mine.Time)+" tarihinde okundu"));box.Children.Add(Gap(6));
  foreach(var g in mine.Gear){
   string name=RankRow.Base(g);var u=usage.FirstOrDefault(x=>x.Name==name);double share=u==null?0:u.Share;
   box.Children.Add(Box(Cols("250 90 * 150",IconLabel(name,28,Ink,14),T(g.Substring(name.Length).Trim(),13,Gold,true),Bar(share,share>=30?Mint:share>0?Blue:"#5B7396"),T("   "+(u==null?"Kullanan yok":u.Count+" / "+u.Total+" oyuncu"),13,share>0?Ink:Sub,true)),9,Bg,5));
  }
  page.Children.Add(Box(box,14));
  var have=new HashSet<string>(mine.Gear.Select(RankRow.Base));
  var missing=usage.Where(u=>!u.Boots&&!have.Contains(u.Name)).Take(6).ToList();
  var more=V(Section("Sende olmayan yaygın eşyalar"));
  foreach(var u in missing){
   var gear=Rules.Items.FirstOrDefault(i=>i.Name==u.Name);var act=(FrameworkElement)T("Katalogda yok",12,Sub);
   int hero=Array.IndexOf(Rules.Heroes,liveName);
   if(gear!=null&&hero>=0){var b=Btn("Kıyasla",()=>{book.Hero=hero;Pair();pairs[H][1]=new Choice{Item=gear,Tier=gear.BaseLevel};book.Tab=3;Render();});b.Padding=new Thickness(9,4,9,4);act=b;}
   else if(gear!=null)act=T("",12,Sub);
   more.Children.Add(Box(Cols("250 * 150 100",IconLabel(u.Name,28,Ink,14),Bar(u.Share,Mint),T("   "+u.Count+" / "+u.Total+" oyuncu",13,Ink,true),act),9,Bg,5));
  }
  more.Children.Add(Hint("Yaygın olması senin için daha iyi olduğunu kanıtlamaz. Seviye, kalite ve pasifleri oyunda kontrol et."));
  page.Children.Add(Box(more,14));
 }
}}
