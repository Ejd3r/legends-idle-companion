using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
namespace Companion {
// Bütün iletişim kutuları seçili dilde açılır.
static class MessageBox {
 static string X(string s){return string.Join("\n",s.Split('\n').Select(Lang.Of));}
 public static MessageBoxResult Show(string text,string title="Legends Idle Companion",MessageBoxButton b=MessageBoxButton.OK,MessageBoxImage i=MessageBoxImage.None){return System.Windows.MessageBox.Show(X(text),Lang.Of(title),b,i);}
 public static MessageBoxResult Show(Window owner,string text,string title,MessageBoxButton b,MessageBoxImage i){return System.Windows.MessageBox.Show(owner,X(text),Lang.Of(title),b,i);}
}
// Dil seçimi. Yeni ekranlar L("tr","pt") yazar. Eski ekranların Türkçe metni dil.tsv sözlüğüyle çevrilir.
// Oyun ekranını okuyan ScreenParser/Scan metinleri buradan geçmez: oyun arayüzü Türkçe okunur.
static class Lang {
 public static bool Pt;
 static readonly Dictionary<string,string> exact=new Dictionary<string,string>(StringComparer.Ordinal);
 static readonly List<KeyValuePair<Regex,string>> shapes=new List<KeyValuePair<Regex,string>>();
 static readonly Dictionary<string,string> cache=new Dictionary<string,string>(StringComparer.Ordinal);
 // Yalnız denetimde dolar: sözlükte karşılığı bulunmayan metinler.
 public static HashSet<string> Missing;
 static readonly HashSet<string> made=new HashSet<string>(StringComparer.Ordinal);
 public static string L(string tr,string pt){if(!Pt)return tr;if(Missing!=null)made.Add(pt);return pt;}
 public static string F(string tr,string pt,params object[] args){var s=string.Format(Pt?pt:tr,args);if(Missing!=null)made.Add(s);return s;}
 public static void Load(){
  exact.Clear();shapes.Clear();cache.Clear();
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("dil.tsv"),Encoding.UTF8)){
   string line;
   while((line=r.ReadLine())!=null){
    if(line==""||line[0]=='#')continue;
    var a=line.Split('\t');if(a.Length<2)throw new InvalidDataException("dil.tsv: "+line);
    if(Regex.IsMatch(a[0],@"\{\d\}")){
     var p=Regex.Escape(a[0]);p=Regex.Replace(p,@"\\\{(\d)}","(?<g$1>.*?)");
     shapes.Add(new KeyValuePair<Regex,string>(new Regex("^"+p+"$",RegexOptions.Singleline),a[1]));
    }else exact[a[0]]=a[1];
   }
  }
  // Resmî adlar iki dilde de wikiden gelir.
  Action<Two> add=t=>{if(t!=null&&t.Tr!=""&&!exact.ContainsKey(t.Tr))exact[t.Tr]=t.Pt;};
  foreach(var i in Guide.Items.Values){add(i.Name);add(i.Work);}
  foreach(var c in Guide.Champs){exact[c.Name]=c.Name;foreach(var w in c.Ways)add(w.Name);foreach(var n in c.Nodes){add(n.Name);if(n.Feat!=null)add(n.Feat);}foreach(var s in c.Skills)add(s.Name);}
  // Eski kataloğun kısa av şartları, aynı düğümün resmî Portekizce şartına bağlanır.
  for(int h=0;h<Rules.Heroes.Length;h++){var c=Guide.Champ(Rules.Heroes[h]);foreach(var n in Rules.Trees[h])if(n.Feat!=""){var g=c.Nodes.First(x=>x.Name.Tr==n.Name);exact[n.Feat]=g.Feat.Pt.TrimEnd('.');}}
  foreach(var code in Guide.StatOrder){bool old=Pt;Pt=true;var pt=Guide.Stat(code);Pt=old;string tr=Guide.RuleName(code);if(!exact.ContainsKey(tr))exact[tr]=pt+(tr.EndsWith(" %")?" %":"");shapes.Add(new KeyValuePair<Regex,string>(new Regex("^"+Regex.Escape(tr)+" (?<g0>[\\d.,]+)$"),exact[tr]+" {0}"));}
 }
 static readonly Regex plain=new Regex(@"^[\s\d.,:;%+\-–—−()#/·×•●○◇✓▲▼<>=←→＋\uE000-\uF8FF]*$|^v[\d.]+$|^[A-DSQWER]{1,3}( ?\+?\d+)?$");
 static readonly string[] seps={"\n","   ·   ","  ·  ","   /   ","    /    "," • ","   ","  "};
 public static string Of(string s){
  if(!Pt||string.IsNullOrEmpty(s))return s;
  string r;if(cache.TryGetValue(s,out r))return r;
  r=Find(s);
  if(r==null){
   if(Missing!=null&&!made.Contains(s))Missing.Add(s);
   // Kullanıcının kendi notu gibi çevrilemeyen parça olduğu gibi kalır, yanındaki metin çevrilir.
   r=string.Join("   ·   ",s.Split(new[]{"   ·   "},StringSplitOptions.None).Select(p=>Find(p)??p));
  }
  if(cache.Count>20000)cache.Clear();
  cache[s]=r;return r;
 }
 static string Find(string s){
  string r;if(exact.TryGetValue(s,out r))return r;
  if(plain.IsMatch(s))return Regex.Replace(s,@"%(\d+(?:[.,]\d+)*)","$1%");
  if(made.Contains(s))return s;
  // "Eşya adı D+10" kalite ekiyle birlikte
  var name=RankRow.Base(s);if(name!=s&&exact.TryGetValue(name,out r))return r+s.Substring(name.Length);
  foreach(var sep in seps){
   int at=s.IndexOf(sep,StringComparison.Ordinal);if(at<0)continue;
   var parts=s.Split(new[]{sep},StringSplitOptions.None).Select(p=>p==""?p:Find(p.Trim())==null?null:p.Replace(p.Trim(),Find(p.Trim()))).ToArray();
   if(parts.All(p=>p!=null))return string.Join(sep,parts);
  }
  foreach(var x in shapes){
   var m=x.Key.Match(s);if(!m.Success)continue;
   return Regex.Replace(x.Value,@"\{(\d)\}",k=>{var v=m.Groups["g"+k.Groups[1].Value].Value;var f=Find(v);if(f==null&&Missing!=null&&Regex.IsMatch(v,@"\p{L}{3}"))Missing.Add("{} "+v);return f??v;});
  }
  return null;
 }
}
}
