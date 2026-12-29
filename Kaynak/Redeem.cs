using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
// Davet kodunu, oyuncu onaylayınca onun yerine girer. Başka hiçbir işe kullanılmaz.
// Yol: "Ayarlar" > "Hesap" > "Arkadaşlarını davet et" > "Davet kodum var" kutusu > kutunun yanındaki "Kullan" > "Kapat".
// Hesap ekranında geri alınamaz düğmeler, "Hediye kodu" kutusu ve oyuncunun e-posta adresi de vardır.
// Orada yalnız "Hesap" ve "Arkadaşlarını davet et" aranır. "Kullan" yalnız davet penceresinin içinde aranır.
// Ekrandaki yazıları yalnız aşağıdaki sabit adlarla karşılaştırır. Hiçbir yazıyı saklamaz, döndürmez, kaydetmez.
namespace Companion {
enum CodeEnd {Accepted,Unclear,NoBox,NoGame,NoMenu,OtherCode,NotSure,NotWritten,Cancelled}
sealed class Redeemer {
 public const string Menu="Eylem menüsü",Settings="Ayarlar",Account="Hesap",Door="Arkadaşlarını davet et",Heading="Davet kodum var",Use="Kullan",Shut="Kapat",Gift="Hediye kodu";
 // Basabildiği tek düğme listesi. Listede olmayan hiçbir öğeye basılmaz.
 public static bool Allowed(int role,string name){
  if(NodeTools.Never(name))return false;
  if(name==Account)return Choice(role);
  return role==NodeTools.Button&&(name==Settings||name==Door||name==Use||name==Shut);
 }
 // "Hesap" oyunda düğme, sekme ya da seçenek olarak görünebilir.
 static bool Choice(int role){return role==NodeTools.Button||role==NodeTools.Tab||role==NodeTools.Radio;}
 sealed class Halt:Exception {public readonly CodeEnd End;public Halt(CodeEnd end){End=end;}}
 sealed class Spot {public INode Node;public readonly List<Spot> Kids=new List<Spot>();public int Heads,Boxes,Uses,Gifts;}
 // Tek okumada görülenler. Box ve Button yalnız kutu kesin olarak ayırt edildiyse doludur.
 sealed class Sight {
  public bool Window,Heading,AnyBox;public IBox Box,Button;public INode Shut;
  public string Key(){return Window+"|"+Heading+"|"+AnyBox+"|"+(Box!=null);}
 }
 readonly Func<INode> open;readonly string code;readonly CancellationToken token;readonly Action<int> report;readonly int poll,patience;
 public int Presses;
 public bool Used{get;private set;}
 // report: 0 ekran, 1 pencere açılıyor, 2 kutu aranıyor, 3 kod yazılıyor, 4 Kullan, 5 sonuç bekleniyor
 public Redeemer(Func<INode> open,string code,CancellationToken token,Action<int> report,int poll=60,int patience=6000){this.open=open;this.code=code;this.token=token;this.report=report;this.poll=poll;this.patience=patience;}

 static IEnumerable<INode> Windows(INode doc){return doc.Kids().SelectMany(x=>x.Kids()).Where(x=>x.Name!=""&&x.Role!=NodeTools.Button&&x.Role!=NodeTools.Label&&!NodeTools.Closed(x.Name));}
 // Oyunda başlığın yanında "bitiş: ..." yazar. İkisi tek yazı olarak da okunabilir.
 static bool Head(string name){return name.StartsWith(Heading,StringComparison.Ordinal)&&(name.Length==Heading.Length||!char.IsLetterOrDigit(name[Heading.Length]));}
 static Spot Map(INode n,int depth){
  var s=new Spot{Node=n};int role=n.Role;string name=n.Name;
  if(role!=NodeTools.Button&&Head(name))s.Heads++;
  if(name.StartsWith(Gift,StringComparison.Ordinal))s.Gifts++;
  if(role==NodeTools.Button){if(name==Use)s.Uses++;return s;}
  var box=role==NodeTools.Text?n as IBox:null;
  if(box!=null&&box.Editable){s.Boxes++;return s;}
  if(depth>0)foreach(var k in n.Kids()){var m=Map(k,depth-1);s.Kids.Add(m);s.Heads+=m.Heads;s.Boxes+=m.Boxes;s.Uses+=m.Uses;s.Gifts+=m.Gifts;}
  return s;
 }
 static bool Fits(Spot s){return s.Heads>0&&s.Boxes>0&&s.Uses>0;}
 static IEnumerable<Spot> Flat(Spot s){yield return s;foreach(var k in s.Kids)foreach(var x in Flat(k))yield return x;}
 static Sight See(INode doc){
  var sight=new Sight();var all=Windows(doc).ToList();
  var mine=all.Where(w=>w.Name==Door).ToList();if(mine.Count==0)return sight;
  sight.Window=true;if(mine.Count>1){sight.Heading=sight.AnyBox=true;return sight;}
  var map=Map(mine[0],12);sight.Heading=map.Heads>0;sight.AnyBox=map.Boxes>0&&map.Uses>0;
  sight.Shut=mine[0].Walk(4).FirstOrDefault(x=>x.Role==NodeTools.Button&&x.Name==Shut);
  // "Hediye kodu" aynı pencerede görünüyorsa burası beklenen yer değildir.
  if(map.Gifts>0||!Fits(map))return sight;
  // Başlığı, kutuyu ve düğmeyi birlikte taşıyan en dar bölüme inilir. Orada tek kutu ve tek düğme olmalı.
  var at=map;for(;;){var down=at.Kids.Where(Fits).ToList();if(down.Count!=1)break;at=down[0];}
  if(at.Boxes!=1||at.Uses!=1)return sight;
  var flat=Flat(at).ToList();
  int head=flat.FindIndex(x=>Head(x.Node.Name)),box=flat.FindIndex(x=>x.Kids.Count==0&&x.Boxes==1),use=flat.FindIndex(x=>x.Kids.Count==0&&x.Uses==1);
  if(head<0||head>box||box>use)return sight;
  sight.Box=flat[box].Node as IBox;sight.Button=flat[use].Node as IBox;return sight;
 }
 static INode Panel(INode doc){return One(Windows(doc),x=>x.Name==Settings);}
 // Aynı addan iki tane varsa hangisi olduğu bilinemez, hiçbiri alınmaz.
 static INode One(IEnumerable<INode> list,Func<INode,bool> fit){var hits=list.Where(fit).Take(2).ToList();return hits.Count==1?hits[0]:null;}
 // Ayarlar penceresinde yalnız bu iki ad aranır.
 static INode DoorIn(INode doc){var w=Panel(doc);return w==null?null:One(w.Walk(12),x=>x.Role==NodeTools.Button&&x.Name==Door);}
 static INode AccountIn(INode doc){var w=Panel(doc);return w==null?null:One(w.Walk(12),x=>Choice(x.Role)&&x.Name==Account);}
 static INode MenuKey(INode doc){var m=doc.Find(Menu,0,6);return m==null?null:One(m.Walk(2),x=>x.Role==NodeTools.Button&&x.Name==Settings);}
 void Pause(){token.WaitHandle.WaitOne(poll);token.ThrowIfCancellationRequested();}
 // Oyun ekranı okunurken değişebilir, o zaman yeniden okunur. Bulunamazsa null döner.
 T Wait<T>(Func<INode,T> get,int limit) where T:class {
  var clock=Stopwatch.StartNew();
  while(true){
   token.ThrowIfCancellationRequested();
   bool lost=false;INode doc=null;
   // Pencere yok, sayfa henüz okunamıyor ya da adres doğrulanamadı.
   try{doc=open();}catch(InvalidOperationException){lost=true;}catch(Exception e){if(!NodeTools.Moving(e))throw;}
   if(doc!=null)try{var v=get(doc);if(v!=null)return v;}catch(Exception e){if(!NodeTools.Moving(e))throw;}
   if(clock.ElapsedMilliseconds>limit){if(lost)throw new Halt(CodeEnd.NoGame);return null;}
   Pause();
  }
 }
 // want: o adımda basılması gereken düğmenin adı. Başka bir ada basılamaz.
 void Press(INode n,string want){
  token.ThrowIfCancellationRequested();
  var p=n as IPress;if(p==null||n.Name!=want||!Allowed(n.Role,want))throw new Halt(CodeEnd.NotSure);
  Presses++;p.Press();
 }
 public CodeEnd Run(){
  try{return Go();}
  catch(Halt h){return Used?CodeEnd.Unclear:h.End;}
  catch(OperationCanceledException){return Used?CodeEnd.Unclear:CodeEnd.Cancelled;}
  catch(Exception){return Used?CodeEnd.Unclear:CodeEnd.NotSure;}
 }
 CodeEnd Go(){
  report(0);
  var s=Wait(See,patience/2);if(s==null)return CodeEnd.NoGame;
  bool opened=!s.Window,settings=false;
  if(opened){
   report(1);
   // Ayarlar zaten açıksa oradan devam edilir.
   var at=Wait(d=>Panel(d)??MenuKey(d),patience/2);if(at==null)return CodeEnd.NoMenu;
   if(at.Role==NodeTools.Button){Press(at,Settings);settings=true;}
   var door=Wait(d=>DoorIn(d)??AccountIn(d),patience);if(door==null)return CodeEnd.NoMenu;
   if(door.Name==Account){Press(door,Account);door=Wait(DoorIn,patience);if(door==null)return CodeEnd.NoMenu;}
   Press(door,Door);
   if(Wait(d=>See(d).Window?"1":null,patience)==null)return CodeEnd.NotSure;
  }
  report(2);
  // İki okumada da aynı görünen kutu kabul edilir.
  string last=null;Sight seen=null;
  var ready=Wait(d=>{seen=See(d);string key=seen.Key();bool same=key==last;last=key;return same&&seen.Box!=null&&seen.Button!=null?seen:null;},patience/2);
  if(ready==null)return seen==null||!seen.Window?CodeEnd.NotSure:seen.AnyBox?CodeEnd.NotSure:CodeEnd.NoBox;
  string old=(ready.Box.Value??"").Trim();
  if(old!=""&&old!=code)return CodeEnd.OtherCode;
  report(3);
  token.ThrowIfCancellationRequested();
  if(old!=code)ready.Box.Write(code);
  if(Wait(d=>{var x=See(d);return x.Box!=null&&x.Box.Value==code?"1":null;},patience/2)==null)return CodeEnd.NotWritten;
  report(4);
  // Basmadan hemen önce kutu, içindeki kod ve düğme aynı okumada yeniden doğrulanır. Kullan'a yalnız bir kez basılır.
  bool pressed=Wait(d=>{
   var x=See(d);if(x.Box==null||x.Button==null||x.Box.Value!=code||!x.Button.Enabled)return null;
   if(!Used){token.ThrowIfCancellationRequested();if(!Allowed(x.Button.Role,x.Button.Name))throw new Halt(CodeEnd.NotSure);Used=true;try{Press(x.Button,Use);}catch(Exception){throw new Halt(CodeEnd.Unclear);}}
   return "1";
  },patience/2)!=null;
  if(!pressed)return CodeEnd.NotWritten;
  report(5);
  int gone=0;var done=Wait(d=>{var x=See(d);gone=x.Window&&!x.Heading?gone+1:0;return gone>1?x:null;},patience);
  if(done==null)return CodeEnd.Unclear;
  // Uygulamanın açtığı pencereler kapatılır. Oyuncunun açtıkları açık kalır.
  if(opened&&done.Shut!=null)try{
   Press(done.Shut,Shut);
   if(settings){
    var shut=Wait(d=>{if(See(d).Window)return null;var w=Panel(d);return w==null?null:One(w.Walk(4),x=>x.Role==NodeTools.Button&&x.Name==Shut);},patience/4);
    if(shut!=null)Press(shut,Shut);
   }
  }catch(Exception){}
  return CodeEnd.Accepted;
 }
}
}
