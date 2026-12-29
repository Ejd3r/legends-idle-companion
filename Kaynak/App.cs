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
partial class Desk : Window {

 const string Bg="#0B101C",PanelBg="#141E2F",Edge="#27354C",Ink="#EDF4FF",Sub="#C3D1E6",Mint="#59E2C1",MintFill="#42B397",Gold="#FFC670",Pink="#FF97AB",Blue="#8FAFFF",Wiki="https://wiki.legendsidle.lol/tr/";
 static string[] Colors4={Blue,"#D59AFF","#FF8A90","#C2F56C"};
 // Sekme numaraları kayıt dosyasında durur, bu yüzden değişmez. 0, 1 ve 2 v1.8'de kaldırılan ekranlardı.
 static readonly int[] TabOrder={7,6,5,3,4};
 static readonly Dictionary<int,string> Tabs=new Dictionary<int,string>{{3,"Eşya kıyası"},{4,"Kaynaklar"},{5,"Wiki setleri"},{6,"İlk 15"},{7,"Danışman"}};
 static readonly Dictionary<int,string> Icons=new Dictionary<int,string>{{3,"\uE7B8"},{4,"\uE8F1"},{5,"\uE719"},{6,"\uE734"},{7,"\uE82F"}};
 static string file=FilePath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LegendsIdleCompanion","kayitlar.xml");
 static string PriceFile{get{return FilePath.Combine(FilePath.GetDirectoryName(file),"fiyatlar.xml");}}
 Book book;
 PriceBook prices=new PriceBook();
 int H{get{return book.Hero;}}
 int Tab{get{return book.Tab;}}
 StackPanel page,header;
 ScrollViewer scroller;
 static Brush B(string c){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));b.Freeze();return b;}
 // İnce ve soluk yazı okunmuyordu: en küçük boy 13, normal yazı yarı kalın, başlık kalındır.
 static TextBlock T(string text,double size=14,string color=Ink,bool bold=false,double bottom=0){
  size=size<13?13:size<15?size+.5:size;
  return new TextBlock{Text=Lang.Of(text),Foreground=B(color),FontSize=size,FontWeight=bold?FontWeights.Bold:FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,bottom)};
 }
 // Oyuncu adı gibi çevrilmemesi gereken metin
 static TextBlock Raw(string text,double size=14,string color=Ink,bool bold=false,double bottom=0){var t=T("",size,color,bold,bottom);t.Text=text;return t;}
 static StackPanel V(params UIElement[] kids){var s=new StackPanel();foreach(var k in kids)s.Children.Add(k);return s;}
 static StackPanel Row(params UIElement[] kids){var s=V(kids);s.Orientation=Orientation.Horizontal;return s;}
 static Grid Cols(string sizes,params UIElement[] kids){
  var g=new Grid();int i=0;
  foreach(var str in sizes.Split(' ')){
   var w=str=="*"?new GridLength(1,GridUnitType.Star):str=="a"?GridLength.Auto:new GridLength(double.Parse(str,CultureInfo.InvariantCulture));
   g.ColumnDefinitions.Add(new ColumnDefinition{Width=w});
   if(i<kids.Length){Grid.SetColumn(kids[i],i);g.Children.Add(kids[i]);}i++;
  }
  return g;
 }
 static Border Box(UIElement content,int pad=17,string bg=PanelBg,int margin=12,string edge=Edge){
  return new Border{Child=content,Background=B(bg),Padding=new Thickness(pad),CornerRadius=new CornerRadius(12),BorderBrush=B(edge),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,0,margin)};
 }
 static FrameworkElement Gap(int w=10){return new Border{Width=w,Height=w};}
 static Button Btn(string label,Action action,bool primary=false){
  label=Lang.Of(label);
  var b=new Button{Content=label,Foreground=B(primary?Bg:Ink),FontWeight=FontWeights.Bold,Background=B(primary?MintFill:"#202E45"),BorderBrush=B(primary?MintFill:"#31405B"),Padding=new Thickness(14,8,14,8),VerticalAlignment=VerticalAlignment.Center,FontSize=14};
  AutomationProperties.SetName(b,label);
  b.Click+=(s,e)=>{try{action();}catch(Exception ex){MessageBox.Show(ex.Message,"Legends Idle Companion",MessageBoxButton.OK,MessageBoxImage.Warning);}};
  return b;
 }
 static TextBox Field(object v=null){return new TextBox{Text=v==null?"":v.ToString(),Height=36,MaxLength=32,FontSize=15,FontWeight=FontWeights.SemiBold};}
 static ComboBox Pick(System.Collections.IEnumerable options,int index=0){
  return new ComboBox{ItemsSource=options,SelectedIndex=index,Height=36,FontSize=15,FontWeight=FontWeights.SemiBold,IsTextSearchEnabled=true,ItemTemplate=Translated()};
 }
 // Seçenek metni ekranda çevrilir, seçim mantığı Türkçe anahtarla çalışmaya devam eder.
 sealed class Shown:System.Windows.Data.IValueConverter {
  public object Convert(object v,Type t,object p,CultureInfo c){return v==null?"":Lang.Of(v.ToString());}
  public object ConvertBack(object v,Type t,object p,CultureInfo c){throw new NotSupportedException();}
 }
 static DataTemplate Translated(){
  var f=new FrameworkElementFactory(typeof(TextBlock));f.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding{Converter=new Shown()});return new DataTemplate{VisualTree=f};
 }
 static StackPanel Labelled(string label,FrameworkElement input){
  AutomationProperties.SetName(input,Lang.Of(label));var s=V(T(label,13,Sub,true,5),input);s.Margin=new Thickness(0,0,0,10);return s;
 }
 static double? Num(TextBox f,string name,bool required=false,bool whole=false,double max=1e15){
  var v=f.Text.Trim();
  if(v.Contains(".")){
   if(!System.Text.RegularExpressions.Regex.IsMatch(v,@"^[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]+)?$"))
    throw new Exception(name+" için Türkçe sayı biçimi kullan. Örneğin 1.250 veya 12,5.");
   v=v.Replace(".","");
  }
  v=v.Replace(',','.');
  double n;
  if(v==""&&!required)return null;
  if(!double.TryParse(v,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||double.IsNaN(n)||n<0||n>max||(whole&&n!=Math.Floor(n)))throw new Exception(name+" alanına 0–"+max.ToString("0")+" arasında "+(whole?"tam sayı":"sayı")+" gir.");
  return n;
 }
 static int Level(TextBox f){int v=(int)Num(f,"Seviye",true,true,1000000);if(v<1)throw new Exception("Seviye en az 1 olmalı.");return v;}
 static string N(double? x){return x.HasValue?x.Value.ToString("#,0.##"):"—";}
 static string D(double d){return (d>0?"+":"")+N(d);}
 static string Stamp(DateTime dt){return dt.ToString("dd.MM.yyyy HH:mm");}
 static DateTime Date(TextBox f){
  DateTime dt;if(!DateTime.TryParseExact(f.Text.Trim(),new[]{"dd.MM.yyyy HH:mm","dd.MM.yyyy"},CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))throw new Exception("Tarihi gg.aa.yyyy ss:dd biçiminde gir.");
  return dt;
 }
 static TextBlock Section(string title){return T(title,18,Ink,true,10);}
 static TextBlock Hint(string s){return T(s,13,Sub,false,8);}
 static TextBlock Symbol(string icon,string c,int size){var t=T(icon,size,c);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;}
 static UIElement Crest(int id,string color){
  var paths=new[]{
   "M16 1L20 12 31 16 20 20 16 31 12 20 1 16 12 12Z M16 10L13 16 16 22 19 16Z M25 1L27 5 31 7 27 9 25 13 23 9 19 7 23 5Z",
   "M15 18 Q2 18 2 3 Q14 5 15 18Z M17 18 Q17 4 30 1 Q31 16 17 18Z M14 20 Q13 29 5 28 Q5 20 14 20Z M18 20 Q26 19 28 27 Q20 30 18 20Z M16 17L18 22 16 31 14 22Z",
   "M2 2L9 5 24 22 27 19 29 21 25 25 30 30 27 32 22 27 18 30 16 28 20 24 4 9Z M30 1L28 9 20 18 16 14 23 5Z M12 18L16 22 11 26 14 29 11 31 7 28 3 32 1 29 5 25 2 21 4 19 8 22Z",
   "M16 0L30 0 18 13 28 13 5 32 13 18 3 18Z",
   "M16 0L31 15 16 32 1 15Z M16 5L6 15 16 27 26 15Z M21 9L18 18 11 22 14 13Z"
  };
  return new System.Windows.Shapes.Path{Data=Geometry.Parse(paths[id]),Width=30,Height=30,Stretch=Stretch.Uniform,Fill=B(color),VerticalAlignment=VerticalAlignment.Center};
 }
 void Save(){
   if(!testing)book.Save(file);
  }
 // keep=true: aynı ekranda kal, kaydırma yerini koru. Aksi hâlde kısa bir geçişle başa dön.
 void Render(bool keep=false){
  double y=keep?scroller.VerticalOffset:0;
  if(!Tabs.ContainsKey(Tab))book.Tab=7; // Eski kayıt kaldırılan bir ekranda kalmış olabilir.
  header.Children.Clear();page.Children.Clear();
  if(!keep&&!testing&&SystemParameters.ClientAreaAnimation)page.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0.25,1,TimeSpan.FromMilliseconds(140)));
  var brand=Row(Crest(4,Mint),Gap(),T("Legends Idle",21,Ink,true),Gap(6),T("Companion",21,Mint));
  var web=Btn("Siteyi aç",OpenSite);web.Padding=new Thickness(12,5,12,5);web.ToolTip=Lang.Of("Kayıtlarını siteye yazar ve tarayıcında açar. İnternete gönderilmez.");
  var speak=Row();
  foreach(var code in new[]{"tr","pt-BR"}){
   string to=code;bool on=Lang.Pt==(code!="tr");var b=Btn(code=="tr"?"TR":"PT-BR",()=>{if(coach.Language==to)return;coach.Language=to;Lang.Pt=to!="tr";SaveCoach();Render(true);},on);
   b.Padding=new Thickness(11,5,11,5);b.Margin=new Thickness(0,0,5,0);b.ToolTip=code=="tr"?"Türkçe":"Português (Brasil)";AutomationProperties.SetName(b,code=="tr"?"Dil: Türkçe":"Idioma: Português");speak.Children.Add(b);
  }
  var help=Act(Lang.L("Destek ol","Apoiar"),SupportCard);help.Padding=new Thickness(12,5,12,5);help.Margin=new Thickness(0,0,7,0);help.Background=B("#17312F");help.BorderBrush=B("#2F6A5D");help.Foreground=B(Mint);help.FontSize=14;
  header.Children.Add(Cols("* a 14 a 8 a a",brand,followBadge=T(following?(scanning?"●  Taranıyor":"●  Takip açık")+"    /    v1.8":"v1.8    /    Yerel kayıtlar",13,following?Gold:Sub,true),Gap(),speak,Gap(8),help,web));
  header.Children.Add(Gap(14));
  var nav=new UniformGrid{Rows=1};
  foreach(int i in TabOrder){
   int j=i;bool on=Tab==i;var b=Btn(Tabs[i],()=>{if(j==5&&Tab!=5)ChooseHero();if(j==6&&Tab!=6&&!following&&liveName=="")liveName=Rules.Heroes[H];book.Tab=j;Render();});
   b.Padding=new Thickness(2,9,2,9);
   b.Content=Row(Symbol(Icons[i],on?Mint:Sub,18),Gap(8),T(Tabs[i],16,on?Mint:"#E3ECF9",true));
   b.Background=B(on?"#153337":"#101829");b.BorderBrush=B(on?"#295551":"#1C283D");b.Margin=new Thickness(0,0,i==4?0:8,0);nav.Children.Add(b);
  }
  header.Children.Add(nav);header.Children.Add(Gap(12));
  if(Tab==3){
   var cards=new UniformGrid{Rows=1};
   for(int i=0;i<4;i++){
    int j=i;var s=Known(Rules.Heroes[j]);string c=Colors4[j];var b=Btn(Rules.Heroes[j],()=>{book.Hero=j;Render();});
    string status=s==null?"Kayıt yok":"Sv. "+s.Item1+"   ·   "+Age(s.Item2);
    b.Content=Cols("40 *",Crest(i,c),V(T(Rules.Heroes[i],16,Ink,true,4),T(status,13,j==H?c:Sub)));
    b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(14,13,8,13);
    b.Margin=new Thickness(0,0,i==3?0:10,0);
    b.Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString((H==j?"#42":"#16")+c.Substring(1)),(Color)ColorConverter.ConvertFromString(PanelBg),20);
    b.BorderBrush=B(H==j?c:Edge);cards.Children.Add(b);
   }
   header.Children.Add(cards);header.Children.Add(Gap(16));
  }
  switch(Tab){case 3:Items();break;case 4:Sources();break;case 5:SetView();break;case 6:Live();break;case 7:Coach();break;}
  scroller.UpdateLayout();scroller.ScrollToVerticalOffset(y);
 }
 void TitleRow(string title,string detail,UIElement action){
  page.Children.Add(Cols("* a",V(T(title,24,Ink,true,3),T(detail,13,Sub)),action));page.Children.Add(Gap(15));
 }
 Window Dialog(string title,StackPanel content,int width){
  var d=new Window{Owner=IsVisible?this:null,Title=Lang.Of(title),Width=Math.Min(SystemParameters.WorkArea.Width-20,width),SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height-40,Background=B(Bg),FontFamily=FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  content.Margin=new Thickness(22);d.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  d.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)d.Close();};return d;
 }
 Window opened;
 // Denetimde pencere gösterilmez, yalnız içeriği kurulur.
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
 // Başlık çubuğu da koyu olsun. Desteklemeyen eski Windows sürümünde bir şey değişmez.
 static void DarkTitle(Window w){w.SourceInitialized+=(s,e)=>{try{int on=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle,20,ref on,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}};}
 void Open(Window d){opened=d;DarkTitle(d);Watch(d);if(!testing)d.ShowDialog();}
 // Yalnız deneme derlemesinde (Derle.ps1 -Deneme) gövdesi vardır, yayımlanan sürümde boştur.
 partial void Watch(Window w);
 static TextBox Link(string path){
  if(Lang.Pt)path=path.Replace("wiki.legendsidle.lol/tr/","wiki.legendsidle.lol/");
  var f=Field(path);f.IsReadOnly=true;f.Foreground=B(Mint);f.MaxLength=400;f.GotKeyboardFocus+=(s,e)=>f.SelectAll();return f;
 }
 void Sources(){
  TitleRow("Kaynaklar ve hesaplar","Resmî wiki   /   Temel katalog 28 Aralık 2026",T("v1.8",15,Mint,true));
  var s=V(Section("Veri kapsamı"),Hint("Wiki setleri açıkken seçili şampiyonun herkese açık wiki sayfası saatte bir kontrol edilir. Eşya ikonları Türkçe wiki kataloğundan alınmıştır. Diğer hesaplar yerel katalog kullanır. İlk 15 taraması yalnız sen başlatınca sıralama ve profil menülerini açar. Pazar okunmaz."),
    Row(Badge("GERÇEK"),Badge("RESMÎ"),Badge("TAHMİN"),Badge("NOTUN")),Gap(8),
    Hint("Gerçek • Ekrandan okunan veya senin ölçtüğün değer. Resmî • Wiki tablosunda doğrudan yazan değer. Tahmin • Resmî formülle hesaplanan değer. Notun • Pazarda görüp elle yazdığın fiyat."),
    Hint("Fiyat • Satıcı fiyatları 28.12.2026 tarihli wiki eşya sayfalarından gelir. Oyuncu pazarı için herkese açık bir veri kaynağı bulunamadı. Oyunun koşulları (madde 4.5) ilanları izleyen programları yasakladığı için pazar otomatik okunmaz."),
    Hint("Danışman • Bilgiler 29 Aralık 2026 tarihinde resmî wikiden okunan 1.108 sayfadan gelir. Uyum puanı hasar hesabı değildir ve oyunda ölçülmedi. Ayrıntı Danışman sekmesinin Bilgi bankası bölümünde."),
    Hint("Puanlar • Sv. 1'de 2, Sv. 6 hariç her seviyede +1, tavan 500. Kök yol eşiklerine katılmaz. Zirve 40 + 60, diğer rütbeler için toplam maliyet eşit bölünür."),
    Hint("Eşya • A +0 referansı × kalite × (1 + yükseltme). Hız, kritik ihtimali, can çalma türleri, sıvışma, iyileştirme ve kalkan için çarpanın karekökü kullanılır. Yüzdesel zırh delme yalnız kaliteye bağlıdır."),
    Hint("Can, can/5 sn., SG ve YG için seviye ölçeği oranı ve 1 / (1 + 0,12 × kademe sonunu aşan seviye / 50) uygulanır. Yuvarlanmış referanslar sapma yaratabilir. Seviye ölçeği ayrıntısı aşağıdaki formülde."),
    Hint("Yetenek ağacı • Resimler 29 Aralık 2026 tarihinde resmî wikinin ağaç sayfalarından alındı ve uygulamanın içinde durur. Başka oyuncunun yolu eşyalarından tahmin edilir, puanlar ve sıra öneridir."),
    Section("Resmî adresler"));
  foreach(var p in new[]{"atualizacoes","arvores","sistemas/clas-e-ranking","sistemas/mercado","sistemas/arvores","sistemas/atributos","formulas/atributos-por-nivel","itens","sistemas/qualidade","sistemas/craft","sistemas/convites"})s.Children.Add(Link(Wiki+p));
  s.Children.Add(Gap());s.Children.Add(Section("Yerel dosya"));s.Children.Add(Link(file));page.Children.Add(Box(s));
 }
 // Geliştirici denemesi için ayrı veri klasörü. Asıl kayıtlara dokunmaz.
 static void UseFolder(string dir){file=FilePath.Combine(FilePath.GetFullPath(dir),"kayitlar.xml");cacheDir=FilePath.Combine(FilePath.GetFullPath(dir),"WikiSets");}
 Desk(Book data,bool testMode=false){
  testing=testMode;
  if(!testing){
   prices=PriceBook.Read(PriceFile);
   if(File.Exists(OwnFile))using(var x=System.Xml.XmlReader.Create(OwnFile,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null}))own=(List<OwnGear>)new System.Xml.Serialization.XmlSerializer(typeof(List<OwnGear>)).Deserialize(x);
   catalog=catalog.Select(p=>p.Cached(cacheDir)).ToArray();
   if(!data.RankIntroduced){data.RankIntroduced=true;data.Tab=6;data.SetsIntroduced=true;}if(!data.SetsIntroduced){data.Tab=5;data.SetsIntroduced=true;}
   Schedule();
  }
  book=data;bool newcomer=!testing&&!File.Exists(CoachPath);LoadCoach();if(newcomer){book.Tab=7;SaveCoach();}
  Title="Legends Idle Companion";Background=B(Bg);FontFamily=new FontFamily("Segoe UI");FontSize=14;
  Width=Math.Min(1160,SystemParameters.WorkArea.Width-16);Height=Math.Min(890,SystemParameters.WorkArea.Height-20);
  MinWidth=Math.Min(960,Width);MinHeight=510;WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
  var root=new DockPanel{Margin=new Thickness(24,17,19,8)};
  header=V();header.Margin=new Thickness(0,0,5,0);DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  page=V();page.Margin=new Thickness(0,0,5,10);
  scroller=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};root.Children.Add(scroller);
  Content=root;DarkTitle(this);Watch(this);
  Render();
  Closing+=(s,e)=>{if(following)stopFollow.Cancel();try{Save();}catch(Exception err){e.Cancel=MessageBox.Show(err.Message+"\n"+"Kaydetmeden kapat?","Kayıt hatası",MessageBoxButton.YesNo)!=MessageBoxResult.Yes;}};
 }
 [STAThread] public static int Main(string[] args){
  System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("tr-TR");
#if CHECKS
  bool test=args.Length==2&&args[0]=="--check";
#endif
  try{
   System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
   Rules.Load();Market.Load();Guide.Load();Lang.Load();
   var app=new Application();
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))app.Resources=(ResourceDictionary)XamlReader.Load(s);
#if CHECKS
   if(test){Verify(args[1]);return 0;}
   return 2;
#else
   bool first,trial=args.Length==2&&args[0]=="--veri";if(trial)UseFolder(args[1]);
   using(var mutex=new System.Threading.Mutex(true,"Local\\LegendsIdleCompanionV1"+(trial?"Deneme":""),out first)){
    if(!first){MessageBox.Show("Legends Idle Companion zaten açık. Görev çubuğundaki pencereyi seç.");return 0;}
    return app.Run(new Desk(Book.Read(file)));
   }
#endif
  }catch(Exception err){
#if CHECKS
   if(test)File.WriteAllText(FilePath.Combine(args[1],"check-error.txt"),err.ToString());
#else
   MessageBox.Show(err.Message+"\nVeri yolu\n"+file,"Legends Idle Companion • Açılış hatası");
#endif
   return 1;
  }
 }

}}


