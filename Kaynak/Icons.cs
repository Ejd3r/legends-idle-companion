using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;

namespace Companion {
partial class Desk {
 static Dictionary<string,string> iconData;
 static readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>();
 static ImageSource Art(string name){
  if(iconData==null){
   iconData=new Dictionary<string,string>(StringComparer.Ordinal);
   using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("icons.tsv"))){
    string line;
    while((line=r.ReadLine())!=null){
     var c=line.Split('\t');if(c.Length==3)iconData[c[0]]=c[2];
    }
   }
  }
  ImageSource source;string bytes;
  if(images.TryGetValue(name,out source))return source;
  if(!iconData.TryGetValue(name,out bytes))return null;
  using(var s=new MemoryStream(Convert.FromBase64String(bytes))){
   var bmp=new BitmapImage();bmp.BeginInit();bmp.StreamSource=s;bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.EndInit();bmp.Freeze();
   images[name]=bmp;return bmp;
  }
 }
 static FrameworkElement Picture(string name,int size){
  var source=Art(name);
  if(source==null)return new Border{Width=size,Height=size,Child=T("◇",18,Sub),ToolTip=Lang.Of("Görsel bulunamadı")};
  var img=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform,ToolTip=Lang.Of(name)};
  RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);
  return img;
 }
 static Grid IconLabel(string name,int size=32,string color=Ink,int font=15){
  return Cols("a 10 *",Picture(name,size),Gap(),T(name,font,color,true));
 }
 // Simge yalın eşya adıyla aranır, yazıda kalite gibi ekler olabilir.
 static Grid IconText(string icon,string text,int size,string color,int font){return Cols("a 10 *",Picture(icon,size),Gap(),T(text,font,color,true));}
 static UniformGrid GearList(IEnumerable<string> items){
  var grid=new UniformGrid{Columns=4};
  foreach(var item in items){
   string name=RankRow.Base(item);
   string suffix=item.Substring(name.Length).Trim();
   var label=T(name,13,Ink,true);
   var txt=V(label);txt.VerticalAlignment=VerticalAlignment.Center;
   if(suffix!="")txt.Children.Add(T(suffix,12,suffix.StartsWith("S")?Gold:suffix.StartsWith("A")?"#D0AEFF":Blue,true));
   var cell=Cols("32 8 *",Picture(name,32),Gap(),txt);
   cell.ToolTip=Lang.Of(item);cell.Margin=new Thickness(2,4,7,4);
   grid.Children.Add(cell);
  }
  return grid;
 }
}}
