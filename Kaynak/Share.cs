using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FilePath=System.IO.Path;
namespace Companion {
// Build'i kısa metne çevirir: LI1-XXXXXX-XXXXXX-…
// İçinde yalnız şampiyon, seviye, öncelik, yol ve eşyalar vardır. Build adı, oyuncu adı ve tarih girmez.
// Kod başkasından gelir: her alan sınanır, tanınmayan ya da bozuk kod FormatException verir ve hiçbir kaydı değiştirmez.
static class BuildCode {
 public const int Version=1;
 // Karışan I, L, O ve U harfleri yok. Büyük küçük harf fark etmez, Discord'un silebileceği işaret (_ * ~) kullanılmaz.
 const string Letters="0123456789ABCDEFGHJKMNPQRSTVWXYZ";
 const int NoGrade=7,NoRefine=15;
 // Eşya sırası sürümden sürüme değişebilir. Kimlik, wikideki sabit adresin özetidir.
 static uint Hash(string key,int bits){uint h=2166136261;foreach(byte b in Encoding.UTF8.GetBytes(key)){h^=b;h*=16777619;}return (h>>bits^h)&((1u<<bits)-1);}
 public static uint Id(Item i){return Hash(i.Key,22);}
 public static uint Id(Champ c){return Hash(c.Key,12);}
 static void Put(List<bool> bits,uint value,int size){for(int i=size-1;i>=0;i--)bits.Add((value>>i&1)==1);}
#if CHECKS
 public static string Raw(params int[] pairs){var bits=new List<bool>();for(int i=0;i<pairs.Length;i+=2)Put(bits,(uint)pairs[i],pairs[i+1]);return Seal(bits);}
#endif
 static uint Take(List<bool> bits,ref int at,int size){uint v=0;for(int i=0;i<size;i++)v=v<<1|(bits[at++]?1u:0);return v;}
 // CRC-32, 20 bite indirilmiş. Sürüm numarası da denetime girer.
 static uint Check(IEnumerable<bool> bits){
  uint c=0xFFFFFFFF;var all=new List<bool>();Put(all,Version,8);all.AddRange(bits);
  foreach(bool b in all){bool x=(c>>31==1)!=b;c<<=1;if(x)c^=0x04C11DB7;}
  return (c^c>>12)&0xFFFFF;
 }
 static bool Fits(string raw){return !string.IsNullOrWhiteSpace(raw)&&Guide.ByName(RankRow.Base(raw))!=null;}
 // Katalogda bulunmayan ad koda giremez, yuvası boş kalır.
 public static int Lost(SavedBuild b){return b.Gear.Count(g=>!string.IsNullOrWhiteSpace(g)&&!Fits(g));}
 public static string Write(SavedBuild b){
  var bits=new List<bool>();
  Put(bits,Id(Guide.Champ(b.Champion)),12);Put(bits,(uint)Math.Max(1,Math.Min(100000,b.Level)),17);Put(bits,(uint)Math.Max(0,Math.Min(3,b.Focus)),2);Put(bits,(uint)(Math.Max(-1,Math.Min(2,b.Way))+1),2);
  foreach(var g in b.Gear)bits.Add(Fits(g));
  foreach(var g in b.Gear.Where(Fits)){
   var p=Piece.Parse(g);int? plus=RankRow.Refine(g);
   Put(bits,Id(p.Item),22);bits.Add(p.Work);Put(bits,(uint)(p.Grade<0?NoGrade:p.Grade),3);Put(bits,(uint)(p.Grade<0||!plus.HasValue||plus>10?NoRefine:plus.Value),4);
  }
  return Seal(bits);
 }
 static string Seal(List<bool> bits){
  Put(bits,Check(bits),20);
  var s=new StringBuilder("LI"+Version);int at=0;
  for(int n=0;at<bits.Count;n++){if(n%6==0)s.Append('-');s.Append(Letters[(int)Take(bits,ref at,5)]);}
  return s.ToString();
 }
 static FormatException Broken(){return new FormatException(Lang.L("Kod eksik veya bozuk. Kodun tamamını kopyalayıp yeniden yapıştır.","O código está incompleto ou corrompido. Copie o código inteiro e cole de novo."));}
 public static SavedBuild Read(string text){
  if(string.IsNullOrWhiteSpace(text))throw new FormatException(Lang.L("Önce bir build kodu yapıştır.","Cole primeiro um código de build."));
  var m=text.Length>4000?Match.Empty:Regex.Match(text,@"(?<![0-9A-Za-z])LI([0-9]{1,4})-([0-9A-Za-z-]+)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  if(!m.Success)throw new FormatException(Lang.L("Burada build kodu yok. Kod LI1- ile başlar.","Não há código de build aqui. O código começa com LI1-."));
  int version=int.Parse(m.Groups[1].Value);
  if(version!=Version)throw new FormatException(version>Version?Lang.L("Bu kod daha yeni bir sürümle yapılmış. Uygulamayı güncelle.","Este código foi feito em uma versão mais nova. Atualize o aplicativo."):Lang.L("Bu kodun sürümü tanınmıyor.","A versão deste código não é reconhecida."));
  string body=m.Groups[2].Value.Replace("-","").ToUpperInvariant().Replace('O','0').Replace('I','1').Replace('L','1');
  if(body.Length<12||body.Length>54||body.Length%6!=0||body.Any(x=>Letters.IndexOf(x)<0))throw Broken();
  var bits=new List<bool>();foreach(char x in body)Put(bits,(uint)Letters.IndexOf(x),5);
  int at=bits.Count-20;uint sum=Take(bits,ref at,20);
  if(Check(bits.Take(bits.Count-20))!=sum)throw Broken();
  at=0;uint champ=Take(bits,ref at,12);int level=(int)Take(bits,ref at,17),focus=(int)Take(bits,ref at,2),way=(int)Take(bits,ref at,2)-1;
  var mask=Enumerable.Range(0,7).Select(i=>Take(bits,ref at,1)==1).ToArray();
  if(bits.Count!=60+30*mask.Count(x=>x)||level<1||level>100000)throw Broken();
  var c=Guide.Champs.FirstOrDefault(x=>Id(x)==champ);
  if(c==null)throw new FormatException(Lang.L("Kodda bu sürümün tanımadığı bir şampiyon var. Uygulamayı güncelle.","O código traz um campeão que esta versão não conhece. Atualize o aplicativo."));
  var b=new SavedBuild{Champion=c.Name,Level=level,Focus=focus,Way=way,Time=DateTime.Now};int unknown=0;
  for(int k=0;k<7;k++){
   if(!mask[k])continue;
   uint id=Take(bits,ref at,22);bool work=Take(bits,ref at,1)==1;int grade=(int)Take(bits,ref at,3),refine=(int)Take(bits,ref at,4);
   if(refine>10&&refine!=NoRefine||grade==NoGrade&&refine!=NoRefine)throw Broken();
   var i=Guide.Items.Values.FirstOrDefault(x=>Id(x)==id);if(i==null||work&&i.Work==null){unknown++;continue;}
   b.Gear[k]=(work?i.Work.Tr:i.Name.Tr)+(grade==NoGrade?"":" "+Rules.Grades[grade]+(refine==NoRefine?"":"+"+refine));
  }
  if(unknown>0)throw new FormatException(Lang.F("Kodda bu sürümün tanımadığı {0} eşya var. Uygulamayı güncelle.","O código traz {0} item(ns) que esta versão não conhece. Atualize o aplicativo.",unknown));
  return b;
 }
}
partial class Desk {
 string shareNote="",shareCode="";ImageSource shareImage;
 // Paylaş satırı. Uygulama hiçbir yere göndermez: yalnız panoya kopyalar ya da dosyaya yazar.
 UIElement ShareRow(SavedBuild b){
  Action<Action> full=go=>{if(b.Gear.All(string.IsNullOrWhiteSpace))throw new Exception(Lang.L("Önce en az bir eşya seç.","Escolha pelo menos um item."));go();};
  Action<string,ImageSource> done=(note,image)=>{int lost=BuildCode.Lost(b);shareCode=BuildCode.Write(b);shareImage=image;shareNote=note+(lost==0?"":" "+Lang.F("Katalogda olmayan {0} eşya koda girmedi.","{0} item(ns) fora do catálogo não entraram no código.",lost));Render(true);};
  var row=Wrap(new UIElement[]{
   Space(Label(Lang.L("Paylaş:","Compartilhar:"))),
   Space(Act(Lang.L("Resmi kopyala","Copiar imagem"),()=>full(()=>{var img=CardImage(b);ToClipboard(()=>Clipboard.SetDataObject(ImageData(img),true));done(Lang.L("Resim kopyalandı. Discord’da Ctrl+V ile yapıştır.","Imagem copiada. Cole no Discord com Ctrl+V."),img);}),true)),
   Space(Act(Lang.L("Resmi kaydet","Salvar imagem"),()=>full(()=>{var img=CardImage(b);var path=AskPath(Guide.Champ(b.Champion).Key+"-build.png");if(path==null)return;SavePng(img,path);done(Lang.F("Resim kaydedildi: {0}","Imagem salva: {0}",path),img);}))),
   Space(Act(Lang.L("Kodu kopyala","Copiar código"),()=>full(()=>{ToClipboard(()=>Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText,BuildCode.Write(b)),true));done(Lang.L("Kod kopyalandı. Arkadaşın “Kod yapıştır” ile açar.","Código copiado. Seu amigo abre com “Colar código”."),null);}))),
   Space(Act(Lang.L("Kod yapıştır","Colar código"),PasteCode))});
  if(shareNote==""||shareCode!=BuildCode.Write(b))return row;
  var v=V(W("✓  "+shareNote,16,Good,true,6));
  if(shareImage!=null){var pic=new Image{Source=shareImage,Width=440,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left};RenderOptions.SetBitmapScalingMode(pic,BitmapScalingMode.HighQuality);AutomationProperties.SetName(pic,Lang.L("Kopyalanan resmin önizlemesi","Prévia da imagem"));v.Children.Add(pic);}
  else v.Children.Add(W(shareCode,16,Dark,true));
  return V(row,Card(v,14,GoodBg,0,"#3D7566"));
 }
 static FrameworkElement Label(string text){var t=W(text,16,Sub,true);t.Margin=new Thickness(2,0,4,0);return t;}
 // Pano başka bir uygulamada açık kalabilir. Birkaç kez denenir.
 static void ToClipboard(Action put){
  for(int i=0;;i++)try{put();return;}catch(System.Runtime.InteropServices.ExternalException){if(i==5)throw new Exception(Lang.L("Pano şu an başka bir uygulamada açık. Birkaç saniye sonra yeniden dene.","A área de transferência está em uso. Tente de novo em alguns segundos."));System.Threading.Thread.Sleep(80);}
 }
 string AskPath(string name){
  if(testing)return null;
  var d=new Microsoft.Win32.SaveFileDialog{Title=Lang.L("Resmi kaydet","Salvar imagem"),FileName=name,DefaultExt=".png",AddExtension=true,OverwritePrompt=true,Filter=Lang.L("PNG resmi|*.png","Imagem PNG|*.png"),InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)};
  return d.ShowDialog(this)==true?d.FileName:null;
 }

 // ——— Koddan yeni build ———
 static string FreeName(IEnumerable<SavedBuild> builds,string wanted){string name=wanted;int n=2;while(builds.Any(x=>x.Name==name))name=wanted+" "+n++;return name;}
 // Mevcut build'lere dokunmaz, sona yeni bir build ekler.
 SavedBuild Import(string text){
  var b=BuildCode.Read(text);b.Name=FreeName(coach.Builds,Lang.F("{0} (koddan)","{0} (código)",b.Champion));
  coach.Builds.Add(b);mine=b;openPiece.Clear();SaveCoach();return b;
 }
 void PasteCode(){
  var f=Field();f.MaxLength=4000;f.Height=84;f.FontSize=16;f.FontWeight=FontWeights.Bold;f.TextWrapping=TextWrapping.Wrap;f.AcceptsReturn=true;f.VerticalContentAlignment=VerticalAlignment.Top;
  if(!testing)try{if(Clipboard.ContainsText()){var t=Clipboard.GetText();BuildCode.Read(t);f.Text=t.Trim();}}catch(FormatException){}catch(System.Runtime.InteropServices.ExternalException){}
  var show=V();Window d=null;
  var ok=Act(Lang.L("Yeni build olarak aç","Abrir como nova build"),()=>{Import(f.Text);d.Close();coachTab=0;Render();},true);
  Action look=()=>{
   show.Children.Clear();ok.IsEnabled=false;
   if(f.Text.Trim()==""){show.Children.Add(W(Lang.L("Kodu buraya yapıştır (Ctrl+V). Kodun içindeki build burada görünür.","Cole o código aqui (Ctrl+V). A build aparece abaixo."),16,Soft));return;}
   SavedBuild b;try{b=BuildCode.Read(f.Text);}catch(FormatException ex){show.Children.Add(W("!  "+ex.Message,16,Bad,true));return;}
   ok.IsEnabled=true;show.Children.Add(W(BuildLine(b),18,Good,true,8));
   show.Children.Add(Wrap(b.Gear.Select(Piece.Parse).Where(p=>p!=null).Select(p=>{var x=V(Icon(p.Item,40),W(p.Quality==""?"—":p.Quality,14,p.Grade>=4?Warn:Deep,true));((TextBlock)x.Children[1]).HorizontalAlignment=HorizontalAlignment.Center;x.ToolTip=Advisor.Held(p);return (UIElement)Space(x);})));
  };
  f.TextChanged+=(s,e)=>look();look();
  d=Dialog(Lang.L("Build kodunu aç","Abrir código de build"),V(Named(Lang.L("Build kodu","Código da build"),f),Card(show,14),W(Lang.L("Mevcut build’lerin değişmez, bu kod yeni bir build olarak eklenir.","Suas builds atuais não mudam; o código entra como uma build nova."),15,Sub,false,12),ok),640);
  d.Loaded+=(s,e)=>f.Focus();Open(d);
 }
 static string BuildLine(SavedBuild b){
  var c=Guide.Champ(b.Champion);
  return Lang.F("{0}   ·   Sv. {1}   ·   {2}   ·   {3}","{0}   ·   Nv. {1}   ·   {2}   ·   {3}",c.Name,b.Level,Advisor.Focuses[b.Focus],b.Way<0?Lang.L("Yol otomatik","Caminho automático"):c.Ways[b.Way].Name.ToString());
 }

 // ——— Resim kartı ———
 // Discord önizlemesi resmi yaklaşık yarıya küçültür. Kartta 22 puntodan küçük ve ince yazı kullanılmaz.
 const int CardWidth=1100;
 static double WordWidth(string text,double size){
  return text.Split(' ').Max(w=>new FormattedText(w,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),size,Brushes.White).WidthIncludingTrailingWhitespace);
 }
 static Border Tile(UIElement content,string bg,string edge){return new Border{Child=content,Background=B(bg),BorderBrush=B(edge),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(14),Padding=new Thickness(12,10,8,10),Margin=new Thickness(0,0,12,12),MinHeight=132};}
 // Build adı karta yazılmaz: Top 15'ten kopyalanan build'in adında oyuncu adı olabilir.
 static FrameworkElement ShareCard(SavedBuild b){
  var c=Guide.Champ(b.Champion);var gear=Pieces(b.Gear);var r=Advisor.Analyze(c,gear,b.Level,b.Focus,b.Way,null,0);string tone=r.Fit>=85?Good:r.Fit>=70?Deep:r.Fit>=55?Warn:Bad;
  var tiles=new UniformGrid{Columns=4,Margin=new Thickness(0,0,-12,0)};
  foreach(var p in gear){
   if(p==null){var none=W(Lang.L("Boş","Vazio"),24,Soft,true);none.HorizontalAlignment=HorizontalAlignment.Center;tiles.Children.Add(Tile(none,"#121B2B",Line));continue;}
   string name=p.Item==null?RankRow.Base(p.Raw):p.Work?p.Item.Work.ToString():p.Item.ToString();double size=23;while(size>13&&WordWidth(name,size)>134)size--;
   var pic=Picture(p.Item==null?"":p.Item.Name.Tr,80);
   var text=V(W(name,size,"#FFFFFF",true,2),W(p.Quality==""?"—":p.Quality,30,p.Grade>=4?Gold:"#B9CDFF",true));((TextBlock)text.Children[0]).LineHeight=size*1.16;text.VerticalAlignment=VerticalAlignment.Center;
   tiles.Children.Add(Tile(Cols("80 12 *",pic,Gap(),text),Paper,Line));
  }
  var score=Row(W(Math.Round(r.Fit).ToString(),66,tone,true),W(" / 100",27,"#FFFFFF",true));((TextBlock)score.Children[1]).VerticalAlignment=VerticalAlignment.Bottom;((TextBlock)score.Children[1]).Margin=new Thickness(0,0,0,13);
  score.Margin=new Thickness(0,-10,0,-6);tiles.Children.Add(Tile(V(W(Lang.L("Uyum puanı","Encaixe"),24,"#FFFFFF",true),score),r.Fit>=85?GoodBg:r.Fit>=70?DeepBg:r.Fit>=55?WarnBg:BadBg,tone));
  string code=BuildCode.Write(b);var parts=code.Split('-');int half=(parts.Length+1)/2;
  string shown=parts.Length<=5?code:string.Join("-",parts.Take(half))+"-\n"+string.Join("-",parts.Skip(half));
  var mono=W(shown,29,"#FFFFFF",true);mono.FontFamily=new FontFamily("Consolas");
  var title=V(W(c.Name,54,"#FFFFFF",true),W(Lang.F("Sv. {0}   ·   {1}","Nv. {0}   ·   {1}",b.Level,r.Main.Way.Name),27,"#DCE6F5",true));((TextBlock)title.Children[0]).Margin=new Thickness(0,-12,0,0);
  var kind=V(W(r.Type,27,"#A9F0D2",true),W(Lang.F("Öncelik: {0}","Prioridade: {0}",Advisor.Focuses[b.Focus]),24,"#DCE6F5",true));foreach(TextBlock t in kind.Children)t.TextAlignment=TextAlignment.Right;kind.VerticalAlignment=VerticalAlignment.Center;kind.MaxWidth=430;
  var sign=V(W("Legends Idle Companion",23,Mint,true),W(Lang.L("Resmî olmayan uygulama","Aplicativo não oficial"),22,"#DCE6F5",true));foreach(TextBlock t in sign.Children)t.TextAlignment=TextAlignment.Right;
  var note=new Border{Background=B(WarnBg),CornerRadius=new CornerRadius(12),Padding=new Thickness(16,9,16,10),Margin=new Thickness(0,4,0,14),Child=W(Lang.L("ÖNERİ   ·   Uyum puanı hasar değildir, oyunda ölçülmedi.","SUGESTÃO   ·   O encaixe não é dano e não foi medido no jogo."),25,Gold,true)};
  var all=V(Cols("* 20 a",title,Gap(),kind),Gap(14),tiles,note,Cols("* 16 a",V(W(Lang.L("Build kodu","Código da build"),22,"#A9F0D2",true,2),mono),Gap(),sign));
  return new Border{Width=CardWidth,Background=B(Bg),BorderBrush=B(MintFill),BorderThickness=new Thickness(0,8,0,0),Padding=new Thickness(32,24,32,26),Child=all,UseLayoutRounding=true,SnapsToDevicePixels=true};
 }
 static BitmapSource CardImage(SavedBuild b){
  var el=ShareCard(b);TextElementFont(el);el.Measure(new Size(CardWidth,double.PositiveInfinity));double h=Math.Ceiling(el.DesiredSize.Height);el.Arrange(new Rect(0,0,CardWidth,h));el.UpdateLayout();
  var raw=new RenderTargetBitmap(CardWidth,(int)h,96,96,PixelFormats.Pbgra32);raw.Render(el);
  // Saydamlık bazı programlarda siyah görünür, kart opak kaydedilir.
  var flat=new FormatConvertedBitmap(raw,PixelFormats.Bgr24,null,0);var copy=new WriteableBitmap(flat);copy.Freeze();return copy;
 }
 static void TextElementFont(FrameworkElement el){System.Windows.Documents.TextElement.SetFontFamily(el,new FontFamily("Segoe UI"));}
 static byte[] Png(BitmapSource image){var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(image));using(var m=new MemoryStream()){p.Save(m);return m.ToArray();}}
 static void SavePng(BitmapSource image,string path){
  try{File.WriteAllBytes(path,Png(image));}
  catch(Exception ex){if(ex is IOException||ex is UnauthorizedAccessException)throw new Exception(Lang.F("Resim kaydedilemedi: {0}","Não foi possível salvar a imagem: {0}",ex.Message));throw;}
 }
 static DataObject ImageData(BitmapSource image){var d=new DataObject();d.SetImage(image);d.SetData("PNG",new MemoryStream(Png(image)),false);return d;}
}
}
