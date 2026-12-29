using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
namespace Companion {
sealed class SetItem {
 public string Key,Name;
 public string Serialize(){return Key+"="+Name;}
}
sealed class Loadout {
 public string Title;
 public SetItem[] Items;
 public string Signature{get{return string.Join("|",Items.Select(i=>i.Key).OrderBy(x=>x,StringComparer.Ordinal));}}
}
sealed class SetPage {
 public string Key,Name;
 public DateTime Published,Checked;
 public Loadout[] Paths;
 public string Url{get{return "https://wiki.legendsidle.lol/tr/arvores/"+Key;}}
 static string Safe(string s){
  if(string.IsNullOrWhiteSpace(s)||s.Length>100||s.IndexOfAny(new[]{'\t','\n','\r','<','>','='})>=0)throw new InvalidDataException("Wiki metni geçersiz.");
  return s.Trim();
 }
 static SetItem Entry(string key,string name){
  if(!Regex.IsMatch(key,@"^[a-z0-9-]{1,100}$"))throw new InvalidDataException("Eşya adresi geçersiz.");
  return new SetItem{Key=key,Name=Safe(name)};
 }
 static Loadout Set(string name,IEnumerable<SetItem> items){
  var parts=items.ToArray();
  if(parts.Length!=7||parts.Select(i=>i.Key).Distinct().Count()!=7)throw new InvalidDataException("Eksik veya yinelenen eşya.");
  return new Loadout{Title=Safe(name),Items=parts};
 }
 SetPage With(Loadout[] builds,DateTime published,DateTime loaded){
  if(builds.Length!=3||builds.Select(b=>b.Title).Distinct().Count()!=3||published<Published)throw new InvalidDataException("Üç yol veya yayın tarihi doğrulanamadı.");
  return new SetPage{Key=Key,Name=Name,Published=published,Checked=loaded,Paths=builds};
 }
 static Loadout FromRow(string[] parts){
  return Set(parts[0],parts.Skip(1).Select(s=>{var a=s.Split('=');if(a.Length!=2)throw new InvalidDataException();return Entry(a[0],a[1]);}));
 }
 public static SetPage[] Bundled(){
  using(var stream=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("sets.tsv"),Encoding.UTF8)){
   return stream.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Split('\t')).GroupBy(a=>a[0]).Select(g=>{
    var page=new SetPage{Key=g.Key,Name=g.First()[1]};
    return page.With(g.Select(row=>FromRow(row.Skip(2).ToArray())).ToArray(),new DateTime(2026,12,28),DateTime.MinValue);
   }).ToArray();
  }
 }
 public SetPage Parse(string html){
  if(!html.Contains("<h1>"+Name+" Ağacı</h1>")&&!html.Contains("/tr/campeoes/"+Key+"\""))throw new InvalidDataException("Şampiyon eşleşmedi.");
  var stamp=Regex.Match(html,@"<p class=""rodape"">(\d{2}\.\d{2}\.\d{4})");
  DateTime dt;
  if(!DateTime.TryParseExact(stamp.Groups[1].Value,"dd.MM.yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))throw new InvalidDataException("Tarih yok.");
  var builds=new List<Loadout>();
  foreach(string block in Regex.Split(html,@"<h2\s[^>]*>")){
   var section=Regex.Match(block,@"^([^<]+)</h2>\s*<p>[^<]*</p>\s*<p>Uyumlu bir set:\s*(.*?)</p>",RegexOptions.Singleline);
   if(!section.Success)continue;
   var found=Regex.Matches(section.Groups[2].Value,@"<a href=""/tr/itens/([a-z0-9-]+)"">([^<]+)</a>");
   builds.Add(Set(WebUtility.HtmlDecode(section.Groups[1].Value),found.Cast<Match>().Select(m=>Entry(m.Groups[1].Value,WebUtility.HtmlDecode(m.Groups[2].Value)))));
  }
  return With(builds.ToArray(),dt,DateTime.UtcNow);
 }
 public SetPage Download(){
  var req=(HttpWebRequest)WebRequest.Create(Url);
  req.Timeout=9000;req.ReadWriteTimeout=9000;req.AllowAutoRedirect=false;
  req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
  req.UserAgent="LegendsIdleCompanion/1.6";req.UseDefaultCredentials=false;
  using(var resp=(HttpWebResponse)req.GetResponse()){
   if(resp.StatusCode!=HttpStatusCode.OK||!resp.ContentType.StartsWith("text/html",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Wiki yanıtı tanınmadı.");
   using(var reader=new StreamReader(resp.GetResponseStream(),new UTF8Encoding(false,true))){
    char[] buf=new char[4096];int n;var text=new StringBuilder();
    while((n=reader.Read(buf,0,buf.Length))>0){if(text.Length+n>500000)throw new InvalidDataException();text.Append(buf,0,n);}
    return Parse(text.ToString());
   }
  }
 }
 string FileFor(string dir){return Path.Combine(dir,Key+".tsv");}
 public void Cache(string dir){
  Directory.CreateDirectory(dir);var path=FileFor(dir);
  var lines=new List<string>{Key+"\t"+Published.Ticks+"\t"+Checked.Ticks};
  lines.AddRange(Paths.Select(x=>x.Title+"\t"+string.Join("\t",x.Items.Select(i=>i.Serialize()))));
  File.WriteAllLines(path+".new",lines,Encoding.UTF8);
  if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
 }
 public SetPage Cached(string dir){
  try{
   var lines=File.ReadAllLines(FileFor(dir));var first=lines[0].Split('\t');
   var time=new DateTime(long.Parse(first[2]),DateTimeKind.Utc);
   if(first[0]!=Key||time>DateTime.UtcNow)return this;
   return With(lines.Skip(1).Select(x=>FromRow(x.Split('\t'))).ToArray(),new DateTime(long.Parse(first[1])),time);
  }catch(Exception){return this;}
 }
}
#if CHECKS
sealed class Offer {
 public string Key,Grade;
 public int Level,Plus;
 public long Price;
 public bool Auction{get{return new[]{"A","S","SS","SSS"}.Contains(Grade);}}
}
sealed class Analysis {
 public Loadout Popular;
 public int Profiles,Count,Ties;
 public Dictionary<string,int> Usage;
 public Dictionary<string,Offer> Cheapest;
 public long? Value{
  get{return Popular==null||Popular.Items.Any(i=>!Cheapest.ContainsKey(i.Key))?(long?)null:Popular.Items.Sum(i=>Cheapest[i.Key].Price);}
 }
 public static Analysis Compute(IEnumerable<Loadout> rankings,IEnumerable<Offer> market,string grade,int level,int plus){
  var rows=rankings.Take(100).Where(r=>r.Items.Length==7&&r.Items.Select(i=>i.Key).Distinct().Count()==7).ToList();
  var groups=rows.GroupBy(r=>r.Signature).OrderByDescending(g=>g.Count()).ToList();
  var result=new Analysis{Profiles=rows.Count};
  if(groups.Count>0){
   result.Popular=groups[0].First();result.Count=groups[0].Count();result.Ties=groups.Count(g=>g.Count()==result.Count);
  }
  result.Usage=rows.SelectMany(x=>x.Items).GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.Count());
  result.Cheapest=market.Where(o=>o.Price>0&&o.Grade==grade&&o.Level==level&&o.Plus==plus).GroupBy(o=>o.Key).ToDictionary(g=>g.Key,g=>g.OrderBy(o=>o.Price).First());
  return result;
 }
}
#endif
}
