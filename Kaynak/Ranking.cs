using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Accessibility;
// Oyun ekranını okur. Etkin çağrılar yalnız Node.Press ve Node.Write'tır. Scan.cs ve Redeem.cs bunları kendi izin listesinden geçirerek kullanır.
// Pazar okuma ekleme: oyunun Kullanım Koşulları madde 4.5 bunu ayrıca yasaklar.
namespace Companion {
public class RankRow {
 public int Rank,Level,Power;
 public string Player;
 public string[] Gear;
 public DateTime? Seen;
 public static string Base(string item){return Regex.Replace(item,@" (SSS|SS|[SABCD])(\+\d{1,2})?$","");}
 public static string Grade(string item){return Regex.Match(item,@" (SSS|SS|[SABCD])(\+\d{1,2})?$").Groups[1].Value;}
 public static int? Refine(string item){var m=Regex.Match(item,@" (?:SSS|SS|[SABCD])\+(\d{1,2})$");return m.Success?int.Parse(m.Groups[1].Value):(int?)null;}
 public string Signature(){return string.Join("|",Gear.Select(Base).OrderBy(k=>k,StringComparer.Ordinal));}
}
public class Reading {
 public string Champion;
 public DateTime Time;
 public List<RankRow> Rows=new List<RankRow>();
 public List<string> Order=new List<string>();
 public IEnumerable<KeyValuePair<string,int>> Counts(){
  return Rows.SelectMany(row=>row.Gear.Select(RankRow.Base).Distinct()).GroupBy(x=>x)
   .OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).Select(g=>new KeyValuePair<string,int>(g.Key,g.Count()));
 }
}
interface INode {
 string Name{get;}
 int Role{get;}
 bool Selected{get;}
 IEnumerable<INode> Kids();
}
interface IPress:INode {void Press();}
// Yalnız davet kodu için (Redeem.cs).
interface IBox:IPress {bool Editable{get;}bool Enabled{get;}string Value{get;}void Write(string code);}
static class NodeTools {
 public const int Button=43,Radio=45,Tab=37,Panel=38,Group=20,Label=41,Text=42,Picture=40,Document=15;
 // Pazar ve sohbet pencerelerinin içine hiç girilmez.
 public static bool Closed(string name){return name=="Sohbet"||name=="Mesajlar"||name.StartsWith("Pazar",StringComparison.Ordinal)||name.StartsWith("Oyuncu pazarı",StringComparison.Ordinal);}
 // Geri alınamaz hesap düğmeleri: Hesabı sil, Hesabı sıfırla, Hesaptan çık, Bağlantıyı kaldır. Kontrol basışın içindedir, hiçbir izin listesi bunu aşamaz.
 public static bool Never(string name){return !name.StartsWith("Profil: ",StringComparison.Ordinal)&&Regex.IsMatch(name,@"(^|\s)([Ss]il|SİL|[Ss]ıfırla|SIFIRLA|[Kk]aldır|KALDIR|[Çç]ık|ÇIK)");}
 // Oyun ekranı okuma sırasında değişirse Chrome bu hataları verir. Yeniden okumak yeter.
 public static bool Moving(Exception e){return e is COMException||e is InvalidCastException||e is ArgumentException||e is NullReferenceException;}
 static bool Skip(INode n){int r=n.Role;return r==Button||r==Radio||r==Label||r==Text||Closed(n.Name);}
 public static IEnumerable<INode> Walk(this INode n,int depth){
  if(depth<=0)yield break;
  foreach(var child in n.Kids()){
   yield return child;
   if(depth>1&&!Skip(child))foreach(var x in child.Walk(depth-1))yield return x;
  }
 }
 public static INode Find(this INode n,string name,int role=0,int depth=6){return n.Walk(depth).FirstOrDefault(x=>(role==0||x.Role==role)&&x.Name==name);}
 // Metinler düğme içinde olduğundan burada tüm alt öğelere inilir.
 public static List<string> Words(this INode n,int depth=5){
  var list=new List<string>();Collect(n,depth,list);return list;
 }
 static void Collect(INode n,int depth,List<string> list){
  if(depth<=0)return;
  foreach(var k in n.Kids()){
   if(k.Role==Label){if(k.Name!="")list.Add(k.Name);}
   else{if(k.Role==Text&&!k.Kids().Any()&&k.Name!="")list.Add(k.Name);Collect(k,depth-1,list);}
  }
 }
}
sealed class BoardView {public string Champion;public string[] Order;public string Key(){return Champion+"|"+string.Join("|",Order);}}
sealed class OwnView {public string Champion;public int Level;public int? Free,Power;public double? XpNow,XpNeed;public string[] Gear;}
sealed class ScreenView {
 public BoardView Board;
 public RankRow Profile;
 public string ProfileChampion,Hint;
 public bool Hall;
 // 0: salon kapalı, 1: salon açık, 2: şampiyon sıralaması veya profil okunuyor
 public int Step{get{return Board!=null||Profile!=null||ProfileOpen?2:Hall?1:0;}}
 public bool ProfileOpen;
 public string Key(){return Profile!=null?"P|"+ProfileChampion+"|"+Profile.Player+"|"+Profile.Level+"|"+Profile.Power+"|"+string.Join("|",Profile.Gear):Board!=null?"B|"+Board.Key():"-"+Hint;}
}
static class ScreenParser {
 public const string Cards="Baktığın oyuncunun şampiyonları",Hall="Onur salonu";
 static int Number(string text,string pattern){
  int i;return int.TryParse(Regex.Match(text,pattern).Groups[1].Value.Replace(".",""),out i)?i:0;
 }
 // "1,1 Mn", "126,2 B", "+52.102" gibi Türkçe kısaltmalar. Kısaltılmış değer yuvarlaktır.
 public static double? Short(string s){
  var m=Regex.Match((s??"").Replace('\u2212','-').Trim(),@"^([+-]?)(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d+))?\s*(B|Mn|Mr)?$");
  if(!m.Success)return null;
  double v=double.Parse(m.Groups[2].Value.Replace(".","")+"."+(m.Groups[3].Success?m.Groups[3].Value:"0"),System.Globalization.CultureInfo.InvariantCulture);
  string u=m.Groups[4].Value;v*=u=="B"?1e3:u=="Mn"?1e6:u=="Mr"?1e9:1;
  return m.Groups[1].Value=="-"?-v:v;
 }
 // Kalite ve yükseltme ayrı metinlerde olabilir. Tek anlamlı değilse boş döner, tahmin edilmez.
 // HUD'da eşya üstündeki çıplak sayı geçici sayaçtır (yük veya bekleme), yükseltme değildir.
 public static string Suffix(IEnumerable<string> words){
  var tokens=words.SelectMany(w=>w.Split(new[]{' ','\u00a0'},StringSplitOptions.RemoveEmptyEntries)).ToList();
  // Oyun profilde "A", "+", "7" diye üç ayrı metin verir. Yalnız açık + işaretinden sonraki sayı birleştirilir.
  for(int i=tokens.Count-2;i>=0;i--)if((tokens[i]=="+"||Regex.IsMatch(tokens[i],@"^(SSS|SS|[SABCD])\+$"))&&Regex.IsMatch(tokens[i+1],@"^\d{1,2}$")){tokens[i]+=tokens[i+1];tokens.RemoveAt(i+1);}
  var full=tokens.Select(t=>Regex.Match(t,@"^(SSS|SS|[SABCD])(\+\d{1,2})?$")).Where(m=>m.Success).ToList();
  if(full.Count!=1)return "";
  string grade=full[0].Groups[1].Value,plus=full[0].Groups[2].Value;
  if(plus==""){
   var p=tokens.Where(t=>Regex.IsMatch(t,@"^\+\d{1,2}$")).ToList();
   if(p.Count==1)plus=p[0];
  }
  if(plus!=""&&int.Parse(plus.Substring(1))>10)plus="";
  return " "+grade+plus;
 }
 static IEnumerable<INode> Windows(INode doc){return doc.Kids().SelectMany(x=>x.Kids()).Where(x=>x.Name!=""&&x.Role!=NodeTools.Button&&x.Role!=NodeTools.Label&&!NodeTools.Closed(x.Name));}
 public static ScreenView Read(INode doc,string[] champions){
  var view=new ScreenView();INode hall=null,person=null,cards=null;
  foreach(var w in Windows(doc)){
   if(w.Name==Hall)hall=w;
   else{var c=w.Find(Cards,0,4);if(c!=null){person=w;cards=c;}}
  }
  view.Hall=hall!=null;view.ProfileOpen=person!=null;
  if(person!=null){Profile(person,cards,view);return view;}
  if(hall==null){view.Hint="Oyunda Onur salonunu aç (R).";return view;}
  Board(hall,champions,view);return view;
 }
 static void Board(INode hall,string[] champions,ScreenView view){
  var panel=hall.Find("Güç",NodeTools.Panel,1);
  if(panel==null){view.Hint="Onur salonunda Güç sekmesini seç.";return;}
  var filter=panel.Walk(4).FirstOrDefault(x=>x.Role==NodeTools.Radio&&x.Selected);
  if(filter==null||!champions.Contains(filter.Name)){view.Hint="Güç sekmesinde bir şampiyon filtresi seç.";return;}
  var podium=panel.Find("Podyum",0,4);
  // Filtre değişince eski liste kısa süre ekranda kalabilir. Podyumdaki şampiyon adı eşleşmeden kabul edilmez.
  if(podium==null||podium.Walk(3).Count(x=>x.Name==filter.Name)<3){view.Hint=filter.Name+" sıralaması yükleniyor…";return;}
  var names=panel.Walk(8).Where(x=>x.Role==NodeTools.Button&&x.Name.StartsWith("Profil: ",StringComparison.Ordinal)).Take(15).Select(x=>x.Name.Substring(8)).ToArray();
  if(names.Length<3||names.Distinct().Count()!=names.Length){view.Hint="Sıralama okunamadı.";return;}
  view.Board=new BoardView{Champion=filter.Name,Order=names};
 }
 // 28.12.2026 oyun güncellemesinden beri pencerenin adı "Profil". Oyuncunun adı pencerenin adlı ilk grubundaki son metindir (önünde VIP Mührü olabilir).
 public static string Player(INode p){
  var head=p.Kids().FirstOrDefault(x=>x.Role==NodeTools.Group&&x.Name!="");
  var text=head==null?null:head.Walk(3).LastOrDefault(x=>x.Role==NodeTools.Label&&x.Name!="");
  return text!=null&&head.Name.EndsWith(text.Name,StringComparison.Ordinal)?text.Name:"";
 }
 static void Profile(INode p,INode cards,ScreenView view){
  var card=cards.Walk(3).FirstOrDefault(x=>x.Role==NodeTools.Tab&&x.Selected);
  var m=card==null?Match.Empty:Regex.Match(card.Name,@"^(.+?), Seviye (\d+)");
  if(!m.Success){view.Hint="Profil yükleniyor…";return;}
  string champ=m.Groups[1].Value;
  // Eşyalar ayrı bir başlık altında değil, şampiyonun kendi panelinde üç sıra halinde durur.
  var panel=p.Walk(2).FirstOrDefault(x=>x.Role==NodeTools.Panel&&x.Name==champ);
  var parts=panel==null?null:panel.Walk(3).Where(x=>x.Role==NodeTools.Button).Take(8).ToList();
  if(parts==null){view.Hint=champ+" kartı yükleniyor…";return;}
  if(parts.Count!=7||parts.Any(x=>x.Name=="")){view.Hint=champ+" • Yedi eşya görünmüyor, kaydedilmedi.";return;}
  var words=panel.Words();int at=words.IndexOf("Güç");
  int power=at<0||at+1>=words.Count?0:Number(words[at+1],@"^([\d.]+)$");
  int level=int.Parse(m.Groups[2].Value);
  if(power==0){view.Hint=champ+" • Güç okunamadı.";return;}
  string player=Player(p);
  if(player==""){view.Hint="Oyuncu adı okunamadı.";return;}
  view.ProfileChampion=champ;
  view.Profile=new RankRow{Player=player,Level=level,Power=power,Gear=parts.Select(x=>x.Name+Suffix(x.Words())).ToArray()};
 }
 // Kendi HUD'un: seviye, XP, boş puan, Güç ve kuşanılmış eşyalar.
 public static OwnView Own(INode doc){
  var o=new OwnView();var all=doc.Walk(12).ToList();
  foreach(var n in all){
   Match m;
   if(n.Role==NodeTools.Picture&&(m=Regex.Match(n.Name,@"^([\d.]+) / ([\d.]+) XP$")).Success){o.XpNow=Short(m.Groups[1].Value);o.XpNeed=Short(m.Groups[2].Value);}
   else if(n.Role==NodeTools.Button&&(m=Regex.Match(n.Name,@"Harcanacak (\d+) kabiliyet")).Success)o.Free=int.Parse(m.Groups[1].Value);
   else if(n.Role==NodeTools.Button&&(m=Regex.Match(n.Name,@"\bGüç ([\d.]+)$")).Success)o.Power=(int?)Short(m.Groups[1].Value);
   else if(n.Name=="Kuşanılmış eşyalar"&&o.Gear==null){
    o.Gear=n.Kids().Where(k=>k.Role!=NodeTools.Button).Select(k=>{
     var pic=k.Walk(2).FirstOrDefault(x=>x.Role==NodeTools.Picture&&x.Name!="");
     return pic==null?null:pic.Name+Suffix(k.Words());
    }).Where(x=>x!=null).ToArray();
   }
  }
  int at=all.FindIndex(x=>x.Role==NodeTools.Button&&x.Name=="Profilini gör");
  for(int i=at+1;at>=0&&i<Math.Min(all.Count,at+5);i++)if(all[i].Role==NodeTools.Label&&Regex.IsMatch(all[i].Name,@"^\d+$")){o.Level=int.Parse(all[i].Name);break;}
  // Odaktaki şampiyonun adı HUD'da yazmaz. Takımda aynı seviyede tek kişi varsa bilinir.
  var same=all.Where(x=>x.Role==NodeTools.Button).Select(x=>Regex.Match(x.Name,@"^(.+?), seviye (\d+),")).Where(m=>m.Success&&m.Groups[2].Value==o.Level.ToString()).ToList();
  if(same.Count==1)o.Champion=same[0].Groups[1].Value;
  return o;
 }
}
// Açık oyun penceresine erişim.
internal sealed class GameScreen {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr root,IntPtr after,string cls,string name);
 [DllImport("oleacc.dll")]static extern int AccessibleObjectFromWindow(IntPtr window,uint objectId,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IAccessible result);
 [DllImport("oleacc.dll")]static extern int AccessibleChildren(IAccessible obj,int start,int count,[Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=2)]object[] children,out int obtained);
 sealed class Node:IBox {
  readonly IAccessible el;string name;int role;
  public Node(IAccessible e){el=e;}
  public string Name{get{return name??(name=(el.get_accName(0)??"").Trim());}}
  public int Role{get{if(role==0){var raw=el.get_accRole(0);role=raw is int?(int)raw:-1;}return role;}}
  public bool Selected{get{return (Convert.ToInt32(el.get_accState(0))&18)!=0;}}
  public string Url{get{return el.get_accValue(0)??"";}}
  int State{get{return Convert.ToInt32(el.get_accState(0));}}
  public bool Enabled{get{return (State&1)==0;}}
  // Yazılabilir, odaklanabilir, parola olmayan metin kutusu.
  public bool Editable{get{return Role==NodeTools.Text&&(State&0x20100041)==0x100000;}}
  public string Value{get{return el.get_accValue(0)??"";}}
  public void Press(){
   if(!Enabled)throw new InvalidOperationException("Menü şu anda devre dışı.");
   string now=(el.get_accName(0)??"").Trim();
   if(now!=Name)throw new InvalidOperationException("Menü değişti.");
   if(NodeTools.Never(now))throw new InvalidOperationException("Bu düğmeye basılamaz.");
   // Yeni açılmış tarayıcı, düğmenin eylemi sorulana kadar basışı sessizce yok sayar. Eylem bir kez görülünce beklenmez.
   for(int i=0;!awake&&i<10;i++){if((el.get_accDefaultAction(0)??"")!="")awake=true;else System.Threading.Thread.Sleep(120);}
   el.accDoDefaultAction(0);
  }
  static bool awake;
  // Davet kodundan başka hiçbir şey yazılamaz.
  public void Write(string code){
   if(code!=Invite.Code||!Editable)throw new InvalidOperationException("Bu kutuya yazılamaz.");
   el.set_accValue(0,code);
  }
  public IEnumerable<INode> Kids(){
   int count=Math.Min(256,el.accChildCount);if(count<=0)yield break;
   object[] a=new object[count];int n;
   try{if(AccessibleChildren(el,0,count,a,out n)<0)n=0;}catch(InvalidCastException){n=0;}
   if(n==0){for(int k=0;k<count;k++)a[k]=el.get_accChild(k+1);n=count;}
   for(int i=0;i<n;i++){
    var child=a[i] as IAccessible;
    if(child==null&&a[i] is int)child=el.get_accChild(a[i]) as IAccessible;
    if(child!=null)yield return new Node(child);
   }
  }
 }
 static Node Root(IntPtr hwnd){
  if(hwnd==IntPtr.Zero)return null;
  var id=typeof(IAccessible).GUID;IAccessible e;
  return AccessibleObjectFromWindow(hwnd,0xfffffffc,ref id,out e)!=0||e==null?null:new Node(e);
 }
 static Node Page(){
  var handle=FindWindow("Chrome_WidgetWin_1","Legends Idle");
  if(handle==IntPtr.Zero)throw new InvalidOperationException("Legends Idle oyun penceresi bulunamadı.");
  var n=Root(FindWindowEx(handle,IntPtr.Zero,"Chrome_RenderWidgetHostHWND",null))??Root(handle);
  return n==null?null:n.Role==NodeTools.Document?n:n.Walk(14).FirstOrDefault(x=>x.Role==NodeTools.Document&&x.Name=="Legends Idle") as Node;
 }
 // Her okumada yeniden bağlanır. Pencere veya adres farklıysa hiçbir şey okunmaz.
 public static INode Open(){
  // Yeni açılmış tarayıcı ekran bilgisini ancak sayfanın adı sorulunca hazırlar. O zamana kadar adres boş gelir.
  Node doc=null;
  for(int i=0;i<8;i++){
   if(i>0)System.Threading.Thread.Sleep(150);
   doc=Page();if(doc!=null&&doc.Name!=""&&doc.Url!="")break;
  }
  if(doc==null||doc.Url=="")throw new InvalidOperationException("Oyun ekranı henüz okunamıyor. Birkaç saniye bekle.");
  Uri url;
#if DENEME
  // Deneme derlemesi gerçek oyuna hiç bağlanamaz, yalnız bilgisayardaki sahte sayfayı kabul eder.
  if(!Uri.TryCreate(doc.Url.Split('?')[0],UriKind.Absolute,out url)||!url.IsFile||System.IO.Path.GetFileName(url.LocalPath)!="sahte-oyun.html")throw
#else
  if(!Uri.TryCreate(doc.Url,UriKind.Absolute,out url)||url.Scheme!="https"||url.Host!="legendsidle.lol"||url.AbsolutePath.TrimEnd('/')!="/jogar")throw
#endif
   new InvalidOperationException("Oyun adresi doğrulanamadı.");
  return doc;
 }
}
}
