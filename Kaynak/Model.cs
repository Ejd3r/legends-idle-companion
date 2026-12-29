using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using System.Xml;

namespace Companion {
public class Snapshot {
 public int Hero, Level;
 public int? Free;
 public double? XP, Power;
 public DateTime At;
 public string Source, Note;
}
public class Run {
 public int Hero;
 public DateTime At;
 public string Zone, Source;
 public double Minutes;
 public double? X0,X1,G0,G1,Cost,Kills;
 public double? Experience {get{return X1-X0;}}
 public double? Net {get{return G1-G0-Cost;}}
 public double? Xph {get{return Experience*60/Minutes;}}
 public double? Gph {get{return Net*60/Minutes;}}
 public string Missing {
  get{
   var a=new List<string>();
   if(!Experience.HasValue)a.Add("XP");
   if(!G0.HasValue||!G1.HasValue)a.Add("altın");
   if(!Cost.HasValue)a.Add("iksir gideri");
   if(!Kills.HasValue)a.Add("leş");
   return a.Count==0?"Tam":"Eksik • "+string.Join(", ",a);
  }
 }
}
public class Plan {
 public int Level=1,Free=2,Goal;
 public int[] Ranks=new int[52];
 public bool[] Done=new bool[52];
 public Plan Copy(){return new Plan{Level=Level,Free=Free,Goal=Goal,Ranks=(int[])Ranks.Clone(),Done=(bool[])Done.Clone()};}
}
public class Book {
 public bool SetsIntroduced,RankIntroduced;
 public List<Snapshot> History=new List<Snapshot>();
 public List<Run> Hunts=new List<Run>();
 public Plan[] Plans=new Plan[]{new Plan(),new Plan(),new Plan(),new Plan()};
 public int Hero,Tab;
 public Snapshot Last(int h){return History.Where(s=>s.Hero==h).OrderBy(s=>s.At).LastOrDefault();}
 public static Book Read(string file){
  if(!File.Exists(file))return new Book();
  using(var x=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null})){
   var b=(Book)new XmlSerializer(typeof(Book)).Deserialize(x);
   if(b.Plans.Length!=4 || b.Plans.Any(p=>p.Ranks.Length!=52||p.Done.Length!=52))throw new InvalidDataException("Plan verisi okunamadı.");
   return b;
  }
 }
 public void Save(string file){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  using(var stream=new FileStream(file+".tmp",FileMode.Create,FileAccess.Write,FileShare.None)){
   new XmlSerializer(typeof(Book)).Serialize(stream,this);stream.Flush(true);
  }
  if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");
  else File.Move(file+".tmp",file);
 }

}
public class Node {
 public int Id,Row,Max,Unit;
 public string Key,Name,Feat;
 public int Branch {get{return Id==0?-1:(Id-1)/17;}}
 public int Cost(int rank){return rank==2&&Row==9?100:Unit*rank;}
 public int Gate {get{return new[]{0,0,6,14,30,45,70,100,140,190}[Row];}}
}
public class Gear {
 public string Name,Key;
 public int BaseLevel;
 public Dictionary<string,double> Stats=new Dictionary<string,double>();
 public override string ToString(){return Name;}
}
public static class Rules {
 public static readonly string[] Heroes={"Aurelion Sol","Lulu","Yone","Zeri"};
 public static readonly string[] Goals={"Farm","Dayanıklılık","Boss"};
 public static readonly string[] Grades={"D","C","B","A","S","SS","SSS"};
 public static readonly int[] Tiers={1,20,50,100,150,200,250,300,350,400,450,500};
 public static List<string[]> Info=new List<string[]>();
 public static List<List<Node>> Trees=new List<List<Node>>();
 public static List<Gear> Items=new List<Gear>();
 public static List<string> Zones=new List<string>();
 public static List<int> Unlock=new List<int>();
 public static string[,] Why={
 {"Yıldızlar yakındaki grupları vurur. Nehir Burcu, öldürme sonrası alan hasarı ekler.","Can ve dirençle başla. Aç Yörünge uzun avda leşlerle azami can kazandırır.","Avcı Burcu elit ve boss hasarını destekler. W ile aynı hedefi yörüngede tutabildiğin avları kıyasla."},
 {"Sim Yelpazesi ek mermi verir. Sürü Burcu ile Q yan hedeflere de sıçrar.","E kalkanı ve kalkan altındaki dirençler için Dev Peri. Dikenli Peri alınan hasarı azaltır.","Ejder Burcu, E isabetinden sonra aynı hedefe verilen hasarı artırır. E ve yetenek hızını öne al."},
 {"Q çizgisi ve Rüzgâr Duruşu ile kalabalık gruplarda isabet etkilerini değerlendir.","Azami can ve her şeyden can çalma ile başla. Doymaz Biçim, E sonrası iyileşme sağlar.","Sürekli temel saldırı için Çelik Duruşu. Kritik isabetlerle zırh azaltma yolunu destekle."},
 {"Kritik vuruşlara yatırım yap. Paralel Devre yakındaki dört canavara yayılabilir.","Can ve kalkanı birleştir. Jeneratör Modu hasarı azaltırken yakın grupları da vurur.","Seri Devre aynı hedefte biriken hasar artışı sağlar. Saldırı hızı yükleri korumaya yardım eder."}
 };
 public static void Load(){
  using(var s=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("wiki.tsv"))){
   string line;
   while((line=s.ReadLine())!=null){
    var a=line.Split('\t');
    switch(a[0]){
     case "C":Info.Add(a.Skip(1).ToArray());Trees.Add(new List<Node>());break;
     case "Z":Zones.Add(a[1]);Unlock.Add(int.Parse(a[2]));break;
     case "N":var t=Trees.Last();t.Add(new Node{Id=t.Count,Key=a[1],Name=a[2],Row=int.Parse(a[3]),Max=int.Parse(a[4]),Unit=int.Parse(a[5]),Feat=a[6]});break;
     case "I":var g=new Gear{Key=a[1],Name=a[2],BaseLevel=int.Parse(a[3])};
      foreach(string part in a.Skip(4)){var kv=part.Split('=');g.Stats.Add(kv[0],double.Parse(kv[1],CultureInfo.InvariantCulture));}
      Items.Add(g);break;
    }
   }
  }
  Items=Items.OrderBy(i=>i.Name).ToList();
 }
 public static int Points(int l){return Math.Min(500,l+(l<6?1:0));}
 public static int AtLevel(int p){return p>500?-1:p<=6?Math.Max(1,p-1):p;}
 public static int Used(int h,Plan p){return Trees[h].Sum(n=>n.Cost(p.Ranks[n.Id]));}
 public static int Lower(int h,Plan p,Node n){return Trees[h].Where(m=>m.Branch==n.Branch&&m.Row<n.Row).Sum(m=>m.Cost(p.Ranks[m.Id]));}
 public static string Check(int h,Plan p,bool exact){
  foreach(Node n in Trees[h]){
   int r=p.Ranks[n.Id];
   if(r<0||r>n.Max)return n.Name+" • Geçersiz rütbe.";
   if(r==0)continue;
   if(Lower(h,p,n)<n.Gate)return n.Name+" için aynı yolun alt sıralarında "+n.Gate+" puan gerekli.";
   if(n.Feat!=""&&!p.Done[n.Id])return n.Name+" • Av şartını doğrula.";
   if((n.Row==5||n.Row==9)&&Trees[h].Any(m=>m.Id!=n.Id&&m.Row==n.Row&&m.Branch==n.Branch&&p.Ranks[m.Id]>0))return n.Name+" • Aynı yolda yalnız bir duruş ve bir zirve seçilebilir.";
  }
  int diff=Points(p.Level)-Used(h,p)-p.Free;
  if(p.Free<0||diff<0)return "Toplam bütçeyi aşıyorsun. Boş puanı veya rütbeleri düzelt.";
  if(exact&&diff!=0)return diff+" harcanmış puanın yeri eksik. Dağılımı gir veya boş puanı düzelt.";
  return null;
 }
 public static IEnumerable<Node> Route(int h,Plan p){
  int g=p.Goal,b=g==1?1:0;
  int stance=new int[,]{{9,10,8},{9,9,8},{9,8,8},{9,9,8}}[h,g];
  int apex=new int[,]{{17,17,16},{16,17,15},{16,16,15},{16,15,17}}[h,g];
  int first=(g==1&&(h==0||h==2))||(g==0&&h==2)||(g==2&&h==3)?2:1;
  int third=(g==1&&h!=1&&h!=3)||(g==0&&h==3)||g==2&&h==0?4:3;
  int sixth=(g==0&&h==2||g==1&&h==3||g==2&&h==1)?7:6;
  int late=(g==0||g==1&&h!=0)?13:12;
  foreach(int i in new[]{first,3-first,third,7-third,5,sixth,13-sixth,stance,11,late,25-late,14,apex}){
   var n=Trees[h][17*b+i];
   if(n.Row==5||n.Row==9)n=Trees[h].FirstOrDefault(m=>m.Branch==b&&m.Row==n.Row&&p.Ranks[m.Id]>0)??n;
   yield return n;
  }
  yield return Trees[h][0];
 }
 public static double Scale(int l){
  return l<=1000?Math.Pow(1621,Math.Pow((l-1)/999.0,1.08)):1621*Math.Pow(1+Math.Log(1621)*1.08*(l-1000)/(999*1.5),1.5);
 }
 public static double TierFactor(int l,int tier){
  int end=tier==1?20:tier==20?50:tier+50;
  return 1/(1+.12*Math.Max(0,l-end)/50.0);
 }
 public static double Factor(string stat,int grade,int refine,int level,int tier,int reference){
  double q=new double[]{.73,.82,.91,1,1.1,1.21,1.34}[grade];
  double full=q*(1+new double[]{0,.02,.04,.07,.10,.14,.18,.23,.29,.36,.45}[refine]);
  if(stat=="Zırh delme %")return q;
  if(new[]{"Saldırı hızı","Kritik vuruş ihtimali","Can çalma","Hareket hızı","Sıvışma","Her şeyden can çalma","İyileştirme ve kalkan gücü"}.Contains(stat.Replace(" %","")))return Math.Sqrt(full);
  if(new[]{"Can","Saldırı Gücü","Yetenek Gücü","Can her 5 sn.","Uyarlanabilir güç"}.Contains(stat))return full*Scale(level)/Scale(reference)*TierFactor(level,tier);
  return full;
 }
}
}
