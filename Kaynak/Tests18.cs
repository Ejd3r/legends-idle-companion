using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using FilePath=System.IO.Path;
namespace Companion {
// v1.8: Ne değişti, build kodu ve build resmi.
partial class Desk {
 static readonly string[] Seven={"Ebedi Kılıç A+7","Kanlı Kılıç A+5","Meltem B+3","Hepbuz S","Melanet A","Habaset","Sahir Pabuçları C+2"};
 static RankRow Man(string player,int rank,DateTime? seen,params string[] swaps){
  var g=Seven.ToArray();for(int i=0;i+1<swaps.Length;i+=2)g[int.Parse(swaps[i])]=swaps[i+1];
  return new RankRow{Player=player,Rank=rank,Level=100+rank,Power=5000-rank,Seen=seen,Gear=g};
 }
 static Reading Day18(DateTime at,params RankRow[] rows){return new Reading{Champion="Yone",Time=at,Rows=rows.ToList(),Order=rows.Select(r=>r.Player).ToList()};}
 static bool Refused(string code,string word=null){
  try{BuildCode.Read(code);return false;}catch(FormatException ex){return ex.Message.Length>10&&(word==null||ex.Message.Contains(word));}
 }
 static void Engine18(Action<bool,string> check,string folder){Changes18(check);Archive18(check,folder);Codes18(check);}

 static void Changes18(Action<bool,string> check){
  DateTime a=new DateTime(2026,12,28,20,0,0),b=a.AddDays(1);
  // Dört oyuncu aynı geçişi yapar, biri yalnız kalite değiştirir, biri okunmaz, biri çıkar, biri girer.
  var before=Enumerable.Range(1,15).Select(i=>Man("P"+i,i,a)).ToArray();
  var after=Enumerable.Range(1,14).Select(i=>i<=4?Man("P"+i,i,b,"2","Muramana A+1"):i==5?Man("P5",5,b,"0","Ebedi Kılıç S+2"):Man("P"+i,i,b)).Concat(new[]{Man("YENI",15,b)}).ToList();
  var second=Day18(b,after.ToArray());second.Rows.RemoveAll(r=>r.Player=="P6");
  var days=Changes.Days(new[]{Day18(a,before),second});var c=Changes.Compare(days[0],days[1]);
  check(days.Count==2&&c.Both.Count==13&&c.Both.Count(m=>m.Changed)==4,"change: only players read on both days are compared");
  check(c.Flows.Count==1&&c.Flows[0].From=="Meltem"&&c.Flows[0].To=="Muramana"&&c.Flows[0].Players.SequenceEqual(new[]{"P1","P2","P3","P4"}),"change: four players, one shared switch");
  var got=c.Items.First(i=>i.Name=="Muramana");var lost=c.Items.First(i=>i.Name=="Meltem");
  check(c.Items.Count==2&&got.Got==4&&got.Before==0&&got.After==4&&lost.Lost==4&&lost.Before==13&&lost.After==9&&!got.AllBefore.HasValue,"change: gained and lost counts, no full-list count while a profile is missing");
  check(c.Left.SequenceEqual(new[]{"P15"})&&c.Entered.SequenceEqual(new[]{"YENI"})&&c.Unread.SequenceEqual(new[]{"P6"}),"change: unread player is not reported as left");
  check(c.Both.First(m=>m.Player=="P5").Up.Single().From=="A+7"&&c.Both.First(m=>m.Player=="P5").Up.Single().To=="S+2"&&!c.Both.First(m=>m.Player=="P5").Changed,"change: quality is separate from item switches");
  var whole=Changes.Compare(Changes.Days(new[]{Day18(a,before)})[0],Changes.Days(new[]{Day18(b,after.ToArray())})[0]);
  check(whole.Items.First(i=>i.Name=="Muramana").AllAfter==4&&whole.Items.First(i=>i.Name=="Meltem").AllBefore==15,"change: full-list counts when both lists are complete");
  // Okunmayan kalite ve yükseltme fark değildir.
  check(Changes.Quality("Meltem","Meltem A+7")==null&&Changes.Quality("Meltem A","Meltem A+7")==null&&Changes.Quality("Meltem A+7","Meltem A")==null&&Changes.Quality("Meltem A+7","Meltem A+7")==null,"change: unread quality or refine is not a change");
  check(Changes.Quality("Meltem A","Meltem S+3").To=="S"&&Changes.Quality("Meltem A+7","Meltem A+9").To=="A+9","change: only the readable part of quality is shown");
  // Ornn şaheseri aynı eşyadır, evrim ayrı söylenir.
  var ornn=Guide.Items.Values.First(i=>i.Work!=null&&!i.Boots);
  var m1=Changes.Compare(Changes.Days(new[]{Day18(a,Man("X",1,a,"0",ornn.Name.Tr+" A+10"))})[0],Changes.Days(new[]{Day18(b,Man("X",1,b,"0",ornn.Work.Tr+" A+10"))})[0]);
  check(!m1.Both[0].Changed&&m1.Both[0].Up.Single().Work,"change: masterwork is an upgrade, not a switch");
  string pre=Guide.Items["manamune"].Name.Tr,post=Guide.Items["muramana"].Name.Tr;
  var m2=Changes.Compare(Changes.Days(new[]{Day18(a,Man("X",1,a,"0",pre+" A","1","Kanlı Kılıç A"))})[0],Changes.Days(new[]{Day18(b,Man("X",1,b,"0",post+" A","1","Ruh Zinciri A"))})[0]);
  check(m2.Flows.Count==2&&m2.Flows.Single(f=>f.Evolved).To==post&&m2.Flows.Select(f=>f.From).Distinct().Count()==2,"change: evolution is recognised and every item is paired once");
  var m3=Changes.Compare(Changes.Days(new[]{Day18(a,Man("X",1,a))})[0],Changes.Days(new[]{Day18(b,Man("X",1,b,"6","Meltem A","2","Sahir Pabuçları A"))})[0]);
  check(!m3.Both[0].Changed,"change: moving an item to another slot is not a switch");
  // Dosya biçimleri
  var bare=new Reading{Champion="Yone",Time=a,Rows=Enumerable.Range(1,15).Select(i=>Man("P"+i,i,null)).ToList(),Order=null};
  check(Changes.Days(new[]{bare})[0].Listed&&Changes.Days(new[]{bare})[0].Rank("P3")==3&&Changes.Days(new[]{bare})[0].Full,"change: first versions without a stored order");
  var few=new Reading{Champion="Yone",Time=a,Rows=bare.Rows.Take(9).ToList()};var cut=Changes.Compare(Changes.Days(new[]{few})[0],Changes.Days(new[]{Day18(b,after.ToArray())})[0]);
  check(!Changes.Days(new[]{few})[0].Listed&&cut.Entered==null&&cut.Left==null,"change: unknown order never names who entered or left");
  // Ertesi günkü dosyada duran eski satır kendi gününe yazılır, aynı günün son okuması geçerlidir.
  var carried=Day18(b,Man("P1",2,a),Man("P2",1,b));var d2=Changes.Days(new[]{Day18(a.AddHours(-2),Man("P1",1,a.AddHours(-2),"0","Meltem A")),carried});
  check(d2.Count==2&&d2[0].Rows["P1"].Gear[0]==Seven[0]&&!d2[1].Rows.ContainsKey("P1")&&d2[1].Has("P1")&&Changes.Compare(d2[0],d2[1]).Unread.Contains("P1"),"change: carried rows belong to the day they were read");
  var hole=Man("P9",9,b);hole.Gear[3]=null;check(!Changes.Days(new[]{Day18(b,Man("P1",1,b),hole)})[0].Rows.ContainsKey("P9"),"change: a row with a missing item counts as unread");
  check(Changes.Days(new Reading[0]).Count==0&&Changes.Days(new[]{Day18(a,before)}).Count==1,"change: none or one day");
 }

 static void Archive18(Action<bool,string> check,string folder){
  string old=file,cache=cacheDir,dir=FilePath.Combine(folder,"arsiv-deneme");if(Directory.Exists(dir))Directory.Delete(dir,true);Directory.CreateDirectory(FilePath.Combine(dir,"Ilk15"));
  try{
   UseFolder(dir);var day=DateTime.Today.AddDays(-1).AddHours(20);string path=ScanFile("Yone"),keep=FilePath.Combine(RankDir,"Arsiv","yone-"+day.ToString("yyyyMMdd"));
   StoreReading(Day18(day,Man("P1",1,day)));File.SetLastWriteTime(path,day);
   StoreReading(Day18(day.AddMinutes(1),Man("P1",1,day),Man("P2",2,day)));File.SetLastWriteTime(path,day.AddMinutes(1));
   check(File.Exists(keep+".xml")&&!File.Exists(keep+"-son.xml")&&ReadRanks(keep+".xml","Yone").Rows.Count==1,"archive: first state of the day as before");
   var now=DateTime.Now;StoreReading(Day18(now,Man("P1",1,day)));var next=Day18(now,Man("P1",1,now,"0","Muramana A"));StoreReading(next);
   check(ReadRanks(keep+"-son.xml","Yone").Rows.Count==2,"archive: last state of a finished day is kept too");
   File.WriteAllText(FilePath.Combine(RankDir,"Arsiv","yone-20260101.xml"),"<bozuk");File.WriteAllText(FilePath.Combine(RankDir,"Arsiv","yone-notlar.xml"),"x");
   var c=Changes.Days(History("Yone",LoadReading("Yone")));var x=Changes.Compare(c[0],c[1]);
   check(c.Count==2&&c[0].Rows.Count==2&&x.Left.SequenceEqual(new[]{"P2"})&&x.Flows.Single().To=="Muramana","archive: damaged file skipped, who left is known from the last state");
  }finally{file=old;cacheDir=cache;}
 }

 static SavedBuild Build18(string champion,int level,int focus,int way,params string[] gear){return new SavedBuild{Name="Yone · OYUNCU",Champion=champion,Level=level,Focus=focus,Way=way,Gear=gear};}
 static bool Equal18(SavedBuild a,SavedBuild b){return a.Champion==b.Champion&&a.Level==b.Level&&a.Focus==b.Focus&&a.Way==b.Way&&a.Gear.SequenceEqual(b.Gear);}
 static void Codes18(Action<bool,string> check){
  check(Guide.Items.Values.Select(BuildCode.Id).Distinct().Count()==Guide.Items.Count&&Guide.Champs.Select(c=>BuildCode.Id(c)).Distinct().Count()==19,"code: every item and champion has its own id");
  int n=0;var rnd=new Random(18);var all=Guide.Items.Values.ToArray();Func<Item,string> suffix=i=>{int g=rnd.Next(-1,7);return g<0?"":" "+Rules.Grades[g]+(rnd.Next(3)==0?"":"+"+rnd.Next(11));};
  foreach(var i in all)foreach(var name in i.Work==null?new[]{i.Name.Tr}:new[]{i.Name.Tr,i.Work.Tr})for(int g=-1;g<7;g++)for(int r=-1;r<=10;r++){
   if(g<0&&r>=0||r>=0&&r!=0&&r!=10&&r!=g)continue;var gear=new string[7];gear[(g+1)%7]=name+(g<0?"":" "+Rules.Grades[g]+(r<0?"":"+"+r));var b=Build18("Yone",71,0,-1,gear);if(!Equal18(b,BuildCode.Read(BuildCode.Write(b))))throw new Exception("code item "+gear[(g+1)%7]);n++;
  }
  check(n>5000,n+" single item codes round trip, masterworks and unread quality included");
  n=0;foreach(var c in Guide.Champs)foreach(int level in new[]{1,71,500,100000})for(int f=0;f<4;f++)for(int way=-1;way<3;way++){
   var b=Build18(c.Name,level,f,way,Enumerable.Range(0,7).Select(k=>rnd.Next(6)==0?null:all[rnd.Next(all.Length)]).Select(i=>i==null?null:i.Name.Tr+suffix(i)).ToArray());
   var back=BuildCode.Read(BuildCode.Write(b));if(!Equal18(b,back))throw new Exception("code build "+BuildCode.Write(b));
   if(++n%12==0){var r=Advisor.Analyze(c,Pieces(back.Gear),level,f,way,null,0);if(r.Fit<0||r.Fit>100)throw new Exception("fit");}
  }
  check(n==19*64,n+" whole builds round trip: champion, level, focus, path, items, empty slots");
  // Sabit örnek: ana sürüm ve arkadaş sürümü aynı kodu üretir, ileriki sürümler de açabilmelidir.
  var known=Build18("Yone",142,1,2,"Ebedi Kılıç S+5","Kanlı Kılıç A+10","Meltem","Hepbuz D",null,"Kontun Kılıcı A+10","Sahir Pabuçları A+0");string code=BuildCode.Write(known);
  check(code==Known18,"code: fixed sample stays the same ("+code+")");
  check(Equal18(BuildCode.Read(Known18),known)&&code.Length<=66,"code: fixed sample opens, "+code.Length+" characters");
  var other=Build18("Yone",142,1,2,known.Gear);other.Name="Başka";other.Time=DateTime.Now;check(BuildCode.Write(other)==code,"code: build name and time are not inside");
  // Kopyalama biçimleri
  foreach(var t in new[]{code.ToLowerInvariant(),"  "+code+"\r\n","Bak knk:\n```\n"+code+"\n```\ngüzel build","`"+code+"`",code.Replace('0','O').Replace('1','l').Replace("Ll","LI").Replace("LIl","LI1"),"LI1-"+code.Substring(4).Replace("-","")})if(!Equal18(BuildCode.Read(t),known))throw new Exception("code text "+t);
  check(true,"code: found inside a message, any letter case, O and l typed for 0 and 1");
  // Bozuk kodlar
  const string letters="0123456789ABCDEFGHJKMNPQRSTVWXYZ";int bad=0;
  for(int i=4;i<code.Length;i++){
   if(code[i]=='-')continue;
   foreach(char x in letters)if(x!=code[i]){if(!Refused(code.Substring(0,i)+x+code.Substring(i+1)))throw new Exception("corrupt accepted "+i+x);bad++;}
   if(!Refused(code.Substring(0,i)))throw new Exception("cut accepted "+i);
   if(i+1<code.Length&&code[i+1]!='-'&&code[i+1]!=code[i]&&!Refused(code.Substring(0,i)+code[i+1]+code[i]+code.Substring(i+2)))throw new Exception("swap accepted "+i);
  }
  check(bad==48*31,bad+" one-letter errors, every cut and every swapped pair refused");
  foreach(var t in new[]{null,"","   ","merhaba","LI1","LI1-","LI1-----","LI1-U","LI1-AAAAAA","LI1-AAAAAA-AAAAAA","LI1-"+new string('A',54),"LI1-"+new string('0',60),"LI1-"+new string('Z',3000),new string('L',100000),"LI1-ÇĞİÖŞÜ-ÇĞİÖŞÜ","LI99999999999-AAAAAA","<xml/>","LI1-\0\0\0","\uD83D\uDE00"})if(!Refused(t))throw new Exception("garbage accepted "+t);
  check(true,"code: garbage, empty and very long text refused with a message");
  check(Refused("LI2-"+code.Substring(4),"yeni")&&Refused("LI0-"+code.Substring(4))&&Refused("LI17-AAAAAA","yeni"),"code: another version is named as such");
  // Denetim toplamı doğru ama içeriği geçersiz kodlar: elle uydurulmuş veri.
  int yone=(int)BuildCode.Id(Guide.Champ("Yone")),sword=(int)BuildCode.Id(Guide.ByName("Ebedi Kılıç")),none=(int)Enumerable.Range(1,9999).First(x=>Guide.Items.Values.All(i=>BuildCode.Id(i)!=x)),nobody=Enumerable.Range(1,4095).First(x=>Guide.Champs.All(k=>BuildCode.Id(k)!=x));
  Func<int,int,int,int,int,int,string> one=(champ,level,item,work,grade,refine)=>BuildCode.Raw(champ,12,level,17,0,2,0,2,64,7,item,22,work,1,grade,3,refine,4);
  check(BuildCode.Read(one(yone,71,sword,0,3,7)).Gear[0]=="Ebedi Kılıç A+7","code: hand made valid sample");
  check(Refused(one(nobody,71,sword,0,3,7),"şampiyon")&&Refused(one(yone,71,none,0,3,7),"1 eşya")&&Refused(one(yone,0,sword,0,3,7))&&Refused(one(yone,131071,sword,0,3,7))&&Refused(one(yone,71,sword,0,3,12))&&Refused(one(yone,71,sword,0,7,5))
   &&Refused(BuildCode.Raw(yone,12,71,17,0,2,0,2,127,7,sword,22,0,1,3,3,7,4))&&Refused(BuildCode.Raw(yone,12,71,17,0,2,0,2,0,7,sword,22,0,1,3,3,7,4)),"code: valid checksum with impossible content refused");
  var plain=Guide.Items.Values.First(i=>i.Work==null);check(Refused(one(yone,71,(int)BuildCode.Id(plain),1,3,7),"1 eşya"),"code: masterwork of an item without one refused");
  var odd=Build18("Yone",71,0,-1,"DEMO A","Meltem A",null,null,null,null,null);check(BuildCode.Lost(odd)==1&&BuildCode.Read(BuildCode.Write(odd)).Gear[0]==null&&BuildCode.Read(BuildCode.Write(odd)).Gear[1]=="Meltem A","code: name outside the catalogue leaves its slot empty and is counted");
  // Eski kayda dokunmadan ekleme
  var w=new Desk(new Book(),true);w.coach.Builds.Clear();w.coach.Builds.Add(known);w.mine=known;w.Import(code);w.Import(code);
  check(w.coach.Builds.Count==3&&w.coach.Builds[0]==known&&known.Name=="Yone · OYUNCU"&&w.coach.Builds.Select(x=>x.Name).Distinct().Count()==3&&w.mine==w.coach.Builds[2]&&w.coach.Builds.Skip(1).All(x=>!x.Name.Contains("OYUNCU")),"code: import adds a new build and never overwrites");
  try{w.Import("LI1-AAAAAA");}catch(FormatException){}check(w.coach.Builds.Count==3,"code: refused import changes nothing");
 }
 const string Known18="LI1-4JG08W-ZVKW51-25ZF1Y-9TMG6E-BZ22VS-0FZF1Y-DTCVQ0-SGYGX3";

 static void Screens18(Action<bool,string> check,Desk w,Book book,string tag,string shots,Func<string,Reading> load){
  bool pt=tag=="pt";DateTime b=DateTime.Today.AddHours(1),a=b.AddDays(-1);var old=w.lastRead;
  // Ne değişti
  var one=Enumerable.Range(1,15).Select(i=>Man("DEMO"+i,i,a)).ToArray();
  var two=Enumerable.Range(1,13).Select(i=>i<=4?Man("DEMO"+i,i,b,"2","Muramana A+1"):i==5?Man("DEMO5",7,b,"0","Ruh Zinciri S+2","6","Demir Pabuçlar B"):i==8?Man("DEMO8",8,b,"0","Ebedi Kılıç S+2"):Man("DEMO"+i,i,b)).Concat(new[]{Man("DEMO16",14,b),Man("DEMO17",15,b)}).ToList();
  book.Tab=6;w.liveName="Yone";w.listMode=5;w.dayFor="";
  Action<string,Reading[]> show=(name,files)=>{w.testFiles=files.ToList();w.lastRead=files.Last();w.dayFor="";w.Render();w.ContentAsLayout();w.Shot(FilePath.Combine(shots,tag+"-degisti-"+name+".png"));};
  show("tam",new[]{Day18(a,one),Day18(b,two.ToArray())});var texts=Texts(w.page).ToList();
  check(texts.Any(t=>t.StartsWith(pt?"Desde ontem, 4 jogadores trocaram":"Dünden beri 4 oyuncu “Meltem”"))&&texts.Any(t=>t.Contains("DEMO16"))&&texts.Any(t=>t.Contains("DEMO14")),"change screen says who switched, entered and left "+tag);
  var cut=Day18(b,two.ToArray());cut.Rows.RemoveRange(3,6);show("eksik",new[]{Day18(a,one),cut});texts=Texts(w.page).ToList();
  check(texts.Any(t=>t.Contains("DEMO5")&&t.Contains(pt?"Não contam":"değişiklik sayılmadı")),"change screen names players it could not compare "+tag);
  var none=new Reading{Champion="Yone",Time=a,Rows=one.Take(6).ToList()};show("sirasiz",new[]{none,Day18(b,two.ToArray())});
  show("ayni",new[]{Day18(a,one),Day18(b,Enumerable.Range(1,15).Select(i=>Man("DEMO"+i,i,b)).ToArray())});show("uzak",new[]{Day18(a.AddDays(-9),one),Day18(a.AddDays(-4),two.ToArray())});show("ortak-yok",new[]{Day18(a,one),Day18(b,Man("DEMO99",1,b))});
  show("tek-gun",new[]{Day18(b,one)});texts=Texts(w.page).ToList();check(texts.Any(t=>t.Contains(pt?"segundo dia":"ikinci bir kayıt günü")),"single day is said openly "+tag);
  var ornn=Guide.Items.Values.First(i=>i.Work!=null&&!i.Boots);string pre=Guide.Items["manamune"].Name.Tr,post=Guide.Items["muramana"].Name.Tr;
  show("evrim",new[]{Day18(a,Man("DEMO1",1,a,"0",ornn.Name.Tr+" A+10","1",pre+" A+1"),Man("DEMO2",2,a,"1",pre+" A+1")),Day18(b,Man("DEMO1",1,b,"0",ornn.Work.Tr+" A+10","1",post+" A+1"),Man("DEMO2",2,b,"1",post+" A+1"))});
  show("evrim1",new[]{Day18(a,Man("DEMO1",1,a,"1",pre+" A+1")),Day18(b,Man("DEMO1",1,b,"1",post+" A+1"))});
  w.testFiles=null;w.lastRead=old;w.listMode=0;w.liveName="Lulu";
  // Paylaş satırı, kod penceresi ve kart
  book.Tab=7;w.coachTab=0;var my=Build18("Yone",142,1,-1,Seven.ToArray());w.coach.Builds.Clear();w.coach.Builds.Add(my);w.mine=my;w.Render();w.ContentAsLayout();
  w.shareCode=BuildCode.Write(my);w.shareNote="DEMO";w.shareImage=CardImage(my);w.Render();w.ContentAsLayout();w.Shot(FilePath.Combine(shots,tag+"-paylas.png"),1111,1100);w.shareImage=null;w.Render();my.Level=143;w.Render();
  check(!Texts(w.page).Any(t=>t.Contains("DEMO")),"share note disappears when the build changes "+tag);w.shareNote="";my.Level=142;
  w.PasteCode();var box=Find18<TextBox>((DependencyObject)w.opened.Content);var ok=Find18<Button>((DependencyObject)w.opened.Content);
  box.Text="LI1-AAAAAA";bool refused=!ok.IsEnabled;w.DialogShot(FilePath.Combine(shots,tag+"-kod-bozuk.png"));box.Text=BuildCode.Write(my);check(refused&&ok.IsEnabled,"paste window opens only a valid code "+tag);w.DialogShot(FilePath.Combine(shots,tag+"-kod.png"));
  double low=99;int cards=0;
  foreach(var c in Guide.Champs){
   var set=c.Ways[cards%3].Set.Select(k=>Guide.Items[k].Name.Tr+" "+Rules.Grades[cards%7]+(cards%2==0?"+10":"")).ToArray();if(cards%5==4)set[2]=null;if(cards%6==5)set[3]="DEMO";
   var card=Build18(c.Name,cards==0?100000:140+cards,cards%4,cards%4-1,set);card.Name=c.Name+" · GIZLIOYUNCU";var el=ShareCard(card);var t=Texts(el).ToList();var image=CardImage(card);
   if(t.Any(x=>x.Contains("GIZLIOYUNCU"))||!t.Contains(c.Name)||t.Count(x=>x.Replace("\n","")==BuildCode.Write(card))!=1||!t.Any(x=>x.Contains(pt?"não é dano":"hasar değildir"))||set.Where(x=>x!=null&&x!="DEMO").Any(x=>!t.Contains(Guide.Show(RankRow.Base(x)))))throw new Exception("card text "+c.Name);
   foreach(var x in Blocks18(el).Where(x=>x.Text!="◇")){low=Math.Min(low,x.FontSize);if(x.FontWeight!=FontWeights.Bold)throw new Exception("card weight "+x.Text);}
   if(image.PixelWidth!=CardWidth||image.PixelHeight<560||image.PixelHeight>800||image.Format!=System.Windows.Media.PixelFormats.Bgr24)throw new Exception("card size "+c.Name+" "+image.PixelWidth+"x"+image.PixelHeight);
   if(cards<6)SavePng(image,FilePath.Combine(shots,tag+"-kart-"+c.Key+".png"));cards++;
  }
  check(cards==19&&low>=13,"19 cards "+tag+": champion, items, code and warning, no player name, bold text from "+low);
  var tight=Guide.Items.Values.SelectMany(i=>i.Work==null?new[]{i.ToString()}:new[]{i.ToString(),i.Work.ToString()}).Where(x=>WordWidth(x,13)>134).ToArray();check(tight.Length==0,"every item name fits its card tile "+tag+" "+string.Join(", ",tight));
  var data=ImageData(CardImage(my));check(data.GetDataPresent(DataFormats.Bitmap)&&data.GetDataPresent("PNG"),"clipboard image in two formats "+tag);
 }
 static T Find18<T>(DependencyObject o) where T:DependencyObject{var hit=o as T;if(hit!=null)return hit;foreach(var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()){var x=Find18<T>(k);if(x!=null)return x;}return null;}
 static IEnumerable<TextBlock> Blocks18(DependencyObject o){var t=o as TextBlock;if(t!=null)yield return t;foreach(var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>())foreach(var x in Blocks18(k))yield return x;}
}}
