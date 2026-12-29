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

 static string cacheDir=FilePath.Combine(FilePath.GetDirectoryName(file),"WikiSets");
 SetPage[] catalog=SetPage.Bundled();
 int selected=-1,route;
 bool testing;
 readonly HashSet<string> updating=new HashSet<string>();
 readonly Dictionary<string,string> problems=new Dictionary<string,string>();
 readonly Dictionary<string,DateTime> attempted=new Dictionary<string,DateTime>();
 readonly System.Windows.Threading.DispatcherTimer refresh=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};
 void ChooseHero(){
  selected=Array.FindIndex(catalog,p=>p.Name==Rules.Heroes[H]);
  route=book.Plans[H].Goal==1?1:0;
 }
 void Schedule(){
  refresh.Tick+=(s,e)=>{if(Tab==5&&selected>=0)Sync(selected,false);};
  refresh.Start();Closed+=(s,e)=>refresh.Stop();
 }
 async void Sync(int index,bool force){
  if(testing||index<0)return;
  var source=catalog[index];var key=source.Key;
  DateTime tried;
  if(updating.Contains(key)||(!force&&(DateTime.UtcNow-source.Checked<TimeSpan.FromHours(1)||
   (attempted.TryGetValue(key,out tried)&&DateTime.UtcNow-tried<TimeSpan.FromMinutes(5)))))return;
  attempted[key]=DateTime.UtcNow;updating.Add(key);problems.Remove(key);
  if(force||IsVisible)ShowRefresh();
  try{
   var next=await System.Threading.Tasks.Task.Run(()=>source.Download());
   catalog[index]=next;
   try{next.Cache(cacheDir);}catch(Exception){problems[key]="Güncellendi, yerel kopya yazılamadı.";}
  }catch(Exception){problems[key]="Güncelleme doğrulanamadı. Son geçerli set gösteriliyor.";}
  finally{
   updating.Remove(key);
   if(IsVisible&&Tab==5&&index==selected){
    double y=scroller.VerticalOffset;
    page.Children.Clear();SetView();scroller.ScrollToVerticalOffset(y);
   }
  }
 }
 TextBlock syncText;
 void ShowRefresh(){
  if(syncText==null||selected<0)return;
  var p=catalog[selected];string msg;
  syncText.Foreground=B(Sub);
  if(updating.Contains(p.Key))msg="Wiki kontrol ediliyor…";
  else if(problems.ContainsKey(p.Key)){msg=problems[p.Key];syncText.Foreground=B(Gold);}
  else msg=p.Checked==DateTime.MinValue?"Uygulamayla gelen set":"Kontrol  "+Stamp(p.Checked.ToLocalTime());
  syncText.Text=Lang.Of(msg+"   ·   Wiki "+p.Published.ToString("dd.MM.yyyy"));
 }
 void Details(SetPage p,SetItem item){
  var gear=Rules.Items.FirstOrDefault(q=>q.Key==item.Key);
  var body=V(IconLabel(item.Name,44,Mint,18),Hint(p.Name+"   /   "+p.Paths[route].Title));
  VendorPrice sale;
  if(gear!=null){
   body.Children.Add(T("A kalite  ·  +0  ·  Sv. "+gear.BaseLevel+"   /   28.12.2026 kataloğu",14,Mint,true,8));
   foreach(var q in gear.Stats)body.Children.Add(Box(Cols("* a",T(q.Key),T(N(q.Value),15,Blue,true)),9,Bg,5));
  }else body.Children.Add(Hint("Sabit katalogda doğrulanmış referans değerleri yok."));
  if(Market.Vendor.TryGetValue(item.Key,out sale)&&sale.Base[3].HasValue)body.Children.Add(Tagged("RESMÎ","Satıcı fiyatı  ·  A  ·  kademe "+sale.Tier+"  ·  "+N(sale.Base[3])+" altın"));
  body.Children.Add(Gap());body.Children.Add(Hint("Pazar aramasında tam eşya adı, kalite, kademe ve yükseltme önemlidir. A ve üstünde teklif tutarı değişebilir."));
  body.Children.Add(Link(Wiki+"itens/"+item.Key));body.Children.Add(Gap());
  var d=Dialog("Eşya ayrıntısı",body,570);
  body.Children.Add(Cols("* 10 *",Btn("Adı kopyala",()=>{Clipboard.SetText(item.Name);d.Close();},true),Gap(),Btn("Kapat",d.Close)));Open(d);
 }
 void SetView(){
  if(selected<0)ChooseHero();
  var p=catalog[selected];var set=p.Paths[route];
  var list=Pick(catalog.Select(c=>c.Name).ToArray(),selected);list.Width=200;
  list.SelectionChanged+=(s,e)=>{if(list.SelectedIndex>=0){selected=list.SelectedIndex;route=0;Render();}};
  var act=Row(list);
  act.Children.Add(Gap());act.Children.Add(Btn("Yenile",()=>Sync(selected,true)));
  TitleRow(p.Name+"  /  Eşya setleri","Resmî wiki önerileri   ·   19 şampiyon, 57 yol",act);
  syncText=T("",13,Sub);ShowRefresh();
  page.Children.Add(Box(V(T("Oyuncuların ekipmanları için İlk 15 sekmesine geç. Burada wiki önerileri bulunur.",15,Gold,true,4),syncText),12,"#1C2430",10,"#36445B"));
  var paths=new UniformGrid{Rows=1};
  for(int j=0;j<3;j++){
   int b=j;var tab=Btn(p.Paths[j].Title,()=>{route=b;Render();},j==route);
   tab.Margin=new Thickness(0,0,j==2?0:7,0);paths.Children.Add(tab);
  }
  page.Children.Add(paths);page.Children.Add(Gap(10));
  string widths="42 * 180 116";
  var table=V(Cols(widths,T("#",12,Sub),T("Eşya",13,Sub,true),T("Wiki setlerinde",13,Sub,true),T("Bilgi",13,Sub,true)));
  int pos=0;
  foreach(var item in set.Items){
   pos++;
   int overlap=p.Paths.Count(a=>a.Items.Any(x=>x.Key==item.Key));
   string rate=overlap+" / 3 yolda";
   var detail=Btn("Ayrıntı",()=>Details(p,item));detail.Padding=new Thickness(9,4,9,4);
   var row=Cols(widths,T(pos.ToString("00"),13,Blue,true),IconLabel(item.Name),T(rate,14,overlap>1?Mint:Sub,true),
    detail);
   row.Margin=new Thickness(0,6,0,0);table.Children.Add(row);
  }
  table.Children.Add(Gap());
  table.Children.Add(T("Sayılar, eşyanın bu şampiyon için önerilen üç yoldan kaçında yer aldığını gösterir.",13,Sub));
  page.Children.Add(Box(table,14));
  page.Children.Add(Cols("* 12 a",Link(p.Url),Gap(),Btn("Seti kopyala",()=>Clipboard.SetText(p.Name+" / "+set.Title+Environment.NewLine+string.Join(Environment.NewLine,set.Items.Select(x=>x.Name))))));
  if(!testing)Dispatcher.BeginInvoke(new Action(()=>{if(Tab==5&&catalog[selected].Key==p.Key)Sync(selected,false);}));
 }

}}
