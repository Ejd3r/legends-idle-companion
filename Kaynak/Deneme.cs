using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FilePath=System.IO.Path;
namespace Companion {
// Geliştirici denemesi: pencere odak almaz ve istenince kendi içeriğini PNG'ye yazar. Yayımlanan EXE'ye derlenmez.
partial class Desk {
 partial void Watch(Window w){
  if(testing)return;
  RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;w.ShowActivated=false;
  string ask=FilePath.Combine(FilePath.GetDirectoryName(file),"resim-istek.txt");
  var t=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
  t.Tick+=(s,e)=>{
   if(!File.Exists(ask)||w==this&&opened!=null&&opened.IsVisible)return;
   try{
    string path=File.ReadAllText(ask).Trim();var el=(FrameworkElement)w.Content;double x=el.ActualWidth+el.Margin.Left+el.Margin.Right,y=el.ActualHeight+el.Margin.Top+el.Margin.Bottom;
    var v=new DrawingVisual();using(var d=v.RenderOpen()){d.DrawRectangle(w.Background,null,new Rect(0,0,x,y));d.DrawRectangle(new VisualBrush(el){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,x,y)},null,new Rect(0,0,x,y));}
    var b=new RenderTargetBitmap((int)x,(int)y,96,96,PixelFormats.Pbgra32);b.Render(v);var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(path))p.Save(f);
    File.Delete(ask);
   }catch(IOException){}
  };
  t.Start();w.Closed+=(s,e)=>t.Stop();
 }
}}
