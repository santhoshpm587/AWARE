using System;
using System.Linq;
using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
public class Journal {
 readonly Tracker tracker;
 Window window;
 StackPanel list=new StackPanel();
 ScrollViewer scroll;
 StackPanel tabs;
 int view;
 public Journal(Tracker t){tracker=t;}
 public void NameSession(Session session){
 var box=new TextBox{Text=session.Name,MaxLength=100,Margin=new Thickness(0,14,0,12)};
 var p=new StackPanel();p.Children.Add(UI.Label("Session name",18));p.Children.Add(box);
 var dialog=UI.Dialog("Aware   /   Session",392,p);
 var save=UI.Button("Save",()=>{tracker.Rename(session,box.Text);dialog.Close();});
 var keep=UI.Button("Keep name",()=>dialog.Close());keep.IsCancel=true;
 save.IsDefault=true;p.Children.Add(UI.Row(save,keep));
 dialog.Loaded+=delegate{box.Focus();box.SelectAll();};dialog.Topmost=true;dialog.ShowDialog();
 if(window!=null)Render();
 }
 public void Open(){
 if(window!=null){window.WindowState=WindowState.Normal;window.Activate();Render();return;}
 var p=new StackPanel{Background=UI.Back};
 p.Children.Add(UI.Row(UI.Label("History     ",23),UI.Button("Refresh",Render)));
 var key=UI.Row();key.Margin=new Thickness(0,10,0,0);
 for(int i=0;i<5;i++){
 var item=UI.Label(i==4?"●  Mind wander":"■  "+names[i]+"        ",13);
 item.Foreground=i==4?UI.Brush("#FFDA82"):colors[i];key.Children.Add(item);
 }
 p.Children.Add(key);
 tabs=UI.Row();
 foreach(string label in new[]{"Sessions","Daily","Weekly"}){
 int i=tabs.Children.Count;tabs.Children.Add(UI.Button(label,()=>{view=i;Render();}));
 }
 tabs.Margin=new Thickness(0,12,0,12);p.Children.Add(tabs);
 scroll=new ScrollViewer{Height=Math.Max(170,Math.Min(520,SystemParameters.WorkArea.Height-245)),Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 p.Children.Add(scroll);
 window=UI.Dialog("Aware   /   History",790,p);window.Closed+=delegate{window=null;list=new StackPanel();};
 Render();window.Show();window.Activate();
 }
 public static string Totals(IEnumerable<Session> sessions){
 // Allocate the leftover whole second to the larger fractional component.
 const long unit=TimeSpan.TicksPerSecond;
 long focus=sessions.Sum(x=>x.Focus.Ticks), away=sessions.Sum(x=>x.Away.Ticks);
 long rest=sessions.Sum(x=>x.Planned);
 if(rest>0||sessions.Any(s=>s.FixedRun || s.UntrackedTicks>0))return "Focus   "+Time(focus)+"      Away   "+Time(away)+"      Break   "+Time(rest)+"      Elapsed   "+Time(sessions.Sum(x=>x.ElapsedTicks));
 long total=(focus+away)/unit, work=focus/unit;
 if(work+away/unit<total && focus%unit>=away%unit)work++;
 return "Focus  "+UI.Time(TimeSpan.FromSeconds(work))+"      Away  "+UI.Time(TimeSpan.FromSeconds(total-work))+"      Elapsed  "+UI.Time(TimeSpan.FromSeconds(total));
 }
 static string Count(int n,string label){return n+" "+label+(n==1?"":"s");}
 void Render(){
 scroll.ScrollToTop();
 for(int i=0;i<tabs.Children.Count;i++){
 var tab=(Button)tabs.Children[i];
 if(i==view){tab.Background=UI.Ink;tab.Foreground=UI.Back;}
 else{tab.ClearValue(Control.BackgroundProperty);tab.ClearValue(Control.ForegroundProperty);}
 }
 list.Children.Clear();var all=tracker.Records().ToList();
 if(view==0){
 if(all.Count==0)list.Children.Add(UI.Label("Start a session to see your timeline.",14,true));
 foreach(var s in all){
 var b=UI.Button(s.Start.ToString("dd MMM yyyy   HH:mm")+"     "+s.Name+(s.End==default(DateTime)?"   /   LIVE":""),()=>Detail(s));
 b.ToolTip=s.Name;b.MaxWidth=680;b.HorizontalAlignment=HorizontalAlignment.Left;list.Children.Add(b);
 Timeline(s);AddStats(new[]{s});
 }
 return;
 }
 var rows=all.SelectMany(s=>SpanRow.Read(s)).Concat(all.Where(s=>s.FixedRun).SelectMany(s=>SpanRow.Read(s,true))).Concat(tracker.Master.Records().SelectMany(s=>SpanRow.Read(s,true))).ToList();
 var days=rows.GroupBy(x=>x.From.Date).ToDictionary(g=>g.Key,g=>new Report(g));
 if(days.Count==0)list.Children.Add(UI.Label("Start master or focus to see your totals.",14,true));
 if(view==1){
 foreach(var pair in days.OrderByDescending(x=>x.Key)){
 var date=pair.Key;var report=pair.Value;
 Heading(date.ToString("dddd, d MMM yyyy"));
 var events=all.SelectMany(x=>x.Events).Where(e=>e.At.Date==date).ToList();
 DayBar(report,events);
 Breakdown(report);
 Info(Count(report.Rows.Where(x=>x.Kind!=3).Select(x=>x.Source).Distinct().Count(),"session")+"     ·     "+Count(events.Count(e=>e.Kind==Activity.Wander),"mind wander")+"     ·     "+Count(events.Count(e=>e.Kind==Activity.Leave),"distraction"));
 Report prior;days.TryGetValue(date.AddDays(-1),out prior);
 if(prior!=null&&prior.Master>0&&report.Master>0){
 var badge=UI.Label((report.Earned(prior,tracker.Threshold)?"★   Daily goal reached     ":"")+ (report.Rate-prior.Rate).ToString("+0.0;-0.0;0")+" points vs yesterday   /   Goal +"+tracker.Threshold,13);
 badge.Foreground=report.Earned(prior,tracker.Threshold)?UI.Brush("#71E5AD"):UI.Dim;list.Children.Add(badge);
 }
 }
 }else foreach(var week in days.Keys.GroupBy(d=>d.AddDays(-((int)d.DayOfWeek+6)%7)).OrderByDescending(g=>g.Key)){
 Heading("Week of "+week.Key.ToString("d MMM yyyy"));
 var report=new Report(week.SelectMany(d=>days[d].Rows));
 Breakdown(report);
 Info("Daily hours   /   Focus, away and planned breaks across all sessions, plus untracked time");
 long max=week.Max(d=>days[d].Total+days[d].Inside[3]);
 for(int j=0;j<7;j++){
 var date=week.Key.AddDays(j);Report day;
 var c=Track(456,16);var label=UI.Label(date.ToString("ddd dd"),12,true);label.Width=66;
 string total="   —";
 if(days.TryGetValue(date,out day)){
 long pos=0;
 for(int k=0;k<4;k++){
 long n=k==3?day.Inside[3]+day.All[4]:day.All[k];
 Block(c,pos,n,max,k,names[k]+"   "+Time(n));pos+=n;
 }
 total="    "+Time(pos)+(day.Master>0?"    "+day.Rate.ToString("0")+"% focus":"");
 }
 list.Children.Add(UI.Row(label,c,UI.Label(total,12)));
 }
 var previous=new Report(rows.Where(x=>x.From>=week.Key.AddDays(-7)&&x.From<week.Key));
 if(previous.Master>0&&report.Master>0)Info((report.Rate-previous.Rate).ToString("+0.0;-0.0;0")+" focus points vs previous week");
 }
 }
 static readonly string[] names={"Focus","Away","Break","Untracked"};
 static readonly Brush[] colors={UI.Brush("#96B6FF"),UI.Brush("#F1977A"),UI.Brush("#7BD5C9"),UI.Brush("#60606E")};
 static string Time(long n){return UI.Time(TimeSpan.FromTicks(n));}
 void Heading(string title){
 var t=UI.Label(title,18);t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,17,0,6);list.Children.Add(t);
 }
 void Info(string text){
 var t=UI.Label(text,13,true);t.Margin=new Thickness(0,3,0,3);t.TextWrapping=TextWrapping.Wrap;list.Children.Add(t);
 }
 void Breakdown(Report r){
 var cards=UI.Row();
 for(int k=0;k<4;k++){
 var panel=new StackPanel();
 var caption=UI.Label(k==3?"MASTER TIME":names[k].ToUpperInvariant()+"   /   ALL SESSIONS",10,true);
 var value=UI.Label(Time(r.All[k]),20);
 value.FontFamily=new FontFamily("Consolas");value.Foreground=k==3?UI.Ink:colors[k];
 panel.Children.Add(caption);panel.Children.Add(value);
 cards.Children.Add(new Border{Width=164,Padding=new Thickness(12,9,8,9),Background=UI.Brush("#232329"),CornerRadius=new CornerRadius(6),Margin=new Thickness(0,4,8,9),Child=panel});
 }
 list.Children.Add(cards);
 if(r.All[4]>0)Info("Standalone untracked   "+Time(r.All[4]));
 if(r.Master==0){Info("Master was off");return;}
 list.Children.Add(UI.Label(""+r.Rate.ToString("0.0")+"% of master focused     /     "+Time(r.Inside[1]+r.Inside[3])+" away or untracked",15));
 var c=Track(680,10);long pos=0;
 for(int i=0;i<4;i++){Block(c,pos,r.Inside[i],r.Master,i,names[i]+"   "+Time(r.Inside[i]));pos+=r.Inside[i];}
 list.Children.Add(c);
 Info("Within master     Focus  "+Time(r.Inside[0])+"     Away  "+Time(r.Inside[1])+"     Break  "+Time(r.Inside[2])+"     Untracked  "+Time(r.Inside[3]));
 }
 static Canvas Track(double width,double height){
 return new Canvas{Width=width,Height=height,Background=UI.Brush("#2C2C34"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,8)};
 }
 static void Block(Canvas c,long offset,long length,long total,int kind,string tip){
 if(length<=0||total<=0)return;
 var b=new Border{Width=Math.Max(1,c.Width*length/total),Height=c.Height,Background=colors[Math.Min(kind,3)],ToolTip=tip};
 Canvas.SetLeft(b,c.Width*offset/total);c.Children.Add(b);
 }
 static void Dot(Canvas c,long n,long total,Entry e){
 var b=new Border{Width=9,Height=9,CornerRadius=new CornerRadius(5),Background=UI.Brush("#FFDA82"),BorderBrush=UI.Back,BorderThickness=new Thickness(1),ToolTip="Wander   "+e.At.ToString("HH:mm:ss.fff")};
 Canvas.SetLeft(b,Math.Max(0,Math.Min(c.Width-9,c.Width*n/Math.Max(1,total)-4)));Canvas.SetTop(b,-4);c.Children.Add(b);
 }
 void DayBar(Report r,List<Entry> events){
 var c=Track(680,18);long day=TimeSpan.TicksPerDay;
 foreach(var x in r.Rows.OrderByDescending(x=>x.Kind))
 Block(c,x.From.TimeOfDay.Ticks,x.Length,day,x.Kind,names[Math.Min(x.Kind,3)]+"   "+x.From.ToString("HH:mm:ss")+" – "+x.To.ToString("HH:mm:ss"));
 foreach(var e in events.Where(e=>e.Kind==Activity.Wander))Dot(c,e.At.TimeOfDay.Ticks,day,e);
 list.Children.Add(c);
 var axis=new Grid{Width=680,HorizontalAlignment=HorizontalAlignment.Left};
 for(int i=0;i<5;i++){var t=UI.Label((i*6).ToString("00")+":00",11,true);t.HorizontalAlignment=HorizontalAlignment.Left;t.Margin=new Thickness(162*i,0,0,0);axis.Children.Add(t);}
 list.Children.Add(axis);
 }
 void Timeline(Session s){
 var c=Track(680,18);
 if(s.FixedRun)Block(c,0,s.ElapsedTicks,s.ElapsedTicks,3,"Untracked");
 foreach(var x in SpanRow.Read(s))Block(c,x.Offset,x.Length,s.ElapsedTicks,x.Kind,names[Math.Min(x.Kind,3)]+"   "+x.From.ToString("HH:mm:ss")+" – "+x.To.ToString("HH:mm:ss")+"   ·   "+Time(x.Length));
 foreach(var e in s.Events.Where(e=>e.Kind==Activity.Wander))Dot(c,e.OffsetTicks,s.ElapsedTicks,e);
 list.Children.Add(c);
 }
 void AddStats(IEnumerable<Session> group){
 var run=group.First();
 if(!run.FixedRun && run.UntrackedTicks>0)Info("Untracked   "+Time(run.UntrackedTicks));
 if(run.FixedRun)Info("Master   "+run.Start.ToString("dd MMM HH:mm:ss")+" → "+run.MasterEndUtc.ToLocalTime().ToString("dd MMM HH:mm:ss")+"     ·     Untracked  "+Time(run.UntrackedTicks)+(run.MealUsed>0?"     ·     Meal #"+run.MealUsed:""));
 list.Children.Add(UI.Label(Totals(group)));
 var row=UI.Label(Count(group.Sum(s=>s.Wanders),"mind wander")+"      "+Count(group.Sum(s=>s.Breaks),"timed distraction"),13,true);
 row.Margin=new Thickness(0,3,0,17);list.Children.Add(row);
 }
 void Detail(Session s){
 scroll.ScrollToTop();
 list.Children.Clear();var nav=UI.Row(UI.Button("Back",Render));
 if(s.End!=default(DateTime))nav.Children.Add(UI.Button("Rename",()=>NameSession(s)));
 list.Children.Add(nav);
 var name=UI.Label(s.Name,19);name.TextWrapping=TextWrapping.Wrap;list.Children.Add(name);Timeline(s);
 AddStats(new[]{s});
 list.Children.Add(UI.Label(s.Plan!=null?"Pomodoro   ·   "+s.Plan.Rounds+" rounds   ·   "+s.Plan.Work+"/"+s.Plan.Rest+(s.Plan.MealRound>0?"   ·   Meal round "+s.Plan.MealRound:""):s.TargetTicks==0?"Stopwatch":"Target  "+UI.Time(s.Target)+"     Overtime  "+UI.Time(s.Overtime)));
 foreach(var e in s.Events){
 var row=UI.Label(e.At.ToString("yyyy-MM-dd   HH:mm:ss.fff")+"      "+e.Text,13,true);
 row.Margin=new Thickness(0,7,0,0);list.Children.Add(row);
 }
 }
}
