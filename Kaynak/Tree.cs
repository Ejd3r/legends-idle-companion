using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
namespace Companion {
// Kabiliyet ağacının resimleri. agac.tsv wiki sayfalarındaki yerleri ve 86 resmi taşır, uygulama çalışırken indirme yapmaz.
static class TreeArt {
 sealed class Spot {public string Sheet;public int X,Y,Size;}
 static Dictionary<string,string> raw;static readonly Dictionary<string,Spot> spots=new Dictionary<string,Spot>();
 static readonly Dictionary<string,List<string>> order=new Dictionary<string,List<string>>();
 static readonly Dictionary<string,BitmapSource> sheets=new Dictionary<string,BitmapSource>(),done=new Dictionary<string,BitmapSource>();
 static void Load(){
  if(raw!=null)return;
  raw=new Dictionary<string,string>(StringComparer.Ordinal);
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("agac.tsv"))){
   string line;
   while((line=r.ReadLine())!=null){
    var a=line.Split('\t');
    if(a[0]=="R")raw[a[1]]=a[3];
    else if(a[0]=="N"){
     List<string> ids;if(!order.TryGetValue(a[1],out ids))order[a[1]]=ids=new List<string>();ids.Add(a[2]);
     if(a[3]!="")spots[a[1]+"|"+a[2]]=new Spot{Sheet=a[3],X=int.Parse(a[4]),Y=int.Parse(a[5]),Size=int.Parse(a[6])};
    }
   }
  }
 }
 public static int Sheets{get{Load();return raw.Count;}}
 // Oyundaki diziliş: yol yol, zirveden aşağıya. Kayıt yoksa düğümler sıra ve numaraya göre dizilir.
 public static List<Talent> Order(Champ c){
  Load();List<string> ids;
  var known=order.TryGetValue(c.Key,out ids)?ids.Where(id=>c.Nodes.Any(n=>n.Id==id)).Select(c.Node).ToList():new List<Talent>();
  return known.Count==c.Nodes.Count?known:c.Nodes.OrderBy(n=>n.Way).ThenByDescending(n=>n.Row).ThenBy(n=>n.Id.Length).ThenBy(n=>n.Id,StringComparer.Ordinal).ToList();
 }
 public static bool Skill(string champ,string node){Load();Spot s;return spots.TryGetValue(champ+"|"+node,out s)&&s.Sheet.StartsWith("skills__");}
 // dim: önerilmeyen düğüm. Renkleri alınmış ve koyulaştırılmış kopyası. Resim yoksa null.
 public static BitmapSource Icon(string champ,string node,bool dim){
  Load();string key=champ+"|"+node;Spot at;BitmapSource made;
  if(!spots.TryGetValue(key,out at)||!raw.ContainsKey(at.Sheet))return null;
  if(done.TryGetValue(key+dim,out made))return made;
  BitmapSource sheet;
  if(!sheets.TryGetValue(at.Sheet,out sheet)){
   using(var s=new MemoryStream(Convert.FromBase64String(raw[at.Sheet]))){
    var bmp=new BitmapImage();bmp.BeginInit();bmp.StreamSource=s;bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.EndInit();
    sheet=new FormatConvertedBitmap(bmp,PixelFormats.Bgra32,null,0);sheet.Freeze();sheets[at.Sheet]=sheet;
   }
  }
  int n=at.Size;var px=new byte[n*n*4];sheet.CopyPixels(new Int32Rect(at.X,at.Y,n,n),px,n*4,0);
  if(dim)for(int i=0;i<px.Length;i+=4){byte g=(byte)((.114*px[i]+.587*px[i+1]+.299*px[i+2])*.55);px[i]=px[i+1]=px[i+2]=g;}
  made=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,px,n*4);made.Freeze();done[key+dim]=made;return made;
 }
}
partial class Desk {
 static readonly string[] WayTone={"#7EC8FF","#FFB86B","#D59BFF"};
 const string Lit="#7EC8FF";
 string treeNode="",pathPlayer="";int treeWay=-1,pathWay=-1;

 static Border Pill(string text,string color,string bg){return new Border{Child=W(text,13,color,true),Background=B(bg),BorderBrush=B(color),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(7),Padding=new Thickness(9,2,9,3),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};}
 // Oyuna yeni şampiyon gelirse ağacı bu sürümde olmayabilir. O zaman tahmin ve rota gösterilmez.
 static bool HasTree(Champ c){return c!=null&&c.Nodes.Any(n=>n.Row==0)&&Enumerable.Range(0,3).All(w=>new[]{3,5,6,8,9}.All(r=>c.Nodes.Any(n=>n.Way==w&&n.Row==r)));}
 static Border NoTree(string name){return Card(V(W(Lang.F("{0} için ağaç bilgisi yok","Sem dados da árvore de {0}",name),20,Ink,true,4),W(Lang.L("Bu sürümde şampiyonun yetenek ağacı eksik. Yol tahmini ve rota gösterilmedi.","Esta versão não tem a árvore completa deste campeão. A estimativa e a rota não foram mostradas."),16,Ink)),16,WarnBg);}
 static string Tone(Sure s){return s==Sure.Strong?Mint:s==Sure.Fair?Deep:s==Sure.Between?Gold:Soft;}

 // Rotanın düğüm başına özeti: kaçıncı sırada, kaç rütbe, şimdi mi.
 sealed class Mark {public int Order,Rank;public bool Now,Next;public List<Step> Steps;}
 static Dictionary<string,Mark> Marks(RoutePlan plan){
  var m=new Dictionary<string,Mark>();var next=plan.Steps.FirstOrDefault(s=>!s.Now);
  foreach(var s in plan.Steps){
   Mark k;if(!m.TryGetValue(s.Node.Id,out k))m[s.Node.Id]=k=new Mark{Order=m.Count+1,Steps=new List<Step>()};
   k.Steps.Add(s);if(s.Now){k.Now=true;k.Rank=Math.Max(k.Rank,s.To);}if(s==next)k.Next=true;
  }
  return m;
 }
 static int WaySpent(RoutePlan plan,int way){return plan.Steps.Where(s=>s.Now&&s.Node.Way==way).Sum(s=>s.Cost);}

 // Ağaç solda, bilgi sağda. first: sağ sütunun en üstündeki kart. pick: yol başlığına basınca.
 FrameworkElement TreeBoard(Champ c,RoutePlan plan,IList<Piece> gear,UIElement first,Action<int> pick){
  var marks=Marks(plan);var worn=gear.Where(p=>p!=null&&p.Item!=null).Select(p=>p.Item).ToList();
  Func<Talent,Item> lit=n=>worn.FirstOrDefault(i=>n.Shine.Contains(i.Key));
  var rings=new Dictionary<string,Border>();var info=new Border();
  Action<Talent> show=n=>{
   treeNode=c.Key+"|"+n.Id;foreach(var r in rings)r.Value.BorderBrush=r.Key==n.Id?Brushes.White:Brushes.Transparent;
   info.Child=NodeCard(c,n,plan,marks,worn);
  };
  Func<Talent,FrameworkElement> cell=n=>{
   Mark k;marks.TryGetValue(n.Id,out k);bool on=k!=null&&k.Now,next=k!=null&&k.Next;var item=lit(n);
   var area=new Grid{Width=52,Height=52};
   if(item!=null&&(on||next))area.Children.Add(new Border{Background=B(Gold),CornerRadius=new CornerRadius(9),Margin=new Thickness(1),Effect=new DropShadowEffect{Color=(Color)ColorConverter.ConvertFromString(Gold),ShadowDepth=0,BlurRadius=20,Opacity=.95}});
   string edge=item!=null?Gold:on?Lit:next?Gold:"#4A5D7C";
   var art=TreeArt.Icon(c.Key,n.Id,!on&&!next);FrameworkElement face;
   if(art==null)face=W(n.Way<0?"P":n.Slot.ToString(),22,on?Ink:Soft,true);
   else{var img=new Image{Source=art,Width=48,Height=48,Stretch=Stretch.Fill};RenderOptions.SetBitmapScalingMode(img,TreeArt.Skill(c.Key,n.Id)?BitmapScalingMode.HighQuality:BitmapScalingMode.NearestNeighbor);if(next&&!on)img.Opacity=.8;face=img;}
   face.HorizontalAlignment=HorizontalAlignment.Center;face.VerticalAlignment=VerticalAlignment.Center;
   area.Children.Add(new Border{Background=B("#0E1626"),CornerRadius=new CornerRadius(6),Child=face,Margin=new Thickness(2)});
   var frame=new Rectangle{RadiusX=7,RadiusY=7,Stroke=B(edge),StrokeThickness=on||item!=null||next?3:2};if(next)frame.StrokeDashArray=new DoubleCollection{2,1.2};area.Children.Add(frame);
   var ring=new Border{BorderThickness=new Thickness(3),CornerRadius=new CornerRadius(11),Margin=new Thickness(-6),BorderBrush=Brushes.Transparent};rings[n.Id]=ring;area.Children.Add(ring);
   if(k!=null&&(on||next||n.Way==plan.Main.Index))area.Children.Add(new Border{Child=new TextBlock{Text=k.Order.ToString(),FontSize=13,FontWeight=FontWeights.Black,Foreground=B(on?"#06231C":"#DCE6F5"),HorizontalAlignment=HorizontalAlignment.Center},Background=B(on?Mint:"#3A4C6B"),CornerRadius=new CornerRadius(10),MinWidth=21,Height=20,Padding=new Thickness(4,0,4,0),Margin=new Thickness(-9,-9,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top});
   string rank=on?k.Rank+"/"+n.Max:next?Lang.L("sırada","a seguir"):null;
   if(rank!=null)area.Children.Add(new Border{Child=new TextBlock{Text=rank,FontSize=13,FontWeight=FontWeights.Black,Foreground=B(on?"#8DFFB0":Gold)},Background=B("#06101C"),BorderBrush=B(on?"#3D5478":Gold),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(4,0,4,1),Margin=new Thickness(0,0,on?-6:-9,-9),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom});
   if(item!=null){var mini=Picture(item.Name.Tr,20);mini.IsHitTestVisible=false;area.Children.Add(new Border{Child=mini,Background=Brushes.Black,BorderBrush=B(Gold),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(5),Margin=new Thickness(0,-10,-10,0),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top});}
   // Kart ekranın dışında kaldıysa sayfa yalnız görünecek kadar kayar.
   var b=Btn("",()=>{show(n);if(!testing)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,(Action)(()=>info.BringIntoView()));});b.Content=area;b.Padding=new Thickness(0);b.Background=Brushes.Transparent;b.BorderBrush=Brushes.Transparent;b.Margin=new Thickness(8,0,8,0);
   string said=n.Name+(rank==null?"":", "+rank);AutomationProperties.SetName(b,said);b.ToolTip=n.Name.ToString()+(item==null?"":"   ·   "+item);return b;
  };
  var trunks=new UniformGrid{Rows=1};var all=TreeArt.Order(c);
  for(int w=0;w<3;w++){
   int way=w;string tone=WayTone[w];bool main=way==plan.Main.Index;int spent=WaySpent(plan,way);
   var head=Btn("",()=>{if(pick!=null)pick(way);});var name=W(c.Ways[w].Name.ToString(),19,tone,true);name.TextAlignment=TextAlignment.Center;var points=W(Lang.F("{0} puan","{0} pontos",spent),15,spent>0?Mint:Soft,true);points.TextAlignment=TextAlignment.Center;
   head.Content=V(name,points);head.HorizontalContentAlignment=HorizontalAlignment.Stretch;head.Padding=new Thickness(6,6,6,7);head.Margin=new Thickness(3,0,3,12);head.Background=B(main?"#1B3148":"#172235");head.BorderBrush=B(main?tone:"#2C3D59");
   AutomationProperties.SetName(head,Lang.F("Yol: {0}","Caminho: {0}",c.Ways[w].Name));head.ToolTip=Lang.L("Bu yolun önerisini göster","Mostrar a sugestão deste caminho");
   var stack=V();var rows=all.Where(n=>n.Way==way).GroupBy(n=>n.Row).ToList();
   for(int r=0;r<rows.Count;r++){
    var line=Row(rows[r].Select(cell).ToArray());line.HorizontalAlignment=HorizontalAlignment.Center;
    var frame=new Border{Child=line,HorizontalAlignment=HorizontalAlignment.Center,Padding=new Thickness(0,5,0,5),CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(2),BorderBrush=B(rows[r].Count()>2?"#33445F":"#00000000"),Background=B(rows[r].Count()>2?"#101827":"#00000000")};
    Mark top;bool live=rows[r].Any(n=>marks.TryGetValue(n.Id,out top)&&(top.Now||top.Next));
    stack.Children.Add(frame);stack.Children.Add(new Rectangle{Width=4,Height=9,Fill=B(live?Lit:"#33445F"),HorizontalAlignment=HorizontalAlignment.Center});
   }
   if(!main&&spent==0)stack.Opacity=.72;
   trunks.Children.Add(V(head,stack));
  }
  // Gövdeler alttaki kökte birleşir.
  var beam=new Grid{Height=4};for(int k=0;k<6;k++)beam.ColumnDefinitions.Add(new ColumnDefinition());
  var back=new Rectangle{Fill=B("#33445F")};Grid.SetColumn(back,1);Grid.SetColumnSpan(back,4);beam.Children.Add(back);
  if(plan.Main.Index!=1){var lead=new Rectangle{Fill=B(Lit)};Grid.SetColumn(lead,plan.Main.Index==0?1:3);Grid.SetColumnSpan(lead,2);beam.Children.Add(lead);}
  var root=cell(c.Node("root"));root.HorizontalAlignment=HorizontalAlignment.Center;
  var stem=new Rectangle{Width=4,Height=9,Fill=B(Lit),HorizontalAlignment=HorizontalAlignment.Center};
  var tree=V(trunks,beam,stem,root);tree.Width=700;tree.Margin=new Thickness(0,0,0,4);
  var fit=new Viewbox{Child=tree,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Center};
  Func<string,string,bool,UIElement> key=(label,edge,dash)=>{var q=new Rectangle{Width=20,Height=20,RadiusX=5,RadiusY=5,Stroke=B(edge),StrokeThickness=3,Fill=B("#0E1626"),Margin=new Thickness(0,0,7,0)};if(dash)q.StrokeDashArray=new DoubleCollection{2,1.2};var s=Row(q,W(label,14,Dark,true));s.Margin=new Thickness(0,0,18,5);return s;};
  var count=new Border{Child=new TextBlock{Text="3",FontSize=13,FontWeight=FontWeights.Black,Foreground=B("#06231C"),HorizontalAlignment=HorizontalAlignment.Center},Background=B(Mint),CornerRadius=new CornerRadius(10),MinWidth=21,Height=20,Margin=new Thickness(0,0,7,0)};
  var legend=Wrap(new[]{key(Lang.L("Önerilen","Sugerido"),Lit,false),key(Lang.L("Eşyayla parlıyor","Brilha com item"),Gold,false),key(Lang.L("Sırada","A seguir"),Gold,true),key(Lang.L("Şimdilik önerilmiyor","Ainda não sugerido"),"#4A5D7C",false),(UIElement)Row(count,W(Lang.L("Veriliş sırası","Ordem dos pontos"),14,Dark,true))});legend.Margin=new Thickness(4,12,0,0);
  var start=all.FirstOrDefault(n=>c.Key+"|"+n.Id==treeNode);
  if(start==null)start=plan.Steps.Where(s=>s.Now&&lit(s.Node)!=null).Select(s=>s.Node).FirstOrDefault()??(plan.Steps.Count>0?plan.Steps[0].Node:all[0]);
  show(start);
  var side=first==null?V(info):V(first,info);
  return Cols("* 12 326",Top(Card(V(fit,legend),14,"#141E2F")),Gap(),Top(side));
 }
 // Seçili düğüm: ne yaptığı, neden önerildiği ve önerilen puan.
 Border NodeCard(Champ c,Talent n,RoutePlan plan,Dictionary<string,Mark> marks,List<Item> worn){
  Mark k;marks.TryGetValue(n.Id,out k);var items=worn.Where(i=>n.Shine.Contains(i.Key)).ToList();
  Action<StackPanel,string> part=(s,t)=>{var h=W(t,16,Deep,true,3);h.Margin=new Thickness(0,11,0,3);s.Children.Add(h);};
  string place=k==null?Lang.L("öneride yok","fora da sugestão"):Lang.F("{0}. sırada","{0}º na ordem",k.Order);
  var v=V(W(n.Name.ToString(),21,Ink,true,2),W(Advisor.Kind(n)+(n.Way<0?"":" · "+(n.Slot=='P'?Lang.L("Pasif","Passiva"):n.Slot.ToString()))+"   ·   "+place,15,Deep,true));
  part(v,Lang.L("Ne yapar","O que faz"));v.Children.Add(W(n.Text.ToString(),15.5,Ink));
  if(n.Feat!=null){var f=W(Lang.L("Önce avda şart: ","Façanha antes: ")+n.Feat,15,Warn,true);f.Margin=new Thickness(0,6,0,0);v.Children.Add(f);}
  if(k!=null){part(v,Lang.L("Neden öneriliyor","Por que é sugerido"));v.Children.Add(W(k.Steps[0].Why,15.5,Ink));}
  else{
   part(v,Lang.L("Neden önerilmiyor","Por que não é sugerido"));
   var rival=n.Row==5||n.Row==9?c.Nodes.FirstOrDefault(o=>o.Way==n.Way&&o.Row==n.Row&&marks.ContainsKey(o.Id)):null;
   v.Children.Add(W(rival!=null?Lang.F("Bu sıradan yalnız biri seçilir. Öneri: {0}.","Só um desta fileira pode ser escolhido. Sugestão: {0}.",rival.Name):n.Way!=plan.Main.Index?Lang.F("Puanlar {0} yoluna veriliyor, bu yola sıra gelmiyor.","Os pontos vão para {0}, e não sobra para este caminho.",plan.Main.Way.Name):Lang.L("500 puan sınırında bu düğüme sıra gelmiyor.","No limite de 500 pontos, este nó fica de fora."),15.5,Ink));
  }
  if(items.Count>0){part(v,Lang.L("Parlatan eşya","Item que faz brilhar"));foreach(var i in items){var r=Cols("34 10 *",Picture(i.Name.Tr,30),Gap(),W(i.ToString(),15.5,Gold,true));r.Margin=new Thickness(0,0,0,4);v.Children.Add(r);}}
  part(v,Lang.L("Önerilen puan","Pontos sugeridos"));
  if(k==null)v.Children.Add(W("0 / "+n.Max,19,Soft,true));
  else{
   int paid=k.Steps.Where(s=>s.Now).Sum(s=>s.Cost);var later=k.Steps.FirstOrDefault(s=>!s.Now);
   v.Children.Add(W(k.Rank+" / "+n.Max+"   ·   "+Lang.F("{0} puan","{0} pontos",paid),19,k.Now?Mint:Soft,true));
   if(later!=null)v.Children.Add(W(later.Level<0?Lang.L("Kalanı 500 puan sınırına sığmıyor.","O resto não cabe no limite de 500 pontos."):Lang.F("{0} / {1} için Sv. {2} gerekir.","{0} / {1} pede Nv. {2}.",later.To,n.Max,later.Level),15,Warn,true));
  }
  if(n.Gate>0)v.Children.Add(W(Lang.F("Kapı: bu yolun alt sıralarında {0} puan","Exige {0} pontos nas fileiras de baixo deste caminho",n.Gate),14.5,Soft));
  return Card(v,16,"#141E2F");
 }
 // Tahminin gücü ve dayandığı eşyalar.
 Border GuessCard(PathGuess g){
  var v=V(Pill(Lang.L("TAHMİN","ESTIMATIVA"),Gold,"#2B2618"),Gap(8),
   W(g.Sure==Sure.None?Lang.L("Yolu belirsiz","Caminho indefinido"):g.Sure==Sure.Between?g.Title:Lang.F("{0} yolunda","No caminho {0}",g.Way(g.First)),21,Ink,true,2),W(g.Power,18,Tone(g.Sure),true,6));
  if(g.Sure==Sure.None)v.Children.Add(W(g.Known==0?Lang.L("Eşyalar okunamadığı için yol tahmin edilmedi. Ağaç, şampiyonun genel yapısına göre bir öneridir.","Os itens não foram lidos, então não há estimativa. A árvore é uma sugestão pelo perfil geral do campeão."):Lang.L("Eşyaları hiçbir yolu yeterince göstermiyor. Ağaç, eşyalara en uygun yolun önerisidir.","Os itens não indicam bem nenhum caminho. A árvore é a sugestão do caminho que mais combina com eles."),15.5,Ink));
  foreach(int w in g.Sure==Sure.None?new int[0]:g.Sure==Sure.Between?new[]{g.First,g.Second}:new[]{g.First}){
   var glow=g.Proofs[w].Where(p=>p.Nodes.Length>0).ToList();var set=g.Proofs[w].Where(p=>p.Nodes.Length==0).ToList();
   if(g.Sure==Sure.Between){var t=W(g.Way(w),17,WayTone[w],true);t.Margin=new Thickness(0,8,0,2);v.Children.Add(t);}
   if(glow.Count>0)v.Children.Add(W(Lang.F("{0} eşya bu yolun düğümlerini parlatıyor:","{0} itens fazem nós deste caminho brilhar:",glow.Count),15.5,Ink));
   foreach(var p in glow){var r=Cols("38 10 *",new Border{Child=Picture(p.Item.Name.Tr,30),BorderBrush=B(Gold),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(6),Background=Brushes.Black,Padding=new Thickness(1),VerticalAlignment=VerticalAlignment.Top},Gap(),V(W(p.Item.ToString(),15.5,Ink,true),W(string.Join(", ",p.Nodes.Select(n=>n.Name.ToString())),15,"#C3D1E6")));r.Margin=new Thickness(0,8,0,0);v.Children.Add(r);}
   if(set.Count>0){var s=W(Lang.F("Yolun resmî setinden: {0}","Do conjunto oficial: {0}",string.Join(", ",set.Select(p=>p.Item.ToString()))),15,"#C3D1E6");s.Margin=new Thickness(0,9,0,0);v.Children.Add(s);}
  }
  var sum=W(Lang.L("Eşya kanıtı: ","Indícios: ")+string.Join(",  ",Enumerable.Range(0,3).OrderByDescending(w=>g.Points[w]).Select(w=>g.Way(w)+"\u00A0"+g.Points[w])),14.5,Soft,true);sum.Margin=new Thickness(0,11,0,0);sum.ToolTip=Lang.L("Eşya yolun resmî setindeyse 1, o yolda bir düğümü parlatıyorsa 1 puan.","1 ponto se o item está no conjunto oficial do caminho e 1 se faz brilhar um nó dele.");v.Children.Add(sum);
  return Card(v,16,"#141E2F");
 }
 // Kendi build'i için sağ sütunun ilk kartı: tahmin değil, öneri.
 Border WayCard(PathGuess g,RoutePlan plan){
  var v=V(Pill(Lang.L("ÖNERİ","SUGESTÃO"),Mint,"#17312F"),Gap(8),W(plan.Main.Way.Name.ToString(),21,Ink,true,2),W(Lang.F("Yol uyumu {0}","Encaixe do caminho {0}",Math.Round(plan.Main.Score)),17,Mint,true,4));
  var glow=g.Proofs[plan.Main.Index].Where(p=>p.Nodes.Length>0).ToList();
  v.Children.Add(W(glow.Count==0?Lang.L("Takılı eşyaların hiçbiri bu yolda düğüm parlatmıyor.","Nenhum item equipado faz brilhar um nó deste caminho."):Lang.F("{0} eşya bu yolun düğümlerini parlatıyor:","{0} itens fazem nós deste caminho brilhar:",glow.Count),15.5,Ink));
  foreach(var p in glow){var r=Cols("34 10 *",Picture(p.Item.Name.Tr,30),Gap(),V(W(p.Item.ToString(),15.5,Gold,true),W(string.Join(", ",p.Nodes.Select(n=>n.Name.ToString())),15,"#C3D1E6")));r.Margin=new Thickness(0,8,0,0);v.Children.Add(r);}
  return Card(v,16,"#141E2F");
 }

 // ——— İlk 15 > Yol eğilimi ———
 void PathView(List<RankRow> rows,SetPage wiki){
  var c=Guide.Champ(liveName);
  if(!HasTree(c)){page.Children.Add(NoTree(liveName));return;}
  var view=rows.Select(r=>new{Row=r,Guess=Advisor.Guess(c,Pieces(r.Gear))}).ToList();
  var one=view.FirstOrDefault(x=>x.Row.Player==pathPlayer);
  if(one!=null){PlayerTree(c,one.Row,one.Guess,rows);return;}
  var box=V(Row(Badge("TAHMİN"),T("Eşyalara göre yetenek yolu eğilimi",18,Ink,true)),Gap(8),
   W(Lang.L("Oyun, başka oyuncuların kabiliyet puanlarını göstermez. Yol, takılı eşyalardan tahmin edilir: eşya yolun resmî setindeyse 1, o yolda bir düğümü parlatıyorsa 1 puan.","O jogo não mostra os pontos de talento dos outros. O caminho é estimado pelos itens: 1 ponto se o item está no conjunto oficial e 1 se faz brilhar um nó do caminho."),15,"#C3D1E6",false,10));
  Action<string,string,List<int>> bar=(title,color,who)=>{
   double share=100.0*who.Count/rows.Count;
   box.Children.Add(Box(Cols("250 * 150 190",W(title,16,color,true),Bar(share,who.Count==0?"#5B7396":color,10),W("   "+who.Count+" / "+rows.Count+"   ·   "+Pct(share),15,Ink,true),W(Ranks(who),14,Sub,true)),11,Bg,6));
  };
  for(int k=0;k<3;k++){int w=k;bar(c.Ways[w].Name.ToString(),WayTone[w],view.Where(x=>x.Guess.Sure>=Sure.Fair&&x.Guess.First==w).Select(x=>x.Row.Rank).ToList());}
  bar(Lang.L("İki yol arasında","Entre dois caminhos"),Gold,view.Where(x=>x.Guess.Sure==Sure.Between).Select(x=>x.Row.Rank).ToList());
  bar(Lang.L("Belirsiz","Indefinido"),Sub,view.Where(x=>x.Guess.Sure==Sure.None).Select(x=>x.Row.Rank).ToList());
  box.Children.Add(Row(Btn("Wiki setlerini aç",()=>{selected=Array.IndexOf(catalog,wiki);route=0;book.Tab=5;Render();})));
  page.Children.Add(Box(box,14));
  page.Children.Add(Head(Lang.L("Oyuncuya tıkla, ağacı açılsın","Clique no jogador para abrir a árvore"),Lang.L("Sarı çerçeveli eşyalar, tahmin edilen yolda bir düğümü parlatıyor.","Itens com borda dourada fazem brilhar um nó do caminho estimado.")));
  foreach(var q in view){
   var x=q;var lit=new HashSet<string>(x.Guess.Sure==Sure.None?new string[0]:(x.Guess.Sure==Sure.Between?new[]{x.Guess.First,x.Guess.Second}:new[]{x.Guess.First}).SelectMany(w=>x.Guess.Proofs[w]).Where(p=>p.Nodes.Length>0).Select(p=>p.Item.Key));
   var icons=Wrap(x.Row.Gear.Select(raw=>{var i=Guide.ByName(RankRow.Base(raw??""));var f=new Border{Child=Picture(i==null?"":i.Name.Tr,30),BorderThickness=new Thickness(2),BorderBrush=B(i!=null&&lit.Contains(i.Key)?Gold:"#33445F"),CornerRadius=new CornerRadius(6),Background=B("#0E1626"),Padding=new Thickness(1),Margin=new Thickness(0,0,5,0)};return (UIElement)f;}));
   var state=V(W(x.Guess.Title,16,x.Guess.Sure==Sure.None?Soft:Ink,true,1),W(x.Guess.Power,14.5,Tone(x.Guess.Sure),true));
   var line=Cols("46 168 302 * 112",W("#"+x.Row.Rank,18,x.Row.Rank<=3?Gold:Deep,true),V(W(x.Row.Player,16,Ink,true,1),W(Lang.F("Sv. {0}","Nv. {0}",x.Row.Level),14.5,Sub,true)),icons,state,W(Lang.L("Ağacı aç  ›","Abrir árvore  ›"),15,Mint,true));
   var b=Btn("",()=>{pathPlayer=x.Row.Player;treeNode="";pathWay=-1;Render();});b.Content=line;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(12,9,12,9);b.Background=B(PanelBg);b.BorderBrush=B(Edge);b.Margin=new Thickness(0,0,0,6);
   AutomationProperties.SetName(b,Lang.L("Ağacı aç: ","Abrir árvore: ")+x.Row.Player);page.Children.Add(b);
  }
 }
 void PlayerTree(Champ c,RankRow row,PathGuess guess,List<RankRow> rows){
  var gear=Pieces(row.Gear);var ways=Advisor.Ways(c,rankFocus,gear);int lead=Advisor.Lead(guess,ways),way=pathWay<0?lead:pathWay;
  var plan=Advisor.Route(c,rankFocus,gear,row.Level,ways,way);int at=rows.FindIndex(r=>r.Player==row.Player);
  Action<int> go=i=>{pathPlayer=rows[i].Player;pathWay=-1;treeNode="";Render(true);};
  var bar=Row(new UIElement[]{Space(Act("‹  "+Lang.L("Listeye dön","Voltar à lista"),()=>{pathPlayer="";Render();})),Space(Act(Lang.L("Önceki oyuncu","Jogador anterior"),()=>go((at+rows.Count-1)%rows.Count))),Space(Act(Lang.L("Sonraki oyuncu","Próximo jogador"),()=>go((at+1)%rows.Count))),
   Space(Act(Lang.L("Adımları Danışman’da aç","Abrir os passos no Conselheiro"),()=>{rankChamp=c.Name;treeFrom=row.Rank;treeWay=-1;coachTab=2;book.Tab=7;Render();}))});
  page.Children.Add(Box(Cols("* 12 a",V(W("#"+row.Rank+"  "+row.Player,23,Ink,true,2),W(Lang.F("Sv. {0}","Nv. {0}",row.Level)+"   ·   "+Lang.F("{0} Güç","{0} Poder",N(row.Power))+"   ·   "+Lang.F("{0} kabiliyet puanı","{0} pontos de talento",plan.Points),16,Sub,true)),Gap(),bar),12));
  var lit=new HashSet<string>(guess.Proofs[way].Where(p=>p.Nodes.Length>0).Select(p=>p.Item.Key));
  page.Children.Add(GearStrip(row.Gear,lit));
  if(way!=lead)page.Children.Add(Card(Cols("* a",W(Lang.F("Tahmin edilen yol değil, {0} yolunun önerisi açık.","Você está vendo a sugestão de {0}, não o caminho estimado.",c.Ways[way].Name),16,Warn,true),Act(Lang.L("Tahmine dön","Voltar à estimativa"),()=>{pathWay=-1;Render(true);})),13,WarnBg));
  page.Children.Add(TreeBoard(c,plan,gear,GuessCard(guess),w=>{pathWay=w==lead?-1:w;Render(true);}));
  page.Children.Add(W(Lang.L("Oyun başka oyuncuların puanlarını göstermez. Yol eşyalardan tahmin edilir, puanlar ve sıra öneridir.","O jogo não mostra os pontos de outros jogadores. O caminho é estimado pelos itens; pontos e ordem são sugestões."),15,Sub,true,8));
 }
 // Yedi eşya yan yana. Seçili yolda bir düğümü parlatanlar sarı çerçevelidir.
 static UIElement GearStrip(string[] gear,HashSet<string> lit){
  var strip=new UniformGrid{Rows=1,Margin=new Thickness(0,0,4,12)};
  for(int k=0;k<gear.Length;k++){
   string raw=gear[k]??"",name=RankRow.Base(raw),suffix=raw.Substring(name.Length).Trim();var i=Guide.ByName(name);bool on=i!=null&&lit.Contains(i.Key);
   var pic=Picture(i==null?"":i.Name.Tr,40);pic.HorizontalAlignment=HorizontalAlignment.Center;var t=W(name==""?Lang.L("Okunamadı","Não lido"):Guide.Show(name),14.5,name==""?Soft:Ink,true);t.TextAlignment=TextAlignment.Center;t.Margin=new Thickness(0,5,0,0);t.MinHeight=38;
   var q=W(suffix==""?"—":suffix,15,Mint,true);q.TextAlignment=TextAlignment.Center;
   strip.Children.Add(new Border{Child=V(pic,t,q),Background=B(on?"#2B2A2A":Paper),BorderBrush=B(on?Gold:Line),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(10),Padding=new Thickness(5,8,5,7),Margin=new Thickness(k==0?0:4,0,k==gear.Length-1?0:4,0)});
  }
  return strip;
 }
}}
