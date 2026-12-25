using System;using System.Drawing;using System.Drawing.Imaging;using System.IO;using ClaudeMeter;
class T{
 static string J(string pct,string sev){return "{\"type\":\"system\"}\n{\"type\":\"assistant\",\"usage_report\":{\"session\":{},\"rate_limits\":{\"limits\":[{\"kind\":\"session\",\"group\":\"session\",\"percent\":34,\"resets_at\":\"2027-01-01T02:00:30.123456+00:00\",\"severity\":\"normal\",\"is_active\":false},{\"kind\":\"weekly_all\",\"group\":\"weekly\",\"percent\":"+pct+",\"resets_at\":\"2027-01-04T05:00:00Z\",\"severity\":\""+sev+"\",\"is_active\":true},{\"kind\":\"weekly_scoped\",\"group\":\"weekly\",\"percent\":2,\"resets_at\":null,\"scope\":{\"model\":{\"display_name\":\"Fable\"}},\"severity\":\"normal\"}],\"extra_usage\":{\"is_enabled\":true,\"monthly_limit\":5000,\"used_credits\":1240,\"utilization\":24.8,\"currency\":\"USD\"}}}}\n";}
 static int bad;static void Eq(object a,object b,string n){if(!Equals(a,b)){bad++;Console.WriteLine("FAIL "+n+": "+a+" != "+b);}}
 static void Main(string[] a){
  if(a[0]=="swap"){ // replaces this very program with the file a[1], the way an update does
   try{Updater.Install(new Updater.Release{Url=new Uri(a[1]).AbsoluteUri,Sha256=new string('0',64)});Environment.Exit(2);}catch(IOException){}
   if(File.Exists(System.Windows.Forms.Application.ExecutablePath+".new"))Environment.Exit(3);
   Updater.Install(new Updater.Release{Url=new Uri(a[1]).AbsoluteUri,Sha256=a[2]});Environment.Exit(0);}
  var now=new DateTime(2027,1,1,0,0,0,DateTimeKind.Utc);Rectangle x,y;
  var r=UsageReader.Parse(J("60.2","warning"));
  Eq(r.Limits.Count,3,"rows");Eq(r.Limits[0].Name,"Session","n");Eq(r.Limits[2].Name,"Fable","n2");
  Eq(Painter.Percent(r.Limits[1],false),"39%","left");Eq(Painter.Percent(r.Limits[1],true),"61%","used");
  Eq(Painter.Countdown(r.Limits[0].ResetsAt.Value,now),"2h 0m","cd");Eq(Painter.Countdown(r.Limits[1].ResetsAt.Value,now),"3d 5h","cd2");
  Eq(r.ExtraUsed,12.4,"extra");Eq(r.ExtraLimit,50.0,"cap");
  Eq(UsageReader.Parse("{\"type\":\"assistant\",\"usage_report\":{\"rate_limits\":null}}"),null,"null");Eq(UsageReader.Parse("junk usage_report {"),null,"junk");Eq(UsageReader.Parse(""),null,"empty");
  Eq(r.Limits[0].Expired(now.AddHours(3)),true,"exp");
  var al=new Alert{Kind="weekly_all",Left=25};var L=new Limit{Kind="weekly_all",Used=70,ResetsAt=now.AddDays(3)};
  Eq(al.Check(L,now),false,"30 left");L.Used=75;Eq(al.Check(L,now),true,"25 left fires");Eq(al.Check(L,now),false,"once");
  L.ResetsAt=now.AddDays(3).AddSeconds(2);L.Used=80;Eq(al.Check(L,now),false,"jitter");L.ResetsAt=now.AddDays(10);Eq(al.Check(L,now.AddDays(7)),true,"new window");
  L.Used=1;al.Check(L,now);L.Used=90;Eq(al.Check(L,now),true,"rearmed");Eq(new Alert{Kind="session",Left=50}.Check(L,now),false,"other kind");Eq(new Alert{Kind="weekly_all",Left=50,On=false}.Check(L,now),false,"off");
  L=new Limit{Kind="weekly_all",Used=80,ResetsAt=now.AddDays(3)};al=new Alert{Kind="weekly_all",Left=25};al.Check(L,now);L.ResetsAt=null;Eq(al.Check(L,now),false,"no reset time");L.ResetsAt=now.AddDays(3);Eq(al.Check(L,now),false,"time is back");
  L.ResetsAt=null;al=new Alert{Kind="weekly_all",Left=25};Eq(al.Check(L,now),true,"fires without time");L.ResetsAt=now.AddDays(3);Eq(al.Check(L,now),false,"time arrives later");
  string H=new string('a',64);Func<string,string> rel=u=>"{\"tag_name\":\"v1.2.0\",\"assets\":[{\"name\":\"ClaudeMeter.exe\",\"browser_download_url\":\""+u+"\",\"digest\":\"sha256:"+H+"\"}]}";
  var R=Updater.Parse(rel("https://github.com/"+Updater.Repo+"/releases/download/v1.2.0/ClaudeMeter.exe"));Eq(R.Version,new Version(1,2,0),"ver");Eq(R.Sha256,H,"sha");
  Eq(Updater.Parse(rel("https://evil.example/x.exe")).Url,null,"other host");Eq(Updater.Parse("{\"tag_name\":\"v1.2.0\",\"assets\":[]}").Url,null,"no files yet");Eq(Updater.Parse("{}"),null,"none");
  Eq(Updater.IsNewer(new Version(1,2),new Version(1,1,9,0)),true,"newer");Eq(Updater.IsNewer(new Version(1,0,0),new Version(1,0,0,0)),false,"same");
  Eq(Settings.DefaultAlerts().Count,4,"defaults");
  var da=Settings.DefaultAlerts();var ls=new System.Collections.Generic.List<Limit>{new Limit{Kind="session",Name="Session",Used=96,ResetsAt=now.AddHours(2)},new Limit{Kind="weekly_all",Name="Weekly",Used=92,ResetsAt=now.AddDays(3)}};
  Eq(Alert.Lines(da,ls,now).Count,0,"nothing passed yet");foreach(var l0 in ls)foreach(var a0 in da)a0.Check(l0,now);Eq(Alert.Lines(da,ls,now).Count,2,"both limits in one warning");
  Eq(Alert.Lines(da,ls,now)[0].StartsWith("Session: 4% left. Resets in 2h"),true,"warning text");Eq(Alert.Lines(da,ls,now.AddHours(3)).Count,1,"a reset limit leaves the warning");
  Action<string,View,float> d=(n,v,s)=>{v.Now=now;using(var b=Painter.Draw(v,s,out x,out y))b.Save(Path.Combine(a[0],n+".png"),ImageFormat.Png);};
  d("1full",new View{State=State.Ready,Report=r},1);d("2full",new View{State=State.Ready,Report=r},2);
  d("3small",new View{State=State.Ready,Report=r,Compact=true},2);d("4setup",new View{State=State.NotInstalled},2);
  d("5stale",new View{State=State.Failed,Report=UsageReader.Parse(J("91","critical")),Stale=true,ShowUsed=true},1.5f);
  d("6crit",new View{State=State.Ready,Report=UsageReader.Parse(J("91","critical"))},1);
  foreach(int z in new[]{16,24,32,48,64,256})Painter.IconImage(z,0.75).Save(Path.Combine(a[0],"icon"+z+".png"),ImageFormat.Png);
  Action<string,Bitmap> k=(n,b)=>{using(b)b.Save(Path.Combine(a[0],n+".png"),ImageFormat.Png);};
  foreach(int z in new[]{36,44,66})k("strip"+z,Painter.DrawStrip(new View{State=State.Ready,Report=r,Now=now},1,z));
  k("strip_crit",Painter.DrawStrip(new View{State=State.Ready,Report=UsageReader.Parse(J("91","critical")),Now=now,ShowUsed=true},1,44));
  k("strip_setup",Painter.DrawStrip(new View{State=State.SignedOut,Now=now},1,44));
  k("notice",Painter.DrawNotice("Weekly usage is running low",new[]{"24% left. Resets in 3d 4h."},1));
  k("details",Painter.DrawNotice("Claude usage",new[]{"Session: 66% left, resets in 2h 5m","Weekly: 39% left, resets in 3d 4h","Updated just now"},1));
  var pj=Project.Parse("A","# A\r\n- [x] one\r\n- [ ] two\r\n  * [X] three\r\n[ ] no\r\n- [link](x)\r\nProgress: 90%");Eq(pj.Done,2,"done");Eq(pj.Total,3,"steps");Eq(pj.Percent,66,"steps percent");
  Eq(Project.Parse("B","notes\n**Progress:** 40 %\n").Percent,40,"by hand");Eq(Project.Parse("B","no number, in progress"),null,"no progress");Eq(Project.Parse("B","Progress: 400%").Percent,100,"cap");
  string pd=Path.Combine(Path.GetTempPath(),"cm"+Guid.NewGuid());Eq(Project.Load(pd).Count,0,"no folder");Eq(Project.Add(pd," Kitchen: job? "),null,"add");Eq(Project.Add(pd,"Kitchen job")!=null,true,"twice");Eq(Project.Add(pd," ?. ")!=null,true,"no name");
  var pl=Project.Load(pd);Eq(pl.Count,1,"one");Eq(pl[0].Name,"Kitchen job","clean name");File.AppendAllText(pl[0].Path,"my notes");pl[0].SetPercent(35);pl=Project.Load(pd);Eq(pl[0].Percent,35,"set");Eq(File.ReadAllText(pl[0].Path).EndsWith("my notes"),true,"notes kept");
  string pb1=pd+"in";Directory.CreateDirectory(pb1);File.WriteAllText(pb1+"/Kitchen job.md","- [x] a\n- [ ] b");File.WriteAllText(pb1+"/letter.txt","Dear Bob");Project.Collect(pb1,pd,true);
  Eq(Project.Parse("t","- [x ] a\n- [\u2713] b\n- [\u2705] c\n- [] d\n- [ ] e").Done,3,"other ticks");
  string fin=pd+"fin";Directory.CreateDirectory(fin);File.WriteAllText(fin+"/a.md","# T [ ]\n- [x] a\n- [ ] b [ ] z\n1. [] c\n");var fp=Project.Load(fin)[0];Eq(fp.Percent,33,"before finish");fp.Finish();Eq(File.ReadAllText(fin+"/a.md"),"# T [ ]\n- [x] a\n- [x] b [ ] z\n1. [x] c\n","finish ticks every step");Eq(Project.Load(fin)[0].Percent,100,"finished");
  Eq(Project.Load(pd)[0].Percent,50,"newer list wins");Eq(File.Exists(pb1+"/Kitchen job.md"),false,"taken in");Eq(File.Exists(pb1+"/letter.txt"),true,"other files stay");File.Delete(pb1+"/letter.txt");Project.Collect(pb1,pd,true);Eq(Directory.Exists(pb1),false,"empty folder goes");Project.Collect(pb1,pd,true);
  File.WriteAllText(pd+"/Done.md","- [x] a");Project.ClearFinished(pd,DateTime.UtcNow.AddHours(23));Eq(File.Exists(pd+"/Done.md"),true,"kept a day");Project.ClearFinished(pd,DateTime.UtcNow.AddHours(25));Eq(File.Exists(pd+"/Done.md"),false,"cleared");Eq(File.Exists(pd+"/Kitchen job.md"),true,"unfinished stays");
  Directory.Delete(pd,true);
  var cw=new ChatWatch();string cj="note\n[{\"cwd\":\"C:\\\\work\\\\site\",\"kind\":\"background\",\"id\":\"a1\",\"state\":\"working\",\"status\":\"busy\"},{\"cwd\":\"C:\\\\x\",\"kind\":\"interactive\",\"pid\":7,\"status\":\"waiting\",\"name\":\"Fix login\"},{\"cwd\":\"C:\\\\x\",\"kind\":\"interactive\",\"pid\":8,\"status\":\"idle\"},{\"cwd\":\"C:\\\\me\",\"kind\":\"interactive\",\"pid\":9,\"status\":\"busy\"},{\"cwd\":\"C:\\\\y\",\"id\":\"old\",\"state\":\"done\"}]";
  cw.Update(cj,"C:\\me",now);var chl=cw.Now(now);Eq(chl.Count,2,"chats at work");Eq(chl[0].Name+chl[0].State,"siteWORKING","chat 1");Eq(chl[1].Name+chl[1].State,"Fix loginWAITING","chat 2");
  cw.Update("unknown option",  "C:\\me",now);Eq(cw.Now(now).Count,2,"no answer keeps them");cw.Update("[{\"cwd\":\"C:\\\\work\",\"id\":\"a1\",\"state\":\"failed\"}]","C:\\me",now);chl=cw.Now(now.AddMinutes(9));Eq(chl[0].State,"FAILED","failed");Eq(chl[1].State,"DONE","ended");Eq(cw.Now(now.AddMinutes(11)).Count,0,"forgotten");
  var ps=new System.Collections.Generic.List<Project>{new Project{Name="Claude Meter",Percent=80,Done=8,Total=10},new Project{Name="Red Seal study hub and exams",Percent=35},new Project{Name="Website",Percent=100},new Project{Name="Fix login",State="WAITING"},new Project{Name="site",State="WORKING"}};
  int bw=0;for(int i=0;i<5;i++)foreach(bool sm in new[]{false,true}){var pv=new View{State=State.Ready,Report=r,Now=now,Projects=ps,ProjectAt=i,Compact=sm};var pb=Painter.Draw(pv,2,out x,out y);if(!sm){if(i>0)Eq(pb.Width,bw,"steady width");bw=pb.Width;}
   k("proj"+(sm?"s":"f")+i,pb);if(!sm)k("projt"+i,Painter.DrawStrip(pv,2,88));}
  Eq(Theme.Named("nonsense").Name,"Hey Claude","unknown theme");Eq(Theme.Named(null).Name,"Hey Claude","no theme");Eq(Theme.All[1].Name,"Hey Claude Light","second theme");Eq(new Settings().Theme,"Hey Claude","default theme");
  var pages=new System.Collections.Generic.List<string>();foreach(Theme th in Theme.All)if(!pages.Contains(th.Set))pages.Add(th.Set);Eq(string.Join(",",pages),"Hey Claude,Imperium,More 40K,Anime","pages");Eq(Theme.All.FindAll(q=>q.Clean).Count,2,"clean themes");
  foreach(Theme th in Theme.All){Theme.Now=Theme.Named(th.Name);Eq(Theme.Now,th,"theme "+th.Name);string n=th.Name.Replace(" ","").ToLower();
   k("theme_"+n+"_bar",Painter.Draw(new View{State=State.Ready,Report=r,Now=now},2,out x,out y));
   k("theme_"+n+"_strip",Painter.DrawStrip(new View{State=State.Ready,Report=r,Now=now},2,88));k("theme_"+n+"_strip1",Painter.DrawStrip(new View{State=State.Ready,Report=r,Now=now},1,44));
   k("theme_"+n+"_note",Painter.DrawNotice("Weekly usage is running low",new[]{"24% left. Resets in 3d 4h."},2));
   k("theme_"+n+"_icon",Painter.IconImage(16,0.5));k("theme_"+n+"_dial",Painter.IconImage(256,0.6));}
  Theme.Now=Theme.All[0];Eq(Theme.All.Count,24,"themes");Eq(Theme.All.FindAll(q=>q.Set=="Anime").Count,7,"anime");
  var names=new System.Collections.Generic.HashSet<string>();foreach(Theme th in Theme.All)Eq(names.Add(th.Name),true,"name twice "+th.Name);
  foreach(bool sm in new[]{false,true})foreach(float cl in new[]{0f,0.5f,1f}){var cv=new View{State=State.Ready,Report=r,Now=now,Compact=sm,Clear=cl};var cb=Painter.Draw(cv,1,out x,out y);
   int pa=cb.GetPixel(cb.Width-32-34,16).A;Eq(cl==0?pa==255:cl==1?pa>=3&&pa<=6:pa>120&&pa<136,true,"plate alpha "+pa+" at "+cl);Eq((int)cb.GetPixel(31,31).A,255,"dial stays");k("clear"+(sm?"s":"f")+(int)(cl*100),cb);
   k("cleart"+(int)(cl*100),Painter.DrawStrip(cv,1,44));}
  Func<Bitmap,Bitmap,int> differ=(m,n)=>{int c=0;for(int i=0;i<m.Width;i++)for(int j=0;j<m.Height;j++)if(m.GetPixel(i,j)!=n.GetPixel(i,j))c++;m.Dispose();n.Dispose();return c;};
  var kinds=new System.Collections.Generic.HashSet<Motion>();
  foreach(Theme th in Theme.All){Theme.Now=th;Eq(kinds.Add(th.Motion),true,"motion twice "+th.Name);string n=th.Name.Replace(" ","").ToLower();
   using(var sc=Painter.Build(new View{State=State.Ready,Report=r,Now=now},1.5f,out x,out y)){Eq(differ(sc.Render(-1),sc.Render(-1)),0,"still "+th.Name);Eq(differ(sc.Render(7),sc.Render(7)),0,"steady "+th.Name);Eq(differ(sc.Render(7),sc.Render(7.4))>60,true,"moves "+th.Name);
    foreach(double q in new[]{0,1e4,3e7})sc.Render(q).Dispose();k("move_"+n+"_bar",sc.Render(8.3));}
   using(var sc=Painter.BuildStrip(new View{State=State.Ready,Report=r,Now=now},44))k("move_"+n+"_strip",sc.Render(8.3));}
  // The voice moves the ribbon, and it calms down again.
  Theme.Now=Theme.All[0];using(var sc=Painter.Build(new View{State=State.Ready,Report=r,Now=now},1.5f,out x,out y)){Mover.Level=0;for(int i=0;i<60;i++)Mover.Listen(0.05);Eq(Mover.Loud,false,"quiet");int slow=Mover.Pause(sc,5);var calm=sc.Render(7);
   Mover.Level=0.9f;for(int i=0;i<40;i++)Mover.Listen(0.05);Eq(Mover.Loud,true,"loud");Eq(Mover.Pause(sc,5)<slow,true,"more pictures while it talks");var talk=sc.Render(7);talk.Save(Path.Combine(a[0],"level.png"),ImageFormat.Png);int far=differ(calm,talk);Eq(far>4000,true,"the voice moves the ribbon "+far);
   Mover.Level=5;Mover.Listen(1);sc.Render(7).Dispose();Mover.Level=-3;Mover.Listen(double.NaN);Mover.Listen(-9);sc.Render(7).Dispose();Mover.Level=0;for(int i=0;i<80;i++)Mover.Listen(0.05);Eq(Mover.Loud,false,"quiet again");}
  // Numbers run to their new value, and the ring follows.
  Func<double,View> used=u=>new View{State=State.Ready,Now=now,Report=new Report{Limits=new System.Collections.Generic.List<Limit>{new Limit{Kind="weekly_all",Name="Weekly",Used=u,ResetsAt=now.AddDays(3)}}}};
  using(var fl=new Flow()){Func<View,double> says=q=>q.Used(q.Report.Limits[0]);Eq(says(fl.At(used(10),5,false)),10.0,"the first number is there at once");Eq(fl.Busy,false,"nothing runs");
   double n0=says(fl.At(used(60),8,false)),n1=says(fl.At(used(60),8.3,false)),n2=says(fl.At(used(60),8.6,false));Eq(n0==10&&n1>20&&n1<n2&&n2<60,true,"it runs "+n0+" "+n1+" "+n2);Eq(fl.Busy,true,"runs");
   using(var sc=Painter.Build(fl.At(used(60),8.6,false),1,out x,out y)){double ring=sc.Left;Eq(Math.Abs(ring-(1-n2/100))<0.001,true,"the ring follows");int steps=0;for(double q=8.6;q<9.2;q+=0.01)if(fl.Step(sc,q))steps++;Eq(steps>0&&steps<60,true,"new letters only for a new number "+steps);Eq(fl.Busy,false,"arrived");}
   Eq(says(fl.At(used(60),9.5,false)),60.0,"arrived at");Eq(says(fl.At(used(20),10,true)),20.0,"at once when nothing may move");
   fl.At(new View{State=State.Loading,Now=now},11,false);Eq(says(fl.At(used(77),12,false)),77.0,"after a pause it starts anew");}
  // One theme melts into the next, also when the new bar is narrower.
  using(var fl=new Flow()){Func<string,Scene> bar=q=>{Theme.Now=Theme.Named(q);return Painter.Build(new View{State=State.Ready,Report=r,Now=now},1,out x,out y);};
   using(var one=bar("Imperium"))using(var two=bar("Hidden Leaf")){Eq(one.Size.Width>two.Size.Width,true,"widths differ");fl.Leave(one,5);Eq(fl.Busy,true,"melts");Eq(differ(fl.Paint(two,5).Copy(),one.Render(5)),0,"starts as the old one");
    var half=fl.Paint(two,5.35).Copy();Eq(half.Width,one.Size.Width,"as wide as the wider one");half.Save(Path.Combine(a[0],"melt.png"),ImageFormat.Png);Eq(differ((Bitmap)half.Clone(),one.Render(5))>9000,true,"half way");half.Dispose();Eq(differ(fl.Paint(two,6).Copy(),two.Render(6)),0,"ends as the new one");Eq(fl.Busy,false,"melted");
    fl.Leave(two,7);Eq(differ(fl.Paint(one,7).Copy(),one.Render(7))>9000,true,"and back");Eq(differ(fl.Paint(one,-1).Copy(),one.Render(-1)),0,"no melting when nothing may move");}}
  // Many pictures take no more memory than a few, and nothing is drawn outside the plate.
  foreach(string q in new[]{"Hey Claude","Imperial Fists","Demon Slayer","Adeptus Mechanicus"}){Theme.Now=Theme.Named(q);using(var sc=Painter.Build(new View{State=State.Ready,Report=r,Now=now},1,out x,out y)){for(int i=0;i<20;i++)sc.Paint(i);long mem=GC.GetTotalMemory(true);for(int i=0;i<400;i++)sc.Paint(20+i*0.03);mem=GC.GetTotalMemory(true)-mem;Eq(mem<300000,true,"memory "+q+" "+mem);
    int spill=0;var still=sc.Render(-1);for(double q2=0;q2<30;q2+=1.7)using(var b=sc.Render(q2))for(int i=0;i<b.Width;i+=3)for(int j=0;j<b.Height;j++)if((j<sc.Plate.Top-1||j>sc.Plate.Bottom+1)&&i>62&&i<b.Width-64&&b.GetPixel(i,j)!=still.GetPixel(i,j))spill++;still.Dispose();Eq(spill,0,"outside the plate "+q);}}
  // The cards of the theme window.
  foreach(Theme th in Theme.All){Theme.Now=th;using(var sc=Painter.BuildCard(328,80,1,true))k("card_"+th.Name.Replace(" ","").ToLower(),sc.Render(6));}
  Theme.Now=Theme.All[0];var ts=new Settings{SwitchHours=5,ThemeSince=now.Ticks};
  Eq(MeterForm.ThemeIsDue(ts,now.AddHours(4.9)),false,"theme stays");Eq(MeterForm.ThemeIsDue(ts,now.AddHours(5)),true,"theme changes");Eq(MeterForm.ThemeIsDue(ts,now.AddHours(-1)),true,"clock set back");
  Eq(TransparencyForm.Whole(0),(byte)255,"solid");Eq(TransparencyForm.Whole(50),(byte)128,"half");Eq(TransparencyForm.Whole(100),(byte)26,"never gone");
  Console.WriteLine(bad==0?"all checks passed":bad+" failed");Environment.Exit(bad==0?0:1);}}
