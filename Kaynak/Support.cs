using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
namespace Companion {
// Davet kodu yalnız burada durur. Değişirse bu satırı değiştir ve SiteVeri.py'yi çalıştır: site de buradan okur.
// Oyunda kod 30 günde bir değiştirilebilir, eski bağlantılar geçerli kalır.
static class Invite {
 public const string Code="MREJDER";
 public const string Link="https://legendsidle.lol/?ref="+Code;
}
partial class Desk {
 // Denetimde pano, tarayıcı ve oyun yerine başka bir şey konur.
 static Action<string> putText=text=>ToClipboard(()=>Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText,text),true));
 static Action<string> browse=url=>System.Diagnostics.Process.Start(url);
 static Func<INode> codeGame=GameScreen.Open;
 // Kullan'a bir kez basıldıysa uygulama kapanana kadar yeniden denenmez.
 static bool codeSent;
 CancellationTokenSource stopCode;
 // Yalnız "Destek ol" düğmesine basınca açılır. Kendiliğinden açılmaz, hatırlatma yapmaz. Kodu yalnız oyuncu onaylarsa girer.
 void SupportCard(){
  var note=W("",16,Good,true);note.Margin=new Thickness(0,4,0,0);note.Visibility=Visibility.Collapsed;
  Action<string> say=t=>{note.Text=t==""?"":"✓  "+t;note.Visibility=t==""?Visibility.Collapsed:Visibility.Visible;};
  Func<string,string,UIElement> line=(head,text)=>{var r=V(W(head,16,Deep,true,2),W(text,16,Ink));r.Margin=new Thickness(0,0,0,11);return r;};
  var code=W(Invite.Code,38,Mint,true);code.TextAlignment=TextAlignment.Center;code.HorizontalAlignment=HorizontalAlignment.Center;AutomationProperties.SetName(code,Lang.L("Davet kodu","Código de convite"));
  var link=W(Invite.Link,16,Ink,true);link.TextAlignment=TextAlignment.Center;link.HorizontalAlignment=HorizontalAlignment.Center;
  var stage=new StackPanel();
  Action<UIElement> show=x=>{stage.Children.Clear();if(x!=null)stage.Children.Add(x);if(!testing)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,(Action)(()=>stage.BringIntoView()));};
  Action copy=()=>{putText(Invite.Code);say(Lang.F("Kod kopyalandı: {0}","Código copiado: {0}",Invite.Code));};
  var v=V(
   W(Lang.L("Davet kodumla destek ol","Apoie com meu código de convite"),24,Ink,true,6),
   W(Lang.L("Bu uygulama ücretsiz. Destek olmak istersen oyunda davet kodumu kullan, ikimiz de kazanırız. Zorunlu değil, uygulama kodsuz da aynı çalışır.","Este aplicativo é gratuito. Se quiser apoiar, use meu código de convite no jogo e nós dois ganhamos. Não é obrigatório: sem o código, o aplicativo funciona igual."),17,Ink,false,12),
   Card(V(code,link),14,"#101B2C",10,Mint),
   Wrap(new UIElement[]{
    Space(Act(Lang.L("Kodu benim için gir","Inserir o código por mim"),()=>{say("");show(AskCode(()=>show(null),()=>EnterCode(show,copy)));},true)),
    Space(Act(Lang.L("Kodu kopyala ve adımları göster","Copiar o código e ver os passos"),()=>{copy();show(CodeSteps(null));}))}),
   note,Gap(8),stage,
   Card(V(W(Lang.L("Hesabın yoksa bu bağlantıyla aç, kod kendiliğinden girilir.","Se ainda não tem conta, abra por este link: o código entra sozinho."),16,Ink,true,9),
    Wrap(new UIElement[]{
     Space(Act(Lang.L("Oyunu bu bağlantıyla aç","Abrir o jogo com este link"),()=>{browse(Invite.Link);say(Lang.L("Bağlantı tarayıcında açıldı.","Link aberto no navegador."));})),
     Space(Act(Lang.L("Bağlantıyı kopyala","Copiar link"),()=>{putText(Invite.Link);say(Lang.L("Bağlantı kopyalandı.","Link copiado."));}))})),16,"#141E2F",10),
   Card(V(W(Lang.L("Kim ne kazanır?","Quem ganha o quê?"),19,Ink,true,9),
    line(Lang.L("Kodu kullanan","Quem usa o código"),Lang.L("2 saat boyunca +%10 XP ve altın. Seviye 20’de 10 Bakır Jeton, seviye 50’de 5 Gümüş Jeton.","+10% de XP e ouro por 2 horas. No nível 20, 10 Moedas de cobre; no nível 50, 5 Moedas de prata.")),
    line(Lang.L("Ben, uygulamayı yapan","Eu, que faço o aplicativo"),Lang.L("Kodu kullanan seviye 20 ve 50’ye gelince aynı jetonları ben de kazanırım. Oyuna bağış yaparsa %10’u kadar LP de bana gelir.","Quando quem usou o código chega aos níveis 20 e 50, eu ganho as mesmas moedas. Se fizer uma doação ao jogo, eu também recebo 10% em LP.")),
    W(Lang.L("Resmî wikiye göre, 29.12.2026.","Segundo a wiki oficial, 29/12/2026."),15,Soft,true)),16,"#141E2F",10),
   Card(V(W(Lang.L("Kurallar","Regras"),19,Ink,true,9),
    line(Lang.L("7 gün içinde, yalnız bir kez","Em até 7 dias, uma vez só"),Lang.L("Kodsuz açılmış hesaba kod ilk 7 gün içinde girilir. 7 günden eski hesaba girilemez.","Conta criada sem código aceita um código nos primeiros 7 dias. Conta com mais de 7 dias não aceita mais.")),
    line(Lang.L("Jeton ödülü","Prêmio em moedas"),Lang.L("Kodu kullananın 10 saat oynamış olması gerekir. Bir haftada en fazla 10 arkadaş ödül getirir.","Quem usa o código precisa ter jogado 10 horas. No máximo 10 amigos por semana dão prêmio.")),
    line(Lang.L("Son kullanma tarihi","Prazo"),Lang.L("Oyunda kod kutusunun yanında yazar. Kutuyu göremiyorsan süre dolmuş olabilir.","Aparece ao lado do campo do código no jogo. Se o campo não aparece, o prazo pode ter acabado."))),16,"#141E2F",10),
   W(Lang.L("Uygulama kodu yalnız sen onaylarsan girer. Bağlantı yalnız düğmeye basınca açılır.","O aplicativo só insere o código se você confirmar. O link só abre quando você clica no botão."),15,Sub,true));
  var d=Dialog(Lang.L("Destek ol","Apoiar"),v,680);
  // Kart uzayınca ekranın altına taşmaz.
  d.SizeChanged+=(s,e)=>{var area=SystemParameters.WorkArea;double low=area.Bottom-10-d.ActualHeight;if(d.Top>low)d.Top=Math.Max(area.Top+10,low);};
  // Kart kapanırsa giriş de durur.
  d.Closed+=(s,e)=>{if(stopCode!=null)stopCode.Cancel();};
  Open(d);
 }
 static string TurkishOnly{get{return Lang.L("Oyun açık ve Türkçe olmalı.","O jogo precisa estar aberto e em turco.");}}
 // Onay: hangi düğmelere basılacağı yazılır. Oyuncu onaylamadan oyuna hiç bakılmaz.
 UIElement AskCode(Action cancel,Action go){
  if(codeSent)return Card(V(W(Lang.L("Kod bu açılışta bir kez gönderildi","O código já foi enviado uma vez nesta sessão"),19,Ink,true,6),W(Lang.L("Uygulama yeniden denemez. Sonucu oyundaki davet penceresinden kontrol et.","O aplicativo não tenta de novo. Confira o resultado na janela de convite do jogo."),16,Ink)),16,"#141E2F",12,Warn);
  var list=new StackPanel{Margin=new Thickness(0,8,0,4)};int i=0;
  foreach(var x in new[]{
   Lang.F("Üst menüde “{0}” düğmesine basar.","Clica em “{0}” (Configurações) no menu do alto.",Redeemer.Settings),
   Lang.F("Orada “{0}” bölümünü açar.","Abre ali a parte “{0}” (Conta).",Redeemer.Account),
   Lang.F("“{0}” düğmesine basar.","Clica em “{0}” (Convidar amigos).",Redeemer.Door),
   Lang.F("“{0}” kutusuna {1} yazar.","Escreve {1} no campo “{0}” (código de convite).",Redeemer.Heading,Invite.Code),
   Lang.F("O kutunun yanındaki “{0}” düğmesine bir kez basar.","Clica uma vez em “{0}” (usar), ao lado desse campo.",Redeemer.Use),
   Lang.F("Açtığı pencereleri “{0}” ile kapatır.","Fecha as janelas que abriu em “{0}” (fechar).",Redeemer.Shut)}){
   var row=Cols("34 *",W((++i).ToString(),17,Mint,true),W(x,16,Ink));row.Margin=new Thickness(0,0,0,5);list.Children.Add(row);
  }
  return Card(V(W(Lang.L("Uygulama oyunda senin yerine tıklayacak","O aplicativo vai clicar no jogo por você"),19,Ink,true),list,
   W(Lang.F("{0} kodu bir hesapta yalnız bir kez kullanılır ve geri alınamaz.","O código {0} só pode ser usado uma vez por conta e não dá para desfazer.",Invite.Code),16,Warn,true,4),
   W(TurkishOnly+" "+Lang.L("Başka bir düğmeye basmaz. Hesap silme, sıfırlama ve çıkış düğmelerine basması kodda yasak. Hesap bilgilerini almaz. Bitene kadar oyuna dokunma.","Não clica em mais nada. O programa é proibido de clicar em excluir, zerar ou sair da conta. Não coleta dados da conta. Não mexa no jogo até terminar."),16,Ink,false,10),
   Wrap(new UIElement[]{Space(Act(Lang.L("Onaylıyorum, kodu gir","Confirmo, inserir o código"),go,true)),Space(Act(Lang.L("Vazgeç","Cancelar"),cancel))})),16,"#141E2F",12,Warn);
 }
 static readonly string[][] CodeDoing={
  new[]{"Oyun ekranı kontrol ediliyor…","Verificando a tela do jogo…"},new[]{"Davet penceresi açılıyor…","Abrindo a janela de convite…"},new[]{"Kod kutusu aranıyor…","Procurando o campo do código…"},
  new[]{"Kod yazılıyor…","Escrevendo o código…"},new[]{"Kullan’a basılıyor…","Clicando em “Kullan”…"},new[]{"Oyunun yanıtı bekleniyor…","Esperando a resposta do jogo…"}};
 static string CodeText(CodeEnd end){
  switch(end){
   case CodeEnd.Accepted:return Lang.L("Kod girildi ve kod kutusu kapandı. Teşekkürler! Kesin sonucu oyundaki davet penceresinde görebilirsin.","O código foi inserido e o campo sumiu. Obrigado! Confira o resultado na janela de convite do jogo.");
   case CodeEnd.Unclear:return Lang.L("Kullan’a basıldı ama oyunun sonucu okunamadı. Oyundaki davet penceresine bak. Uygulama yeniden denemez.","O botão foi clicado, mas não deu para ler o resultado. Veja a janela de convite no jogo. O aplicativo não tenta de novo.");
   case CodeEnd.NoBox:return Lang.L("Bu hesapta kod kutusu görünmüyor. Süre dolmuş ya da kod daha önce kullanılmış olabilir. Uygulama yeniden denemez.","O campo do código não aparece nesta conta. O prazo pode ter acabado ou um código já foi usado. O aplicativo não tenta de novo.");
   case CodeEnd.NoGame:return Lang.L("Oyun penceresi bulunamadı. Oyunu kendi uygulama penceresinde aç ya da adımları kendin yap.","A janela do jogo não foi encontrada. Abra o jogo na janela própria dele ou siga os passos você mesmo.");
   case CodeEnd.NoMenu:return Lang.F("Oyunda “{0} > {1} > {2}” yolu bulunamadı. Oyun Türkçe değilse ya da başka bir pencere açıksa böyle olur. Adımları kendin yapabilirsin.","O caminho “{0} > {1} > {2}” não foi encontrado no jogo. Isso acontece se o jogo não está em turco ou se há outra janela aberta. Você pode seguir os passos.",Redeemer.Settings,Redeemer.Account,Redeemer.Door);
   case CodeEnd.OtherCode:return Lang.L("Kutuda başka bir kod yazıyor. Uygulama ona dokunmadı.","Já há outro código escrito no campo. O aplicativo não mexeu nele.");
   case CodeEnd.NotWritten:return Lang.L("Kod kutuya yazılamadı, Kullan’a basılmadı. Adımları kendin yapabilirsin.","Não deu para escrever o código e o botão não foi clicado. Você pode seguir os passos.");
   case CodeEnd.Cancelled:return Lang.L("Durduruldu. Kullan’a basılmadı.","Interrompido. O botão não foi clicado.");
   default:return Lang.L("Kod kutusu kesin olarak ayırt edilemedi, bu yüzden durdu. Kullan’a basılmadı. Adımları kendin yapabilirsin.","Não deu para ter certeza de qual é o campo do código, então parou. O botão não foi clicado. Você pode seguir os passos.");
  }
 }
 async void EnterCode(Action<UIElement> show,Action copy){
  if(stopCode!=null||codeSent)return;
  if(following){show(Card(W(Lang.L("Önce İlk 15 takibini ya da taramasını durdur.","Antes, pare a leitura do Top 15."),16,Ink,true),16,"#141E2F",12,Warn));return;}
  var stop=stopCode=new CancellationTokenSource();
  var doing=W(CodeDoing[0][Lang.Pt?1:0],17,Ink,true);var halt=Act(Lang.L("Durdur","Parar"),()=>stop.Cancel());
  show(Card(Cols("* 12 a",doing,Gap(),halt),16,"#141E2F",12,Mint));
  Action<int> report=n=>{if(testing)doing.Text=CodeDoing[n][Lang.Pt?1:0];else Dispatcher.BeginInvoke(new Action(()=>doing.Text=CodeDoing[n][Lang.Pt?1:0]));};
  var work=new Redeemer(codeGame,Invite.Code,stop.Token,report,testing?1:60,testing?120:6000);CodeEnd end;
  try{end=testing?work.Run():await System.Threading.Tasks.Task.Run(()=>work.Run());}
  finally{stopCode=null;stop.Dispose();}
  if(work.Used)codeSent=true;
  bool guide=end==CodeEnd.NoGame||end==CodeEnd.NoMenu||end==CodeEnd.NotSure||end==CodeEnd.NotWritten;
  var told=Card(W(CodeText(end),17,Ink,true),16,"#141E2F",12,end==CodeEnd.Accepted?Mint:Warn);
  show(guide?(UIElement)V(told,CodeSteps(copy)):told);
 }
 // Oyundaki dört adım, yazı ve basit çizimle. Adlar oyundaki gibidir. Portekizce adlar resmî wikidendir.
 // Wikide kod kutusunun başlığı ve yanındaki düğme Portekizce geçmiyor, o yüzden orada ad yazılmaz.
 UIElement CodeSteps(Action copy){
  string settings=Lang.L("Ayarlar","Configurações"),account=Lang.L("Hesap","Conta"),friends=Lang.L("Arkadaşlarını davet et","Convidar amigos");
  var v=V(W(Lang.L("Oyunda sırayla şunları yap","Faça isto no jogo, nesta ordem"),19,Ink,true,8));
  Action<int,string,UIElement> step=(n,text,art)=>{
   var number=new Border{Child=W(n.ToString(),17,"#062018",true),Background=B(MintFill),CornerRadius=new CornerRadius(15),Width=30,Height=30,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
   ((TextBlock)number.Child).HorizontalAlignment=HorizontalAlignment.Center;
   var row=Cols("42 * 12 300",number,W(text,17,Ink,true),Gap(),art);row.Margin=new Thickness(0,0,0,10);v.Children.Add(row);
  };
  step(1,Lang.F("Oyunda {0}’ı aç.","Abra {0} no jogo.",settings),Sketch(Row(Blank(34),LitKey(settings),Blank(34))));
  step(2,Lang.F("Üstte {0}’a bas.","No alto, clique em {0}.",account),Sketch(Row(Blank(52),LitKey(account),Blank(52))));
  step(3,Lang.F("Sağda “{0}” düğmesine bas.","À direita, clique em “{0}”.",friends),Sketch(Cols("* a",Blank(40),LitKey(friends))));
  step(4,Lang.L("“Davet kodum var” kutusuna yapıştır (Ctrl+V) ve Kullan’a bas.","Na janela do convite, cole (Ctrl+V) no campo do código e confirme no botão ao lado."),
   Sketch(Lang.Pt?(UIElement)Cols("* 8 a",CodeField(Invite.Code),Gap(),LitKey("✓")):V(W("Davet kodum var",15,Soft,true,4),Cols("* 8 a",CodeField(Invite.Code),Gap(),LitKey("Kullan")))));
  v.Children.Add(W(Lang.L("Kısa yol: üst menüdeki “Davet et, kazan” aynı pencereyi açar.","Atalho: o botão “Convide e ganhe”, no alto da tela, abre a mesma janela."),16,Ink,false,copy==null?0:10));
  if(copy!=null)v.Children.Add(Wrap(new UIElement[]{Space(Act(Lang.L("Kodu kopyala","Copiar código"),copy))}));
  return Card(v,16,"#141E2F",12,Mint);
 }
 static Border Sketch(UIElement inside){return new Border{Child=inside,Background=B("#0B1422"),BorderBrush=B(Line),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9),Padding=new Thickness(10,9,10,9),VerticalAlignment=VerticalAlignment.Center};}
 static Border Blank(int width){return new Border{Width=width,Height=12,Background=B("#33445F"),CornerRadius=new CornerRadius(6),Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};}
 static Border LitKey(string text){return new Border{Child=W(text,15,Gold,true),Background=B(WarnBg),BorderBrush=B(Gold),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(7),Padding=new Thickness(9,3,9,4),Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};}
 static Border CodeField(string text){return new Border{Child=W(text,15,Ink,true),Background=B("#16233A"),BorderBrush=B(Soft),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=new Thickness(9,4,9,5),VerticalAlignment=VerticalAlignment.Center};}
}}
