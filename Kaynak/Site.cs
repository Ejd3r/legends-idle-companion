using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
namespace Companion {
// Yerel kayıtları yanındaki Site klasörünün okuyacağı tek dosyaya yazar. Hiçbir yere göndermez.
// yerel\kayitlarim.js oyuncu adları içerir. Site yayınlanırsa bu klasör dışarıda bırakılmalı.
static class SiteExport {
 static string S(string s){
  if(s==null)return "null";
  var b=new StringBuilder("\"");
  foreach(char c in s)if(c=='"'||c=='\\')b.Append('\\').Append(c);else if(c<' '||c=='<'||c=='\u2028'||c=='\u2029')b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);
  return b.Append('"').ToString();
 }
 static string N(double? d){return d.HasValue?d.Value.ToString("R",CultureInfo.InvariantCulture):"null";}
 static string T(DateTime d){return S(d.ToString("yyyy-MM-ddTHH:mm:ss"));}
 static string A(IEnumerable<string> x){return "["+string.Join(",",x)+"]";}
 public static string Json(DateTime now,IEnumerable<Reading> ranks,IEnumerable<OwnGear> own){
  return "{\"at\":"+T(now)+
   ",\"readings\":"+A(ranks.Select(r=>"{\"c\":"+S(r.Champion)+",\"time\":"+T(r.Time)+",\"rows\":"+A(r.Rows.OrderBy(x=>x.Rank).Select(x=>"{\"rank\":"+x.Rank+",\"player\":"+S(x.Player)+",\"level\":"+x.Level+",\"power\":"+x.Power+",\"seen\":"+T(x.Seen??r.Time)+",\"gear\":"+A(x.Gear.Select(S))+"}"))+"}"))+
   ",\"own\":"+A(own.Select(o=>"{\"c\":"+S(o.Champion)+",\"time\":"+T(o.Time)+",\"level\":"+o.Level+",\"gear\":"+A(o.Gear.Select(S))+"}"))+
   "}";
 }
 // Site bulunamazsa hata verir, bulunursa açılacak dosyanın yolunu döner.
 public static string Write(string root,string json){
  string page=Path.Combine(root,"index.html"),dir=Path.Combine(root,"yerel"),path=Path.Combine(dir,"kayitlarim.js");
  if(!File.Exists(page))throw new FileNotFoundException("Site klasörü bulunamadı. Uygulamanın yanında olmalı: "+root);
  Directory.CreateDirectory(dir);
  File.WriteAllText(path+".new","var YEREL="+json+";\n",new UTF8Encoding(false));
  if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
  return page;
 }
}
partial class Desk {
 void OpenSite(){
  if(testing)return;
  Save();
  var ranks=catalog.Select(c=>LoadReading(c.Name)).Where(r=>r!=null&&r.Rows.Count>0).ToList();
  System.Diagnostics.Process.Start(SiteExport.Write(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Site"),SiteExport.Json(DateTime.Now,ranks,own)));
 }
}
}
