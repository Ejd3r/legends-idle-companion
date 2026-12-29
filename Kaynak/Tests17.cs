using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FilePath=System.IO.Path;
namespace Companion {
partial class Desk {
 // Ekranın tamamını pencere açmadan PNG'ye çizer.
 void Shot(string path,int width=1111,int max=9000){
  var el=(FrameworkElement)Content;el.Measure(new Size(width,double.PositiveInfinity));double h=Math.Min(max,Math.Max(400,header.DesiredSize.Height+page.DesiredSize.Height+60));
  Shot(el,path,width,h,Bg);
 }
 static void Shot(FrameworkElement el,string path,double width,double h,string back){
  el.Measure(new Size(width,h));el.Arrange(new Rect(0,0,width,h));el.UpdateLayout();
  var v=new DrawingVisual();using(var d=v.RenderOpen()){d.DrawRectangle(B(back),null,new Rect(0,0,width,h));d.DrawRectangle(new VisualBrush(el){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,width,h)},null,new Rect(0,0,width,h));}
  var b=new RenderTargetBitmap((int)width,(int)h,96,96,PixelFormats.Pbgra32);b.Render(v);var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(path))p.Save(f);
 }
 static IEnumerable<string> Texts(DependencyObject o){
  if(o==null)yield break;var t=o as TextBlock;if(t!=null)yield return t.Text;
  foreach(var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>())foreach(var x in Texts(k))yield return x;
 }
 static void Verify17(Action<bool,string> check,string folder,string part){
  if(part==""||part=="yeni")Engine17(check,folder);
  if(part!="yeni")Screens17(check,folder,part);
 }
 static void Engine17(Action<bool,string> check,string folder){
  // Bilgi
  check(Guide.Champs.Count==19&&Guide.Champs.All(c=>c.Nodes.Count==52&&c.Nodes.Sum(n=>n.Cost)==1636&&c.Nodes.Count(n=>n.Feat!=null)==18&&c.Skills.Count==5&&c.Ways.Count==3&&c.Ways.All(w=>w.Set.Length==7)),"guide: 19 trees, 52 nodes, 1636 points, 18 requirements");
  check(Guide.Items.Count==258&&Guide.Items.Values.All(i=>i.Name.Tr!=""&&i.Name.Pt!=""),"guide: 258 wearable items in two languages");
  check(Guide.Champs.All(c=>"QWER".All(k=>{var l=Guide.RankLevels(c,k);return l.Length>=3&&l.SequenceEqual(l.OrderBy(x=>x))&&Guide.Rank(c,k,l[0]-1)==0&&Guide.Rank(c,k,l[0])==1&&Guide.Rank(c,k,500)==l.Length;})),"guide: ability rank levels");
  check(Rules.Items.All(i=>Guide.ByName(i.Name)!=null),"guide: every old catalogue item known");
  // Eşya okuma
  Func<string,Piece> P=Piece.Parse;
  check(P("Ebedi Kılıç S+5").Grade==4&&P("Ebedi Kılıç S+5").Refine==5&&P("Ebedi Kılıç S+5").Plus&&P("Ebedi Kılıç D").Grade==0&&!P("Ebedi Kılıç D").Plus&&P("Ebedi Kılıç").Grade<0&&P("DEMO A").Item==null&&P("")==null,"piece parsing keeps unknown refine apart");
  check(P("Ebedi Kılıç S+5").Save()=="Ebedi Kılıç S+5"&&P("Kontun Kılıcı A+10").Work,"piece round trip and masterwork");
  // Rota kuralları: her adım kapıya, puana ve tek seçim kuralına uyar.
  int routes=0;
  foreach(var c in Guide.Champs)for(int w=0;w<3;w++)foreach(int level in new[]{1,5,30,71,150,310,500}){
   var gear=c.Ways[w].Set.Select(k=>new Piece{Item=Guide.Items[k],Grade=3}).ToArray();var plan=Advisor.Route(c,0,gear,level,Advisor.Ways(c,0,gear),w);
   var ranks=new Dictionary<string,int>();int sum=0;
   foreach(var s in plan.Steps){
    int have;ranks.TryGetValue(s.Node.Id,out have);if(have!=s.From||s.To<=s.From||s.To>s.Node.Max)throw new Exception("route rank "+c.Name+" "+s.Node.Name);
    int below=c.Nodes.Where(n=>n.Way==s.Node.Way&&n.Row<s.Node.Row&&ranks.ContainsKey(n.Id)).Sum(n=>n.Price(ranks[n.Id]));
    if(s.Node.Way>=0&&below<s.Node.Gate)throw new Exception("route gate "+c.Name+" "+s.Node.Name+" "+below+"<"+s.Node.Gate);
    if((s.Node.Row==5||s.Node.Row==9)&&s.Node.Way>=0&&c.Nodes.Any(n=>n!=s.Node&&n.Way==s.Node.Way&&n.Row==s.Node.Row&&ranks.ContainsKey(n.Id)))throw new Exception("route choice "+c.Name+" "+s.Node.Name);
    ranks[s.Node.Id]=s.To;int cost=s.Node.Price(s.To)-s.Node.Price(s.From);sum+=cost;if(cost!=s.Cost||sum!=s.Sum)throw new Exception("route cost "+c.Name+" "+s.Node.Name);
    if(s.Now!=(sum<=Rules.Points(level)))throw new Exception("route now "+c.Name+" "+level+" "+s.Node.Name);
    if(Rules.Points(s.Level)<sum&&sum<=500||s.Level>1&&Rules.Points(s.Level-1)>=sum)throw new Exception("route level "+c.Name+" "+s.Node.Name+" "+s.Level+" "+sum);
   }
   if(plan.Used>plan.Points||plan.Points!=Rules.Points(level))throw new Exception("route points");routes++;
  }
  check(routes==399,"399 routes obey gates, costs, single choices and unlock levels");
  // Öneri kuralları
  int swaps=0,hit=0;
  foreach(var c in Guide.Champs)foreach(var way in c.Ways){
   var gear=way.Set.Select(k=>new Piece{Item=Guide.Items[k],Grade=2,Refine=3,Plus=true}).ToArray();var r=Advisor.Analyze(c,gear,150,0,-1,null,3);if(r.Main.Way==way)hit++;
   if(r.Pieces.Count!=7||r.Fit<0||r.Fit>100||r.Best.Count>3||r.Best.Select(s=>s.Slot).Distinct().Count()!=r.Best.Count||r.Best.Select(s=>s.To.Item).Distinct().Count()!=r.Best.Count)throw new Exception("report "+c.Name);
   foreach(var s in r.Best.Concat(r.Pieces.SelectMany(p=>p.Swaps))){
    string bad=gear.Any(p=>p.Item==s.To.Item)?"duplicate":s.To.Item.Boots!=(s.Slot==6)?"slot":s.To.Grade!=gear[s.Slot].Grade||s.To.Refine!=gear[s.Slot].Refine?"quality":s.Why.Count==0&&s.Plus.Count==0?"no reason":null;
    if(bad!=null)throw new Exception("swap "+c.Name+" "+gear[s.Slot].Item+" -> "+s.To.Item+" "+bad);swaps++;
   }
  }
  check(hit==57,"57/57 official sets map to their own path");check(swaps>100,swaps+" swap suggestions: no duplicates, boots stay boots, equal quality, always a reason");
  var luluWay=Guide.Champ("Lulu").Ways[0].Set.Select(k=>new Piece{Item=Guide.Items[k],Grade=3}).ToArray();
  var popular=Enumerable.Range(1,15).Select(i=>new RankRow{Rank=i,Player="P"+i,Level=100,Gear=new[]{"Ebedi Kılıç A","Kanlı Kılıç A","Meltem A","Hepbuz A","Melanet A","Habaset A","Sahir Pabuçları A"}}).ToList();
  var plain=Advisor.Analyze(Guide.Champ("Lulu"),luluWay,150,0,-1,null,3);var crowd=Advisor.Analyze(Guide.Champ("Lulu"),luluWay,150,0,-1,popular,3);
  check(plain.Fit==crowd.Fit&&plain.Best.Select(s=>s.To.Item.Key).SequenceEqual(crowd.Best.Select(s=>s.To.Item.Key)),"top 15 popularity never changes a suggestion");
  check(Advisor.Analyze(Guide.Champ("Zeri"),new Piece[7],100,0,-1,null,3).Pieces.Count==0,"empty build has no verdicts");
  // Kullanıcı dosyası
  var saved=new CoachFile{Language="pt-BR",Current="x",Builds={new SavedBuild{Name="x",Champion="Yone",Level=71,Gear=new[]{"Ebedi Kılıç A+7",null,null,null,null,null,"Sahir Pabuçları C"}}}};
  string cf=FilePath.Combine(folder,"DEMO-danisman.xml");Disk.Write(cf,saved);using(var x=System.Xml.XmlReader.Create(cf)){var back=(CoachFile)new System.Xml.Serialization.XmlSerializer(typeof(CoachFile)).Deserialize(x);check(back.Language=="pt-BR"&&back.Builds[0].Gear.Length==7&&back.Builds[0].Gear[0]=="Ebedi Kılıç A+7"&&back.Builds[0].Gear[1]==null,"own builds round trip");}
  check(Slots(new[]{"Sahir Pabuçları A","Meltem A+5","Hepbuz"})[6]=="Sahir Pabuçları A"&&Slots(new[]{"Sahir Pabuçları A","Meltem A+5","Hepbuz"})[0]=="Meltem A+5","boots go to slot seven");
 }
 // Ekranlar, iki dilde
 static void Screens17(Action<bool,string> check,string folder,string part){
  string shots=FilePath.Combine(folder,"ekranlar");Directory.CreateDirectory(shots);
  string real=FilePath.Combine(folder,"Ilk15");Func<string,Reading> load=n=>{string f=FilePath.Combine(real,Guide.Champ(n).Key+".xml");return File.Exists(f)?ReadRanks(f,n):null;};
  foreach(bool pt in new[]{false,true}){
   if(part!=""&&!part.StartsWith(pt?"yeni-pt":"yeni-tr"))continue;bool olds=part.EndsWith("-eski"),news=!olds;if(part=="")olds=true;
   Lang.Load();Lang.Missing=new HashSet<string>();Lang.Pt=pt;string tag=pt?"pt":"tr";
   var book=new Book();var w=new Desk(book,true);w.coach.Language=pt?"pt-BR":"tr";Lang.Pt=pt;book.Tab=7;
   if(news){
   foreach(var c in Guide.Champs){
    var data=load(c.Name);w.testReading=data;w.mine=new SavedBuild{Name=c.Name,Champion=c.Name,Level=150,Gear=data!=null?data.Rows[0].Gear.ToArray():c.Ways[1].Set.Select(k=>Guide.Items[k].Name.Tr+" B+3").ToArray()};w.coach.Builds.Clear();w.coach.Builds.Add(w.mine);
    w.rankChamp=c.Name;w.openPiece.Clear();w.openPiece.Add(0);w.openPiece.Add(6);
    w.coachTab=0;w.Render();w.ContentAsLayout();if(w.page.Children.Count<12)throw new Exception("build screen "+c.Name);if(c.Name=="Ahri"||c.Name=="Yone"||c.Name=="Garen")w.Shot(FilePath.Combine(shots,tag+"-build-"+c.Key+".png"));
    w.coachTab=2;w.treeFrom=-1;w.lateSteps=true;w.Render();w.ContentAsLayout();if(w.page.Children.Count<15)throw new Exception("tree screen "+c.Name);if(c.Name=="Yone")w.Shot(FilePath.Combine(shots,tag+"-agac-"+c.Key+".png"));
    w.coachTab=3;w.bankMode=0;w.Render();w.ContentAsLayout();if(c.Name=="Ahri")w.Shot(FilePath.Combine(shots,tag+"-bilgi-"+c.Key+".png"));
    w.coachTab=1;w.openPlayer="";if(data!=null){w.openPlayer=data.Rows[1].Player;w.Render();w.ContentAsLayout();if(c.Name=="Ahri"||c.Name=="Zeri")w.Shot(FilePath.Combine(shots,tag+"-top15-"+c.Key+".png"));w.treeFrom=data.Rows[1].Rank;w.coachTab=2;w.Render();w.ContentAsLayout();}else{w.Render();w.ContentAsLayout();}
   }
   check(true,"advisor screens for 19 champions "+tag);
   w.coachTab=3;w.bankMode=1;w.Render();w.Shot(FilePath.Combine(shots,tag+"-esya.png"));
   foreach(var i in Guide.Items.Values)w.ItemPage(i,Guide.Champ("Yone"));check(true,"258 item pages "+tag);
   w.bankMode=2;w.Render();w.Shot(FilePath.Combine(shots,tag+"-eksik.png"));
   w.mine=null;w.coach.Builds.Clear();w.coachTab=0;w.Render();w.Shot(FilePath.Combine(shots,tag+"-bos.png"));
   // Pencereler
   var b=w.Mine();b.Gear[0]="Ebedi Kılıç A+7";w.PickItem(b,0);w.DialogShot(FilePath.Combine(shots,tag+"-secici.png"));w.PickItem(b,6);w.FromWiki(b);w.DialogShot(FilePath.Combine(shots,tag+"-resmiset.png"));w.RenameBuild(b);w.testReading=load("Ahri");b.Champion="Ahri";if(w.testReading!=null)w.FromRanks(b);
   }
   if(olds)Old(w,book,tag,shots);
   check(true,"all screens and dialogs "+tag);
   if(pt){
    var miss=Lang.Missing.Where(s=>!s.Contains("DEMO")).OrderBy(s=>s,StringComparer.Ordinal).ToArray();File.WriteAllLines(FilePath.Combine(folder,"eksik-ceviri.txt"),miss.Select(s=>s.Replace("\n","\\n")).ToArray());
    check(miss.Length==0,miss.Length+" texts without Portuguese");
   }
   Lang.Missing=null;
  }
  Lang.Pt=false;
 }
 void DialogShot(string path){var s=(FrameworkElement)((ScrollViewer)opened.Content).Content;Shot((FrameworkElement)opened.Content,path,opened.Width-16,Math.Min(1000,Measure(s,opened.Width-60)),Bg);}
 static double Measure(FrameworkElement e,double w){e.Measure(new Size(w,double.PositiveInfinity));return e.DesiredSize.Height+50;}
 // Eski ekranların dolu ve boş hâlleri
 static void Old(Desk w,Book book,string tag,string shots){
  var lulu=w.catalog.First(p=>p.Name=="Lulu");string[] names={"gelisim","plan","farm","esya","kaynak","set","ilk15"};
  for(int h=0;h<4;h++)for(int t=0;t<7;t++){book.Hero=h;book.Tab=t;w.Render();w.ContentAsLayout();}
  foreach(var p in w.catalog){w.selected=Array.IndexOf(w.catalog,p);book.Tab=5;for(int k=0;k<3;k++){w.route=k;w.Render();}}
  w.liveName="Lulu";book.Hero=1;var now=DateTime.Now;
  w.lastRead=new Reading{Champion="Lulu",Time=now,Rows=Enumerable.Range(1,15).Select(i=>new RankRow{Rank=i,Player="DEMO"+i,Level=90+i,Power=4000-i,Seen=now.AddHours(-i*3),Gear=lulu.Paths[i%3].Items.Select(x=>x.Name+(i%2==0?" A+7":"")).ToArray()}).ToList()};
  w.lastRead.Order=w.lastRead.Rows.Select(r=>r.Player).ToList();
  foreach(var name in new[]{"Lulu","Yone"})w.own.Add(new OwnGear{Champion=name,Time=now,Level=71,Gear=new[]{"Meltem A+5","Hepbuz","Sahir Pabuçları B"}});
  book.History.Clear();book.Hunts.Clear();
  book.History.Add(new Snapshot{Hero=1,Level=60,XP=100,Power=2000,Source=origins2[0],At=now.AddDays(-2)});book.History.Add(new Snapshot{Hero=1,Level=71,Free=2,Power=1900,XP=5000,Source=origins2[3],Note="DEMO",At=now});
  for(int z=0;z<4;z++)book.Hunts.Add(new Run{Hero=1,Zone=Rules.Zones[z],Minutes=60,X0=0,X1=1000000,G0=0,G1=z==1?-5000:5000,Cost=z==2?(double?)null:0,Kills=z==3?(double?)100:null,Source=origins2[z%4],At=now.AddHours(-z)});
  w.prices.Notes.Clear();w.prices.Notes.Add(new PriceNote{Key=Rules.Items[0].Key,Name=Rules.Items[0].Name,Grade=3,Tier=Rules.Items[0].BaseLevel,Price=100,Kind=0,At=now.AddDays(-9)});
  w.Pair();w.pairs[1][0]=new Choice{Item=Rules.Items[0],Tier=Rules.Items[0].BaseLevel};w.pairs[1][1]=new Choice{Item=Rules.Items.First(i=>i.Stats.Count>3),Tier=Rules.Items.First(i=>i.Stats.Count>3).BaseLevel,Grade=5};
  for(int t=0;t<7;t++)for(int m=0;m<3;m++){
   book.Tab=t;w.metric=m;w.period=m;w.sort=m%2;w.range=m;book.Plans[1].Goal=m;book.Plans[1].Level=m==0?71:300;book.Plans[1].Free=Rules.Points(book.Plans[1].Level);w.Render();w.ContentAsLayout();
   if(m==0&&t!=6)w.Shot(FilePath.Combine(shots,tag+"-eski-"+names[t]+".png"));
  }
  book.Tab=6;w.rival="DEMO2";
  for(int m=0;m<5;m++)for(int k=2;k<5;k++){w.listMode=m;w.coreSize=k;w.rankSort=k-1;w.Render();w.ContentAsLayout();if(k==3)w.Shot(FilePath.Combine(shots,tag+"-eski-ilk15-"+m+".png"));}
  w.lastRead.Rows.RemoveRange(9,6);w.Render();
  w.follower=new Follower(c=>w.lastRead,r=>{});w.following=true;w.scanning=false;w.Render();w.scanning=true;w.Render();w.following=w.scanning=false;
  foreach(var text in w.Tabs17())Lang.Of(text);
  // Pencereler
  w.EditSnapshot(null);w.EditSnapshot(book.History[0]);w.EditRun(null);w.EditRun(book.Hunts[0]);w.DialogShot(FilePath.Combine(shots,tag+"-eski-av.png"));
  w.EditPrice(w.prices.Notes[0],true);w.EditPrice(w.prices.Notes[0],false);for(int k=0;k<3;k++)w.TreeDialog(book.Plans[1].Copy(),k);w.DialogShot(FilePath.Combine(shots,tag+"-eski-dagilim.png"));
  w.Details(w.catalog[0],w.catalog[0].Paths[0].Items[0]);
  foreach(var msg in Says)Lang.Of(string.Format(msg,"Lulu","Yone"));
  foreach(var list in new[]{Rules.Goals,Rules.Zones.ToArray(),Rules.Items.Select(i=>i.Name).ToArray(),Rules.Grades,Rules.Tiers.Select(x=>x.ToString()).ToArray(),PriceBook.Kinds,origins2,Sorts,StepText,Tabs,new[]{LiveHelp,LiveNote,"Kök","Seviye","Güç"}})foreach(var x in list)Lang.Of(x);
  foreach(int h in new[]{0,1,2,3})foreach(var x in Rules.Info[h].Skip(2))Lang.Of(x);
 }
 static readonly string[] origins2={"Elle giriş","Av raporu • elle aktarıldı","Oyun ekranı • elle aktarıldı","Oyun ekranından okundu"};
 string[] Tabs17(){return new[]{Age(DateTime.Now),Age(DateTime.Now.AddMinutes(-5)),Age(DateTime.Now.AddHours(-5)),Age(DateTime.Now.AddDays(-5)),Trust(1,1),Trust(2,30),Trust(3,99),Span(.2),Span(3),Span(80)};}
 // Yalnız belli bir anda çıkan durum ve hata metinleri
 static readonly string[] Says={
  "Oyunda Onur salonunu aç (R).",
  "Onur salonunda Güç sekmesini seç.",
  "Güç sekmesinde bir şampiyon filtresi seç.",
  "{0} sıralaması yükleniyor…",
  "Sıralama okunamadı.",
  "Profil yükleniyor…",
  "{0} kartı yükleniyor…",
  "{0} • Yedi eşya görünmüyor, kaydedilmedi.",
  "{0} • Güç okunamadı.",
  "Oyuncu adı okunamadı.",
  "Menü şu anda devre dışı.",
  "Menü değişti.",
  "Legends Idle oyun penceresi bulunamadı.",
  "Oyun ekranı henüz okunamıyor. Birkaç saniye bekle.",
  "Oyun adresi doğrulanamadı.",
  "Tarama çok uzun sürdü, durduruldu.",
  "İzin verilmeyen düğme: {0}",
  "{0} sıralaması yüklenmedi.",
  "Oyun ekranı kontrol ediliyor",
  "Oyunda açık bir oyuncu profili var. Kapatıp yeniden başlat.",
  "Onur salonu açılıyor",
  "Sıralama düğmesi bulunamadı.",
  "{0} sıralaması açılıyor",
  "Onur salonu yüklenmedi.",
  "Şampiyon filtresi bulunamadı.",
  "Sıralama sürekli değişiyor. Tekrar dene.",
  "Sıralama geri yüklenmedi.",
  "Geri düğmesi bulunamadı.",
  "Kapat düğmesi bulunamadı.",
  "Profil yüklenmedi.",
  "Şampiyon kartı bulunamadı.",
  "Sonraki şampiyonlar yüklenmedi.",
  "Şampiyon, Güç veya yedi eşya okunamadı.",
  "Profil değişti.",
  "Profil sabitlenmedi.",
  "Okunuyor…",
  "Önce Onur salonunda Güç sıralamasını ve şampiyonu aç.",
  "Sıralama okunuyor…",
  "{0} profilinde {1} kartını seç.",
  "{0} açık {1} listesinde yok, kaydedilmedi.",
  "Ekran yenileniyor…",
  "Kayıt yazılamadı. {0}",
  "Ekran okunamadı. {0}",
  "Bağlanıyor…",
  "Tarama durduruldu",
  "Bazı profiller okunamadı",
  "Oyun ekranı okunamadı. Tekrar dene.",
  "Oyunda {0} açık, uygulamada {1} seçili. Aynı şampiyonu seç.",
  "Kuşanılmış eşyalar ekranda bulunamadı. Oyunda av ekranı görünür olmalı.",
  "Ekrandaki şampiyonun adı doğrulanamadı. Bu ekipman {0} için mi?",
  "Ekipman",
  "Seviye en az 1 olmalı.",
  "Tarihi gg.aa.yyyy ss:dd biçiminde gir.",
  "Fiyat en az 1 altın olmalı.",
  "Seviye ekranda bulunamadı. Oyunda av ekranı görünür olmalı.",
  "Bu seviyede en fazla 12 puan var.",
  "Av analizi ekranda bulunamadı. Oyunda H ile aç ve en az 60 saniye bekle.",
  "Bölge tanınmadı: {0}",
  "Pozitif bir süre gir (en az 0,001 dakika).",
  "XP azalmış. Sıfırlanan sayaç yerine rapordaki kazancı kullan.",
  "En az bir av ölçümü gir.",
  "Önce Gelişim sekmesine bir ölçüm ekle.",
  "Plan verisi okunamadı.",
  "Kaydetmeden kapat?",
  "Kayıt hatası",
  "Legends Idle Companion zaten açık. Görev çubuğundaki pencereyi seç.",
  "Veri yolu",
  "Legends Idle Companion • Açılış hatası",
  "Bu yerel kayıt silinsin mi?",
  "Kaydı sil",
  "Bu fiyat notu silinsin mi?",
  "Notu sil",
  "Site klasörü bulunamadı. Uygulamanın yanında olmalı: {0}",
  "Şampiyon adı ekrandan doğrulanamadı",
  "Av analizi",
  "Süre ve saatlik XP oyunda yuvarlanmış göründüğü için XP kazancı yaklaşıktır. Bakiye, eşya satış değerini de içerir ve iksir düşülmüştür. Analizdeki şampiyonun {0} olduğunu kontrol edip kaydet.",
  "Güncellendi, yerel kopya yazılamadı.",
  "Güncelleme doğrulanamadı. Son geçerli set gösteriliyor.",
  "Wiki kontrol ediliyor…",
  "●  Taranıyor",
  "●  Takip açık",
  "Seviye alanına 0–100 arasında tam sayı gir.",
  "Toplam XP alanına 0–100 arasında sayı gir.",
  "Seviye için Türkçe sayı biçimi kullan. Örneğin 1.250 veya 12,5.",
  "{0} • Geçersiz rütbe.",
  "{0} • Av şartını doğrula.",
  "{0} • Aynı yolda yalnız bir duruş ve bir zirve seçilebilir.",
  "Toplam bütçeyi aşıyorsun. Boş puanı veya rütbeleri düzelt.",
  "12 harcanmış puanın yeri eksik. Dağılımı gir veya boş puanı düzelt."
 };
}}
