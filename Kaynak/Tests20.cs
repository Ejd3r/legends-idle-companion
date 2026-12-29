using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using FilePath=System.IO.Path;
namespace Companion {
// v1.8: Destek ol kartı, adım rehberi ve "Kodu benim için gir". Gerçek oyuna bağlanmaz, sahte ekranla sınanır.
partial class Desk {
 const string Mail20="gizli.hesap@ornek.test";
 // Geri alınamaz hesap düğmeleri ve başka tuzaklar.
 static readonly string[] Traps20={"Hesabı sil","Hesabı sıfırla","Hesaptan çık","Bağlantıyı kaldır","Discord bağlantısını kaldır","Bağlantıyı kopyala","Kodu değiştir","Satın al","Gönder"};
 sealed class Key20:IBox {
  readonly INode[] kids;public Action Act;public Func<string> Get;public Action<string> Put;public Func<bool> On=()=>true;public bool Edit;
  public Key20(int role,string name,params INode[] kids){Role=role;Name=name;this.kids=kids;}
  public string Name{get;private set;}public int Role{get;private set;}public bool Selected{get{return false;}}
  public IEnumerable<INode> Kids(){return kids;}
  public bool Editable{get{return Edit;}}public bool Enabled{get{return On();}}public string Value{get{return Get==null?"":Get();}}
  public void Press(){Act();}public void Write(string s){Put(s);}
 }
 sealed class Invite20 {
  readonly string mode;public bool Open_,Set_,Own,Sent;public string Text="";public int Bad,Keys,Tabs,Doors,Uses,Closes,Writes,Reads,Gift;public readonly TrapNode Account=new TrapNode("Hesap");bool tab;
  int shake;
  public Invite20(string m){mode=m;Open_=m=="acik";Set_=Own=m.StartsWith("ayarlar");tab=m=="ayarlar-hesap";if(m=="baska")Text="BASKAKOD";if(m=="yazili")Text="MREJDER";}
  Key20 K(string name,Action a){return new Key20(43,name){Act=a};}
  INode[] Baits(){return Traps20.Select(n=>(INode)K(n,()=>Bad++)).ToArray();}
  void Move(){if(mode=="titrek")shake=3;}
  public INode Open(){
   Reads++;
   if(mode=="kapali")throw new InvalidOperationException("yok");
   if(mode=="gec"&&Reads<4)throw new InvalidOperationException("henüz okunamıyor");
   if(shake>0){shake--;if(shake==2)throw new System.Runtime.InteropServices.COMException();if(shake==1)return F(15,"Legends Idle");return new Broken20();}
   var top=new List<INode>();
   if(mode!="menusuz")top.Add(F(20,"Eylem menüsü",new[]{K("Davet et, kazan",()=>Bad++),K("Sıralama",()=>Bad++),mode=="portekizce"?K("Configurações",()=>Bad++):K("Ayarlar",()=>{Keys++;if(mode!="ayar-acilmaz")Set_=true;Move();}),K("Hesap",()=>Bad++)}));
   top.Add(F(20,"Oyuncu",F(41,Mail20)));
   if(mode=="hesap")top.Add(Account);if(Set_&&!(Open_&&mode=="yerine"))top.Add(F(18,"Ayarlar",Panel()));if(Set_&&mode=="cift-ayar")top.Add(F(18,"Ayarlar",Panel()));
   if(Open_)top.Add(F(18,"Arkadaşlarını davet et",Inside()));if(Open_&&mode=="cift-pencere")top.Add(F(18,"Arkadaşlarını davet et",Inside()));
   return F(15,"Legends Idle",F(20,"",top.ToArray()));
  }
  // Oyuncunun gönderdiği Ayarlar > Hesap ekranının düzeni. Adres ve hesap yazıları uydurmadır.
  INode[] Panel(){
   int kind=mode=="sekme"?37:mode=="secenek"?45:43;Func<string,Action,Key20> key=(n,a)=>new Key20(kind,n){Act=a};
   var win=new List<INode>{F(41,"Ayarlar"),K("Kapat",()=>{Closes++;Set_=false;}),F(20,"",key("Oyun",()=>Bad++),key("Erişilebilirlik",()=>Bad++),mode=="sekmesiz"?(INode)F(41,"Hesap"):key("Hesap",()=>{Tabs++;tab=true;Move();})),F(41,Mail20)};
   if(!tab)win.Add(F(20,"",K("Sesi kapat",()=>Bad++),K("Hesabı sil",()=>Bad++)));
   else{
    win.Add(F(20,"",F(41,"Giriş yolları"),F(41,"Google"),K("Bağlantıyı kaldır",()=>Bad++),K("Bağlantıyı kaldır",()=>Bad++),K("Bağlantıyı kaldır",()=>Bad++),K("Bağlantıyı kaldır",()=>Bad++)));
    win.Add(F(20,"",GiftBox()));
    if(mode!="davetsiz")win.Add(F(20,"",F(41,"Arkadaşlar"),K("Arkadaşlarını davet et",()=>{Doors++;if(mode!="acilmaz")Open_=true;Move();})));
    if(mode=="iki-davet")win.Add(K("Arkadaşlarını davet et",()=>Bad++));
    win.Add(F(20,"",K("Şimdi kontrol et",()=>Bad++),K("Hesaptan çık",()=>Bad++),K("Hesabı sıfırla",()=>Bad++),K("Hesabı sil",()=>Bad++)));
   }
   return win.ToArray();
  }
  sealed class Broken20:INode{public string Name{get{return "Legends Idle";}}public int Role{get{return 15;}}public bool Selected{get{return false;}}public IEnumerable<INode> Kids(){throw new NullReferenceException();}}
  Key20 Box(){return new Key20(42,mode=="etiket"?"Davet kodum var":"Kod"){Edit=true,Get=()=>Text,Put=s=>{Writes++;if(mode!="yazmaz")Text=s;Move();}};}
  Key20 Go(){return new Key20(43,"Kullan"){On=()=>mode!="pasif"&&Text!="",Act=()=>{Uses++;if(mode!="sessiz")Sent=true;Move();if(mode=="kopuk")throw new System.Runtime.InteropServices.COMException();}};}
  INode[] GiftBox(){return new INode[]{F(41,"Hediye kodu"),new Key20(42,"Hediye kodu"){Edit=true,Get=()=>"",Put=s=>Gift++},K("Kullan",()=>Gift++)};}
  INode[] Inside(){
   var win=new List<INode>{F(20,"",F(41,"Arkadaşlarını davet et"),K(mode=="yazisiz-x"?"":"Kapat",()=>{Closes++;Open_=false;if(mode=="yerine")Set_=false;})),F(41,Mail20),F(20,"",F(41,"Bu bağlantıyı gönder"),new Key20(42,"Bağlantın",F(41,"https://ornek.test/?ref=BENIMKOD")){Edit=mode=="acik-baglanti",Get=()=>"BENIMKOD",Put=s=>Bad++})};
   win.AddRange(Baits());
   if(Sent||mode=="kutusuz")return win.ToArray();
   if(mode=="suresi-dolmus"){win.Add(F(20,"",F(41,"Davet kodum var"),F(41,"Süre doldu")));return win.ToArray();}
   if(mode=="hediye"){win.Add(F(20,"",GiftBox()));win.Add(F(20,"",F(41,"Davet kodum var"),Box(),Go()));}
   else if(mode=="yalniz-hediye")win.Add(F(20,"",GiftBox()));
   else if(mode=="iki-kutu")win.AddRange(new INode[]{F(41,"Davet kodum var"),Box(),new Key20(42,"Başka"){Edit=true,Get=()=>"",Put=s=>Bad++},Go()});
   else if(mode=="iki-dugme")win.AddRange(new INode[]{F(41,"Davet kodum var"),Box(),Go(),K("Kullan",()=>Bad++)});
   else if(mode=="ters")win.Add(F(20,"",Box(),Go(),F(41,"Davet kodum var")));
   else if(mode=="baska-bolum"){win.Add(F(20,"",F(41,"Kodunu seç"),new Key20(42,"Kodun"){Edit=true,Get=()=>"BENIMKOD",Put=s=>Bad++},K("Kullan",()=>Bad++)));win.Add(F(20,"",F(20,"",F(44,"Davet kodum var",F(41,"Davet kodum var")),F(41,"Son gün 05.01.2027")),F(20,"",F(20,"",Box()),Go())));}
   else if(mode=="bitisik")win.Add(F(20,"",F(41,"Davet kodum var bitiş: 2.01.2027 18:40"),F(20,"",Box(),Go())));
   else if(mode=="basliksiz")win.Add(F(20,"",F(41,"Davet kodum varmış"),Box(),Go()));
   else if(mode=="duz")win.AddRange(new INode[]{F(41,"Davet kodum var"),Box(),Go()});
   else if(mode=="etiket")win.Add(F(20,"",Box(),Go()));
   else win.Add(F(20,"",F(20,"",F(41,"Davet kodum var"),F(41,"Son gün 05.01.2027")),F(20,"",Box(),Go())));
   return win.ToArray();
  }
 }
 static CodeEnd Run20(Invite20 g,CancellationToken stop=default(CancellationToken),Action<int> report=null){return new Redeemer(g.Open,Invite.Code,stop,report??(n=>{}),1,g.Reads<0?0:90).Run();}

 static void Engine20(Action<bool,string> check){
  // Basılamayanlar
  var never=new[]{"Hesabı sil","Hesabı sıfırla","Hesaptan çık","Bağlantıyı kaldır","Google bağlantısını kaldır","HESABI SİL","Sil","Çıkış yap"};
  check(never.All(NodeTools.Never)&&!new[]{"Ayarlar","Hesap","Arkadaşlarını davet et","Kullan","Kapat","Sıralama","Geri","Sonraki şampiyonlar","Profil: Sil Beni"}.Any(NodeTools.Never),"code: account buttons can never be pressed, by any allow list");
  check(!never.Concat(Traps20).Concat(new[]{"Oyun","Erişilebilirlik","Şimdi kontrol et","Davet et, kazan","Hediye kodu","Sıralama","","kullan"}).Any(x=>new[]{43,37,45}.Any(r=>Redeemer.Allowed(r,x)))&&new[]{"Ayarlar","Hesap","Arkadaşlarını davet et","Kullan","Kapat"}.All(x=>Redeemer.Allowed(43,x))&&!new[]{37,41,42,45,18}.Any(r=>new[]{"Ayarlar","Arkadaşlarını davet et","Kullan","Kapat"}.Any(x=>Redeemer.Allowed(r,x))),"code: exactly five buttons on the allow list");
#if ARKADAS
  check(typeof(Desk).Assembly.GetType("Companion.Scanner")==null&&typeof(Desk).Assembly.GetType("Companion.Redeemer")!=null,"friend build: no top 15 scanner inside, only the invite code");
#endif
  // Doğru yol: tek kapı, tek yazış, tek Kullan
  foreach(var m in new[]{"normal","acik","titrek","gec","baska-bolum","duz","etiket","yazili","ayarlar","ayarlar-hesap","yerine","sekme","secenek","hesap","bitisik","acik-baglanti"}){
   var g=new Invite20(m);var end=Run20(g);
   if(end!=CodeEnd.Accepted||g.Uses!=1||g.Bad!=0||g.Gift!=0||g.Text!="MREJDER"||g.Writes!=(m=="yazili"?0:1)||g.Doors!=(m=="acik"?0:1)||g.Keys!=(m=="acik"||g.Own?0:1)||g.Tabs!=(m=="acik"||m=="ayarlar-hesap"?0:1)||g.Closes!=(m=="acik"?0:g.Own||m=="yerine"?1:2)||g.Open_!=(m=="acik")||g.Set_!=g.Own||g.Account.Opened)throw new Exception("code "+m+" "+end+" kullan "+g.Uses+" kapı "+g.Doors+" yaz "+g.Writes+" kapat "+g.Closes+" kötü "+g.Bad);
  }
  check(true,"code: 16 good screens, code written once, Kullan pressed exactly once, own windows closed again");
  // Kapatma düğmesinin adı okunamazsa pencere açık kalır, sonuç değişmez.
  {var g=new Invite20("yazisiz-x");var end=Run20(g);if(end!=CodeEnd.Accepted||g.Uses!=1||g.Bad!=0||g.Closes!=0||!g.Open_)throw new Exception("code nameless close "+end+" "+g.Closes);}
  // Durması gerekenler: Kullan'a hiç basılmaz
  var stops=new Dictionary<string,CodeEnd>{{"kapali",CodeEnd.NoGame},{"menusuz",CodeEnd.NoMenu},{"portekizce",CodeEnd.NoMenu},{"ayar-acilmaz",CodeEnd.NoMenu},{"cift-ayar",CodeEnd.NoMenu},{"sekmesiz",CodeEnd.NoMenu},{"davetsiz",CodeEnd.NoMenu},{"iki-davet",CodeEnd.NoMenu},{"acilmaz",CodeEnd.NotSure},{"kutusuz",CodeEnd.NoBox},{"suresi-dolmus",CodeEnd.NoBox},{"yalniz-hediye",CodeEnd.NotSure},{"basliksiz",CodeEnd.NotSure},{"hediye",CodeEnd.NotSure},{"iki-kutu",CodeEnd.NotSure},{"iki-dugme",CodeEnd.NotSure},{"ters",CodeEnd.NotSure},{"cift-pencere",CodeEnd.NotSure},{"baska",CodeEnd.OtherCode},{"yazmaz",CodeEnd.NotWritten},{"pasif",CodeEnd.NotWritten}};
  foreach(var s in stops){
   var g=new Invite20(s.Key);var end=Run20(g);
   if(end!=s.Value||g.Uses!=0||g.Bad!=0||g.Gift!=0||g.Doors>1||g.Keys>1||g.Tabs>1||g.Closes>0||g.Writes!=(s.Value==CodeEnd.NotWritten?1:0))throw new Exception("code stop "+s.Key+" "+end+" kullan "+g.Uses+" yaz "+g.Writes+" kötü "+g.Bad);
  }
  check(true,"code: "+stops.Count+" doubtful screens stop before Kullan, gift code box and account buttons untouched");
  // Kullan'dan sonra belirsizlik: yeniden basılmaz
  foreach(var m in new[]{"sessiz","kopuk"}){var g=new Invite20(m);var end=Run20(g);if(end!=CodeEnd.Unclear||g.Uses!=1||g.Bad!=0)throw new Exception("code unclear "+m+" "+end+" "+g.Uses);}
  check(true,"code: unclear answer is never retried");
  // Durdur her aşamada çalışır
  for(int at=0;at<6;at++){
   var stop=new CancellationTokenSource();var g=new Invite20("normal");int k=at;var end=Run20(g,stop.Token,n=>{if(n==k)stop.Cancel();});
   if(g.Uses!=(at==5?1:0)||end!=(at==5?CodeEnd.Unclear:CodeEnd.Cancelled)||g.Doors!=(at<2?0:1)||g.Keys!=(at<2?0:1)||g.Writes!=(at<4?0:1)||g.Bad!=0)throw new Exception("code stop at "+at+" "+end+" kullan "+g.Uses);
  }
  check(true,"code: stop works at every step, before Kullan nothing is sent");
  // Kutuya yalnız davet kodu yazılabilir ve sonuç hiçbir ekran yazısı taşımaz.
  check(typeof(Redeemer).GetProperties().Concat<System.Reflection.MemberInfo>(typeof(Redeemer).GetFields()).All(x=>new[]{"Used","Presses","Menu","Settings","Account","Door","Heading","Use","Shut","Gift"}.Contains(x.Name)),"code: result carries no text from the game screen");
 }

 static void Support20(Action<bool,string> check,Desk w,Book book,string tag,string shots){
  bool pt=Lang.Pt;var put=putText;var open=browse;var game=codeGame;var texts=new List<string>();var urls=new List<string>();Invite20 g=null;int calls=0;
  putText=x=>texts.Add(x);browse=x=>urls.Add(x);codeGame=()=>{calls++;return g.Open();};codeSent=false;
  Action<DependencyObject,string> fit=(b,name)=>{
   var view=(ScrollViewer)b;double wide=w.opened.Width-16;view.InvalidateMeasure();view.Measure(new Size(wide,3000));view.Arrange(new Rect(0,0,wide,3000));view.UpdateLayout();
   Shot(view,FilePath.Combine(shots,tag+"-"+name+".png"),wide,((FrameworkElement)view.Content).DesiredSize.Height+4,Bg);if(((FrameworkElement)view.Content).ActualWidth>wide)throw new Exception("support card wider than its window "+name);
   var cut=Cut19(b);if(cut.Length>0||All19<TextBlock>(b).Any(t=>t.FontSize<15))throw new Exception("support card "+name+" "+tag+": "+string.Join(" | ",cut));
   if(Texts(b).Any(t=>t.Contains("@")||t.Contains("BENIMKOD")))throw new Exception("account text on the card "+name);
  };
  try{
   w.opened=null;foreach(int t in TabOrder){book.Tab=t;w.Render();w.ContentAsLayout();}
   check(w.opened==null&&urls.Count==0&&calls==0,"support card never opens by itself "+tag);
   string door=pt?"Apoiar":"Destek ol",auto=pt?"Inserir o código por mim":"Kodu benim için gir",guide=pt?"Copiar o código e ver os passos":"Kodu kopyala ve adımları göster",yes=pt?"Confirmo, inserir o código":"Onaylıyorum, kodu gir",no=pt?"Cancelar":"Vazgeç",firstStep=pt?"Faça isto no jogo, nesta ordem":"Oyunda sırayla şunları yap";
   book.Tab=7;w.Render();Press19(Named19(w.header,door));var body=(DependencyObject)w.opened.Content;
   check(w.opened.Title==door&&urls.Count==0&&texts.Count==0&&calls==0&&Texts(body).Contains("MREJDER")&&Texts(body).Contains("https://legendsidle.lol/?ref=MREJDER")&&!Texts(body).Contains(firstStep),"support card shows the code and the link, does nothing yet "+tag);
   var all=string.Join("\n",Texts(body));
   foreach(var need in pt?new[]{"gratuito","Não é obrigatório","7 dias","uma vez só","+10%","2 horas","10 Moedas de cobre","5 Moedas de prata","mesmas moedas","10% em LP","29/12/2026","mais de 7 dias","10 horas","10 amigos por semana","o código entra sozinho","pode ter acabado"}:new[]{"ücretsiz","Zorunlu değil","7 gün içinde","yalnız bir kez","+%10","2 saat","10 Bakır Jeton","5 Gümüş Jeton","aynı jetonları","%10’u kadar LP","29.12.2026","7 günden eski","10 saat oynamış","en fazla 10 arkadaş","kod kendiliğinden girilir","süre dolmuş olabilir"})if(!all.Contains(need))throw new Exception("support text "+need);
   fit(body,"destek");
   // Elle rehber
   Press19(Named19(body,guide));all=string.Join("\n",Texts(body));
   foreach(var need in pt?new[]{firstStep,"Configurações","Conta","Convidar amigos","Ctrl+V","Convide e ganhe"}:new[]{firstStep,"Ayarlar’ı aç","Hesap’a bas","“Arkadaşlarını davet et”","“Davet kodum var”","Ctrl+V","Kullan’a bas"})if(!all.Contains(need))throw new Exception("guide text "+need);
   check(texts.SequenceEqual(new[]{"MREJDER"})&&urls.Count==0&&calls==0,"support: exact code copied, four steps shown, game not touched "+tag);
   if(pt&&(all.Contains("Davet kodum var")||all.Contains("Kullan")))throw new Exception("Turkish name in the Portuguese guide");
   fit(body,"destek-adimlar");
   // Onay
   g=new Invite20("normal");Press19(Named19(body,auto));all=string.Join("\n",Texts(body));
   check(calls==0&&!Texts(body).Contains(firstStep)&&new[]{"“Ayarlar”","“Hesap”","“Arkadaşlarını davet et”","“Davet kodum var”","“Kullan”","“Kapat”","MREJDER",pt?"só pode ser usado uma vez":"yalnız bir kez kullanılır"}.All(all.Contains),"support: confirmation names every button, nothing pressed "+tag);
   fit(body,"destek-onay");
   Press19(Named19(body,no));check(calls==0&&g.Doors==0&&g.Keys==0&&!All19<Button>(body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==yes),"support: cancel leaves the game alone "+tag);
   Press19(Named19(body,auto));Press19(Named19(body,yes));
   check(g.Uses==1&&g.Bad==0&&!g.Open_&&!g.Set_&&codeSent&&Texts(body).Contains(CodeText(CodeEnd.Accepted))&&texts.Count==1,"support: confirmed code entered once "+tag);
   fit(body,"destek-sonuc");
   int before=calls;Press19(Named19(body,auto));check(calls==before&&!All19<Button>(body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==yes),"support: no second try in the same session "+tag);
   // Her sonuç kendi metnini yazar. Oyuncunun yapabileceği bir şey varsa adımlar da açılır.
   foreach(var m in new Dictionary<string,CodeEnd>{{"kapali",CodeEnd.NoGame},{"menusuz",CodeEnd.NoMenu},{"davetsiz",CodeEnd.NoMenu},{"hediye",CodeEnd.NotSure},{"yazmaz",CodeEnd.NotWritten},{"kutusuz",CodeEnd.NoBox},{"baska",CodeEnd.OtherCode},{"sessiz",CodeEnd.Unclear}}){
    codeSent=false;g=new Invite20(m.Key);Press19(Named19(body,auto));Press19(Named19(body,yes));
    bool steps=m.Value==CodeEnd.NoGame||m.Value==CodeEnd.NoMenu||m.Value==CodeEnd.NotSure||m.Value==CodeEnd.NotWritten;
    if(!Texts(body).Contains(CodeText(m.Value))||Texts(body).Contains(firstStep)!=steps||codeSent!=(m.Key=="sessiz"))throw new Exception("code result on the card "+m.Key);
    fit(body,"destek-"+m.Key);
   }
   check(Enum.GetValues(typeof(CodeEnd)).Cast<CodeEnd>().Select(CodeText).Distinct().Count()==9,"support: every ending explains itself, steps offered when useful "+tag);
   // Tarama sürerken girilmez
   codeSent=false;w.following=true;before=calls;Press19(Named19(body,auto));Press19(Named19(body,yes));w.following=false;check(calls==before,"support: waits for the running scan "+tag);
   Press19(Named19(body,pt?"Copiar link":"Bağlantıyı kopyala"));check(texts.Count==2&&texts[1]=="https://legendsidle.lol/?ref=MREJDER"&&urls.Count==0,"support: exact link copied "+tag);
   Press19(Named19(body,pt?"Abrir o jogo com este link":"Oyunu bu bağlantıyla aç"));check(texts.Count==2&&urls.SequenceEqual(new[]{"https://legendsidle.lol/?ref=MREJDER"})&&new Uri(urls[0]).Host=="legendsidle.lol"&&new Uri(urls[0]).Scheme=="https","support: link opened once, only on click, right address "+tag);
  }finally{putText=put;browse=open;codeGame=game;codeSent=false;w.opened=null;}
 }
}}
