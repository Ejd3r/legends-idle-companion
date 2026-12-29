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

 class Choice {
  public Gear Item;
  public int Grade=3,Refine,Tier;
  public Dictionary<string,double> Values(int level){
   return Item.Stats.ToDictionary(a=>a.Key,a=>a.Value*Rules.Factor(a.Key,Grade,Refine,level,Tier,Item.BaseLevel));
  }
 }
 Choice[][] pairs=new Choice[4][];
 string[] userLevel=new string[4];
 void Pair(){
  if(pairs[H]!=null)return;
  var names=H<2?new[]{"Kuvvet Kitabı","Yakut Kristal"}:new[]{"Uzun Kılıç","Hançer"};
  pairs[H]=names.Select(name=>{var item=Rules.Items.First(i=>i.Name==name);return new Choice{Item=item,Tier=item.BaseLevel};}).ToArray();
 }
 void Items(){
  var plan=coach.Builds.Where(x=>x.Champion==Rules.Heroes[H]).OrderByDescending(x=>x.Time).FirstOrDefault();
  int initial=LastLevel(Rules.Heroes[H])??(plan==null?150:plan.Level);
  var lv=Field(userLevel[H]??initial.ToString());lv.Width=105;
  TitleRow("Eşya kıyası","A +0 referansından tahmin   /   "+Rules.Items.Count+" eşya   /   "+Rules.Heroes[H],Row(T("Şampiyon seviyesi",13,Sub),Gap(),lv));
  Pair();var ranks=testing?null:LoadReading(Rules.Heroes[H]);var usage=ranks==null?null:Meta.Usage(ranks.Rows);
  var pair=pairs[H];var result=V();
  Action draw=()=>{
   result.Children.Clear();
   int level;
   try{level=Level(lv);userLevel[H]=level.ToString();}catch(Exception ex){result.Children.Add(Box(T(ex.Message,14,Gold)));return;}
   if(pair.Any(x=>x.Item==null)){result.Children.Add(Box(T("Her iki tarafta da bir eşya seç.",15,Gold)));return;}
   if(pair.Any(x=>x.Tier>level)){result.Children.Add(Box(T("Kademe seviyenin üzerinde. Kuşanılabilir bir kademe seç veya simülasyon seviyesini artır.",15,Gold)));return;}
   var left=pair[0].Values(level);var right=pair[1].Values(level);
   string widths="* 115 115 135 235";
   Money(result,pair,usage,ranks);
   bool table=pair.All(x=>x.Grade==3&&x.Refine==0&&x.Tier==x.Item.BaseLevel&&level==x.Item.BaseLevel);
   var diff=V(Row(Badge(table?"RESMÎ":"TAHMİN"),T("A → B   /   Nitelik değişimi",18,Ink,true)),Gap(8),Cols(widths,T("Nitelik",13,Sub),T("Mevcut",13,Sub),T("Aday",13,Sub),T("Fark",13,Sub),T("Ne değişir?",13,Sub)));
   foreach(string key in left.Keys.Union(right.Keys)){
    if(key=="Uyarlanabilir güç"){
     diff.Children.Add(T("Uyarlanabilir güç • Eşyaların SG'den çok YG topluyorsa YG'ye, değilse %60 oranında SG'ye döner.",13,Gold));continue;
    }
    double a,b;left.TryGetValue(key,out a);right.TryGetValue(key,out b);double delta=Math.Round(b-a,2);
    string context=key=="Saldırı Gücü"?(H<2?"Temel saldırı":"Temel saldırı ve SG oranları"):
     key=="Kritik vuruş ihtimali %"?(H<2?"Eşya şansının %25’i işler":H==2?"Yone pasifi şansı ikiye katlar":"Eşya şansı tam işler"):
     key=="Yetenek Gücü"?"YG oranlı yetenekler":key.Contains("Can çalma")||key.Contains("can çalma")?"Canavarda %40 etkinlik":
     key=="Zırh"?"Fiziksel dayanıklılık":key=="Büyü direnci"?"Büyü dayanıklılığı":key=="Can"?"Hayatta kalma":key=="Saldırı hızı %"?"2/sn üstü yarı verimli":delta>0?"Adayda daha yüksek":delta<0?"Adayda daha düşük":"Değişmez";
    diff.Children.Add(Gap(8));diff.Children.Add(Cols(widths,T(key,14,Ink,true),T(N(a)),T(N(b)),T(D(delta)+(key.EndsWith("%")?" puan":""),15,delta>0?Mint:delta<0?Pink:Sub,true),T(context,13,Sub)));
   }
   diff.Children.Add(Gap(12));diff.Children.Add(T("Kademe sonrası korunan oran   A  %"+N(100*Rules.TierFactor(level,pair[0].Tier))+"     B  %"+N(100*Rules.TierFactor(level,pair[1].Tier))+"   ·   Can, can yenileme, SG ve YG için",13,Blue));
   result.Children.Add(Box(diff));
   result.Children.Add(Hint("Yeşil artış, pembe kayıp. Yüzdelerde fark yüzde puanıdır. Oyundaki Güç veya DPS hesaplanmaz. Pasifler, yuvalar, setler, şampiyon dönüşümleri ve kuşanma sınırlamaları toplama dahil değil. Yükseltilmiş kademede etkin kademeyi seç."));
   result.Children.Add(Hint("A +0 tablosundaki yuvarlanmış değerler seviye ölçeğiyle dönüştürülür. Ayrıntılar Kaynaklar’da. Düşme veya üretim olasılığı kontrol edilmez."));
  };
  Func<int,Border> side=i=>{
   var o=pair[i];var find=Field();var picker=Pick(Rules.Items,Rules.Items.IndexOf(o.Item));
   var grade=Pick(Rules.Grades,o.Grade);var refine=Pick(Enumerable.Range(0,11).Select(n=>"+"+n).ToArray(),o.Refine);
   var tier=Pick(Rules.Tiers,Array.IndexOf(Rules.Tiers,o.Tier));var baseline=T("",13,Sub,false,7);var link=Link("");
   var preview=new Border{VerticalAlignment=VerticalAlignment.Center};
   Action summary=()=>{
    preview.Child=o.Item==null?null:Picture(o.Item.Name,32);
    baseline.Text=Lang.Of(o.Item==null?"Sonuç yok":"A +0   ·   Sv. "+o.Item.BaseLevel+"   /   "+string.Join("   ·   ",o.Item.Stats.Select(v=>v.Key+" "+N(v.Value))));
    link.Text=o.Item==null?"":(Lang.Pt?Wiki.Replace("/tr/","/"):Wiki)+"itens/"+o.Item.Key;
   };
   picker.SelectionChanged+=(s,e)=>{
    o.Item=picker.SelectedItem as Gear;
    if(o.Item!=null){o.Tier=o.Item.BaseLevel;tier.SelectedItem=o.Tier;}
    summary();draw();
   };
   find.TextChanged+=(s,e)=>{
    var hits=Rules.Items.Where(it=>CultureInfo.CurrentCulture.CompareInfo.IndexOf(it.Name,find.Text.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0).ToList();
    picker.ItemsSource=hits;picker.SelectedIndex=hits.Count>0?0:-1;
   };
   grade.SelectionChanged+=(s,e)=>{o.Grade=grade.SelectedIndex;draw();};
   refine.SelectionChanged+=(s,e)=>{o.Refine=refine.SelectedIndex;draw();};
   tier.SelectionChanged+=(s,e)=>{o.Tier=(int)tier.SelectedItem;draw();};
   summary();
   return Box(V(T(i==0?"A    MEVCUT":"B    ADAY",13,i==0?Blue:Mint,true,9),
    Cols("128 10 *",Labelled("İsimle ara",find),Gap(),Labelled("Eşya",Cols("32 8 *",preview,Gap(),picker))),
    Cols("* 10 * 10 *",Labelled("Kalite",grade),Gap(),Labelled("Kademe",tier),Gap(),Labelled("Yükseltme",refine)),
    baseline,link),14);
  };
  var mine=own.FirstOrDefault(x=>x.Champion==Rules.Heroes[H]);
  var bar=new WrapPanel();
  if(mine!=null)foreach(var g in mine.Gear){
   string raw=g,name=RankRow.Base(g);var item=Rules.Items.FirstOrDefault(i=>i.Name==name);if(item==null)continue;
   var b=Btn(raw,()=>{
    int at=Array.IndexOf(Rules.Grades,RankRow.Grade(raw));
    pair[0]=new Choice{Item=item,Tier=item.BaseLevel,Grade=at<0?3:at,Refine=RankRow.Refine(raw)??0};Render(true);
   });
   b.Content=Row(Picture(name,22),Gap(6),T(raw,12,Ink,true));b.Padding=new Thickness(8,4,8,4);b.Margin=new Thickness(0,0,6,6);b.ToolTip=Lang.Of("A tarafına al. Okunamayan yükseltme +0 olur.");bar.Children.Add(b);
  }
  page.Children.Add(Box(V(Cols("* a 8 a",mine==null?T("Kuşandıklarını okuyup tek tıkla A tarafına alabilirsin.",13,Sub):(FrameworkElement)Tagged("GERÇEK","Kuşandıkların   ·   "+Age(mine.Time)),Btn("Ekrandan oku",()=>ReadOwn(Rules.Heroes[H],x=>{if(x.Level>0)userLevel[H]=x.Level.ToString();Render(true);})),Gap(),Btn("A ⇄ B",()=>{var x=pair[0];pair[0]=pair[1];pair[1]=x;Render(true);})),bar.Children.Count>0?Gap(8):Gap(0),bar,T(bar.Children.Count>0?"Tıklayınca A tarafına geçer. Kademe ekrandan okunmaz, yükseltme okunamadıysa +0 kalır. İkisini de elle kontrol et.":"",12,Sub)),12));
  page.Children.Add(Cols("* 12 *",side(0),Gap(),side(1)));page.Children.Add(result);
  PriceList();
  lv.TextChanged+=(s,e)=>draw();draw();
 }

 static string Span(double hours){
  if(hours<1)return Math.Max(1,Math.Ceiling(hours*60))+" dk";
  if(hours<48)return hours.ToString("0.#")+" saat";
  return (hours/24).ToString("0.#")+" gün";
 }
 // Kayıt dosyasındaki eski av ölçümlerinden saatlik net altın. Ölçüm yoksa süre tahmini gösterilmez.
 double? GoldRate(out string zone){
  var best=book.Hunts.Where(x=>x.Hero==H).GroupBy(x=>x.Zone).Select(g=>new{g.Key,Rate=Rate(g,x=>x.Net)}).Where(x=>x.Rate>0).OrderByDescending(x=>x.Rate).FirstOrDefault();
  zone=best==null?null:best.Key;return best==null?null:best.Rate;
 }
 static double? Rate(IEnumerable<Run> hunts,Func<Run,double?> measure){
  var a=hunts.Where(x=>measure(x).HasValue).ToList();return a.Count==0?null:a.Sum(measure)*60/a.Sum(x=>x.Minutes);
 }
 // Fiyatın kaynağı her satırda yazar. Bilinmeyen fiyat boş kalır.
 void Money(StackPanel result,Choice[] pair,List<ItemUse> usage,Reading ranks){
  string zone;double? rate=GoldRate(out zone);
  Func<int,FrameworkElement> side=i=>{
   var o=pair[i];var box=V(T(o.Item.Name+"   "+Rules.Grades[o.Grade]+(o.Refine>0?"+"+o.Refine:"")+"   ·   Kademe "+o.Tier,14,i==0?Blue:Mint,true,7));
   VendorPrice v;bool official=true;double? sale=Market.Vendor.TryGetValue(o.Item.Key,out v)?v.Get(o.Grade,o.Tier,out official):null;
   box.Children.Add(Tagged(official?"RESMÎ":"TAHMİN",sale.HasValue?"Satıcıya satış  "+N(sale)+" altın"+(o.Refine>0?"  (yükseltmesiz)":""):"Bu kalite ve kademe için satıcı fiyatı yok"));box.Children.Add(Gap(5));
   if(usage!=null){
    var u=usage.FirstOrDefault(x=>x.Name==o.Item.Name);
    box.Children.Add(Tagged("GERÇEK","Güç sıralaması: "+(u==null?0:u.Count)+" / "+ranks.Rows.Count+" oyuncu   ·   "+Stamp(ranks.Time)));box.Children.Add(Gap(5));
   }
   var note=prices.Latest(o.Item.Key,o.Grade,o.Tier,o.Refine);
   box.Children.Add(Tagged("NOTUN",note==null?"Bu varyant için pazar fiyatı yazmadın":N(note.Price)+" altın   ·   "+PriceBook.Kinds[note.Kind]+"   ·   "+Age(note.At)));
   if(note!=null&&rate.HasValue){box.Children.Add(Gap(5));box.Children.Add(Tagged("TAHMİN","≈ "+Span(note.Price/rate.Value)+" farm   ·   "+zone));}
   box.Children.Add(Gap(8));box.Children.Add(Row(Btn("Pazar fiyatı yaz",()=>EditPrice(new PriceNote{Key=o.Item.Key,Name=o.Item.Name,Grade=o.Grade,Tier=o.Tier,Refine=o.Refine,At=DateTime.Now},true))));
   return Box(box,13);
  };
  result.Children.Add(Cols("* 12 *",side(0),Gap(),side(1)));
 }
 void EditPrice(PriceNote n,bool fresh){
  var price=Field(fresh?null:(object)n.Price.ToString("0.##"));var kind=Pick(PriceBook.Kinds,n.Kind);var when=Field(Stamp(n.At));var note=Field(n.Note);note.MaxLength=160;
  var form=V(IconText(n.Name,n.Name+"   "+Rules.Grades[n.Grade]+(n.Refine>0?"+"+n.Refine:"")+"   ·   Kademe "+n.Tier,36,Mint,17),Gap(),
   Hint("Oyunda P ile pazarı açıp gördüğün fiyatı yaz. Pazar otomatik okunmaz. 30 günlük normal, oyunun eşya kartında yazan medyandır."),
   Cols("* 12 *",Labelled("Fiyat • altın",price),Gap(),Labelled("Tür",kind)),Labelled("Tarih ve saat",when),Labelled("Not",note));
  var d=Dialog("Pazar fiyatı notu",form,560);
  Action submit=()=>{
   var x=new PriceNote{Key=n.Key,Name=n.Name,Grade=n.Grade,Tier=n.Tier,Refine=n.Refine,Kind=kind.SelectedIndex,Price=Num(price,"Fiyat",true,true,1e9).Value,At=Date(when),Note=note.Text.Trim()};
   if(x.Price<1)throw new Exception("Fiyat en az 1 altın olmalı.");
   Put(fresh?null:n,x);d.Close();Render(true);
  };
  form.Children.Add(Cols("* 12 *",fresh?Btn("Vazgeç",d.Close):Btn("Notu sil",()=>{if(MessageBox.Show(d,"Bu fiyat notu silinsin mi?","Notu sil",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){Put(n,null);d.Close();Render(true);}}),Gap(),Btn("Kaydet",submit,true)));Open(d);
 }
 // Önce diske yaz, sonra ekrandaki listeyi değiştir.
 void Put(PriceNote old,PriceNote add){
  var next=new PriceBook{Notes=prices.Notes.Where(x=>x!=old).ToList()};if(add!=null)next.Notes.Add(add);
  if(!testing)next.Save(PriceFile);prices=next;
 }
 void PriceList(){
  var box=V(Row(Badge("NOTUN"),T("Pazar fiyatı notların   ·   "+prices.Notes.Count,18,Ink,true)),Gap(8));
  if(prices.Notes.Count==0)box.Children.Add(Hint("Oyuncu pazarının herkese açık veri kaynağı yok ve oyunun koşulları ilan izleyen programları yasaklar. Gördüğün fiyatı yukarıdan yazarak kendi geçmişini tutabilirsin."));
  foreach(var n in prices.Notes.OrderByDescending(x=>x.At).Take(40)){
   bool old=DateTime.Now-n.At>TimeSpan.FromDays(7);
   var b=Btn("Düzenle",()=>EditPrice(n,false));b.Padding=new Thickness(9,4,9,4);
   box.Children.Add(Box(Cols("* 150 190 150 84",IconText(n.Name,n.Name+"  "+Rules.Grades[n.Grade]+(n.Refine>0?"+"+n.Refine:"")+"  ·  K"+n.Tier,26,Ink,13),T(N(n.Price)+" altın",14,Gold,true),V(T(PriceBook.Kinds[n.Kind],12,Sub),T(Age(n.At)+(old?"  ·  eski olabilir":""),12,old?Gold:Sub)),V(T("Satarsan eline geçen",11,Sub),T(N(Market.AfterFee(n.Price)),13,Ink,true)),b),9,Bg,5));
  }
  if(prices.Notes.Count>0)box.Children.Add(Hint("Eline geçen tutar, wiki'deki %5 komisyonun yukarı yuvarlanıp düşülmüş hâlidir."));
  page.Children.Add(Box(box));
 }

}}
