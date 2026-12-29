using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
// Kullanıcının başlattığı İlk 15 taraması. Ekip 28.12.2026'da incelemek istedi, geliştirici onayı henüz yok.
// Kapsam: Onur salonu > Güç > şampiyon > ilk 15 herkese açık profil. Pazar, alım satım ve av kapsam dışıdır.
namespace Companion {
interface IPress:INode {void Press();}
sealed class Scanner {
 // Tarayıcının basabildiği tek düğme listesi. Listede olmayan hiçbir öğeye basılmaz.
 public static bool Allowed(int role,string name,string champion){
  if(role==NodeTools.Button)return name=="Sıralama"||name=="Geri"||name=="Kapat"||name=="Sonraki şampiyonlar"||name.StartsWith("Profil: ",StringComparison.Ordinal);
  if(role==NodeTools.Tab)return name=="Güç"||name.StartsWith(champion+", Seviye ",StringComparison.Ordinal);
  return role==NodeTools.Radio&&name==champion;
 }
 readonly Func<INode> open;readonly string champ;readonly string[] champions;readonly CancellationToken token;readonly Action<ScreenView> found;readonly Action<string> report;
 readonly Stopwatch clock=Stopwatch.StartNew();readonly int poll,patience;
 public readonly List<string> Failed=new List<string>();
 public int Read,Presses;
 public Scanner(Func<INode> open,string champion,string[] champions,CancellationToken token,Action<ScreenView> found,Action<string> report,int poll=40,int patience=6000){
  this.open=open;champ=champion;this.champions=champions;this.token=token;this.found=found;this.report=report;this.poll=poll;this.patience=patience;
 }
 void Pause(){token.WaitHandle.WaitOne(poll);token.ThrowIfCancellationRequested();}
 T Wait<T>(Func<INode,T> get,string why,int limit=0) where T:class {
  long end=clock.ElapsedMilliseconds+(limit==0?patience:limit);
  while(true){
   token.ThrowIfCancellationRequested();
   if(clock.Elapsed.TotalSeconds>150)throw new InvalidOperationException("Tarama çok uzun sürdü, durduruldu.");
   try{var v=get(open());if(v!=null)return v;}catch(Exception e){if(!NodeTools.Moving(e))throw;}
   if(clock.ElapsedMilliseconds>end)throw new TimeoutException(why);
   Pause();
  }
 }
 void Press(INode n){
  token.ThrowIfCancellationRequested();
  var p=n as IPress;
  if(p==null||!Allowed(n.Role,n.Name,champ))throw new InvalidOperationException("İzin verilmeyen düğme: "+n.Name);
  p.Press();Presses++;
 }
 // Öğe tam basılırken yenilenirse yeniden bulunur. Arama yalnız doğru ekranda sonuç verir.
 void Press(Func<INode,INode> find,string why){
  for(int i=0;;i++)try{Press(Wait(find,why));return;}catch(Exception e){if(i==2||!NodeTools.Moving(e))throw;}
 }
 // Zaten seçiliyse basmaz.
 void Choose(Func<INode,INode> find,string why){
  if(Wait(d=>{var n=find(d);return n==null?null:n.Selected?"1":"0";},why)=="0")Press(find,why);
 }
 bool Check(Func<INode,bool> f){return Wait(d=>f(d)?"1":"0","Oyun ekranı okunamadı.")=="1";}
 static INode Window(INode doc,Func<INode,bool> match){return doc.Kids().SelectMany(x=>x.Kids()).FirstOrDefault(x=>x.Name!=""&&x.Role!=NodeTools.Button&&x.Role!=NodeTools.Label&&!NodeTools.Closed(x.Name)&&match(x));}
 static INode Hall(INode doc){return Window(doc,x=>x.Name==ScreenParser.Hall);}
 static INode Opened(INode doc){return Window(doc,x=>x.Find(ScreenParser.Cards,0,4)!=null);}
 static INode Person(INode doc,string name){var p=Opened(doc);return p!=null&&ScreenParser.Player(p)==name?p:null;}
 static INode Panel(INode doc){var h=Hall(doc);return h==null?null:h.Find("Güç",NodeTools.Panel,1);}
 ScreenView Look(INode doc){return ScreenParser.Read(doc,champions);}
 ScreenView Board(){return Wait(d=>{var v=Look(d);return v.Board!=null&&v.Board.Champion==champ?v:null;},champ+" sıralaması yüklenmedi.");}
 static bool Blank(RankRow r){return r.Gear.Any(g=>RankRow.Grade(g)=="");}
 public void Run(){
  report("Oyun ekranı kontrol ediliyor");
  if(Check(d=>Look(d).ProfileOpen))throw new InvalidOperationException("Oyunda açık bir oyuncu profili var. Kapatıp yeniden başlat.");
  bool opened=Check(d=>Hall(d)==null);
  if(opened){
   report("Onur salonu açılıyor");
   Press(d=>{var m=d.Find("Eylem menüsü",0,6);return m==null?null:m.Find("Sıralama",NodeTools.Button,2);},"Sıralama düğmesi bulunamadı.");
  }
  report(champ+" sıralaması açılıyor");
  Choose(d=>{var h=Hall(d);return h==null?null:h.Find("Güç",NodeTools.Tab);},"Onur salonu yüklenmedi.");
  Choose(d=>{var p=Panel(d);return p==null?null:p.Find(champ,NodeTools.Radio,4);},"Şampiyon filtresi bulunamadı.");
  // Liste iki okumada aynıysa kabul edilir.
  ScreenView board=Board(),again;
  for(int i=0;;i++){Pause();again=Board();if(again.Key()==board.Key())break;board=again;if(i>20)throw new InvalidOperationException("Sıralama sürekli değişiyor. Tekrar dene.");}
  found(board);
  var names=board.Board.Order;
  for(int i=0;i<names.Length;i++){
   string name=names[i];report((i+1)+" / "+names.Length+"   ·   "+name);
   try{Press(d=>{var v=Look(d);var p=v.Board==null||v.Board.Champion!=champ?null:Panel(d);return p==null?null:p.Walk(8).FirstOrDefault(x=>x.Role==NodeTools.Button&&x.Name=="Profil: "+name);},"Sıralama geri yüklenmedi.");}
   catch(TimeoutException){if(Check(d=>Look(d).Board==null))throw;Failed.Add(name);continue;} // Oyuncu bu sırada listeden çıkmış olabilir.
   try{found(Card(name));Read++;}
   catch(TimeoutException){
    // Tek profil okunamazsa kalanlara devam edilir.
    Failed.Add(name);
    if(Check(d=>Opened(d)==null)){if(Check(d=>Look(d).Board==null))throw;continue;}
   }
   Press(d=>{var p=Opened(d);return p==null?null:p.Find("Geri",NodeTools.Button,3);},"Geri düğmesi bulunamadı.");
  }
  if(opened){Board();Press(d=>{var h=Hall(d);return h==null?null:h.Find("Kapat",NodeTools.Button,3);},"Kapat düğmesi bulunamadı.");}
 }
 ScreenView Card(string name){
  Func<INode,List<INode>> tabs=d=>{var p=Person(d,name);var c=p==null?null:p.Find(ScreenParser.Cards,0,4);return c==null?new List<INode>():c.Walk(3).Where(x=>x.Role==NodeTools.Tab).ToList();};
  string prefix=champ+", Seviye ";
  Func<INode,INode> card=d=>tabs(d).FirstOrDefault(x=>x.Name.StartsWith(prefix,StringComparison.Ordinal));
  Func<INode,INode> next=d=>{var p=Person(d,name);return p==null?null:p.Find("Sonraki şampiyonlar",NodeTools.Button);};
  for(int page=0;page<7;page++){
   string first=Wait(d=>{var t=tabs(d);return t.Count==0?null:t[0].Name;},"Profil yüklenmedi.");
   if(Wait(d=>card(d)!=null?"kart":next(d)!=null?"sonraki":null,"Şampiyon kartı bulunamadı.",1500)=="kart"){Choose(card,"Şampiyon kartı bulunamadı.");break;}
   Press(next,"Şampiyon kartı bulunamadı.");
   Wait(d=>{var t=tabs(d);return t.Count>0&&t[0].Name!=first?t:null;},"Sonraki şampiyonlar yüklenmedi.",2500);
  }
  Func<INode,ScreenView> read=d=>{var v=Look(d);return v.Profile!=null&&v.Profile.Player==name&&v.ProfileChampion==champ?v:null;};
  var one=Wait(read,"Şampiyon, Güç veya yedi eşya okunamadı.",3500);
  // Aynı değer iki kez görülmeli. Kalite rozetleri geç gelirse en çok yarım saniye daha beklenir.
  for(long until=clock.ElapsedMilliseconds+500;;){
   Pause();var two=Wait(read,"Profil değişti.",1500);
   bool same=two.Key()==one.Key();one=two;
   if(same&&(!Blank(one.Profile)||clock.ElapsedMilliseconds>until))return one;
   if(clock.ElapsedMilliseconds>until+3000)throw new TimeoutException("Profil sabitlenmedi.");
  }
 }
}
}
