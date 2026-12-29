using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
namespace Companion {
// Resmî metin iki dilde durur. Boş Portekizce metin Türkçesine düşer.
sealed class Two {
 public readonly string Tr,Pt;
 public Two(string tr,string pt){Tr=tr;Pt=pt;}
 public override string ToString(){return Lang.Pt&&!string.IsNullOrEmpty(Pt)?Pt:Tr;}
}
sealed class Skill {public char Slot;public Two Name,Text,Facts;}
sealed class Talent {
 public string Id;public Two Name,Text,Feat;public char Slot;public int Row,Gate,Max,Cost,Way;public string[] Shine;public HashSet<string> Tags;
 // Zirve 40+60 puandır, diğerlerinde maliyet rütbelere eşit bölünür.
 public int Price(int rank){return Row==9?(rank<=0?0:rank==1?40:100):Cost/Max*rank;}
 public string Kind{get{return Row==0?"kök":Row==3||Row==6||Row==8?"teknik":Row==5?"duruş":Row==9?"zirve":"kabiliyet";}}
}
sealed class Combo {public Two Name,Text;public string[] Ids;public HashSet<string> Tags;}
sealed class Way {public string Id;public Two Name,Style;public string[] Set;}
sealed class Passive {public Two Name,Text;public string[] With;}
sealed class Clash {public string Kind;public Two Name;public string[] Others;}
sealed class Item {
 public string Key,Class;public Two Name,Work,WorkText;public int Tier,Zones,Weight;public string[] Families,Trig,Feeds,Roles;
 public Dictionary<string,double> Stats=new Dictionary<string,double>();public List<Passive> Passives=new List<Passive>();public List<Clash> Clashes=new List<Clash>();
 public bool Boots{get{return Class=="boots"||Key=="botas";}}
 public bool Legend{get{return Class=="legendary";}}
 public override string ToString(){return Name.ToString();}
}
sealed class Champ {
 public string Key,Name,Order;public string[] Families;public Two Role,Range,Resource,About,Hunt,Tips;public double Speed;
 public List<Skill> Skills=new List<Skill>();public List<Way> Ways=new List<Way>();public List<Talent> Nodes=new List<Talent>();public List<Combo> Combos=new List<Combo>();
 // Nitelik kodu -> o niteliği hasarda kullanan yetenek harfleri ve resmî açıklama
 public Dictionary<string,string> Letters=new Dictionary<string,string>();public Dictionary<string,Two> Uses=new Dictionary<string,Two>(),Trig=new Dictionary<string,Two>();
 public bool Melee{get{return Range.Tr!="menzilli";}}
 public bool Mana{get{return Resource.Tr=="Mana";}}
 // Wiki, Ekipman sayfası: bu şampiyonlarda SG eşyaları daha seyrek düşer. Katarina'nın üç ailesi de YG tarafında olduğu için eklenir.
 public bool Magic{get{return new[]{"ahri","aurelion-sol","braum","galio","locke","lulu","lux","singed","katarina"}.Contains(Key);}}
 // Wiki, Nitelikler sayfası: eşya kritik ihtimali yalnız bu altı şampiyonda tam sayılır.
 public bool FullCrit{get{return new[]{"draven","ezreal","twitch","yasuo","yone","zeri"}.Contains(Key);}}
 public Talent Node(string id){return Nodes.First(n=>n.Id==id);}
 public int Count(string stat){string s;return Letters.TryGetValue(stat,out s)?s.Length:0;}
 public override string ToString(){return Name;}
}
static class Guide {
 public static List<Champ> Champs=new List<Champ>();
 public static Dictionary<string,Item> Items=new Dictionary<string,Item>();
 static Dictionary<string,Item> names=new Dictionary<string,Item>(StringComparer.Ordinal);
 public static string ReadDate="";public static int Pages;
 public static double[,] Odds=new double[11,7],Sure=new double[11,7];public static double[] Gold=new double[7];
 public static readonly string[] StatOrder={"ap","ad","as","crit","critd","hp","armor","mr","ah","mpen","mpenp","leth","arp","ls","omni","hsp","mana","mreg","mregp","hreg","hregp","ms","msp","ten","adapt"};
 static readonly Dictionary<string,string[]> stat=new Dictionary<string,string[]>{
  // kod: Türkçe, Portekizce, hesap dosyasındaki ad, birim
  {"ap",new[]{"Yetenek Gücü","Poder de habilidade","Yetenek Gücü",""}},{"ad",new[]{"Saldırı Gücü","Dano de ataque","Saldırı Gücü",""}},
  {"as",new[]{"Saldırı hızı","Velocidade de ataque","Saldırı hızı %","%"}},{"crit",new[]{"Kritik ihtimali","Chance de crítico","Kritik vuruş ihtimali %","%"}},
  {"critd",new[]{"Kritik hasarı","Dano crítico","Kritik vuruş hasarı %","%"}},{"hp",new[]{"Can","Vida","Can",""}},{"armor",new[]{"Zırh","Armadura","Zırh",""}},
  {"mr",new[]{"Büyü direnci","Resistência mágica","Büyü direnci",""}},{"ah",new[]{"Yetenek hızı","Aceleração de habilidade","Yetenek hızı",""}},
  {"mpen",new[]{"Büyü nüfuzu","Penetração mágica","Büyü nüfuzu",""}},{"mpenp",new[]{"Büyü nüfuzu","Penetração mágica","Büyü nüfuzu %","%"}},
  {"leth",new[]{"Zırh deşme","Letalidade","Zırh deşme",""}},{"arp",new[]{"Zırh delme","Penetração de armadura","Zırh delme %","%"}},
  {"ls",new[]{"Can çalma","Roubo de vida","Can çalma %","%"}},{"omni",new[]{"Her şeyden can çalma","Vampirismo universal","Her şeyden can çalma %","%"}},
  {"hsp",new[]{"İyileştirme ve kalkan gücü","Cura e escudo","İyileştirme ve kalkan gücü %","%"}},{"mana",new[]{"Mana","Mana","Mana",""}},
  {"mreg",new[]{"Mana / 5 sn.","Mana / 5 s","Mana her 5 sn.",""}},{"mregp",new[]{"Mana yenilenmesi","Regeneração de mana","Taban mana yenilenmesi %","%"}},
  {"hreg",new[]{"Can / 5 sn.","Vida / 5 s","Can her 5 sn.",""}},{"hregp",new[]{"Can yenilenmesi","Regeneração de vida","Taban can yenilenmesi %","%"}},
  {"ms",new[]{"Hareket hızı","Velocidade de movimento","Hareket hızı",""}},{"msp",new[]{"Hareket hızı","Velocidade de movimento","Hareket hızı %","%"}},
  {"ten",new[]{"Sıvışma","Tenacidade","Sıvışma %","%"}},{"adapt",new[]{"Değişken kuvvet","Força adaptativa","Uyarlanabilir güç",""}}};
 public static string Stat(string code){return Lang.L(stat[code][0],stat[code][1]);}
 public static string Unit(string code){return stat[code][3];}
 public static string RuleName(string code){return stat[code][2];}
 static readonly Dictionary<string,Two> family=new Dictionary<string,Two>{
  {"burst",new Two("Ani hasar","Explosão")},{"burn",new Two("Yanık","Queimadura")},{"mana",new Two("Mana","Mana")},{"colossus",new Two("Dev","Colosso")},{"armor",new Two("Zırh","Armadura")},
  {"resist",new Two("Dayanıklılık","Resistência")},{"enchanter",new Two("Büyüleyici","Encantador")},{"fighter",new Two("Dövüşçü","Lutador")},{"crit",new Two("Kritik","Crítico")},
  {"lethality",new Two("Zırh deşme","Letalidade")},{"vampire",new Two("Can çalma","Vampirismo")},{"on-hit",new Two("İsabet","Ao acertar")}};
 public static IEnumerable<string> FamilyKeys{get{return family.Keys;}}
 public static string Family(string key){return family[key].ToString();}
 // Wiki, Ağaç sayfası: ilk/ikinci/üçüncü açılan yeteneğin ve R'nin rank seviyeleri.
 static readonly int[][] ranks={new[]{1,20,50,145,315},new[]{2,25,80,230,325},new[]{3,45,85,240,400},new[]{6,155,390}};
 public static int[] RankLevels(Champ c,char slot){return ranks[Math.Max(0,c.Order.IndexOf(slot))];}
 public static int Rank(Champ c,char slot,int level){return RankLevels(c,slot).Count(l=>l<=level);}
 static string[] A(string s,char sep=','){return s.Split(new[]{sep},StringSplitOptions.RemoveEmptyEntries);}
 // Wiki nitelik başlığı -> kod
 static readonly Dictionary<string,string[]> useCodes=new Dictionary<string,string[]>{{"Yetenek Gücü",new[]{"ap"}},{"Saldırı Gücü",new[]{"ad"}},{"Saldırı hızı",new[]{"as"}},{"Kritik",new[]{"crit"}},{"Can",new[]{"hp"}},{"Zırh",new[]{"armor"}},{"Büyü direnci",new[]{"mr"}},
  {"Büyü nüfuzu",new[]{"mpen","mpenp"}},{"Zırh delme",new[]{"leth","arp"}},{"Can çalma",new[]{"ls"}},{"İyileştirme ve Kalkan Gücü",new[]{"hsp"}}};
 public static void Load(){
  Champs.Clear();Items.Clear();names.Clear();Champ c=null;
  using(var s=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("danisman.tsv"))){
   string line;
   while((line=s.ReadLine())!=null){
    var a=line.Split('\t');
    switch(a[0]){
     case "V":ReadDate=a[2];Pages=int.Parse(a[3]);break;
     case "C":c=new Champ{Key=a[1],Name=a[2],Families=A(a[3]),Order=a[4],Role=new Two(a[5],a[6]),Range=new Two(a[7],a[8]),Resource=new Two(a[9],a[10]),About=new Two(a[11],a[12]),
       Speed=double.Parse(a[13].Replace(',','.'),CultureInfo.InvariantCulture),Hunt=new Two(a[14],a[15]),Tips=new Two(a[16],a[17])};Champs.Add(c);break;
     case "S":c.Skills.Add(new Skill{Slot=a[2][0],Name=new Two(a[3],a[4]),Text=new Two(a[5],a[6]),Facts=new Two(a[7],a[8])});break;
     case "U":string[] codes;if(useCodes.TryGetValue(a[2],out codes))foreach(var u in codes){c.Letters[u]=a[3];c.Uses[u]=new Two(a[4],a[5]);}break;
     case "T":c.Trig[a[2]]=new Two(a[3],a[4]);break;
     case "Y":c.Ways.Add(new Way{Id=a[2],Name=new Two(a[3],a[4]),Style=new Two(a[5],a[6]),Set=A(a[7])});break;
     case "N":c.Nodes.Add(new Talent{Id=a[2],Name=new Two(a[3],a[4]),Slot=a[5][0],Row=int.Parse(a[6]),Gate=int.Parse(a[7]),Max=int.Parse(a[8]),Cost=int.Parse(a[9]),Text=new Two(a[10],a[11]),
       Feat=a[12]==""?null:new Two(a[12],a[13]),Shine=A(a[14]),Tags=new HashSet<string>(A(a[15])),Way=a[2]=="root"?-1:"xyz".IndexOf(a[2][0])});break;
     case "B":c.Combos.Add(new Combo{Name=new Two(a[3],a[4]),Ids=A(a[5]),Text=new Two(a[6],a[7]),Tags=new HashSet<string>(A(a[8]))});break;
     case "I":
      var i=new Item{Key=a[1],Name=new Two(a[2],a[3]),Class=a[4],Tier=int.Parse(a[5]),Families=A(a[6]),Zones=int.Parse(a[8]),Work=a[9]==""?null:new Two(a[9],a[10]),WorkText=a[9]==""?null:new Two(a[11],a[12]),
       Trig=A(a[13]),Feeds=A(a[14]),Roles=A(a[15]),Weight=int.Parse(a[16])};
      foreach(var kv in A(a[7],' ')){var p=kv.Split('=');i.Stats[p[0]]=double.Parse(p[1],CultureInfo.InvariantCulture);}
      Items[i.Key]=i;names[i.Name.Tr]=i;if(i.Work!=null&&!names.ContainsKey(i.Work.Tr))names[i.Work.Tr]=i;break;
     case "P":Items[a[1]].Passives.Add(new Passive{Name=new Two(a[2],a[3]),Text=new Two(a[4],a[5]),With=A(a[8])});break;
     case "X":Items[a[1]].Clashes.Add(new Clash{Name=new Two(a[2],a[3]),Kind=a[4],Others=A(a[5])});break;
     case "R":
      if(a[1]=="altin")Gold=a.Skip(2).Select(x=>double.Parse(x,CultureInfo.InvariantCulture)).ToArray();
      else for(int g=0;g<7;g++)(a[1]=="sans"?Odds:Sure)[int.Parse(a[2]),g]=double.Parse(a[3+g],CultureInfo.InvariantCulture);
      break;
    }
   }
  }
  Champs=Champs.OrderBy(x=>x.Name,StringComparer.Ordinal).ToList();
 }
 public static Champ Champ(string name){return Champs.FirstOrDefault(c=>c.Name==name);}
 // Türkçe eşya adı veya Ornn şaheseri adı. Bilinmiyorsa null.
 public static Item ByName(string name){Item i;return names.TryGetValue(name,out i)?i:null;}
 // Kayıtlar Türkçe ad tutar. Ekranda seçili dilin adı gösterilir.
 public static string Show(string trName){
  if(!Lang.Pt)return trName;
  var i=ByName(trName);return i==null?trName:i.Work!=null&&i.Work.Tr==trName&&i.Name.Tr!=trName?i.Work.ToString():i.Name.ToString();
 }
}
// Kuşanılan bir eşya: ad, kalite ve yükseltme. Kalite okunamadıysa Grade=-1.
sealed class Piece {
 public Item Item;public int Grade=-1,Refine;public bool Work,Plus=true;public string Raw;
 public static Piece Parse(string raw){
  if(string.IsNullOrWhiteSpace(raw))return null;
  string name=RankRow.Base(raw),grade=RankRow.Grade(raw);var item=Guide.ByName(name);
  return new Piece{Raw=raw,Item=item,Grade=grade==""?-1:Array.IndexOf(Rules.Grades,grade),Refine=RankRow.Refine(raw)??0,Plus=RankRow.Refine(raw).HasValue,Work=item!=null&&item.Name.Tr!=name};
 }
 public static Piece Even(Item i){return new Piece{Item=i,Grade=3,Refine=0,Raw=i.Name.Tr};}
 public Piece As(Item i){return new Piece{Item=i,Grade=Grade,Refine=Refine,Plus=Plus,Raw=i.Name.Tr};}
 public string Quality{get{return Grade<0?"":Rules.Grades[Grade]+(Refine>0?"+"+Refine:"");}}
 // Kayıt biçimi oyun ekranındakiyle aynıdır: "Rabadon'un Şapkası D+10"
 public string Save(){return (Work&&Item!=null?Item.Work.Tr:Item==null?RankRow.Base(Raw):Item.Name.Tr)+(Grade<0?"":" "+Quality);}
}
}
