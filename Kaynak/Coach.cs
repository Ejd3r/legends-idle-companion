using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using FilePath=System.IO.Path;
namespace Companion {
// Kullanıcının kendi dizilimleri ve dil seçimi. Eski kayıt dosyalarına dokunmaz, ayrı dosyada durur.
public class SavedBuild {public string Name="",Champion="";public int Level=100,Focus,Way=-1;public string[] Gear=new string[7];public DateTime Time;}
public class CoachFile {public string Language="tr";public string Current="";public List<SavedBuild> Builds=new List<SavedBuild>();}
partial class Desk {
 // Açık zemin üzerinde koyu ve kalın yazı: öneri kartları uzaktan da okunur.
 // Koyu ve yumuşak kart renkleri: Paper zemin, Dark ana yazı, Soft ikinci yazı. Zemin parlamaz, yazı kalın ve açıktır.
 const string Paper="#1B2739",Line="#33445F",Dark="#E6ECF5",Soft="#BCC8DB",Good="#7FD3B1",GoodBg="#1D3C36",Bad="#F0A39C",BadBg="#452A30",Warn="#E6BF7C",WarnBg="#3E3423",Deep="#A5BEF2",DeepBg="#28395C";
 static string CoachPath{get{return FilePath.Combine(FilePath.GetDirectoryName(file),"danisman.xml");}}
 CoachFile coach=new CoachFile();SavedBuild mine;
 int coachTab,treeFrom=-1,bankMode;string rankChamp="",openPlayer="",bankItem="",bankFind="";bool lateSteps;int rankFocus;
 readonly HashSet<int> openPiece=new HashSet<int>();
 Reading testReading;
 static TextBlock W(string text,double size=15,string color=Dark,bool heavy=false,double bottom=0){
  return new TextBlock{Text=text,Foreground=B(color),FontSize=size,FontWeight=heavy?FontWeights.Bold:FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,bottom)};
 }
 static Border Card(UIElement content,int pad=18,string bg=Paper,int margin=12,string edge=Line){return Box(content,pad,bg,margin,edge);}
 static Border Chip(string text,string color=Deep,string bg=DeepBg,double size=14){
  return new Border{Child=W(text,size,color,true),Background=B(bg),CornerRadius=new CornerRadius(7),Padding=new Thickness(10,4,10,4),Margin=new Thickness(0,0,8,6),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
 }
 static Button Act(string label,Action action,bool primary=false){
  var b=Btn("",action,primary);b.Content=label;b.Foreground=B(primary?"#062018":Ink);b.Background=B(primary?MintFill:"#24406B");b.BorderBrush=B(primary?MintFill:"#24406B");b.FontWeight=FontWeights.Bold;b.FontSize=15;AutomationProperties.SetName(b,label);return b;
 }
 static WrapPanel Wrap(IEnumerable<UIElement> kids){var w=new WrapPanel();foreach(var k in kids)w.Children.Add(k);return w;}
 static Border LightBar(double percent,string color,int height=12){var b=(Grid)Bar(percent,color,height);((Border)b.Children[0]).Background=B("#2E3E59");return new Border{Child=b};}
 static FrameworkElement Icon(Item i,int size){var p=Picture(i==null?"":i.Name.Tr,size);p.ToolTip=i==null?null:i.ToString();return new Border{Child=p,Background=B("#0E1A2C"),CornerRadius=new CornerRadius(8),Padding=new Thickness(3),Width=size+8,Height=size+8,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};}
 static string Pct(double v){return Lang.Pt?Math.Round(v)+"%":"%"+Math.Round(v);}
 UIElement Advice(){return Wrap(new UIElement[]{Chip(Lang.L("ÖNERİ","SUGESTÃO"),Warn,WarnBg),W(Lang.F("Uyum puanı hasar hesabı değildir ve oyunda ölçülmedi. Kaynak: resmî wiki, {0}.","A pontuação de encaixe não é cálculo de dano e não foi medida no jogo. Fonte: wiki oficial, {0}.",Guide.ReadDate.Substring(8,2)+"."+Guide.ReadDate.Substring(5,2)+"."+Guide.ReadDate.Substring(0,4)),14,Soft)});}

 // ——— Dosya ———
 void LoadCoach(){
  if(!testing&&File.Exists(CoachPath))try{using(var x=System.Xml.XmlReader.Create(CoachPath,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null}))coach=(CoachFile)new System.Xml.Serialization.XmlSerializer(typeof(CoachFile)).Deserialize(x);}
   catch(Exception){try{File.Copy(CoachPath,CoachPath+".bozuk",true);}catch(IOException){}coach=new CoachFile();}
  coach.Builds=coach.Builds.Where(b=>b!=null&&Guide.Champ(b.Champion)!=null&&b.Gear!=null&&b.Gear.Length==7).ToList();
  Lang.Pt=coach.Language=="pt-BR";mine=coach.Builds.FirstOrDefault(b=>b.Name==coach.Current)??coach.Builds.FirstOrDefault();
 }
 void SaveCoach(){coach.Current=mine==null?"":mine.Name;if(!testing)Disk.Write(CoachPath,coach);}
 SavedBuild Fresh(string champion){
  string name=champion;int n=2;while(coach.Builds.Any(b=>b.Name==name))name=champion+" "+n++;
  return new SavedBuild{Name=name,Champion=champion,Time=DateTime.Now,Level=Math.Max(1,Math.Min(100000,LastLevel(champion)??100))};
 }
 // Bilinen son seviye: ekrandan okunan ekipman ile kayıt dosyasındaki eski ölçümden hangisi yeniyse.
 Tuple<int,DateTime> Known(string champion){
  int h=Array.IndexOf(Rules.Heroes,champion);var old=h<0?null:book.Last(h);var read=own.FirstOrDefault(x=>x.Champion==champion&&x.Level>0);
  if(old!=null&&(read==null||old.At>read.Time))return Tuple.Create(old.Level,old.At);
  return read==null?null:Tuple.Create(read.Level,read.Time);
 }
 int? LastLevel(string champion){var k=Known(champion);return k==null?(int?)null:k.Item1;}
 SavedBuild Mine(){
  if(mine==null){
   var have=own.OrderByDescending(o=>o.Time).FirstOrDefault(o=>Guide.Champ(o.Champion)!=null&&o.Gear!=null);
   mine=Fresh(have!=null?have.Champion:Rules.Heroes[H]);if(have!=null){mine.Gear=Slots(have.Gear);mine.Level=Math.Max(1,have.Level);}coach.Builds.Add(mine);
  }
  return mine;
 }
 // Ekrandan okunan eşyalar yuva sırası taşımaz: çizme yedinci yuvaya alınır.
 static string[] Slots(IEnumerable<string> gear){
  var list=gear.Where(g=>!string.IsNullOrEmpty(g)).ToList();var slots=new string[7];
  var boots=list.FirstOrDefault(g=>{var i=Guide.ByName(RankRow.Base(g));return i!=null&&i.Boots;});if(boots!=null){slots[6]=boots;list.Remove(boots);}
  for(int k=0;k<6&&k<list.Count;k++)slots[k]=list[k];return slots;
 }
 static Piece[] Pieces(string[] gear){return gear.Select(Piece.Parse).ToArray();}
 Reading CoachRows(string champion){return testing?testReading!=null&&testReading.Champion==champion?testReading:null:LoadReading(champion);}

 // ——— Ana ekran ———
 void Coach(){
  string[] names={Lang.L("Benim build’im","Minha build"),Lang.L("Top 15 analizi","Análise do Top 15"),Lang.L("Yetenek ağacı","Árvore de talentos"),Lang.L("Bilgi bankası","Banco de dados")};
  page.Children.Add(Segments(names,coachTab,k=>{coachTab=k;Render();}));page.Children.Add(Gap(12));
  switch(coachTab){case 0:MineView();break;case 1:RankView();break;case 2:TreeView();break;case 3:BankView();break;}
 }
 ComboBox Heroes(string current,Action<string> pick){
  var names=Guide.Champs.Select(c=>c.Name).ToArray();var box=Pick(names,Array.IndexOf(names,current));box.FontSize=16;box.FontWeight=FontWeights.Bold;box.Height=40;
  box.SelectionChanged+=(s,e)=>{if(box.SelectedIndex>=0)pick(names[box.SelectedIndex]);};return box;
 }
 static StackPanel Named(string label,FrameworkElement input){AutomationProperties.SetName(input,label);var s=V(W(label,14,Sub,true,5),input);s.Margin=new Thickness(0,0,12,8);return s;}
 void MineView(){
  var b=Mine();var c=Guide.Champ(b.Champion);
  var level=Field(b.Level);level.FontSize=16;level.FontWeight=FontWeights.Bold;level.Height=40;
  Action store=()=>{SaveCoach();Render(true);};
  Action applyLevel=()=>{int v;if(int.TryParse(level.Text.Trim().Replace(".",""),out v)&&v>=1&&v<=100000&&v!=b.Level){b.Level=v;store();}else level.Text=b.Level.ToString();};
  level.LostKeyboardFocus+=(s,e)=>applyLevel();level.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter)applyLevel();};
  var focus=Pick(Advisor.Focuses,b.Focus);focus.Height=40;focus.FontSize=16;focus.FontWeight=FontWeights.Bold;focus.SelectionChanged+=(s,e)=>{b.Focus=focus.SelectedIndex;store();};
  var ways=new[]{Lang.L("Otomatik seç","Escolher sozinho")}.Concat(c.Ways.Select(w=>w.Name.ToString())).ToArray();
  var way=Pick(ways,b.Way+1);way.Height=40;way.FontSize=16;way.FontWeight=FontWeights.Bold;way.SelectionChanged+=(s,e)=>{b.Way=way.SelectedIndex-1;store();};
  var saved=Pick(coach.Builds.Select(x=>x.Name).ToArray(),coach.Builds.IndexOf(b));saved.Height=40;saved.FontSize=16;saved.FontWeight=FontWeights.Bold;saved.ItemTemplate=null;saved.SelectionChanged+=(s,e)=>{if(saved.SelectedIndex<0)return;mine=coach.Builds[saved.SelectedIndex];openPiece.Clear();SaveCoach();Render(true);};
  var hero=Heroes(b.Champion,name=>{if(name==b.Champion)return;mine=coach.Builds.FirstOrDefault(x=>x.Champion==name)??Fresh(name);if(!coach.Builds.Contains(mine))coach.Builds.Add(mine);openPiece.Clear();SaveCoach();Render(true);});
  var top=new Grid();foreach(var w in new[]{1.15,1.0,.65,1.0,1.25})top.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
  int at=0;foreach(var x in new[]{Named(Lang.L("Kayıtlı build","Build salva"),saved),Named(Lang.L("Şampiyon","Campeão"),hero),Named(Lang.L("Seviye","Nível"),level),Named(Lang.L("Öncelik","Prioridade"),focus),Named(Lang.L("Yetenek yolu","Caminho"),way)}){Grid.SetColumn(x,at++);top.Children.Add(x);}
  var slots=new UniformGrid{Rows=1};
  for(int k=0;k<7;k++){
   int j=k;var p=Piece.Parse(b.Gear[k]);var cell=V();
   var pic=p==null||p.Item==null?(FrameworkElement)new Border{Child=W("+",26,Dark,true),Width=52,Height=52,Background=B("#2A3A56"),CornerRadius=new CornerRadius(8),HorizontalAlignment=HorizontalAlignment.Center}:Icon(p.Item,44);
   if(p==null||p.Item==null){((TextBlock)((Border)pic).Child).HorizontalAlignment=HorizontalAlignment.Center;}
   pic.HorizontalAlignment=HorizontalAlignment.Center;cell.Children.Add(pic);cell.Children.Add(Gap(6));
   var label=W(p==null?(k==6?Lang.L("Çizme seç","Escolher botas"):Lang.L("Eşya seç","Escolher item")):p.Item==null?p.Raw:p.Work?p.Item.Work.ToString():p.Item.ToString(),14,Dark,true);label.TextAlignment=TextAlignment.Center;label.MinHeight=38;cell.Children.Add(label);
   var q=W(p==null?" ":p.Quality==""?Lang.L("kalite seç","qualidade?"):p.Quality,15,p!=null&&p.Grade>=4?Warn:Deep,true);q.TextAlignment=TextAlignment.Center;cell.Children.Add(q);
   var but=Btn("",()=>PickItem(b,j));but.Content=cell;but.Background=B(Paper);but.BorderBrush=B(Line);but.Padding=new Thickness(6,10,6,8);but.Margin=new Thickness(0,0,k==6?0:7,0);but.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   AutomationProperties.SetName(but,Lang.F("{0}. yuva: {1}","Espaço {0}: {1}",k+1,label.Text));slots.Children.Add(but);
  }
  var tools=Wrap(new UIElement[]{
   Space(Act(Lang.L("Yeni build","Nova build"),()=>{mine=Fresh(b.Champion);coach.Builds.Add(mine);openPiece.Clear();SaveCoach();Render(true);})),
   Space(Act(Lang.L("Adını değiştir","Renomear"),()=>RenameBuild(b))),
   Space(Act(Lang.L("Top 15’ten al","Copiar do Top 15"),()=>FromRanks(b))),
   Space(Act(Lang.L("Kendi ekipmanımı al","Usar meu equipamento"),()=>FromOwn(b))),
   Space(Act(Lang.L("Resmî seti al","Usar conjunto oficial"),()=>FromWiki(b))),
   Space(Act(Lang.L("Sil","Excluir"),()=>{if(MessageBox.Show(Lang.F("“{0}” build kaydı silinsin mi?","Excluir a build “{0}”?",b.Name),"Legends Idle Companion",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;coach.Builds.Remove(b);mine=null;openPiece.Clear();Mine();SaveCoach();Render(true);}))});
  page.Children.Add(Box(V(top,slots,Gap(12),tools,ShareRow(b)),16));
  var gear=Pieces(b.Gear);
  if(gear.All(p=>p==null)){page.Children.Add(Card(V(W(Lang.L("Eşyalarını seçerek başla","Comece escolhendo seus itens"),21,Dark,true,8),W(Lang.L("Yukarıdaki yuvalara tıkla ya da hazır bir set al. Kalite ve yükseltmeyi de seçersen öneriler elindeki eşyaya göre hesaplanır.","Clique nos espaços acima ou copie um conjunto pronto. Com qualidade e refino, as sugestões usam os itens que você tem de verdade."),16,Soft))));return;}
  var rows=CoachRows(b.Champion);var report=Advisor.Analyze(c,gear,b.Level,b.Focus,b.Way,rows==null?null:rows.Rows,3);
  Summary(report);
  if(report.Best.Count>0){
   page.Children.Add(Head(Lang.L("Önce bunları değiştir","Troque isto primeiro"),Lang.L("Her öneri, bir öncekinin yapıldığı set üzerinden yeniden hesaplanır. Kalite ve yükseltme eşit sayılır.","Cada sugestão é recalculada após a anterior. Qualidade e refino são comparados como iguais.")));
   int n=1;foreach(var s in report.Best){var x=s;page.Children.Add(SwapCard(x,n++,b.Champion,()=>{b.Gear[x.Slot]=x.To.Save();SaveCoach();Render(true);}));}
  }else page.Children.Add(Card(V(W(Lang.L("Belirgin bir değişiklik önerisi yok","Nenhuma troca clara a sugerir"),20,Good,true,6),W(Lang.L("Bu modelde takılı eşyaların yerine açıkça daha uyumlu bir aday çıkmadı. Kalite ve yükseltmeye odaklan.","Neste modelo nenhum candidato combina claramente mais que os itens equipados. Foque em qualidade e refino."),16,Soft))));
  if(report.Next.Count>0){
   var list=V();int n=1;foreach(var s in report.Next){var line=Cols("44 *",Number(n++,s.Tone>0?Good:Deep),V(W(s.Title,17,Dark,true,3),W(s.Text,15,Soft)));line.Margin=new Thickness(0,0,0,14);list.Children.Add(line);}
   page.Children.Add(Head(Lang.L("Sonraki geliştirme adımları","Próximos passos"),null));page.Children.Add(Card(list));
  }
  TreeShort(report);
  page.Children.Add(Head(Lang.L("Yedi eşyanın tek tek değerlendirmesi","Avaliação dos sete itens"),Lang.L("Karta tıkla: nitelikler, pasifler ve alternatifler açılır.","Clique no cartão para ver atributos, passivas e alternativas.")));
  PieceCards(report,b.Champion,x=>{b.Gear[x.Slot]=x.To.Save();SaveCoach();Render(true);});
  Versus15(report,rows);
 }
 static FrameworkElement Space(FrameworkElement x){x.Margin=new Thickness(0,0,8,6);return x;}
 static FrameworkElement Number(int n,string color){var t=W(n.ToString(),17,"#0B1626",true);t.HorizontalAlignment=HorizontalAlignment.Center;return new Border{Child=t,Width=32,Height=32,CornerRadius=new CornerRadius(16),Background=B(color),VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left};}
 static StackPanel Head(string title,string detail){var v=V(W(title,21,Ink,true,3));if(detail!=null)v.Children.Add(W(detail,15,Sub));v.Margin=new Thickness(2,8,0,10);return v;}
 void RenameBuild(SavedBuild b){
  var f=Field(b.Name);f.FontSize=16;f.Height=40;Window d=null;
  var ok=Act(Lang.L("Kaydet","Salvar"),()=>{var n=f.Text.Trim();if(n=="")throw new Exception(Lang.L("Bir ad yaz.","Digite um nome."));if(coach.Builds.Any(x=>x!=b&&x.Name==n))throw new Exception(Lang.L("Bu ad kullanılıyor.","Esse nome já existe."));b.Name=n;SaveCoach();d.Close();Render(true);},true);
  d=Dialog(Lang.L("Build adı","Nome da build"),V(Named(Lang.L("Build adı","Nome da build"),f),ok),420);Open(d);
 }
 bool Replace(SavedBuild b){return b.Gear.All(string.IsNullOrEmpty)||MessageBox.Show(Lang.L("Bu build’deki eşyalar yenileriyle değişecek. Devam edilsin mi?","Os itens desta build serão substituídos. Continuar?"),"Legends Idle Companion",MessageBoxButton.YesNo)==MessageBoxResult.Yes;}
 void FromOwn(SavedBuild b){
  var o=own.FirstOrDefault(x=>x.Champion==b.Champion);if(o==null)throw new Exception(Lang.F("{0} için ekrandan okunmuş ekipman yok. İlk 15 sekmesindeki “Benim setim” bölümünden okutabilirsin.","Não há equipamento lido da tela para {0}. Leia em Top 15 › Meu conjunto.",b.Champion));
  if(!Replace(b))return;b.Gear=Slots(o.Gear);if(o.Level>0)b.Level=o.Level;SaveCoach();Render(true);
 }
 void FromWiki(SavedBuild b){
  var c=Guide.Champ(b.Champion);var v=V();Window d=null;
  foreach(var w in c.Ways){
   var x=w;var icons=Wrap(x.Set.Select(k=>(UIElement)Space(Icon(Guide.Items[k],34))));
   v.Children.Add(Card(Cols("* a",V(W(x.Name.ToString(),18,Dark,true,2),W(x.Style.ToString(),15,Soft,false,8),icons),Act(Lang.L("Bu seti al","Usar este"),()=>{if(!Replace(b))return;b.Gear=x.Set.Select(k=>Guide.Items[k].Name.Tr+" A").ToArray();b.Way=c.Ways.IndexOf(x);SaveCoach();d.Close();Render(true);},true)),14,Paper,8));
  }
  v.Children.Add(W(Lang.L("Kalite A olarak yazılır. Kendi kaliteni yuvaya tıklayıp seçebilirsin.","A qualidade entra como A. Clique no espaço para informar a sua."),15,Sub));
  d=Dialog(Lang.L("Resmî wiki setleri","Conjuntos oficiais da wiki"),v,760);Open(d);
 }
 void FromRanks(SavedBuild b){
  var r=CoachRows(b.Champion);if(r==null||r.Rows.Count==0)throw new Exception(Lang.F("{0} için kayıtlı Top 15 profili yok.","Não há perfis do Top 15 salvos para {0}.",b.Champion));
  var v=V();Window d=null;
  foreach(var row in r.Rows.OrderBy(x=>x.Rank)){
   var x=row;v.Children.Add(Card(Cols("46 170 * a",W("#"+x.Rank,18,Deep,true),V(W(x.Player,16,Dark,true),W(Lang.F("Sv. {0}","Nv. {0}",x.Level),14,Soft)),Wrap(x.Gear.Select(g=>(UIElement)Icon(Guide.ByName(RankRow.Base(g)),30))),Act(Lang.L("Al","Usar"),()=>{if(!Replace(b))return;b.Gear=x.Gear.ToArray();b.Level=x.Level;b.Way=-1;SaveCoach();d.Close();Render(true);},true)),9,Paper,6));
  }
  d=Dialog(Lang.L("Top 15 kayıtları","Registros do Top 15"),v,820);Open(d);
 }
 // Eşya seçici: adaylar bu build ile uyumuna göre sıralanır.
 void PickItem(SavedBuild b,int slot){
  var c=Guide.Champ(b.Champion);var gear=Pieces(b.Gear);var now=gear[slot];int way=b.Way>=0?b.Way:Advisor.Ways(c,b.Focus,gear)[0].Index;
  var find=Field();find.FontSize=16;find.Height=40;
  var grade=Pick(Rules.Grades,now!=null&&now.Grade>=0?now.Grade:3);var refine=Pick(Enumerable.Range(0,11).Select(n=>"+"+n).ToArray(),now==null?0:now.Refine);
  var fams=Guide.FamilyKeys.ToArray();var family=Pick(new[]{Lang.L("Bütün aileler","Todas as famílias")}.Concat(fams.Select(Guide.Family)).ToArray(),0);
  foreach(var x in new[]{grade,refine,family}){x.Height=40;x.FontSize=16;x.FontWeight=FontWeights.Bold;}
  var list=V();Window d=null;Action<Item> take=i=>{b.Gear[slot]=i==null?null:i.Name.Tr+" "+Rules.Grades[Math.Max(0,grade.SelectedIndex)]+(refine.SelectedIndex>0?"+"+refine.SelectedIndex:"");b.Time=DateTime.Now;SaveCoach();d.Close();Render(true);};
  var ranked=Advisor.Ranked(c,way,b.Focus,gear,slot);
  Action fill=()=>{
   list.Children.Clear();var word=find.Text.Trim();var culture=System.Globalization.CultureInfo.GetCultureInfo(Lang.Pt?"pt-BR":"tr-TR").CompareInfo;
   var show=ranked.Where(p=>(word==""||culture.IndexOf(p.Key.ToString(),word,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0)&&(family.SelectedIndex<=0||p.Key.Families.Contains(fams[family.SelectedIndex-1]))).ToList();
   if(show.Count==0)list.Children.Add(W(Lang.L("Eşleşen eşya yok.","Nenhum item encontrado."),16,Ink,true));
   foreach(var p in show.Take(word==""?40:80)){
    var i=p.Key;bool same=now!=null&&now.Item==i;string tone=same?Deep:p.Value>.3?Good:p.Value<-.6?Bad:Soft;
    string note=now==null||now.Item==null?(p.Value>2?Lang.L("çok uyumlu","ótimo encaixe"):p.Value>1.2?Lang.L("uyumlu","bom encaixe"):Lang.L("zayıf uyum","encaixe fraco")):same?Lang.L("takılı","equipado"):p.Value>.7?Lang.L("belirgin artı","ganho claro"):p.Value>.3?Lang.L("artı","ganho"):p.Value>-.3?Lang.L("yakın","parecido"):Lang.L("eksi","perda");
    var stats=string.Join("  ·  ",Guide.StatOrder.Where(i.Stats.ContainsKey).Select(k=>Guide.Stat(k)+" "+Advisor.Show(k,Advisor.Value(new Piece{Item=i,Grade=Math.Max(0,grade.SelectedIndex),Refine=Math.Max(0,refine.SelectedIndex)},k,b.Level))));
    var but=Btn("",()=>take(i));but.Content=Cols("52 * 130",Icon(i,36),V(W(i.ToString(),16,Dark,true,2),W(stats,14,Soft)),W(note,15,tone,true));but.Background=B(Paper);but.BorderBrush=B(same?Deep:Line);but.HorizontalContentAlignment=HorizontalAlignment.Stretch;but.Padding=new Thickness(10,7,10,7);but.Margin=new Thickness(0,0,0,6);AutomationProperties.SetName(but,i.ToString());list.Children.Add(but);
   }
   if(word==""&&show.Count>40)list.Children.Add(W(Lang.F("İlk 40 aday gösteriliyor. Aramak için ad yaz ({0} eşya).","Mostrando 40 candidatos. Digite um nome para buscar ({0} itens).",show.Count),15,Sub));
  };
  find.TextChanged+=(s,e)=>fill();family.SelectionChanged+=(s,e)=>fill();grade.SelectionChanged+=(s,e)=>fill();refine.SelectionChanged+=(s,e)=>fill();
  var head=new Grid();foreach(var w in new[]{1.6,1.3,.7,.7})head.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});int at=0;
  foreach(var x in new[]{Named(Lang.L("Eşya ara","Buscar item"),find),Named(Lang.L("Aile","Família"),family),Named(Lang.L("Kalite","Qualidade"),grade),Named(Lang.L("Yükseltme","Refino"),refine)}){Grid.SetColumn(x,at++);head.Children.Add(x);}
  var acts=Wrap(new UIElement[]{});
  if(now!=null&&now.Item!=null){acts.Children.Add(Space(Act(Lang.L("Yalnız kaliteyi kaydet","Salvar só a qualidade"),()=>{var p=now;string name=p.Work?p.Item.Work.Tr:p.Item.Name.Tr;b.Gear[slot]=name+" "+Rules.Grades[grade.SelectedIndex]+(refine.SelectedIndex>0?"+"+refine.SelectedIndex:"");SaveCoach();d.Close();Render(true);},true)));acts.Children.Add(Space(Act(Lang.L("Yuvayı boşalt","Esvaziar espaço"),()=>take(null))));}
  var hint=W(Lang.L("Liste, bu build ile uyuma göre sıralı. Bu bir öneridir; oyunda ölçülmedi.","A lista segue o encaixe com esta build. É uma sugestão, não medida no jogo."),15,Sub,false,10);
  fill();d=Dialog(slot==6?Lang.L("Çizme seç","Escolher botas"):Lang.F("{0}. yuva için eşya seç","Escolher item para o espaço {0}",slot+1),V(head,acts,hint,list),820);d.Loaded+=(s,e)=>find.Focus();Open(d);
 }

 // ——— Ortak rapor kartları ———
 void Summary(Report r){
  string tone=r.Fit>=85?Good:r.Fit>=70?Deep:r.Fit>=55?Warn:Bad;
  var fit=V(W(Lang.L("Uyum puanı","Encaixe"),15,Soft,true),Row(W(Math.Round(r.Fit).ToString(),44,tone,true),W(" / 100",18,Soft,true)),LightBar(r.Fit,tone));
  var why=r.Main.Hits.Length>0?Lang.F("Resmî setten {0} eşya sende var","{0} itens do conjunto oficial com você",r.Main.Hits.Length):Lang.L("Resmî setten eşya yok, düğüm uyumuna göre seçildi","Sem itens do conjunto oficial; escolhido pelos nós");
  var type=V(W(Lang.L("Build türü","Tipo de build"),15,Soft,true),W(r.Type,21,Dark,true,6),Wrap(r.Families.Take(3).Select(f=>(UIElement)Chip(Guide.Family(f)))));
  var way=V(W(r.Forced?Lang.L("Seçtiğin yol","Caminho escolhido"):Lang.L("En uyumlu yetenek yolu","Caminho que mais combina"),15,Soft,true),W(r.Main.Way.Name.ToString(),21,Dark,true,4),W(why+".",15,Soft));
  var power=V(W(Lang.L("Ortalama kalite gücü","Força média de qualidade"),15,Soft,true),W(r.Power<=0?"—":Pct(r.Power),30,Dark,true,2),W(Lang.L("A+0 = %100, resmî çarpan","A+0 = 100%, multiplicador oficial"),14,Soft));
  var g=Cols("* 14 * 14 * 14 *",fit,Gap(),type,Gap(),way,Gap(),power);foreach(FrameworkElement k in g.Children)if(k is StackPanel)k.VerticalAlignment=VerticalAlignment.Top;
  page.Children.Add(Card(V(g,Gap(12),Advice())));
  var good=NoteList(Lang.L("Güçlü yönler","Pontos fortes"),r.Notes.Where(n=>n.Tone>0),Good,GoodBg);var bad=NoteList(Lang.L("Zayıf yönler","Pontos fracos"),r.Notes.Where(n=>n.Tone<0),Bad,BadBg);
  var two=Cols("* 12 *",good,Gap(),bad);good.VerticalAlignment=bad.VerticalAlignment=VerticalAlignment.Stretch;page.Children.Add(two);
 }
 static Border NoteList(string title,IEnumerable<Note> notes,string color,string bg){
  var v=V(Chip(title,color,bg,16),Gap(4));int n=0;
  foreach(var x in notes){v.Children.Add(W((color==Good?"✓  ":"!  ")+x.Title,16,color,true,2));v.Children.Add(W(x.Text,15,Dark,false,12));n++;}
  if(n==0)v.Children.Add(W(Lang.L("Belirgin bir madde yok.","Nada de destaque."),15,Soft));return Card(v);
 }
 static Border StatChip(StatLine s,bool delta){
  string text=Guide.Stat(s.Code)+" "+(delta&&s.Value>0?"+":"")+Advisor.Show(s.Code,s.Value);bool minus=delta&&s.Value<0;
  var c=Chip(text+(s.Used?"":Lang.L(" (işe yaramıyor)"," (sem uso)")),minus?Bad:s.Used?Good:Soft,minus?BadBg:s.Used?GoodBg:"#2A384F");c.ToolTip=s.Why;return c;
 }
 static string SizeText(int size){return size==2?Lang.L("Belirgin fark","Diferença clara"):size==1?Lang.L("Orta fark","Diferença média"):Lang.L("Yakın, tercih","Parecido, gosto");}
 Border SwapCard(Swap s,int n,string champion,Action use){
  var from=s.From;var arrow=W("→",30,Deep,true);arrow.HorizontalAlignment=HorizontalAlignment.Center;
  var names=Cols("56 * 50 56 *",Icon(from.Item,42),V(W(Lang.L("Şimdiki","Atual"),14,Soft,true),W(Advisor.Held(from),17,Dark,true)),arrow,Icon(s.To.Item,42),V(W(Lang.L("Daha iyi olabilir","Pode ser melhor"),14,Good,true),W(s.To.Item.ToString(),18,Good,true)));
  var why=V(W(Lang.L("Neden?","Por quê?"),16,Good,true,4));foreach(var x in s.Why.Take(6))why.Children.Add(W("•  "+x,15,Dark,false,4));
  var lose=V(W(Lang.L("Ne kaybedersin?","O que você perde?"),16,Bad,true,4));foreach(var x in s.Lose.Take(5))lose.Children.Add(W("•  "+x,15,Dark,false,4));if(s.Lose.Count==0&&s.Minus.Count==0)lose.Children.Add(W(Lang.L("Belirgin bir kayıp yok.","Nenhuma perda relevante."),15,Dark));
  if(s.Plus.Count>0)why.Children.Add(Wrap(s.Plus.Select(x=>(UIElement)StatChip(x,true))));if(s.Minus.Count>0)lose.Children.Add(Wrap(s.Minus.Select(x=>(UIElement)StatChip(x,true))));
  why.VerticalAlignment=lose.VerticalAlignment=VerticalAlignment.Top;
  var head=Cols("44 * a",Number(n,Good),names,use==null?(UIElement)Gap(1):Act(Lang.L("Build’de dene","Testar na build"),use,true));
  var foot=V(W("⚖  "+s.Even,15,Dark,true,4),W("⌖  "+s.Access+(s.Of>0?"   ·   "+Lang.F("Top 15 kaydında {0}/{1} oyuncu kullanıyor (puana girmez)","No Top 15 salvo, {0}/{1} jogadores usam (não entra na conta)",s.Users,s.Of):""),15,s.Open?Soft:Warn));
  return Card(V(head,Gap(10),Wrap(new UIElement[]{Chip(SizeText(s.Size),s.Size==2?Good:Deep,s.Size==2?GoodBg:DeepBg),Chip(Lang.L("Doğrulanmadı, öneri","Não verificado, sugestão"),Warn,WarnBg)}),Cols("* 16 *",why,Gap(),lose),Gap(6),foot));
 }
 void PieceCards(Report r,string champion,Action<Swap> use){
  foreach(var q in r.Pieces){
   var p=q;var i=p.Piece.Item;bool open=openPiece.Contains(p.Slot);
   if(i==null){page.Children.Add(Card(V(W(p.Piece.Raw,17,Dark,true,4),W(p.Notes[0].Text,15,Soft)),14,Paper,8));continue;}
   string verdict=p.Verdict==2?Lang.L("Setin direği","Peça central"):p.Verdict==1?Lang.L("Uyumlu","Combina"):Lang.L("Zayıf halka","Elo fraco");
   var chips=Wrap(p.Stats.Select(s=>(UIElement)StatChip(s,false)));
   var toggle=Btn("",()=>{if(!openPiece.Remove(p.Slot))openPiece.Add(p.Slot);Render(true);});
   toggle.Content=Cols("60 * a 40",Icon(i,44),V(W((p.Piece.Work?i.Work+" ("+i+")":i.ToString())+"  "+p.Piece.Quality,18,Dark,true,4),chips),Chip(verdict,p.Verdict==2?Good:p.Verdict==1?Deep:Bad,p.Verdict==2?GoodBg:p.Verdict==1?DeepBg:BadBg,15),W(open?"▲":"▼",16,Deep,true));
   toggle.Background=B(Paper);toggle.BorderBrush=B(Paper);toggle.Padding=new Thickness(4);toggle.HorizontalContentAlignment=HorizontalAlignment.Stretch;AutomationProperties.SetName(toggle,i.ToString());
   var body=V(toggle);
   var work=p.Notes.Where(n=>n.Tone!=0||n.Text!="").ToList();
   if(!open){var w=p.Notes.FirstOrDefault(n=>n.Tone<0)??p.Notes.FirstOrDefault(n=>n.Title.Contains(champion));if(w!=null)body.Children.Add(Indent(W(w.Text,15,w.Tone<0?Bad:Soft)));}
   else{
    foreach(var n in work)body.Children.Add(Indent(V(W(n.Title,16,n.Tone>0?Good:n.Tone<0?Bad:Deep,true,2),W(n.Text,15,Dark,false,10))));
    var used=p.Stats.Where(s=>s.Why!="").Select(s=>Guide.Stat(s.Code)+": "+s.Why).ToArray();if(used.Length>0)body.Children.Add(Indent(V(W(Lang.L("Nitelikler ne işe yarıyor?","Para que servem os atributos?"),16,Deep,true,2),W(string.Join("\n",used),15,Dark,false,10))));
    if(p.Swaps.Count>0){
     body.Children.Add(Indent(W(Lang.L("Bu yuva için alternatifler","Alternativas para este espaço"),17,Dark,true,6)));
     foreach(var s in p.Swaps){
      var x=s;var info=V(W(x.To.Item+"   ·   "+SizeText(x.Size),17,x.Size>0?Good:Deep,true,3),Wrap(x.Plus.Concat(x.Minus).Select(k=>(UIElement)StatChip(k,true))));
      foreach(var t in x.Why.Take(4))info.Children.Add(W("+  "+t,15,Dark,false,3));foreach(var t in x.Lose.Take(3))info.Children.Add(W("−  "+t,15,Bad,false,3));
      info.Children.Add(W(x.Even+" "+x.Access+".",15,Soft));
      body.Children.Add(Indent(Card(Cols("60 * a",Top(Icon(x.To.Item,42)),info,use==null?(UIElement)Gap(1):Top(Act(Lang.L("Dene","Testar"),()=>use(x),true))),12,"#142032",8)));
     }
    }else body.Children.Add(Indent(W(Lang.L("Bu yuva için daha uyumlu bir aday çıkmadı.","Nenhum candidato combina mais neste espaço."),15,Good,true)));
   }
   page.Children.Add(Card(body,12,Paper,8,p.Verdict==0?"#7C464B":Line));
  }
 }
 static FrameworkElement Top(FrameworkElement x){x.VerticalAlignment=VerticalAlignment.Top;return x;}
 static FrameworkElement Indent(FrameworkElement x){x.Margin=new Thickness(x.Margin.Left+64,x.Margin.Top+4,x.Margin.Right+8,x.Margin.Bottom);return x;}
 void TreeShort(Report r){
  var plan=r.Route;var now=plan.Steps.Where(s=>s.Now).ToList();var v=V();
  foreach(var g in now.GroupBy(s=>s.Node.Id)){var s=g.Last();v.Children.Add(StepLine(s,g.First().From,g.Sum(x=>x.Cost)));}
  if(now.Count==0)v.Children.Add(W(Lang.L("Bu seviyede ilk düğüm için puan yetmiyor.","Neste nível ainda faltam pontos para o primeiro nó."),15,Soft));
  page.Children.Add(Head(Lang.F("Yetenek ağacı önerisi: {0}","Sugestão de árvore: {0}",r.Main.Way.Name),Lang.F("Sv. {0} için {1} puan. Gerçek dağılımın bilinmiyor, bu bir öneridir.","{1} pontos no Nv. {0}. Sua distribuição real é desconhecida; isto é uma sugestão.",r.Level,plan.Points)));
  page.Children.Add(Card(V(v,Gap(6),Act(Lang.L("Bütün rotayı ve nedenlerini aç","Abrir a rota completa com os motivos"),()=>{treeFrom=-1;coachTab=2;Render();},true))));
 }
 static UIElement StepLine(Step s,int from,int cost){
  var line=Cols("120 * 110 130",Chip(Advisor.Kind(s.Node),s.Node.Row==9?Warn:s.Node.Row==5?Good:Deep,s.Node.Row==9?WarnBg:s.Node.Row==5?GoodBg:DeepBg),W(s.Node.Name.ToString(),17,Dark,true),W(s.To+" / "+s.Node.Max,17,Dark,true),W(Lang.F("{0} puan","{0} pontos",cost),16,Soft,true));line.Margin=new Thickness(0,0,0,4);return line;
 }
 // Kayıtlı oyuncunun yolu: İlk 15'teki tahminle aynı hesap.
 static int Lead(Champ c,int focus,Piece[] gear){return Advisor.Lead(Advisor.Guess(c,gear),Advisor.Ways(c,focus,gear));}
 void Versus15(Report r,Reading rows){
  page.Children.Add(Head(Lang.L("Gerçek Top 15 kayıtlarıyla karşılaştır","Compare com o Top 15 real"),Lang.L("En çok ortak eşyası olan üç oyuncu. Popülerlik uyum puanına girmez.","Os três jogadores com mais itens em comum. Popularidade não entra na pontuação.")));
  if(rows==null||rows.Rows.Count==0){page.Children.Add(Card(W(Lang.F("{0} için kayıtlı Top 15 profili yok. İlk 15 sekmesinden okutunca burada görünür.","Não há perfis do Top 15 salvos para {0}. Eles aparecem aqui depois da leitura na aba Top 15.",r.C.Name),16,Soft)));return;}
  Func<RankRow,Item[]> items=x=>x.Gear.Select(g=>Guide.ByName(RankRow.Base(g))).Where(i=>i!=null).ToArray();var have=new HashSet<string>(r.Gear.Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item.Key));
  foreach(var row in rows.Rows.OrderByDescending(x=>items(x).Count(i=>have.Contains(i.Key))).ThenBy(x=>x.Rank).Take(3)){
   var x=row;var theirs=items(x);var gear=Pieces(x.Gear);double fit=Advisor.Fit(r.C,Lead(r.C,r.Focus,gear),r.Focus,gear);int shared=theirs.Count(i=>have.Contains(i.Key));
   var icons=Wrap(theirs.Select(i=>{var k=(Border)Icon(i,34);k.BorderThickness=new Thickness(2);k.BorderBrush=B(have.Contains(i.Key)?MintFill:"#45587A");return (UIElement)Space(k);}));
   var other=theirs.Where(i=>!have.Contains(i.Key)).Select(i=>i.ToString()).ToArray();
   page.Children.Add(Card(Cols("52 200 * 190 a",W("#"+x.Rank,20,Deep,true),V(W(x.Player,17,Dark,true),W(Lang.F("Sv. {0}","Nv. {0}",x.Level)+"   ·   "+Advisor.TypeOf(r.C,gear),15,Soft)),V(icons,W(other.Length==0?Lang.L("Bütün eşyaları sende de var.","Você tem todos os itens."):Lang.F("Sende olmayan: {0}","Você não tem: {0}",string.Join(", ",other)),14,Soft)),V(W(Lang.F("{0} / 7 ortak","{0} / 7 em comum",shared),17,shared>=3?Good:Soft,true,3),W(Lang.F("Uyum {0} (sen {1})","Encaixe {0} (você {1})",Math.Round(fit),Math.Round(r.Fit)),15,Dark,true)),Act(Lang.L("İncele","Analisar"),()=>{rankChamp=r.C.Name;openPlayer=x.Player;coachTab=1;Render();})),14,Paper,8));
  }
 }

 // ——— Top 15 analizi ———
 void RankView(){
  if(Guide.Champ(rankChamp)==null)rankChamp=Mine().Champion;
  var c=Guide.Champ(rankChamp);var data=CoachRows(rankChamp);
  var hero=Heroes(rankChamp,n=>{rankChamp=n;openPlayer="";openPiece.Clear();Render(true);});
  var focus=Pick(Advisor.Focuses,rankFocus);focus.Height=40;focus.FontSize=16;focus.FontWeight=FontWeights.Bold;focus.SelectionChanged+=(s,e)=>{rankFocus=focus.SelectedIndex;Render(true);};
  var have=Guide.Champs.Where(x=>{var r=CoachRows(x.Name);return r!=null&&r.Rows.Count>0;}).Select(x=>x.Name).ToArray();
  page.Children.Add(Box(Cols("230 200 *",Named(Lang.L("Şampiyon","Campeão"),hero),Named(Lang.L("Öncelik","Prioridade"),focus),W(have.Length==0?Lang.L("Henüz kayıtlı profil yok.","Ainda não há perfis salvos."):Lang.F("Kaydı olan şampiyonlar: {0}","Campeões com registros: {0}",string.Join(", ",have)),15,Sub,true)),16));
  if(data==null||data.Rows.Count==0){page.Children.Add(Card(V(W(Lang.F("{0} için kayıtlı Top 15 profili yok","Não há perfis do Top 15 para {0}",rankChamp),20,Dark,true,6),W(Lang.L("İlk 15 sekmesinden profilleri okutunca analiz burada kendiliğinden çıkar. Olmayan kayıt için tahmin üretilmez.","Leia os perfis na aba Top 15 e a análise aparece aqui. Nada é estimado para registros que não existem."),16,Soft))));return;}
  var rows=data.Rows.OrderBy(r=>r.Rank).ToList();
  var view=rows.Select(r=>{var g=Pieces(r.Gear);var guess=Advisor.Guess(c,g);int lead=Advisor.Lead(guess,Advisor.Ways(c,rankFocus,g));return new{Row=r,Gear=g,Guess=guess,Lead=lead,Fit=Advisor.Fit(c,lead,rankFocus,g),Type=Advisor.TypeOf(c,g)};}).ToList();
  var types=V(W(Lang.L("Ortak build türleri","Tipos de build em comum"),20,Dark,true,8));
  foreach(var g in view.GroupBy(x=>x.Type).OrderByDescending(g=>g.Count()).ThenByDescending(g=>g.Average(x=>x.Fit))){
   var core=g.SelectMany(x=>x.Gear.Take(6).Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item)).GroupBy(i=>i.Key).Where(k=>g.Count()==1||k.Count()>1).OrderByDescending(k=>k.Count()).ThenBy(k=>k.Key,StringComparer.Ordinal).Take(6).Select(k=>k.First()).ToArray();
   var way=g.GroupBy(x=>x.Guess.Title).OrderByDescending(k=>k.Count()).First();
   var line=Cols("210 90 * 260",V(W(g.Key,17,Dark,true),W(string.Join(" ",g.Select(x=>"#"+x.Row.Rank)),14,Soft)),W(g.Count()+" / "+rows.Count,18,Deep,true),core.Length==0?W(Lang.L("Aynı eşyayı paylaşmıyorlar","Não têm itens em comum"),14,Soft):(UIElement)Wrap(core.Select(i=>(UIElement)Space(Icon(i,30)))),V(W(Lang.F("Ortalama uyum {0}","Encaixe médio {0}",Math.Round(g.Average(x=>x.Fit))),15,Good,true,2),W(Lang.F("Ağaç eğilimi: {0} ({1}/{2})","Tendência de árvore: {0} ({1}/{2})",way.Key,way.Count(),g.Count()),14,Soft)));line.Margin=new Thickness(0,0,0,10);types.Children.Add(line);
  }
  types.Children.Add(W(Lang.L("Tür, eşyaların resmî ailelerinden çıkarılır. Simgeler o türde en çok ortak olan eşyalardır.","O tipo vem das famílias oficiais dos itens. Os ícones são os itens mais comuns do grupo."),14,Soft));
  page.Children.Add(Card(types));page.Children.Add(Card(Advice(),12));
  page.Children.Add(Head(Lang.L("Oyuncuların build’leri","Builds dos jogadores"),Lang.L("İncele’ye bas: 7 eşyanın her biri, güçlü ve zayıf yönler, yetenek önerisi açılır.","Clique em Analisar: cada um dos 7 itens, pontos fortes e fracos e sugestão de árvore.")));
  foreach(var q in view){
   var x=q;bool open=openPlayer==x.Row.Player;string tone=x.Fit>=85?Good:x.Fit>=70?Deep:x.Fit>=55?Warn:Bad;
   var who=V(W(x.Row.Player,17,Dark,true,2),W(Lang.F("Sv. {0}   ·   {1} Güç","Nv. {0}   ·   {1} Poder",x.Row.Level,N(x.Row.Power)),14,Soft));
   var kind=V(W(x.Type,16,Dark,true,2),W(x.Guess.Title,14.5,Soft));var fit=V(W(Lang.F("Uyum {0}","Encaixe {0}",Math.Round(x.Fit)),16,tone,true,4),LightBar(x.Fit,tone,9));fit.Margin=new Thickness(0,0,12,0);kind.Margin=new Thickness(0,0,8,0);
   page.Children.Add(Card(Cols("50 168 190 * 120 a",W("#"+x.Row.Rank,20,Deep,true),who,kind,Wrap(x.Gear.Select(p=>(UIElement)Space(Icon(p==null?null:p.Item,30)))),fit,Act(open?Lang.L("Kapat","Fechar"):Lang.L("İncele","Analisar"),()=>{openPlayer=open?"":x.Row.Player;openPiece.Clear();Render(true);},!open)),12,open?"#223453":Paper,8,open?"#5D86DA":Line));
   if(!open)continue;
   var report=Advisor.Analyze(c,x.Gear,x.Row.Level,rankFocus,x.Lead,rows,2);
   Summary(report);
   if(x.Gear.Any(p=>p!=null&&p.Item!=null&&(p.Grade<0||!p.Plus)))page.Children.Add(Card(W(Lang.L("Bazı eşyaların kalitesi veya yükseltmesi kayıtta okunamamış. Okunamayan kalite A, okunamayan yükseltme +0 sayıldı.","Alguns itens não têm qualidade ou refino legível no registro. Qualidade ausente conta como A e refino ausente como +0."),15,Warn,true),12,WarnBg));
   PieceCards(report,c.Name,null);
   page.Children.Add(Card(Wrap(new UIElement[]{Space(Act(Lang.L("Bu build için yetenek rotası","Rota de talentos desta build"),()=>{treeFrom=x.Row.Rank;treeWay=-1;coachTab=2;Render();},true)),Space(Act(Lang.L("Kendi build’lerime kopyala","Copiar para minhas builds"),()=>{mine=Fresh(c.Name);string name=c.Name+" · "+x.Row.Player;if(!coach.Builds.Any(b=>b.Name==name))mine.Name=name;mine.Level=x.Row.Level;mine.Gear=x.Row.Gear.ToArray();mine.Focus=rankFocus;coach.Builds.Add(mine);SaveCoach();coachTab=0;Render();}))}),14));
  }
 }

 // ——— Yetenek ağacı ———
 void TreeView(){
  Champ c;Piece[] gear;int level,focus,way;string source;var b=Mine();
  var data=treeFrom>0?CoachRows(rankChamp):null;var row=data==null?null:data.Rows.FirstOrDefault(r=>r.Rank==treeFrom);
  if(row!=null){c=Guide.Champ(rankChamp);gear=Pieces(row.Gear);level=row.Level;focus=rankFocus;way=-1;source="#"+row.Rank+" "+row.Player;}
  else{treeFrom=-1;c=Guide.Champ(b.Champion);gear=Pieces(b.Gear);level=b.Level;focus=b.Focus;way=b.Way;source=b.Name;}
  if(!HasTree(c)){page.Children.Add(NoTree(c==null?rankChamp:c.Name));return;}
  var ways=Advisor.Ways(c,focus,gear);var guess=Advisor.Guess(c,gear);int lead=row==null?ways[0].Index:Advisor.Lead(guess,ways);if(row!=null&&treeWay>=0)way=treeWay;if(way<0)way=lead;var plan=Advisor.Route(c,focus,gear,level,ways,way);
  var bar=V(Cols("* a",V(W(Lang.F("{0} için yetenek rotası","Rota de talentos de {0}",c.Name),23,Ink,true,3),W(Lang.F("Kaynak: {0}   ·   Sv. {1}   ·   {2} puan   ·   Öncelik: {3}","Base: {0}   ·   Nv. {1}   ·   {2} pontos   ·   Prioridade: {3}",source,level,plan.Points,Advisor.Focuses[focus]),16,Sub,true)),treeFrom>0?(UIElement)Act(Lang.L("Kendi build’ime dön","Voltar à minha build"),()=>{treeFrom=-1;Render();}):Gap(1)));
  page.Children.Add(Box(bar,16));
  if(gear.All(p=>p==null))page.Children.Add(Card(W(Lang.L("Build’inde eşya yok. Rota yalnız şampiyonun genel yapısına göre çıkarıldı.","Sua build está vazia. A rota usa só o perfil geral do campeão."),16,Warn,true),14,WarnBg));
  page.Children.Add(Card(Wrap(new UIElement[]{Chip(Lang.L("ÖNERİ","SUGESTÃO"),Warn,WarnBg,15),W(Lang.L("Oyun, puan dağılımını göstermez; gerçek dağılım bilinmiyor. Rota eşyalara, resmî düğüm metinlerine ve kapı kurallarına göre kurulur.","O jogo não mostra a distribuição de pontos; a real é desconhecida. A rota usa os itens, os textos oficiais e as regras de fileiras."),15,Soft)}),12));
  var pick=new UniformGrid{Rows=1};var choices=new Action[3];
  for(int k=0;k<3;k++){
   var w=ways.First(x=>x.Index==k);int j=k;bool on=k==way;
   var body=V(W(w.Way.Name.ToString(),18,Dark,true,2),W(w.Way.Style.ToString(),14.5,Soft,false,8),W(Lang.F("Yol uyumu {0}","Encaixe do caminho {0}",Math.Round(w.Score)),16,on?Good:Deep,true,4),LightBar(w.Score,on?Good:Deep),Gap(6),W(w.Hits.Length==0?Lang.L("Resmî setinden eşya yok","Nenhum item do conjunto oficial"):Lang.F("Resmî setten: {0}","Do conjunto oficial: {0}",string.Join(", ",w.Hits)),14,Soft));
   Action choose=()=>{if(treeFrom<0){b.Way=b.Way==j?-1:j;SaveCoach();}else treeWay=j==lead?-1:j;Render(true);};choices[j]=choose;var but=Btn("",choose);but.Content=body;but.Background=B(on?"#1C3A37":Paper);but.BorderBrush=B(on?MintFill:Line);but.HorizontalContentAlignment=HorizontalAlignment.Stretch;but.VerticalContentAlignment=VerticalAlignment.Top;but.VerticalAlignment=VerticalAlignment.Stretch;but.Padding=new Thickness(15,13,15,13);but.Margin=new Thickness(0,0,k==2?0:10,0);AutomationProperties.SetName(but,w.Way.Name.ToString());pick.Children.Add(but);
  }
  page.Children.Add(pick);page.Children.Add(Gap(12));
  page.Children.Add(TreeBoard(c,plan,gear,row==null?WayCard(guess,plan):GuessCard(guess),w=>choices[w]()));
  if(plan.Close&&row==null)page.Children.Add(Card(W(Lang.F("İlk iki yol birbirine çok yakın: {0} ve {1}. Karar oyun tarzına kalmış.","Os dois primeiros caminhos estão muito próximos: {0} e {1}. Fica a seu gosto.",ways[0].Way.Name,ways[1].Way.Name),16,Warn,true),14,WarnBg));
  // QWER
  var skills=new UniformGrid{Rows=1};
  foreach(char ch in "QWER"){
   var s=c.Skills.First(x=>x.Slot==ch);int rank=Guide.Rank(c,ch,level);var all=Guide.RankLevels(c,ch);int next=all.FirstOrDefault(l=>l>level);
   skills.Children.Add(new Border{Margin=new Thickness(0,0,ch=='R'?0:10,0),Child=Card(V(Row(Chip(ch.ToString(),Deep,DeepBg,17),W(s.Name.ToString(),16,Dark,true)),W(rank==0?Lang.F("Sv. {0}’te açılır","Abre no Nv. {0}",all[0]):Lang.F("Şimdi {0}. rank","Ranque {0} agora",rank),16,rank==0?Bad:Good,true,3),W(next==0?Lang.L("Son rank","Ranque máximo"):Lang.F("Sıradaki: Sv. {0}","Próximo: Nv. {0}",next),15,Soft),W(Lang.L("Seviyeler: ","Níveis: ")+string.Join(", ",all),14,Soft)),13)});
  }
  page.Children.Add(Head(Lang.L("Q, W, E ve R ne zaman güçlenir?","Quando Q, W, E e R sobem?"),Lang.L("Bunlar puan istemez, şampiyon seviyesiyle kendiliğinden açılır.","Não custam pontos: abrem sozinhos com o nível do campeão.")));page.Children.Add(skills);
  int n=1;var now=plan.Steps.Where(s=>s.Now).ToList();
  page.Children.Add(Head(Lang.F("Şimdi: {0} puanın {1} tanesi dağıtıldı","Agora: {1} de {0} pontos distribuídos",plan.Points,plan.Used),Lang.L("Sırayla al. Üst sıralar, aynı yolun alt sıralarına harcanan puanla açılır.","Siga a ordem. As fileiras de cima abrem com pontos gastos nas de baixo do mesmo caminho.")));
  foreach(var s in now)page.Children.Add(StepCard(s,n++,plan));
  var later=plan.Steps.Where(s=>!s.Now&&!s.Side).ToList();var side=plan.Steps.Where(s=>!s.Now&&s.Side).ToList();
  if(later.Count>0){page.Children.Add(Head(Lang.L("Sonra: seviye atladıkça","Depois: conforme sobe de nível"),null));foreach(var s in later)page.Children.Add(StepCard(s,n++,plan));}
  if(side.Count>0){
   page.Children.Add(Head(Lang.F("Ana yol bitince: {0}","Depois do caminho principal: {0}",plan.Side.Way.Name),Lang.L("Kök ve bir yolun tamamı 310 puandır. Kalan puanlar ikinci yola gider.","A raiz e um caminho completo custam 310. O resto vai para o segundo caminho.")));
   if(lateSteps)foreach(var s in side)page.Children.Add(StepCard(s,n++,plan));
   page.Children.Add(Card(Act(lateSteps?Lang.L("İkinci yolu gizle","Ocultar segundo caminho"):Lang.F("İkinci yolun {0} adımını göster","Mostrar {0} passos do segundo caminho",side.Count),()=>{lateSteps=!lateSteps;Render(true);}),12));
  }
  var combo=V();foreach(var x in plan.Combos)combo.Children.Add(V(W((x.Now?"✓  ":"")+x.Combo.Name+"   ·   "+(x.Now?Lang.L("şimdi etkin","ativo agora"):Lang.F("Sv. {0}","Nv. {0}",x.Level)),16,x.Now?Good:Deep,true,2),W(x.Names+". "+x.Combo.Text,15,Dark,false,10)));
  foreach(var x in plan.Detours)combo.Children.Add(V(W(Lang.L("Küçük sapma seçeneği","Pequeno desvio opcional"),16,Warn,true,2),W(x,15,Dark,false,10)));
  if(combo.Children.Count>0){page.Children.Add(Head(Lang.L("Ücretsiz kombolar","Combos grátis"),Lang.L("İki düğüm de son rütbeye gelince kendiliğinden açılır.","Ativam sozinhos quando os dois nós chegam ao ranque máximo.")));page.Children.Add(Card(combo));}
 }
 static Border StepCard(Step s,int n,RoutePlan plan){
  var t=s.Node;string color=t.Row==9?Warn:t.Row==5?Good:Deep;
  var body=V(Wrap(new UIElement[]{Space(W(t.Name.ToString(),18,Dark,true)),Chip(Advisor.Kind(t)+(t.Slot=='P'?"":" · "+t.Slot),color,t.Row==9?WarnBg:t.Row==5?GoodBg:DeepBg)}),W(t.Text.ToString(),15,Dark,false,5),W(Lang.L("Neden: ","Motivo: ")+s.Why,15,Good,true));
  if(t.Feat!=null&&s.From==0)body.Children.Add(W(Lang.L("Önce avda şart: ","Façanha antes: ")+t.Feat,15,Warn,true));
  if(s.Other!=null)body.Children.Add(W(Lang.F("Seçilince kapanır: {0}","Ao escolher, fecha: {0}",s.Other),14.5,Soft));
  var right=V(W(s.From+" → "+s.To+" / "+t.Max,18,Dark,true,2),W(Lang.F("{0} puan","{0} pontos",s.Cost),15,Soft,true),W(Lang.F("Toplam {0}","Total {0}",s.Sum),15,Soft,true),W(Lang.F("Sv. {0}","Nv. {0}",s.Level),16,s.Now?Good:Deep,true));right.VerticalAlignment=VerticalAlignment.Top;
  return Card(Cols("48 * 16 120",Number(n,s.Now?Good:"#8C9FBD"),body,Gap(),right),13,s.Now?Paper:"#151F30",7,s.Now?"#3D7566":Line);
 }

 // ——— Bilgi bankası ———
 void BankView(){
  if(Guide.Champ(rankChamp)==null)rankChamp=Mine().Champion;var c=Guide.Champ(rankChamp);
  var hero=Heroes(rankChamp,n=>{rankChamp=n;openPlayer="";Render(true);});
  var mode=Segments(new[]{Lang.L("Şampiyon ve ağaç","Campeão e árvore"),Lang.L("Eşyalar","Itens"),Lang.L("Eksik ve çelişen bilgiler","Dados ausentes")},bankMode,k=>{bankMode=k;Render(true);});
  page.Children.Add(Box(V(Cols("230 *",Named(Lang.L("Şampiyon","Campeão"),hero),Named(Lang.L("Bölüm","Seção"),mode)),W(Lang.F("Bütün metinler resmî wikiden alındı. {0} sayfa, okunma tarihi {1}.","Todos os textos vêm da wiki oficial. {0} páginas, lidas em {1}.",Guide.Pages,Guide.ReadDate),15,Sub,true)),16));
  if(bankMode==0){
   var top=V(W(c.Name,25,Dark,true,2),Wrap(new UIElement[]{Chip(c.Role.ToString()),Chip(c.Range.ToString()),Chip(c.Resource.ToString())}.Concat(c.Families.Select(f=>(UIElement)Chip(Guide.Family(f),Good,GoodBg)))),W(c.About.ToString(),16,Dark,false,8));
   foreach(var x in c.Hunt.ToString().Split('|'))top.Children.Add(W("•  "+x,15,Soft,false,3));top.Children.Add(LinkLight("https://wiki.legendsidle.lol/"+(Lang.Pt?"":"tr/")+"campeoes/"+c.Key));page.Children.Add(Card(top));
   foreach(var s in c.Skills){
    string levels=s.Slot=='P'?Lang.L("Pasif","Passiva"):Lang.L("Rank seviyeleri: ","Níveis de ranque: ")+string.Join(", ",Guide.RankLevels(c,s.Slot));
    page.Children.Add(Card(V(Row(Chip(s.Slot=='P'?Lang.L("Pasif","Passiva"):s.Slot.ToString(),Deep,DeepBg,17),W(s.Name.ToString(),19,Dark,true)),W(s.Text.ToString(),16,Dark,false,6),W(s.Facts.ToString().Replace("|","\n"),15,Soft,false,4),W(levels,15,Deep,true)),15,Paper,8));
   }
   foreach(var w in Enumerable.Range(-1,4)){
    var list=V(W(w<0?Lang.L("Kök","Raiz"):c.Ways[w].Name.ToString(),21,Dark,true,2));if(w>=0){list.Children.Add(W(c.Ways[w].Style.ToString(),15,Soft,false,6));list.Children.Add(Wrap(c.Ways[w].Set.Select(k=>(UIElement)Space(Icon(Guide.Items[k],32)))));}
    foreach(var n in c.Nodes.Where(n=>n.Way==w)){
     var line=Cols("150 * 130",Top(V(Chip(Advisor.Kind(n)+(n.Slot=='P'?"":" · "+n.Slot)),W(Lang.F("{0}. sıra","Fileira {0}",n.Row),14,Soft))),V(W(n.Name.ToString(),16,Dark,true,2),W(n.Text.ToString(),15,Dark),W(n.Feat==null?"":Lang.L("Şart: ","Façanha: ")+n.Feat,14.5,Warn,true),W(n.Shine.Length==0?"":Lang.L("Eşya bağı: ","Itens ligados: ")+string.Join(", ",n.Shine.Where(Guide.Items.ContainsKey).Select(k=>Guide.Items[k].ToString())),14.5,Good,true)),Top(V(W(n.Row==9?"40 + 60":n.Max+" × "+n.Cost/n.Max,16,Dark,true),W(Lang.F("{0} puan","{0} pontos",n.Cost),14,Soft),W(n.Gate==0?"":Lang.F("Kapı {0}","Exige {0}",n.Gate),14,Deep,true))));
     foreach(var t in ((StackPanel)line.Children[1]).Children.OfType<TextBlock>().Where(t=>t.Text=="").ToArray())t.Visibility=Visibility.Collapsed;line.Margin=new Thickness(0,8,0,8);list.Children.Add(line);
    }
    page.Children.Add(Card(list));
   }
   var combos=V(W(Lang.L("Kombolar","Combos"),21,Dark,true,6));foreach(var x in c.Combos)combos.Children.Add(V(W(x.Name+"   ·   "+string.Join(" + ",x.Ids.Select(id=>c.Node(id).Name.ToString())),16,Deep,true,2),W(x.Text.ToString(),15,Dark,false,9)));page.Children.Add(Card(combos));
  }else if(bankMode==1){
   var all=Guide.Items.Values.Where(i=>i.Legend||i.Class=="boots"||i.Class=="epic"||i.Class=="basic").OrderBy(i=>i.Legend?0:i.Class=="boots"?1:i.Class=="epic"?2:3).ThenBy(i=>i.ToString(),StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo(Lang.Pt?"pt-BR":"tr-TR"),true)).ToList();
   var find=Field(bankFind);find.FontSize=16;find.Height=40;var tiles=new WrapPanel();var detail=V();
   Action<Item> show=i=>{detail.Children.Clear();detail.Children.Add(ItemPage(i,c));};
   Action fill=()=>{
    bankFind=find.Text;tiles.Children.Clear();var culture=System.Globalization.CultureInfo.GetCultureInfo(Lang.Pt?"pt-BR":"tr-TR").CompareInfo;
    foreach(var x in all.Where(i=>bankFind.Trim()==""?i.Legend||i.Boots:culture.IndexOf(i.ToString(),bankFind.Trim(),System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0)){
     var i=x;var but=Btn("",()=>{bankItem=i.Key;show(i);scroller.ScrollToVerticalOffset(0);});but.Content=Icon(i,34);but.ToolTip=i.ToString();but.Padding=new Thickness(1);but.Background=B(Paper);but.BorderBrush=B(Line);but.Margin=new Thickness(0,0,5,5);AutomationProperties.SetName(but,i.ToString());tiles.Children.Add(but);
    }
   };
   find.TextChanged+=(s,e)=>fill();fill();
   Item first;if(!Guide.Items.TryGetValue(bankItem,out first))first=Guide.Items["capuz-da-morte-de-rabadon"];show(first);
   page.Children.Add(detail);page.Children.Add(Box(V(Named(Lang.L("Eşya ara (epik ve temel eşyalar da bulunur)","Buscar item (inclui épicos e básicos)"),find),tiles),16));
  }else foreach(var n in Gaps())page.Children.Add(Card(V(W(n.Title,18,n.Tone<0?Bad:Deep,true,4),W(n.Text,16,Dark)),15,Paper,8));
 }
 static TextBox LinkLight(string url){var l=Link(url);l.Margin=new Thickness(0,8,0,0);l.FontSize=15;l.FontWeight=FontWeights.SemiBold;return l;}
 Border ItemPage(Item i,Champ c){
  var v=V(Cols("70 *",Icon(i,54),V(W(i.ToString(),24,Dark,true,2),W(ClassName(i)+"   ·   "+Lang.F("Kademe {0}","Faixa {0}",i.Tier)+"   ·   "+(i.Zones==0?Lang.L("Canavarlardan düşmez","Não cai de monstros"):Lang.F("{0} bölgede düşer","Cai em {0} zonas",i.Zones)),15,Soft,true))),Gap(8),Wrap(i.Families.Select(f=>(UIElement)Chip(Guide.Family(f),Good,GoodBg))));
  if(i.Stats.Count>0){
   var table=new Grid();for(int k=0;k<8;k++)table.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(k==0?2.2:1,GridUnitType.Star)});int r=0;
   Action<string[],bool> add=(cells,head)=>{table.RowDefinitions.Add(new RowDefinition());for(int k=0;k<cells.Length;k++){var t=W(cells[k],15,head?Deep:Dark,head||k==0);t.Margin=new Thickness(0,3,0,3);Grid.SetRow(t,r);Grid.SetColumn(t,k);table.Children.Add(t);}r++;};
   add(new[]{Lang.F("Nitelik (Sv. {0})","Atributo (Nv. {0})",i.Tier)}.Concat(Rules.Grades).ToArray(),true);
   foreach(var code in Guide.StatOrder.Where(i.Stats.ContainsKey))add(new[]{Guide.Stat(code)}.Concat(Enumerable.Range(0,7).Select(g=>Advisor.Show(code,Advisor.Value(new Piece{Item=i,Grade=g},code,i.Tier)))).ToArray(),false);
   v.Children.Add(table);v.Children.Add(Gap(8));
  }
  foreach(var p in i.Passives)v.Children.Add(V(W(p.Name.ToString(),17,Deep,true,2),W(p.Text.ToString(),16,Dark,false,9)));
  if(i.Passives.Count>0){bool dead;v.Children.Add(V(W(Lang.F("{0} ile nasıl çalışır?","Como funciona com {0}?",c.Name),17,Good,true,2),W(Advisor.TriggerText(c,i,0,out dead),16,Dark,false,9)));}
  foreach(var x in i.Clashes)v.Children.Add(W(Advisor.ClashText(i,Guide.Items[x.Others[0]])+(x.Others.Length>1?Lang.F(" (aynı kural: {0})"," (mesma regra: {0})",string.Join(", ",x.Others.Skip(1).Select(k=>Guide.Items[k].ToString()))):"")+".",15,Bad,true,6));
  if(i.Work!=null)v.Children.Add(V(W(Lang.F("Ornn şaheseri: {0}","Obra-prima de Ornn: {0}",i.Work),17,Warn,true,2),W(i.WorkText.ToString(),16,Dark,false,6)));
  v.Children.Add(LinkLight("https://wiki.legendsidle.lol/"+(Lang.Pt?"":"tr/")+"itens/"+i.Key));return Card(v);
 }
 static string ClassName(Item i){return i.Legend?Lang.L("Efsanevi","Lendário"):i.Class=="boots"?Lang.L("Çizme","Botas"):i.Class=="epic"?Lang.L("Epik","Épico"):Lang.L("Temel","Básico");}
 // Wikide bulunamayan, çelişen veya doğrulanamayan bilgiler. Tahminle doldurulmaz.
 static Note[] Gaps(){
  return new[]{
   new Note{Tone=-1,Title=Lang.L("Hasar hesabı (DPS) doğrulanmadı","Cálculo de dano (DPS) não verificado"),Text=Lang.L("Uygulama yüzde hasar artışı söylemez. Uyum puanı; resmî nitelikler, tetik listeleri, yol setleri ve bizim yorum ağırlıklarımızla kurulan bir sıralamadır.","O aplicativo não informa aumento percentual de dano. O encaixe é uma ordenação feita com atributos oficiais, listas de gatilho, conjuntos dos caminhos e pesos de interpretação nossos.")},
   new Note{Tone=-1,Title=Lang.L("Oyuncuların yetenek puanları bilinmiyor","Os pontos de talento dos jogadores são desconhecidos"),Text=Lang.L("Oyun başka oyuncuların ağacını göstermez. Rotaların hepsi öneridir.","O jogo não mostra a árvore de outros jogadores. Todas as rotas são sugestões.")},
   new Note{Tone=-1,Title=Lang.L("Pasif ağırlıkları yorumdur","Os pesos das passivas são interpretação"),Text=Lang.L("Her pasifin 0–3 arası etkisi resmî metin okunarak elle verildi. Oyunda ölçülmedi. Kaynak kodda pasif-yorum.tsv dosyasında açık durur.","O efeito de 0 a 3 de cada passiva foi dado à mão lendo o texto oficial. Não foi medido no jogo. Está aberto no arquivo pasif-yorum.tsv do código.")},
   new Note{Tone=-1,Title=Lang.L("Çelişki: ilk puan sıfırlama","Conflito: primeira redistribuição"),Text=Lang.L("“Yetenek ağaçları” sayfası ilk sıfırlamanın 500.000 altın tuttuğunu, “Nitelikler ve seviye” sayfası ise ücretsiz olduğunu yazıyor. Oyunda düğmenin gösterdiği bedele bak.","A página de árvores diz que a primeira redistribuição custa 500.000 de ouro; a de atributos diz que é grátis. Confira o preço no botão do jogo.")},
   new Note{Tone=0,Title=Lang.L("Pasif sayıları tek kademe için yazılı","Números das passivas valem para uma faixa"),Text=Lang.L("Wiki, pasif ve Ornn şaheseri sayılarını eşyanın ilk kademesi için veriyor. Üst kademedeki sayı metinde yoksa eksik sayılır.","A wiki mostra os números das passivas e obras-primas na primeira faixa do item. Valores de faixas maiores, quando ausentes, contam como faltantes.")},
   new Note{Tone=0,Title=Lang.L("Kayıtta eşya kademesi yok","O registro não traz a faixa do item"),Text=Lang.L("Top 15 kayıtlarında kademe görünmediği için oyuncunun seviyesindeki en yüksek kademe varsayılır.","Como a faixa não aparece nos registros do Top 15, usa-se a maior faixa possível para o nível do jogador.")},
   new Note{Tone=0,Title=Lang.L("Mücevher ve büyü yuvaları hesaba girmez","Joias e engastes não entram na conta"),Text=Lang.L("Top 15 kayıtlarında mücevher bilgisi yok. Bu yüzden ne analizde ne öneride kullanılır.","Os registros do Top 15 não trazem joias. Por isso elas não são usadas na análise nem nas sugestões.")},
   new Note{Tone=0,Title=Lang.L("Bazı zirve metinlerinde oran yok","Alguns ápices não trazem escala"),Text=Lang.L("45 kadar düğüm yalnız ne yaptığını anlatır, hangi nitelikle büyüdüğünü yazmaz. Bunlar nötr puan alır.","Cerca de 45 nós só descrevem o efeito, sem dizer com que atributo crescem. Recebem nota neutra.")},
   new Note{Tone=0,Title=Lang.L("Okunmayan kalite ve yükseltme","Qualidade e refino não lidos"),Text=Lang.L("Kayıtta kalite okunmadıysa A, yükseltme okunmadıysa +0 sayılır. Sonucu etkiler, kendi build’inde doğrusunu seç.","Qualidade não lida conta como A e refino não lido conta como +0. Isso afeta o resultado; na sua build, escolha o valor certo.")},
   new Note{Tone=0,Title=Lang.L("Resmî set küçük bir artı alır","O conjunto oficial recebe um pequeno bônus"),Text=Lang.L("Wikinin yol setindeki eşyalar uyum puanında az bir artı alır. Top 15’teki kullanım sayısı ise puana hiç girmez.","Itens do conjunto oficial do caminho ganham um pequeno bônus no encaixe. O número de usos no Top 15 não entra na nota.")},
   new Note{Tone=0,Title=Lang.L("Önerilmeyen eşyalar","Itens que não são sugeridos"),Text=Lang.L("Çok Amaçlı eşyası nitelik taşımaz, efsanevi seçtirir; bu yüzden listede yok. Evrimle çıkan 10 efsanevi eşya düşmez, önceki hâlinden evrilir.","A Multiferramenta não tem atributos, ela deixa escolher um lendário; por isso não está na lista. Os 10 lendários evoluídos não caem, eles evoluem da forma anterior.")},
   new Note{Tone=0,Title=Lang.L("Ekrandan okuma Türkçe oyunla çalışır","A leitura da tela usa o jogo em turco"),Text=Lang.L("Top 15 ve ekipman okuma, oyunun Türkçe ekranına göre yapıldı. Oyun Portekizceyse eşyaları elle seç.","A leitura do Top 15 e do equipamento foi feita para a tela do jogo em turco. Com o jogo em português, escolha os itens à mão.")}};
 }
}}
