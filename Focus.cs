using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Media;

public class Goal { public string Duration="25:00"; public bool Countdown,Pomodoro; public Rhythm Plan=new Rhythm(); public int Threshold=2; }
public class FocusWidget:Widget{
 readonly Tracker tracker;
 readonly TextBlock clock=UI.Label("",19), status=UI.Label("",11,true), counts=UI.Label("",11), details=UI.Label("",12,true), summary=UI.Label("",11,true);
 readonly StackPanel setup,active;
 readonly TextBox duration=new TextBox{Width=82,MaxLength=8};
 readonly Button mode,toggle,start,master;
 readonly ProgressBar progress=new ProgressBar{Height=4,Maximum=1,Background=UI.Brush("#35353C"),BorderThickness=new Thickness(0),Foreground=UI.Brush("#AAB9FF")};
 readonly string path=Path.Combine(Disk.Root,"goal.xml");
 readonly Goal goal;
 public Action Settings,History;
 public Action<Session> NameSession;
 public FocusWidget(Tracker t):base("Focus",254,60,248,true){
 tracker=t;goal=Disk.Load<Goal>(path)??new Goal();
 clock.FontFamily=new FontFamily("Consolas"); clock.Width=109;status.Width=47;tracker.Threshold=goal.Threshold;
 counts.ToolTip="M   Mind wanders     D   Timed distractions";
 var head=UI.Row(status,clock,counts);head.Height=34;Body.Children.Add(head);
 duration.Text=goal.Duration;
 mode=UI.Button("",()=>{
 if(goal.Pomodoro){goal.Pomodoro=false;goal.Countdown=false;}
 else if(goal.Countdown){goal.Countdown=false;goal.Pomodoro=true;}
 else goal.Countdown=true;
 ApplyMode();});
 mode.Width=106;
 setup=UI.Row(mode,duration,UI.Label(" m:s",10,true));ApplyMode();
 duration.LostKeyboardFocus+=delegate{TimeSpan value;if(goal.Countdown)ReadGoal(out value);};
 var wander=UI.Button("Mind wander",Wander);wander.ToolTip="Mark this moment without stopping the clock";wander.Width=102;
 toggle=UI.Button("Step away",Toggle);toggle.ToolTip="Count away time inside the current block. The clock keeps running.";toggle.Width=118;
 active=UI.Row(wander,toggle);
 foreach(var p in new[]{setup,active}){p.Margin=new Thickness(0,14,0,6);Body.Children.Add(p);}
 details.Height=21;summary.Height=21;
 Body.Children.Add(details);Body.Children.Add(summary);
 start=UI.Button("",StartEnd);start.Background=UI.Ink;start.Foreground=UI.Back;start.Width=90;
 var footer=UI.Row(start,UI.Button("History",()=>History()),UI.Button("Settings",()=>Settings()));
 footer.Margin=new Thickness(0,11,0,0);foreach(Button b in footer.Children)b.Padding=new Thickness(6,6,6,6);
 Body.Children.Add(footer);
 master=UI.Button("",()=>{if(tracker.Active==null){tracker.StartMaster(goal.Plan);Refresh();}});
 master.Width=154;master.Padding=new Thickness(4,6,4,6);
 Body.Children.Add(UI.Row(master,UI.Button("Plan",Configure)));
 progress.Margin=new Thickness(0,7,0,0);Body.Children.Add(progress);
 Refresh();
 }
 void ApplyMode(){
 mode.Content=goal.Pomodoro?"Pomodoro":goal.Countdown?"Countdown":"Stopwatch";
 mode.ToolTip="Click to switch timer mode";duration.IsEnabled=goal.Countdown;
 duration.Text=goal.Pomodoro?goal.Plan.Rounds+" rounds":goal.Duration;
 Disk.Save(path,goal);
 }
 bool ReadGoal(out TimeSpan value){
 value=TimeSpan.Zero;
 int m,s=0;string[] a=duration.Text.Split(':');
 if(a.Length>2||!int.TryParse(a[0],out m)||m<0||m>99999||
 (a.Length==2&&(!int.TryParse(a[1],out s)||s<0||s>59))||m+s==0)return false;
 value=TimeSpan.FromSeconds(m*60+s);goal.Duration=duration.Text;Disk.Save(path,goal);return true;
 }
 void Configure(){
 var p=new StackPanel();
 var win=UI.Dialog("Aware   /   Plan",368,p);
 p.Children.Add(UI.Label("Pomodoro & master timer",21));
 var fields=new TextBox[6]; var plan=goal.Plan;
 int[] values={plan.Rounds,plan.Work,plan.Rest,plan.MealRound,plan.Meal,goal.Threshold};
 string[] labels={"Rounds · 1–48","Focus minutes · 1–240","Break minutes · 1–120","Standalone meal round · 0 off","Meal minutes · 1–360","Daily badge · percentage points"};
 for(int i=0;i<6;i++){
 var label=UI.Label(labels[i]);label.Width=220;
 fields[i]=new TextBox{Width=70,Text=values[i].ToString(),Margin=new Thickness(0,5,0,0)};
 p.Children.Add(UI.Row(label,fields[i]));
 }
 var help=UI.Label("Master uses the meal shortcut during a break.\nThe next focus block shortens by the extra minutes.\nStandalone meal round applies only to ordinary Pomodoro.",12,true);
 help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,12,0,12);p.Children.Add(help);
 p.Children.Add(UI.Row(UI.Button("Save",()=>{
 for(int i=0;i<6;i++)if(!int.TryParse(fields[i].Text,out values[i])){help.Text="Enter whole numbers.";return;}
 var next=new Rhythm{Rounds=values[0],Work=values[1],Rest=values[2],MealRound=values[3],Meal=values[4]};
 if(!next.Valid()||values[5]<1||values[5]>100){help.Text="Check ranges. Choose an existing round or 0. Meal must fit the cycle and leave at least 1 focus minute. Badge range 1–100.";return;}
 goal.Plan=next;tracker.Threshold=goal.Threshold=values[5];ApplyMode();Refresh();win.Close();
 }),UI.Button("8h preset",()=>{int[] preset={8,50,10,0,20};for(int i=0;i<5;i++)fields[i].Text=preset[i].ToString();})));
 win.Topmost=true;win.ShowDialog();
 }
 public void StartEnd(){
 if(tracker.Active==null){
 TimeSpan target=TimeSpan.Zero;
 if(goal.Countdown&&!ReadGoal(out target)){MessageBox.Show("Enter a positive duration in minutes or mm:ss.","Aware");return;}
 tracker.Start(target,goal.Pomodoro?goal.Plan:null);
 }else if(!tracker.Active.FixedRun){NameSession(tracker.Finish());}
 Refresh();
 }
 public void Wander(){
 if(tracker.Active==null||tracker.Recovered||tracker.Active.Distracted||tracker.Active.Resting)return;
 tracker.Wander();Tone.Click.Play();Refresh();
 }
 public void Toggle(){tracker.Toggle();Refresh();}
 public override void Refresh(){
 var s=tracker.Active;bool idle=s==null;
 setup.Visibility=idle?Visibility.Visible:Visibility.Collapsed;active.Visibility=idle?Visibility.Collapsed:Visibility.Visible;
 bool locked=!idle&&s.FixedRun;
 start.IsEnabled=!locked;
 start.Content=idle?"Start focus":locked?"Locked":"End session";
 master.IsEnabled=idle||locked;
 master.Focusable=!locked;
 master.Content=locked?"Master  "+UI.Time(TimeSpan.FromSeconds(Math.Ceiling((s.Plan.Total-s.ElapsedTicks)/(double)TimeSpan.TicksPerSecond))):"Start master  "+(goal.Plan.Total/TimeSpan.TicksPerHour)+"h "+(goal.Plan.Total/TimeSpan.TicksPerMinute%60)+"m";
 master.ToolTip=locked?"Ends automatically at "+s.MasterEndUtc.ToLocalTime().ToString("dd MMM HH:mm:ss"):"Starts a fixed Pomodoro plan. Cannot end early.";
 progress.Value=idle?0:s.Plan!=null?(double)s.ElapsedTicks/s.Plan.Total:s.TargetTicks>0?Math.Min(1,(double)s.ElapsedTicks/s.TargetTicks):s.Elapsed.TotalMinutes%60/60;
 progress.ToolTip=idle?"Session progress":s.Plan!=null?UI.Time(s.Elapsed)+" of "+UI.Time(TimeSpan.FromTicks(s.Plan.Total)):s.TargetTicks==0?"Current hour":"Countdown progress";
 status.Text=idle?"READY":tracker.Recovered?"PAUSED":s.Resting?((s.FixedRun?s.MealUsed:s.Plan.MealRound)==s.Stage/2+1?"MEAL":"REST"):s.Distracted?"AWAY":s.Notified?"OVER":"FOCUS";
 counts.Text=string.Format("M  {0}     D  {1}",idle?0:s.Wanders,idle?0:s.Breaks);

 clock.Text=idle?"00:00:00":s.Plan!=null?UI.Time(TimeSpan.FromSeconds(Math.Ceiling((s.Boundary-s.ElapsedTicks)/(double)TimeSpan.TicksPerSecond))):s.Notified?"+"+UI.Time(s.Overtime):s.TargetTicks==0?UI.Time(s.Elapsed):UI.Time(TimeSpan.FromSeconds(Math.Ceiling((s.Target-s.Elapsed).TotalSeconds)));
 if(idle){
 details.Text=goal.Pomodoro?goal.Plan.Rounds+" × "+goal.Plan.Work+"/"+goal.Plan.Rest+"   ·   "+UI.Time(TimeSpan.FromTicks(goal.Plan.Total))+(goal.Plan.MealRound>0?"   Meal #"+goal.Plan.MealRound:""):goal.Countdown?"Overtime starts at zero.":"Open-ended focus session";
 summary.Text=goal.Pomodoro?"Plan sets rounds and meal break.":"Click the mode to switch timers.";
 }else{
 toggle.Content=s.Distracted?"Back  "+UI.Time(s.CurrentBreak):"Step away";
 active.Children[0].IsEnabled=!s.Distracted&&!s.Resting;
 toggle.IsEnabled=!s.Resting;
 details.Text=s.Plan!=null?"Round "+(1+s.Stage/2)+"/"+s.Plan.Rounds+"    ·    "+UI.Time(s.Elapsed)+" / "+UI.Time(TimeSpan.FromTicks(s.Plan.Total)):"Started  "+s.Start.ToString("HH:mm:ss")+"      "+(s.TargetTicks==0?"Stopwatch":"Target  "+UI.Time(s.Target));
 summary.Text=locked&&s.Resting&&s.MealUsed==0&&s.Stage/2+1<s.Plan.Rounds?"Meal shortcut available · see Settings":"Focus  "+UI.Time(s.Focus)+"      Away  "+UI.Time(s.Away);
 }
 }
}
public static class Tone{
 public static readonly SoundPlayer Click=Make(1150,32), Bell=Make(740,420);
 static SoundPlayer Make(int hz,int ms){
 int n=ms*22;var stream=new MemoryStream();var w=new BinaryWriter(stream);
 w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write(65537);w.Write(22000);w.Write(44000);w.Write(1048578);w.Write(0x61746164);w.Write(n*2);
 for(int i=0;i<n;i++)w.Write((short)(5400*Math.Sin(2*Math.PI*hz*i/22000)*Math.Exp(-5.0*i/n)));
 stream.Position=0;var player=new SoundPlayer(stream);player.Load();return player;
 }
}
