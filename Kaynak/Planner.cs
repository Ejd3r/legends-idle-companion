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

 void Planner(){
  var p=book.Plans[H];var last=book.Last(H);var info=Rules.Info[H];
  TitleRow(Rules.Heroes[H]+"  /  Build planı","Yerel taslak   ·   Kartlarda son gerçek kayıt, burada simülasyon görünür.",Btn("Dağılımı düzenle",()=>TreeDialog(p.Copy(),0)));
  var lv=Field(p.Level);var free=Field(p.Free);var goal=Pick(Rules.Goals,p.Goal);
  var result=V();
  Action calculate=()=>{
   var draft=p.Copy();draft.Level=Level(lv);draft.Free=(int)Num(free,"Boş puan",true,true,500);draft.Goal=goal.SelectedIndex;
   if(draft.Free>Rules.Points(draft.Level))throw new Exception("Bu seviyede en fazla "+Rules.Points(draft.Level)+" puan var.");
   string error=Rules.Check(H,draft,true);
   if(error!=null){TreeDialog(draft,0);return;}
   book.Plans[H]=draft;Save();Render();
  };
  var load=Btn("Son kaydı al",()=>{
   if(last==null)throw new Exception("Önce Gelişim sekmesine bir ölçüm ekle.");
   lv.Text=last.Level.ToString();free.Text=last.Free.ToString();
  });
  page.Children.Add(Box(V(Cols("98 10 111 10 * 12 a 10 a",Labelled("Seviye",lv),Gap(),Labelled("Boş puan",free),Gap(),Labelled("Hedef",goal),Gap(),load,Gap(),Btn("Rota oluştur",calculate,true)),
   T("Toplam "+Rules.Points(p.Level)+" puan   /   Dağıtılan "+Rules.Used(H,p)+"   /   Boş "+p.Free+"      •      Yetenek açılışları   "+string.Join("   ",info[1].Select((v,i)=>v+" "+new[]{1,2,3,6}[i])),13,Sub)),14));
  page.Children.Add(result);
  Action stale=()=>{result.Children.Clear();result.Children.Add(Box(T("Girdiler değişti. Yeni seviyeyi ve kalan puanı uygulamak için Rota oluştur’u seç.",15,Gold)));};
  lv.TextChanged+=(s,e)=>stale();free.TextChanged+=(s,e)=>stale();goal.SelectionChanged+=(s,e)=>stale();
  int branch=p.Goal==1?1:0;
  var route=Rules.Route(H,p).ToList();var stance=route.First(n=>n.Row==5);var apex=route.First(n=>n.Row==9);
  var blank=new Plan{Goal=p.Goal};
  bool alternate=Rules.Route(H,blank).Any(n=>(n.Row==5&&stance.Id!=n.Id)||(n.Row==9&&apex.Id!=n.Id));
  string reason=alternate?"Seçili duruş veya zirve korunuyor. Varsayılan öneriden farklı olduğun için etkileri oyunda kontrol et.":Rules.Why[H,p.Goal];
  result.Children.Add(Box(V(T(Rules.Goals[p.Goal]+"   /   "+info[branch+2]+"    →    "+stance.Name+"    →    "+apex.Name,17,Mint,true,6),
   T(reason,14,Ink,false,6),T("Öneri • Önce yolun alt sıralarını tamamla, sonra kökü bitir. Bu sıra zorunlu değil. Alt sıra eşikleri aynı yola aittir.",13,Sub)),15,"#112A32",12,"#235049"));
  var sim=p.Copy();int start=Rules.Used(H,p);bool first=true;
  var lines=V();string widths="68 * 125 120 160 150";
  lines.Children.Add(Cols(widths,T("Sıra",13,Sub),T("Kabiliyet",13,Sub),T("Rütbe",13,Sub),T("Alt eşik",13,Sub),T("Adım maliyeti",13,Sub),T("Plan durumu",13,Sub)));
  foreach(var n in route){
   int r=p.Ranks[n.Id];bool done=r==n.Max;
   int cost=n.Cost(n.Max)-n.Cost(r);
   int next=done?0:n.Cost(r+1)-n.Cost(r);
   int used=Rules.Used(H,sim);
   int level=Rules.AtLevel(used+cost);
   string status="Tamamlandı",color=Sub;
   var row=V();
   if(!done){
    if(first){
     first=false;
     bool need=n.Feat!=""&&!p.Done[n.Id];
     bool ready=next<=p.Free&&!need;
     status=need?"Av şartı bekliyor":ready?"Sıradaki adım":used+next>500?"Tavanı aşar":(next-p.Free)+" puan eksik";color=ready?Mint:Gold;
     var action=Btn(need?"Şartı incele":ready?"＋1 rütbe":"Dağılım",()=>{
      if(!ready){TreeDialog(p.Copy(),n.Branch<0?0:n.Branch);return;}
      var draft=p.Copy();draft.Ranks[n.Id]++;draft.Free-=next;
      string err=Rules.Check(H,draft,true);if(err!=null)throw new Exception(err);
      book.Plans[H]=draft;Save();Render();
     },ready);
     result.Children.Add(Box(Cols("* a",V(T(n.Name+"   ·   "+(r+1)+". rütbe için "+next+" puan",17,color,true,4),
      T(status+(need?"   /   "+n.Feat:"")+"   ·   "+Rules.Lower(H,p,n)+" / "+n.Gate+" alt sıra puanı",14,Sub)),action),14));
    }else{status=level<0?"Tavanı aşar":used+cost<=start+p.Free?"Plan bütçesinde":"Tamamı Sv. "+level;color=level<0?Pink:Sub;}
   }
   row.Children.Add(Cols(widths,T(n.Row==0?"Kök":n.Row.ToString("00"),14,Blue,true),T(n.Name,14,done?Sub:Ink,true),T(r+" / "+n.Max),T(n.Gate+" p"),T(cost+" p"+(n.Row==9&&r==0?"  (40+60)":"")),T(status,13,color,true)));
   if(n.Feat!="")row.Children.Add(T((p.Done[n.Id]?"✓ Onaylı   ":"◇ Gerekli   ")+n.Feat,13,p.Done[n.Id]?Mint:Gold));
   lines.Children.Add(Gap(6));lines.Children.Add(Box(row,9,Bg,0));sim.Ranks[n.Id]=n.Max;
  }
  if(first)result.Children.Add(Box(T("Seçili yol ve kök tamamlandı. Diğer yollara Dağılımı düzenle’den puan ekleyebilirsin.",15,Mint)));
  result.Children.Add(Box(V(Section("Aşamalar"),Hint("İleri adımlar önceki satırların ve av şartlarının tamamlandığını varsayar. Maliyet, kalan tüm rütbeler içindir."),lines,Gap(),Link(TreeLink(H)))));
 }
 void TreeDialog(Plan draft,int branch){
  var level=Field(draft.Level);var free=Field(draft.Free);
  var path=Pick(Rules.Info[H].Skip(2).ToArray(),branch);var status=T("",14,Gold,true,9);
  var list=V();var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=Math.Max(175,Math.Min(430,SystemParameters.WorkArea.Height-425))};
  var form=V(Section(Rules.Heroes[H]+"   /   Mevcut dağılım"),
   Hint("K ekranındaki rütbeleri seç. Üç yolun puanı birlikte sayılır. Av şartını yalnız oyunda gerçekleştiyse işaretle. Kök tüm yollar için ortaktır."),
   Cols("100 12 115 12 *",Labelled("Seviye",level),Gap(),Labelled("Boş puan",free),Gap(),Labelled("Yol",path)),status,scroll,Gap());
  var d=Dialog("Dağılımı düzenle",form,820);
  Action update=()=>{
   try{
    draft.Level=Level(level);draft.Free=(int)Num(free,"Boş puan",true,true,500);
    int used=Rules.Used(H,draft);var err=Rules.Check(H,draft,true);
    status.Text=Lang.Of(used+" / "+Rules.Points(draft.Level)+" harcandı   •   "+(err??"Dağılım tutarlı."));
    status.Foreground=B(err==null?Mint:Gold);
   }catch(Exception ex){status.Text=Lang.Of(ex.Message);status.Foreground=B(Gold);}
  };
  Action draw=()=>{
   list.Children.Clear();
   foreach(var n in Rules.Trees[H].Where(n=>n.Id==0||n.Branch==path.SelectedIndex)){
    var rank=Pick(Enumerable.Range(0,n.Max+1).Select(v=>v+" / "+n.Max).ToArray(),draft.Ranks[n.Id]);
    AutomationProperties.SetName(rank,Lang.Of(n.Name));
    var desc=V(T((n.Row==0?"Kök":n.Row+". sıra")+"   ·   "+n.Name,15,Ink,true),T("Eşik "+n.Gate+"   /   "+(n.Row==9?"40 + 60":n.Unit+" p / rütbe")+(n.Row==5||n.Row==9?"   /   Tek seçim":""),12,Sub));
    if(n.Feat!=""){
     var f=new CheckBox{Content=T(n.Feat,13,Gold),IsChecked=draft.Done[n.Id],Margin=new Thickness(0,5,0,0)};
     f.Click+=(s,e)=>{draft.Done[n.Id]=f.IsChecked==true;update();};desc.Children.Add(f);
    }
    var spent=T(n.Cost(draft.Ranks[n.Id])+" p",14,Mint,true);
    rank.SelectionChanged+=(s,e)=>{draft.Ranks[n.Id]=rank.SelectedIndex;spent.Text=n.Cost(rank.SelectedIndex)+" p";update();};
    list.Children.Add(Box(Cols("* 100 16 55",desc,rank,Gap(),spent),10,PanelBg,5));
   }
   scroll.ScrollToTop();update();
  };
  level.TextChanged+=(s,e)=>update();free.TextChanged+=(s,e)=>update();path.SelectionChanged+=(s,e)=>draw();draw();
  form.Children.Add(Cols("a 10 a * a",Btn("Puanı hesapla",()=>{free.Text=Math.Max(0,Rules.Points(Level(level))-Rules.Used(H,draft)).ToString();}),Gap(),
   Btn("Taslağı sıfırla",()=>{int total=Rules.Points(Level(level));draft.Ranks=new int[52];free.Text=total.ToString();draw();}),Btn("Vazgeç",d.Close),Btn("Planı kaydet",()=>{
    draft.Level=Level(level);draft.Free=(int)Num(free,"Boş puan",true,true,500);
    var err=Rules.Check(H,draft,true);if(err!=null)throw new Exception(err);
    book.Plans[H]=draft;Save();d.Close();Render();
   },true)));
  Open(d);
 }

}}
