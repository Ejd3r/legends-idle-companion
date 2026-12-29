using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;
namespace Companion {
sealed class VendorPrice {
 public string Key,Name;public int Tier;
 public double?[] Base=new double?[7];                 // Resmî tablo: kaliteye göre, başlangıç kademesi
 public Dictionary<int,double> TierA=new Dictionary<int,double>(); // Resmî tablo: A kalite, kademeye göre
 static readonly double[] Ratio={.2,.4,.6,1,2.4,6,16};
 // official=true ise değer doğrudan wiki tablosunda yazar. Diğerleri kalite oranıyla hesaplanır.
 public double? Get(int grade,int tier,out bool official){
  official=true;double a;
  if(tier==Tier)return Base[grade];
  if(!TierA.TryGetValue(tier,out a))return null;
  if(grade==3)return a;
  official=false;
  return Math.Round(a*Ratio[grade]);
 }
}
sealed class ZoneInfo {public string Name,Boss;public int Low,High,Unlock;}
static class Market {
 public static Dictionary<string,VendorPrice> Vendor=new Dictionary<string,VendorPrice>();
 public static Dictionary<int,double> Need=new Dictionary<int,double>(),Total=new Dictionary<int,double>();
 public static List<ZoneInfo> Zones=new List<ZoneInfo>();
 public static void Load(){
  Vendor.Clear();Need.Clear();Total.Clear();Zones.Clear();
  using(var s=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("market.tsv"))){
   string line;
   while((line=s.ReadLine())!=null){
    var a=line.Split('\t');
    if(a[0]=="L"){Need[int.Parse(a[1])]=D(a[2]);Total[int.Parse(a[1])]=D(a[3]);}
    else if(a[0]=="B")Zones.Add(new ZoneInfo{Name=a[1],Low=int.Parse(a[2]),High=int.Parse(a[3]),Unlock=int.Parse(a[4]),Boss=a[5]});
    else if(a[0]=="P"){
     var p=new VendorPrice{Key=a[1],Name=a[2],Tier=int.Parse(a[3])};
     for(int i=0;i<7;i++)if(a[4+i]!="")p.Base[i]=D(a[4+i]);
     foreach(var t in a[11].Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries)){var kv=t.Split(':');p.TierA[int.Parse(kv[0])]=D(kv[1]);}
     Vendor[p.Key]=p;
    }
   }
  }
 }
 static double D(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
 // Wiki: bölge tavanının üstünde seviye başına %2 azalır, en az %10 kalır.
 public static double XpKept(int level,ZoneInfo z){return Math.Max(.1,1-.02*Math.Max(0,level-z.High));}
 // Wiki: komisyon satış fiyatının %5'i, yukarı yuvarlanır.
 public static double AfterFee(double price){return price-Math.Ceiling(price*5/100);}
 // Toplam XP biliniyorsa seviye içi ilerleme, bilinmiyorsa seviye başı kullanılır.
 public static double? XpTo(int target,Snapshot s){
  double goal,start;
  if(!Total.TryGetValue(target,out goal)||!Total.TryGetValue(s.Level,out start))return null;
  double have=s.XP.HasValue&&s.XP>=start&&s.XP<start+Need[s.Level]?s.XP.Value:start;
  return Math.Max(0,goal-have);
 }
}
public class PriceNote {
 public string Key,Name,Note;
 public int Grade,Refine,Tier,Kind;
 public double Price;
 public DateTime At;
}
public class PriceBook {
 public static readonly string[] Kinds={"En düşük ilan","30 günlük normal","Gerçekleşen satış"};
 public List<PriceNote> Notes=new List<PriceNote>();
 public static PriceBook Read(string file){
  if(!File.Exists(file))return new PriceBook();
  using(var x=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))return (PriceBook)new XmlSerializer(typeof(PriceBook)).Deserialize(x);
 }
 public void Save(string file){Disk.Write(file,this);}
 // Yalnız birebir aynı eşya, kalite, kademe ve yükseltme eşleşir.
 public PriceNote Latest(string key,int grade,int tier,int refine){
  return Notes.Where(n=>n.Key==key&&n.Grade==grade&&n.Tier==tier&&n.Refine==refine).OrderBy(n=>n.At).LastOrDefault();
 }
}
public class OwnGear {public string Champion;public DateTime Time;public int Level;public string[] Gear;}
static class Disk {
 public static void Write<X>(string file,X data){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  using(var f=new FileStream(file+".new",FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(X)).Serialize(f,data);f.Flush(true);}
  if(File.Exists(file))File.Replace(file+".new",file,file+".bak");else File.Move(file+".new",file);
 }
}
}
