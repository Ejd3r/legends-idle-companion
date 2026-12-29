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

 int metric,period;
 void Growth(){
  var all=book.History.Where(x=>x.Hero==H).OrderBy(x=>x.At).ToList();
  var last=all.LastOrDefault();
  TitleRow(Rules.Heroes[H]+"  /  Gelişim",last==null?"İlk ölçümünle kişisel geçmişini oluştur.":"Son kayıt   "+Stamp(last.At)+"   ·   "+last.Source,Btn("＋  Kayıt ekle",()=>EditSnapshot(null),true));
  var m=Pick(new[]{"Seviye","Toplam XP","Güç"},metric);var p=Pick(new[]{"Tüm zamanlar","Son 7 gün","Son 30 gün"},period);
  var filtered=all.Where(x=>period==0||x.At>=DateTime.Now.AddDays(period==1?-7:-30)).ToList();
  m.SelectionChanged+=(s,e)=>{metric=m.SelectedIndex;Render();};p.SelectionChanged+=(s,e)=>{period=p.SelectedIndex;Render();};
  Func<Snapshot,double?> val=x=>metric==0?x.Level:metric==1?x.XP:x.Power;
  var points=filtered.Where(x=>val(x)!=null).ToList();
  var top=Cols("* 125 8 140",T("Gelişim grafiği",17,Ink,true),m,Gap(),p);
  var chart=new Canvas{Height=183,ClipToBounds=true};
  chart.SizeChanged+=(s,e)=>{
   chart.Children.Clear();double w=chart.ActualWidth;
   if(w<140)return;
   double lo=points.Count==0?0:points.Min(x=>val(x).Value),hi=points.Count==0?1:points.Max(x=>val(x).Value);
   if(hi==lo){hi++;lo=Math.Max(0,lo-1);}
   Action<UIElement,double,double> put=(o,x,y)=>{Canvas.SetLeft(o,x);Canvas.SetTop(o,y);chart.Children.Add(o);};
   for(int j=0;j<4;j++){
    put(new Line{X2=w,Stroke=B(Edge),StrokeThickness=1},0,22+42*j);
    if(points.Count>0)put(T(N(hi-(hi-lo)*j/3),11,Sub),1,6+42*j);
   }
   if(points.Count==0){var msg=T("Bu aralıkta ölçüm yok",16,Sub,true);put(msg,w/2-82,70);return;}
   var line=new Polyline{Stroke=B(Colors4[H]),StrokeThickness=3,StrokeLineJoin=PenLineJoin.Round};
   chart.Children.Add(line);
   double duration=(points.Last().At-points[0].At).TotalSeconds;
   for(int i=0;i<points.Count;i++){
    var a=points[i];double x=65+(w-95)*(duration==0?(i+1.0)/(points.Count+1):(a.At-points[0].At).TotalSeconds/duration);
    double y=22+126*(hi-val(a).Value)/(hi-lo);
    line.Points.Add(new Point(x,y));put(new Ellipse{Width=10,Height=10,Fill=B(Colors4[H]),Stroke=B(Bg),StrokeThickness=2,ToolTip=Stamp(a.At)+"   •   "+N(val(a))},x-5,y-5);
   }
   put(T(points[0].At.ToString("dd MMM HH:mm"),12,Sub),36,160);
   if(points.Count>1)put(T(points.Last().At.ToString("dd MMM HH:mm"),12,Sub),w-93,160);
  };
  var plot=V(top,chart,T(points.Count==0?"Seçilen ölçüt için değer gir.":points.Count==1?"Değişim için ikinci bir kayıt ekle.":points.Count+" ölçüm    •    Değişim   "+D(val(points.Last()).Value-val(points[0]).Value),13,Mint,true));
  var advice=V(T("SIRADAKİ ADIM",12,Mint,true,8));
  if(last==null){
   advice.Children.Add(Section("Şampiyonunu kaydet"));
   advice.Children.Add(Hint("Oyunda gördüğün seviye ve boş puanı gir. Güç ve birikimli XP isteğe bağlıdır."));
   advice.Children.Add(Hint("Grafikteki değişimi görmek için farklı tarihlerden iki kayıt ekle."));
  }else{
   advice.Children.Add(Section("Seviye "+last.Level+"   ·   "+N(last.Power)+" güç"));
   advice.Children.Add(Hint(last.Free>0?last.Free+" boş puan için build planını kontrol et.":last.Free==null?"Boş puanı K ekranından kaydet.":last.Level<500?"Bir sonraki puan seviye "+(last.Level==5?7:last.Level+1)+" ile gelir.":"Puan tavanındasın. Eşyaların kademesini karşılaştır."));
   int next=Rules.Unlock.FindIndex(x=>x>last.Level);
   var draft=book.Plans[H];
   var node=Rules.Route(H,draft).FirstOrDefault(n=>draft.Ranks[n.Id]<n.Max);
   if(node!=null&&last.Free>0&&draft.Level==last.Level&&draft.Free==last.Free){
    int rank=draft.Ranks[node.Id];int price=node.Cost(rank+1)-node.Cost(rank);
    advice.Children.Add(T(Rules.Goals[draft.Goal]+" • "+node.Name+" ("+price+" p)   "+(node.Feat!=""&&!draft.Done[node.Id]?"Önce av şartını kontrol et.":price>draft.Free?"Puan biriktir.":"Taslakta deneyebilirsin."),13,Mint,true,6));
   }
   var hunt=book.Hunts.Where(x=>x.Hero==H&&x.Net.HasValue).OrderBy(x=>x.At).LastOrDefault();
   if(hunt!=null&&hunt.Net<0)advice.Children.Add(T("Son ölçüm zararda. Dayanıklılık rotasıyla iksir giderini tekrar ölç.",13,Gold,false,6));
   advice.Children.Add(Hint(next<0?"Açık bölgelerde net altın ve XP hızını kıyasla.":"Sıradaki bölge • "+Rules.Zones[next]+" (Sv. "+Rules.Unlock[next]+"). Önce mevcut bölgenin hızını ölç."));
   var prev=all.Take(all.Count-1).LastOrDefault();
   if(prev!=null&&prev.Power>last.Power)advice.Children.Add(T("Güç düştü. Son ekipman değişimini karşılaştır.",13,Gold,false,6));
  }
  advice.Children.Add(Btn("Build planına git   →",()=>{book.Tab=1;Render();}));
  page.Children.Add(Cols("* 12 330",Box(plot),Gap(),Box(advice)));
  var history=V(Section("Kayıt geçmişi   ·   "+filtered.Count));
  if(filtered.Count==0)history.Children.Add(Hint("Bu aralıkta kayıt yok. Her karakterin geçmişi ayrı tutulur."));
  foreach(var x in filtered.AsEnumerable().Reverse()){
   var r=Cols("146 80 * * * 88",T(Stamp(x.At),13),T("Sv. "+x.Level,14,Colors4[H],true),T("XP  "+N(x.XP)),T("Güç  "+N(x.Power)),T("Boş  "+N(x.Free)),Btn("Düzenle",()=>EditSnapshot(x)));
   history.Children.Add(Box(V(r,T(x.Source+(string.IsNullOrEmpty(x.Note)?"":"   ·   "+x.Note),13,Sub)),10,Bg,5));
  }
  page.Children.Add(Box(history));
 }
 string[] origins={"Elle giriş","Av raporu • elle aktarıldı","Oyun ekranı • elle aktarıldı","Oyun ekranından okundu"};
 void EditSnapshot(Snapshot old){
  var lv=Field(old==null?null:(object)old.Level);var free=Field(old==null?null:old.Free);var xp=Field(old==null?null:old.XP);var pow=Field(old==null?null:old.Power);
  var when=Field(Stamp(old==null?DateTime.Now:old.At));var src=Pick(origins,old==null?0:Math.Max(0,Array.IndexOf(origins,old.Source)));
  var note=Field(old==null?"":old.Note);note.MaxLength=240;
  var form=V(Section(Rules.Heroes[H]+"   /   Gelişim kaydı"),Hint("Değerleri yaz veya alanlara Ctrl+V ile yapıştır. Seviye zorunlu. Bilmediğin alanları boş bırak. Türkçe sayı biçimi kullan (1.250 = bin iki yüz elli)."),
   Cols("* 12 *",Labelled("Seviye",lv),Gap(),Labelled("Boş puan",free)),
   Cols("* 12 *",Labelled("Birikimli XP • biliniyorsa",xp),Gap(),Labelled("Güç",pow)),
   Cols("* 12 *",Labelled("Tarih ve saat",when),Gap(),Labelled("Kaynak",src)),Labelled("Not • ör. eşya değişimi",note),
   Hint("Av raporundaki kazanılan XP’yi Farm kıyasına gir. Bu form build taslağını otomatik değiştirmez."));
  if(old==null)form.Children.Insert(2,Fill("Oyun ekranından doldur",()=>FromScreen(ScreenParser.Own,o=>{
   if(o.Level<1)throw new Exception("Seviye ekranda bulunamadı. Oyunda av ekranı görünür olmalı.");
   SameHero(o.Champion);
   lv.Text=o.Level.ToString();free.Text=o.Free.HasValue?o.Free.ToString():"";pow.Text=o.Power.HasValue?o.Power.ToString():"";
   double start,need;xp.Text=o.XpNow.HasValue&&Market.Total.TryGetValue(o.Level,out start)&&Market.Need.TryGetValue(o.Level,out need)&&need==o.XpNeed?(start+o.XpNow.Value).ToString("0"):"";
   when.Text=Stamp(DateTime.Now);src.SelectedIndex=3;
   if(o.Champion==null)note.Text="Şampiyon adı ekrandan doğrulanamadı";
  })));
  var d=Dialog("Gelişim kaydı",form,660);
  Action submit=()=>{
   var x=new Snapshot{Hero=H,Level=Level(lv),Free=(int?)Num(free,"Boş puan",false,true,500),XP=Num(xp,"XP",false,true),Power=Num(pow,"Güç"),At=Date(when),Source=src.Text,Note=note.Text.Trim()};
   if(x.Free>Rules.Points(x.Level))throw new Exception("Bu seviyede en fazla "+Rules.Points(x.Level)+" puan var.");
   if(old!=null)book.History.Remove(old);book.History.Add(x);Save();d.Close();Render();
  };
  form.Children.Add(Cols("* 12 *",old==null?Btn("Vazgeç",d.Close):Btn("Kaydı sil",()=>Delete(d,()=>book.History.Remove(old))),Gap(),Btn("Kaydet",submit,true)));Open(d);
 }
 void Delete(Window d,Action remove){
  if(MessageBox.Show(d,"Bu yerel kayıt silinsin mi?","Kaydı sil",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){remove();Save();d.Close();Render();}
 }
 static Button Fill(string label,Action act){var b=Btn(label,act);b.Margin=new Thickness(0,0,0,12);return b;}
 int sort,range;
 // Kaç av ve kaç dakika ölçüldüğüne göre basit güven düzeyi.
 static string Trust(int count,double minutes){return count>=3&&minutes>=90?"Güçlü":count>=2&&minutes>=30?"Orta":"Zayıf";}
 static string Span(double hours){
  if(hours<1)return Math.Max(1,Math.Ceiling(hours*60))+" dk";
  if(hours<48)return hours.ToString("0.#")+" saat";
  return (hours/24).ToString("0.#")+" gün";
 }
 double? GoldRate(out string zone){
  var best=book.Hunts.Where(x=>x.Hero==H).GroupBy(x=>x.Zone).Select(g=>new{g.Key,Rate=Rate(g,x=>x.Net)}).Where(x=>x.Rate>0).OrderByDescending(x=>x.Rate).FirstOrDefault();
  zone=best==null?null:best.Key;return best==null?null:best.Rate;
 }
 void Farm(){
  TitleRow("Farm kıyası","Yalnız "+Rules.Heroes[H]+"   /   Süreye göre ağırlıklı saatlik verim",Btn("＋  Av ekle",()=>EditRun(null),true));
  var by=Pick(new[]{"XP / saat","Net altın / saat"},sort);var time=Pick(new[]{"Tüm zamanlar","Son 7 gün","Son 30 gün"},range);
  by.SelectionChanged+=(s,e)=>{sort=by.SelectedIndex;Render(true);};time.SelectionChanged+=(s,e)=>{range=time.SelectedIndex;Render(true);};
  var rows=book.Hunts.Where(x=>x.Hero==H&&(range==0||x.At>=DateTime.Now.AddDays(range==1?-7:-30))).OrderByDescending(x=>x.At).ToList();
  var last=book.Last(H);
  var table=V(Cols("* 160 10 145",Row(Badge("GERÇEK"),T("Ölçtüğün bölgeler",18,Ink,true)),by,Gap(),time),Gap(),Hint("Her sütun yalnız geçerli ölçümleri kullanır. Eksik gider sıfır kabul edilmez. Güven, av sayısı ve toplam süreden gelir."));
  string widths="* 150 165 120 96";
  table.Children.Add(Cols(widths,T("Bölge",13,Sub),T("XP / saat",13,Sub),T("Net altın / saat",13,Sub),T("Leş / saat",13,Sub),T("Güven",13,Sub)));
  var groups=rows.GroupBy(x=>x.Zone).Select(g=>new{Zone=g.Key,Runs=g.ToList(),Minutes=g.Sum(x=>x.Minutes),XP=Rate(g,x=>x.Experience),Gold=Rate(g,x=>x.Net),Kills=Rate(g,x=>x.Kills),Potion=Rate(g,x=>x.Cost)}).OrderByDescending(g=>sort==0?g.XP:g.Gold).ToList();
  double max=groups.Select(g=>(sort==0?g.XP:g.Gold)??0).DefaultIfEmpty(0).Max();int j=0;
  foreach(var g in groups){
   double? main=sort==0?g.XP:g.Gold;bool best=j++==0&&groups.Count>1&&main!=null;
   Func<Run,double?> each=x=>sort==0?x.Xph:x.Gph;var valid=g.Runs.Where(x=>each(x).HasValue).ToList();
   string trust=Trust(valid.Count,valid.Sum(x=>x.Minutes));
   string extra=g.Runs.Count+" av   ·   "+N(g.Minutes)+" dk";
   if(valid.Count>1)extra+="   ·   Aralık "+N(Math.Round(valid.Min(each).Value))+" – "+N(Math.Round(valid.Max(each).Value));
   if(g.Potion.HasValue)extra+="   ·   İksir "+N(Math.Round(g.Potion.Value))+" / sa";
   var z=Market.Zones.FirstOrDefault(q=>q.Name==g.Zone);
   if(z!=null){extra+="   ·   Sv. "+z.Low+"–"+z.High;if(last!=null&&last.Level>z.High)extra+="   ·   Seviyen tavanın üstünde, XP'nin %"+N(100*Market.XpKept(last.Level,z))+"'i kalır";}
   table.Children.Add(Box(V(Cols(widths,T(g.Zone,15,best?Mint:Ink,true),T(N(R0(g.XP)),15,Blue,true),T(N(R0(g.Gold)),15,g.Gold<0?Pink:Gold,true),T(N(R0(g.Kills))),T(trust,13,trust=="Güçlü"?Mint:trust=="Orta"?Blue:Gold,true)),Gap(6),Bar(max<=0||main==null?0:100*main.Value/max,best?Mint:Blue,5),Gap(6),T(extra,12,Sub)),11,Bg,6));
  }
  if(groups.Count<2)table.Children.Add(T("Kıyas için aynı karakterle iki ayrı bölgeden ölçüm ekle.",14,Gold,false));
  page.Children.Add(Box(table));
  Forecast(last);
  var history=V(Section("Av geçmişi   ·   "+rows.Count));
  if(rows.Count==0)history.Children.Add(Hint("Av raporundan süre ve kazançları aktarabilir veya iki sayaç okuması girebilirsin."));
  foreach(var x in rows){
   history.Children.Add(Box(Cols("* 145 160 95 90",V(T(x.Zone+"   ·   "+N(x.Minutes)+" dk",15,Ink,true),T(Stamp(x.At)+"   ·   "+x.Source,12,Sub),T(x.Missing,12,x.Missing=="Tam"?Mint:Gold)),T(N(R0(x.Xph))+" XP/sa"),T(N(R0(x.Gph))+" altın/sa"),T(N(x.Kills)+" leş"),Btn("Düzenle",()=>EditRun(x))),12,Bg,6));
  }
  page.Children.Add(Box(history));
 }
 static double? R0(double? x){return x.HasValue?Math.Round(x.Value):(double?)null;}
 void Forecast(Snapshot last){
  var box=V(Row(Badge("TAHMİN"),T("Sıradaki hedefler",18,Ink,true)),Gap(8));
  if(last==null){box.Children.Add(Hint("Seviyeni Gelişim sekmesine kaydedince açık bölgeler ve kalan süre burada görünür."));page.Children.Add(Box(box));return;}
  // Seviyesi geçmiş bölgenin eski hızı bugünkü seviyeyi temsil etmez.
  var best=book.Hunts.Where(x=>x.Hero==H&&x.Xph.HasValue).GroupBy(x=>x.Zone).Select(g=>new{g.Key,Rate=Rate(g,x=>x.Experience),Zone=Market.Zones.FirstOrDefault(z=>z.Name==g.Key)}).Where(x=>x.Rate>0&&(x.Zone==null||last.Level<=x.Zone.High)).OrderByDescending(x=>x.Rate).FirstOrDefault();
  var next=Market.Zones.FirstOrDefault(z=>z.Unlock>last.Level);
  var goals=new List<KeyValuePair<string,int>>{new KeyValuePair<string,int>("Seviye "+(last.Level+1),last.Level+1)};
  if(next!=null&&next.Unlock>last.Level+1)goals.Add(new KeyValuePair<string,int>(next.Name+" açılır (Sv. "+next.Unlock+")",next.Unlock));
  foreach(var g in goals){
   var xp=Market.XpTo(g.Value,last);if(xp==null)continue;
   box.Children.Add(Cols("* 220 200",T(g.Key,14,Ink,true,5),T(N(Math.Round(xp.Value))+" XP kaldı",14,Blue,true),T(best==null?"Hız ölçümü yok":"≈ "+Span(xp.Value/best.Rate.Value),14,Gold,true)));
  }
  box.Children.Add(Hint((best==null?"Süre için bu seviyeye uygun bir bölgede XP ölçümü ekle.":"Süre, "+best.Key+" bölgesindeki ölçülmüş XP hızın sabit kalırsa geçerlidir.")+(last.XP.HasValue?"":" Toplam XP kaydı olmadığından seviyenin başı varsayıldı.")+" Son seviye kaydı "+Age(last.At)+"."));
  var seen=new HashSet<string>(book.Hunts.Where(x=>x.Hero==H).Select(x=>x.Zone));
  var open=Market.Zones.Where(z=>last.Level>=z.Unlock&&last.Level<=z.High&&!seen.Contains(z.Name)).ToList();
  if(open.Count>0){
   box.Children.Add(Gap(4));box.Children.Add(Tagged("RESMÎ","Seviyene uygun, henüz ölçmediğin bölgeler"));box.Children.Add(Gap(5));
   foreach(var z in open)box.Children.Add(T(z.Name+"   ·   Sv. "+z.Low+"–"+z.High+"   ·   Boss  "+z.Boss,14,Ink,false,4));
  }
  page.Children.Add(Box(box));
 }
 static double? Rate(IEnumerable<Run> hunts,Func<Run,double?> measure){
  var a=hunts.Where(x=>measure(x).HasValue).ToList();return a.Count==0?null:a.Sum(measure)*60/a.Sum(x=>x.Minutes);
 }
 void EditRun(Run old){
  var x=old??new Run{At=DateTime.Now,Zone=Rules.Zones[0]};
  var zone=Pick(Rules.Zones,Rules.Zones.IndexOf(x.Zone));var when=Field(Stamp(x.At));var min=Field(old==null?null:(object)x.Minutes);
  var src=Pick(origins,Math.Max(0,Array.IndexOf(origins,x.Source)));
  var a=Field(x.X0);var b=Field(x.X1);var c=Field(x.G0);var g=Field(x.G1);var k=Field(x.Kills);var cost=Field(x.Cost);
  var form=V(Section(Rules.Heroes[H]+"   /   Av kaydı"),
   Hint("Sayaçları yaz veya tek tek yapıştır. Raporda yalnız kazanç varsa başlangıca 0, bitişe kazancı gir. Takım toplamını tek karaktere yazma."),
   Cols("* 12 *",Labelled("Bölge",zone),Gap(),Labelled("Kaynak",src)),
   Cols("* 12 *",Labelled("Tarih ve saat",when),Gap(),Labelled("Süre • dakika",min)),
   Cols("* 12 *",Labelled("Başlangıç XP",a),Gap(),Labelled("Bitiş XP",b)),
   Cols("* 12 *",Labelled("Başlangıç altın",c),Gap(),Labelled("Bitiş altın",g)),
   Cols("* 12 *",Labelled("Öldürme sayısı",k),Gap(),Labelled("İksir maliyeti • toplam altın",cost)),
   Hint("İksir zaten bakiyeden düşüldüyse veya kullanılmadıysa 0 gir. Bilinmiyorsa boş bırak. Nokta binlik, virgül ondalık ayırır. XP sayacı sıfırlandıysa rapor kazancını kullan."));
  if(old==null)form.Children.Insert(2,Fill("Açık av analizinden doldur",()=>FromScreen(doc=>Tuple.Create(ScreenParser.Hunt(doc),ScreenParser.Own(doc)),t=>{
   var r=t.Item1;
   if(r==null||r.Minutes<=0)throw new Exception("Av analizi ekranda bulunamadı. Oyunda H ile aç ve en az 60 saniye bekle.");
   SameHero(t.Item2.Champion);
   int at=Rules.Zones.FindIndex(z=>z==r.Zone);if(at<0)throw new Exception("Bölge tanınmadı: "+r.Zone);
   zone.SelectedIndex=at;when.Text=Stamp(DateTime.Now);min.Text=N(Math.Round(r.Minutes,2));src.SelectedIndex=3;
   a.Text=r.Xph.HasValue?"0":"";b.Text=r.Xph.HasValue?Math.Round(r.Xph.Value*r.Minutes/60).ToString("0"):"";
   // Bakiye'den iksir gideri zaten düşülmüştür. Eksi bakiye forma sığmadığı için maliyet olarak yazılır.
   c.Text=r.Balance.HasValue?"0":"";g.Text=r.Balance.HasValue?Math.Max(0,r.Balance.Value).ToString("0"):"";cost.Text=r.Balance.HasValue?Math.Max(0,-r.Balance.Value).ToString("0"):"";
   MessageBox.Show("Süre ve saatlik XP oyunda yuvarlanmış göründüğü için XP kazancı yaklaşıktır. Bakiye, eşya satış değerini de içerir ve iksir düşülmüştür. Analizdeki şampiyonun "+Rules.Heroes[H]+" olduğunu kontrol edip kaydet.","Av analizi",MessageBoxButton.OK,MessageBoxImage.Information);
  })));
  var d=Dialog("Av kaydı",form,650);
  Action submit=()=>{
   var r=new Run{Hero=H,At=Date(when),Zone=zone.Text,Source=src.Text,Minutes=Num(min,"Süre",true).Value,X0=Num(a,"Başlangıç XP",false,true),X1=Num(b,"Bitiş XP",false,true),G0=Num(c,"İlk altın"),G1=Num(g,"Son altın"),Cost=Num(cost,"İksir"),Kills=Num(k,"Leş",false,true)};
   if(r.Minutes<.001)throw new Exception("Pozitif bir süre gir (en az 0,001 dakika).");
   if(r.X1<r.X0)throw new Exception("XP azalmış. Sıfırlanan sayaç yerine rapordaki kazancı kullan.");
   if(!r.Xph.HasValue&&!r.G0.HasValue&&!r.G1.HasValue&&!r.Kills.HasValue&&!r.X0.HasValue&&!r.X1.HasValue)throw new Exception("En az bir av ölçümü gir.");
   if(old!=null)book.Hunts.Remove(old);book.Hunts.Add(r);Save();d.Close();Render();
  };
  form.Children.Add(Cols("* 12 *",old==null?Btn("Vazgeç",d.Close):Btn("Avı sil",()=>Delete(d,()=>book.Hunts.Remove(old))),Gap(),Btn("Avı kaydet",submit,true)));Open(d);
 }

}}
