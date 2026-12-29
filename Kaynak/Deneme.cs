using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FilePath=System.IO.Path;
namespace Companion {
// Geliştirici denemesi: pencere odak almaz ve istenince kendi içeriğini PNG'ye yazar. Yayımlanan EXE'ye derlenmez.
partial class Desk {
 static IEnumerable<DependencyObject> Tree(DependencyObject o){yield return o;for(int i=0;i<VisualTreeHelper.GetChildrenCount(o);i++)foreach(var x in Tree(VisualTreeHelper.GetChild(o,i)))yield return x;}
 static string Said(System.Windows.Controls.Button b){var n=System.Windows.Automation.AutomationProperties.GetName(b);if(n!="")return n;var t=Tree(b).OfType<System.Windows.Controls.TextBlock>().FirstOrDefault();return t==null?"":t.Text;}
 partial void Watch(Window w){
  if(testing)return;
  RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;w.ShowActivated=false;
  string ask=FilePath.Combine(FilePath.GetDirectoryName(file),"resim-istek.txt");
  var t=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
  t.Tick+=(s,e)=>{
   if(!File.Exists(ask)||w==this&&opened!=null&&opened.IsVisible)return;
   try{
    string path=File.ReadAllText(ask).Trim();var el=(FrameworkElement)w.Content;
    // Panosu ayrı masada UI Automation pencereyi bulamaz. Düğmeye uygulamanın içinden basılır, görünen yazılar dosyaya yazılır.
    if(path.StartsWith("tikla:")){var b2=Tree(el).OfType<System.Windows.Controls.Button>().FirstOrDefault(q=>q.IsVisible&&q.IsEnabled&&Said(q)==path.Substring(6));File.Delete(ask);File.WriteAllText(ask+".cevap",b2==null?"YOK":"TAMAM");if(b2!=null)w.Dispatcher.BeginInvoke(new Action(()=>b2.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent))));return;}
    if(path=="yazi"){File.Delete(ask);File.WriteAllLines(ask+".cevap",Tree(el).Select(q=>q is System.Windows.Controls.TextBox?"KUTU "+((System.Windows.Controls.TextBox)q).Text:q is System.Windows.Controls.TextBlock&&((UIElement)q).IsVisible?((System.Windows.Controls.TextBlock)q).Text:"").Where(q=>q.Trim()!=""));return;}
   double x=el.ActualWidth+el.Margin.Left+el.Margin.Right,y=el.ActualHeight+el.Margin.Top+el.Margin.Bottom;
    var v=new DrawingVisual();using(var d=v.RenderOpen()){d.DrawRectangle(w.Background,null,new Rect(0,0,x,y));d.DrawRectangle(new VisualBrush(el){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,x,y)},null,new Rect(0,0,x,y));}
    var b=new RenderTargetBitmap((int)x,(int)y,96,96,PixelFormats.Pbgra32);b.Render(v);var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(path))p.Save(f);
    File.Delete(ask);
   }catch(IOException){}
  };
  t.Start();w.Closed+=(s,e)=>t.Stop();
 }
}}
