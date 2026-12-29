using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using FilePath=System.IO.Path;
namespace Companion {
// İlk 15 › Ne değişti. Hesap Change.cs'tedir, burada yalnız çizilir.
partial class Desk {
 DateTime dayFrom,dayTo;string dayFor="";
 List<Reading> testFiles;
 static readonly Dictionary<string,KeyValuePair<long,Reading>> archive=new Dictionary<string,KeyValuePair<long,Reading>>();
 // Arşivdeki eski günler ve şimdiki kayıt. Bozuk dosya atlanır, diğerleri okunur.
 static List<Reading> History(string name,Reading now){
  var list=new List<Reading>();string key=SetPage.Bundled().First(p=>p.Name==name).Key,dir=FilePath.Combine(RankDir,"Arsiv");
  if(Directory.Exists(dir))foreach(var path in Directory.GetFiles(dir,key+"-*.xml").Where(p=>Regex.IsMatch(FilePath.GetFileName(p),"^"+Regex.Escape(key)+@"-\d{8}(-son)?\.xml$")).OrderBy(p=>p,StringComparer.Ordinal)){
   long at=File.GetLastWriteTimeUtc(path).Ticks;KeyValuePair<long,Reading> known;
   if(!archive.TryGetValue(path,out known)||known.Key!=at){Reading r;try{r=ReadRanks(path,name);}catch(Exception){r=null;}archive[path]=known=new KeyValuePair<long,Reading>(at,r);}
   if(known.Value!=null)list.Add(known.Value);
  }
  if(now!=null)list.Add(now);return list;
 }
 static string DayText(DateTime d){int ago=(int)(DateTime.Today-d.Date).TotalDays;return d.ToString("dd.MM.yyyy")+(ago==0?Lang.L(" (bugün)"," (hoje)"):ago==1?Lang.L(" (dün)"," (ontem)"):"");}
 static string Since(Change c){
  string a=c.A.Day.ToString("dd.MM.yyyy"),b=c.B.Day.ToString("dd.MM.yyyy");
  return c.B.Day!=DateTime.Today?Lang.F("{0} ile {1} arasında","Entre {0} e {1},",a,b):c.A.Day==DateTime.Today.AddDays(-1)?Lang.L("Dünden beri","Desde ontem,"):Lang.F("{0} tarihinden beri","Desde {0},",a);
 }
 // Eşya adına ek getirilmez: "X'i", "X'ı" yerine her adla doğru okunan kalıp kullanılır.
 static string FlowText(Flow f,string since){
  int n=f.Players.Length;string from=Guide.Show(f.From),to=Guide.Show(f.To),lead=since==""?"":since+" ";
  return lead+(f.Evolved?n==1?Lang.F("1 oyuncuda “{0}” evrildi, “{1}” oldu.","1 jogador evoluiu “{0}” para “{1}”.",from,to):Lang.F("{0} oyuncuda “{1}” evrildi, “{2}” oldu.","{0} jogadores evoluíram “{1}” para “{2}”.",n,from,to)
   :n==1?Lang.F("1 oyuncu “{0}” eşyasını bıraktı, “{1}” eşyasına geçti.","1 jogador trocou “{0}” por “{1}”.",from,to):Lang.F("{0} oyuncu “{1}” eşyasını bıraktı, “{2}” eşyasına geçti.","{0} jogadores trocaram “{1}” por “{2}”.",n,from,to));
 }
 static UIElement GearNames(IEnumerable<string> names,string color){
  var v=V();foreach(var n in names){var g=Cols("46 *",Icon(Guide.ByName(n),30),W(Guide.Show(n),15,color,true));g.Margin=new Thickness(0,0,0,5);v.Children.Add(g);}
  if(v.Children.Count==0)v.Children.Add(W("—",16,Soft,true));return v;
 }
 static string UpText(Upgrade u){return u.Work?Lang.F("{0} → {1} (Ornn şaheseri)","{0} → {1} (obra-prima de Ornn)",Guide.Show(u.From),Guide.Show(u.To)):Guide.Show(u.Item)+" "+u.From+" → "+u.To;}
 static string Steps(int a,int b){return a==b?a.ToString():a+" → "+b;}
 void ChangeView(){
  var days=Changes.Days(testing?testFiles??new List<Reading>{lastRead}:History(liveName,lastRead));
  if(days.Count<2){
   page.Children.Add(Card(V(W(Lang.L("Karşılaştırmak için ikinci bir kayıt günü gerekiyor","É preciso um segundo dia de registro para comparar"),20,Dark,true,8),
    W(days.Count==0?Lang.F("{0} için henüz okunmuş profil yok.","Ainda não há perfis lidos de {0}.",liveName):Lang.F("{0} için şu an tek kayıt günü var: {1}, {2} oyuncu.","Só há um dia de registro de {0}: {1}, {2} jogadores.",liveName,DayText(days[0].Day),days[0].Rows.Count),17,Warn,true,6),
    W(Lang.L("Başka bir gün İlk 15’i yeniden okut. Hangi eşyanın bırakıldığı ve hangisine geçildiği burada kendiliğinden çıkar.","Leia o Top 15 de novo em outro dia. As trocas de itens aparecem aqui sozinhas."),16,Soft))));return;
  }
  if(dayFor!=liveName||!days.Any(d=>d.Day==dayFrom)||!days.Any(d=>d.Day==dayTo)||dayFrom>=dayTo){dayFor=liveName;dayFrom=days[days.Count-2].Day;dayTo=days[days.Count-1].Day;}
  Func<DayList,string> label=d=>Lang.F("{0}   ·   {1} oyuncu","{0}   ·   {1} jogadores",DayText(d.Day),d.Rows.Count);
  var olds=days.Take(days.Count-1).ToList();var news=days.Skip(1).ToList();
  var from=Pick(olds.Select(label).ToArray(),olds.FindIndex(d=>d.Day==dayFrom));var to=Pick(news.Select(label).ToArray(),news.FindIndex(d=>d.Day==dayTo));
  foreach(var x in new[]{from,to}){x.Height=40;x.FontSize=16;x.FontWeight=FontWeights.Bold;}
  from.SelectionChanged+=(s,e)=>{if(from.SelectedIndex<0)return;dayFrom=olds[from.SelectedIndex].Day;if(dayTo<=dayFrom)dayTo=days.First(d=>d.Day>dayFrom).Day;Render(true);};
  to.SelectionChanged+=(s,e)=>{if(to.SelectedIndex<0)return;dayTo=news[to.SelectedIndex].Day;if(dayFrom>=dayTo)dayFrom=days.Last(d=>d.Day<dayTo).Day;Render(true);};
  var c=Changes.Compare(days.First(d=>d.Day==dayFrom),days.First(d=>d.Day==dayTo));var moved=c.Both.Where(m=>m.Changed).ToList();
  var chips=new List<UIElement>{Chip(Lang.F("{0} / {1} oyuncu eşya değiştirdi","{0} / {1} jogadores trocaram itens",moved.Count,c.Both.Count),moved.Count>0?Good:Deep,moved.Count>0?GoodBg:DeepBg,16)};
  if(c.Entered!=null)chips.Add(Chip(Lang.F("Listeye giren: {0}","Entraram: {0}",c.Entered.Length),Deep,DeepBg,16));
  if(c.Left!=null)chips.Add(Chip(Lang.F("Listeden çıkan: {0}","Saíram: {0}",c.Left.Length),Deep,DeepBg,16));
  if(c.Unread.Length>0)chips.Add(Chip(Lang.F("Karşılaştırılamayan: {0}","Sem comparação: {0}",c.Unread.Length),Warn,WarnBg,16));
  page.Children.Add(Box(V(Cols("340 340 *",Named(Lang.L("Önceki kayıt","Registro anterior"),from),Named(Lang.L("Sonraki kayıt","Registro seguinte"),to)),Gap(4),Wrap(chips)),16));

  // Özet cümleler
  var top=c.Flows.Where(f=>f.Players.Length>1).Take(4).ToList();if(top.Count==0)top=c.Flows.Take(3).ToList();
  var say=V(W(Lang.L("Kısaca","Em resumo"),20,Dark,true,8));
  if(c.Both.Count==0)say.Children.Add(W(Lang.L("Bu iki günde de profili okunmuş ortak oyuncu yok. Eşya farkı söylenemez.","Nenhum jogador foi lido nos dois dias. Não dá para dizer o que mudou."),17,Warn,true));
  else if(moved.Count==0)say.Children.Add(W(c.Both.Count==1?Lang.L("İki günde de okunan tek oyuncunun eşyaları aynı.","O único jogador lido nos dois dias usa os mesmos itens."):Lang.F("İki günde de okunan {0} oyuncunun hepsi aynı eşyaları kullanıyor.","Os {0} jogadores lidos nos dois dias usam os mesmos itens.",c.Both.Count),17,Good,true));
  int k=0;foreach(var f in top){var line=Cols("48 34 54 *",Icon(Guide.ByName(f.From),34),W("→",22,Deep,true),Icon(Guide.ByName(f.To),34),W(FlowText(f,k++==0?Since(c):""),k==1?18:17,Dark,true));line.Margin=new Thickness(0,0,0,8);say.Children.Add(line);}
  page.Children.Add(Card(say));

  // Eksik okuma açıkça yazılır.
  var holes=V();
  foreach(var d in new[]{c.A,c.B}){
   if(!d.Listed)holes.Children.Add(W(Lang.F("{0} gününün sıralaması kayıtta yok. Bu yüzden listeye giren ve çıkan yazılmadı.","A classificação de {0} não está no registro. Por isso, entradas e saídas não aparecem.",d.Day.ToString("dd.MM.yyyy")),15,Warn,true,4));
   else if(!d.Full)holes.Children.Add(W(Lang.F("{0} kaydında listedeki {1} oyuncunun {2} tanesi okunmuş.","No registro de {0}, {2} dos {1} jogadores da lista foram lidos.",d.Day.ToString("dd.MM.yyyy"),d.Order.Count,d.Order.Count(d.Rows.ContainsKey)),15,Warn,true,4));
  }
  if(c.Unread.Length>0)holes.Children.Add(W(Lang.F("Eşyaları iki günün birinde okunmadığı için karşılaştırılmayanlar: {0}. Bunlar değişiklik sayılmadı.","Sem comparação, pois os itens não foram lidos em um dos dias: {0}. Não contam como mudança.",string.Join(", ",c.Unread)),15,Warn,true,4));
  int blind=c.Both.Sum(m=>m.A.Gear.Count(g=>{var s=Changes.Same(g);var o=m.B.Gear.FirstOrDefault(x=>Changes.Same(x)==s);return o!=null&&(RankRow.Grade(g)==""||RankRow.Grade(o)==""||!RankRow.Refine(g).HasValue||!RankRow.Refine(o).HasValue);}));
  if(blind>0)holes.Children.Add(W(Lang.F("{0} eşyanın kalitesi veya yükseltmesi iki günün birinde okunamamış. Okunmayan kısım fark olarak yazılmadı.","Em {0} itens, a qualidade ou o refino não foi lido em um dos dias. A parte ausente não aparece como diferença.",blind),15,Warn,true));
  if(holes.Children.Count>0)page.Children.Add(Card(holes,14,WarnBg));

  if(c.Items.Count>0){
   bool all=c.Items.Any(i=>i.AllBefore.HasValue);string widths=all?"54 * 150 110 200 170":"54 * 170 110 230";
   page.Children.Add(Head(Lang.L("Kazanan ve kaybeden eşyalar","Itens que ganharam e perderam jogadores"),Lang.F("İki günde de okunan {0} oyuncu üzerinden sayılır.","Contagem sobre os {0} jogadores lidos nos dois dias.",c.Both.Count)));
   var table=V(Cols(widths,W("",14),W(Lang.L("Eşya","Item"),14,Soft,true),W(Lang.L("Kullanan","Usam"),14,Soft,true),W(Lang.L("Fark","Diferença"),14,Soft,true),W(Lang.L("Geçen ve bırakan","Entradas e saídas"),14,Soft,true),W(all?Lang.L("Listenin tamamı","Lista inteira"):"",14,Soft,true)));
   foreach(var i in c.Items){
    int diff=i.After-i.Before;string tone=diff>0?Good:diff<0?Bad:Soft;
    var line=Cols(widths,Icon(Guide.ByName(i.Name),32),W(Guide.Show(i.Name),16,Dark,true),W(Steps(i.Before,i.After)+" / "+c.Both.Count,16,Dark,true),Chip((diff>0?"+":"")+diff,tone,diff>0?GoodBg:diff<0?BadBg:"#2A384F",16),W(Lang.F("{0} geçti, {1} bıraktı","{0} pegaram, {1} largaram",i.Got,i.Lost),15,Soft),W(i.AllBefore.HasValue?Steps(i.AllBefore.Value,i.AllAfter.Value)+" / 15":"",15,Soft,true));
    line.Margin=new Thickness(0,7,0,0);table.Children.Add(line);
   }
   page.Children.Add(Card(table));
  }
  if(moved.Count>0){
   page.Children.Add(Head(Lang.L("Kim neyi değiştirdi?","Quem trocou o quê?"),null));
   foreach(var m in moved){
    var who=V(W(m.Player,17,Dark,true,2),W(Progress(m),14,Soft));
    var body=V(Cols("104 190 * 40 *",W(RankText(m),18,Deep,true),who,Top(V(Chip(Lang.L("Bıraktı","Largou"),Bad,BadBg),Gap(2),GearNames(m.Out,Dark))),W("→",24,Deep,true),Top(V(Chip(Lang.L("Geçti","Pegou"),Good,GoodBg),Gap(2),GearNames(m.In,Dark)))));
    if(m.Up.Count>0)body.Children.Add(W(Lang.L("Aynı eşyada kalite farkı: ","Mesmos itens, qualidade diferente: ")+string.Join("   ·   ",m.Up.Select(UpText)),15,Soft));
    page.Children.Add(Card(body,14,Paper,8));
   }
  }
  var only=c.Both.Where(m=>!m.Changed&&m.Up.Count>0).ToList();
  if(only.Count>0){
   var v=V();foreach(var m in only){var line=Cols("104 190 *",W(RankText(m),16,Deep,true),W(m.Player,16,Dark,true),W(string.Join("   ·   ",m.Up.Select(UpText)),15,Dark));line.Margin=new Thickness(0,0,0,8);v.Children.Add(line);}
   page.Children.Add(Head(Lang.L("Eşyası aynı, kalitesi veya yükseltmesi farklı olanlar","Mesmos itens, com qualidade ou refino diferente"),null));page.Children.Add(Card(v));
  }
  if(c.Entered!=null&&c.Entered.Length+c.Left.Length>0){
   page.Children.Add(Head(Lang.L("Listeye giren ve çıkanlar","Quem entrou e quem saiu"),Lang.L("Adını değiştiren oyuncu hem çıkan hem giren olarak görünür.","Quem mudou de nome aparece como saída e entrada.")));
   var left=People(Lang.L("Giren","Entrou"),Good,GoodBg,c.Entered,c.B);var right=People(Lang.L("Çıkan","Saiu"),Bad,BadBg,c.Left,c.A);left.VerticalAlignment=right.VerticalAlignment=VerticalAlignment.Stretch;
   page.Children.Add(Cols("* 12 *",left,Gap(),right));
  }
  page.Children.Add(Card(W(Lang.L("Bir eşyaya çok kişinin geçmesi onun daha iyi olduğunu göstermez. Bir oyuncu birkaç eşyayı birden değiştirdiyse hangisinin yerine hangisinin geldiği oyunda yazmaz, en yaygın geçişe göre eşleştirilir.","Muita gente trocar para um item não prova que ele é melhor. Quando alguém troca vários itens de uma vez, o jogo não diz qual substituiu qual; o par segue a troca mais comum."),15,Soft),14));
 }
 static string RankText(Move m){return m.RankB==0?m.RankA==0?"":"#"+m.RankA:m.RankA==0||m.RankA==m.RankB?"#"+m.RankB:"#"+m.RankA+" → #"+m.RankB;}
 static string Progress(Move m){
  string level=Lang.F("Sv. {0}","Nv. {0}",Steps(m.A.Level,m.B.Level));int p=m.B.Power-m.A.Power;
  return level+"   ·   "+(p==0?Lang.F("{0} Güç","{0} de Poder",N(m.B.Power)):Lang.F("Güç {0}","Poder {0}",D(p)));
 }
 static Border People(string title,string color,string bg,string[] names,DayList day){
  var v=V(Chip(title+": "+names.Length,color,bg,16),Gap(4));
  foreach(var n in names){
   RankRow row;int at=day.Rank(n);day.Rows.TryGetValue(n,out row);
   var line=V(W((at>0?"#"+at+"  ":"")+n,16,Dark,true,3),row==null?(UIElement)W(Lang.L("Eşyaları okunmamış","Itens não lidos"),14,Soft):Wrap(row.Gear.Select(g=>{var i=Icon(Guide.ByName(RankRow.Base(g)),28);i.ToolTip=Guide.Show(RankRow.Base(g));return (UIElement)Space(i);})));
   line.Margin=new Thickness(0,0,0,8);v.Children.Add(line);
  }
  if(names.Length==0)v.Children.Add(W(Lang.L("Yok","Ninguém"),15,Soft));return Card(v);
 }
}}
