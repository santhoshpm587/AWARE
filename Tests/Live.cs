using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;
class Live {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 static void Hover(Widget widget,bool enter){
 widget.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=enter?UIElement.MouseEnterEvent:UIElement.MouseLeaveEvent});
 }
 static void Shot(Window w,string name){
 var v=(FrameworkElement)w.Content;v.UpdateLayout();
 if(v is ScrollViewer)((ScrollViewer)v).Background=UI.Back;
 v.UpdateLayout();
 var bitmap=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);
 bitmap.Render(v);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
 using(var file=File.Create("Tests/"+name+".png"))png.Save(file);
 }
 static void Click(Button button){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 static System.Collections.Generic.IEnumerable<T> Children<T>(DependencyObject node) where T:DependencyObject{
 for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
 var child=VisualTreeHelper.GetChild(node,i);
 if(child is T)yield return (T)child;
 foreach(var t in Children<T>(child))yield return t;
 }
 }
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static object Get(object w,string key){return w.GetType().GetField(key,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);}
 static object Call(object w,Type type,string key,params object[] args){return type.GetMethod(key,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,args);}
 static async void Run(Aware app){
 try{
 Call(app,typeof(Aware),"Init");
 await Task.Delay(450);
 var f=(FocusWidget)Get(app,"focus");var d=(Deadline)Get(app,"deadline");var t=(Tracker)Get(app,"tracker");
 var shell=(Shell)Get(app,"shell");
 Check((string)Get(shell,"warning")=="","tray and isolated shortcut registrations");
 var menu=(Forms.ContextMenuStrip)Get(shell,"menu");
 Check(d.Width==420,"calendar opens expanded");
 Call(d,typeof(Deadline),"ToggleCalendar");await Task.Delay(350);
 foreach(Widget w in new Widget[]{f,d}){
 int index=w==f?0:1;
 var before=GetForegroundWindow();
 Hover(w,true);await Task.Delay(35);Hover(w,false);await Task.Delay(340);
 Check(Math.Abs(w.ActualHeight-60)<2,"short hover ignored");
 var h=new WindowInteropHelper(w).Handle;
 Check(IsWindowVisible(h)&&((GetWindowLong(h,-20)&8)!=0)==(w==f),w.Title+" visible and correct topmost flag");
 for(int j=0;j<2;j++)foreach(double height in new double[]{w==f?248:124,60}){
 Hover(w,height!=60);await Task.Delay(590);Check(Math.Abs(w.ActualHeight-height)<2,"animated height "+height);}
 Check(before==GetForegroundWindow(),"hover preserves foreground window");
 w.Left+=18;w.Top+=12;w.Save();
 menu.Items[index].PerformClick();await Task.Delay(200);Check(!w.IsVisible,"hide");
 menu.Items[index].PerformClick();await Task.Delay(200);Check(w.IsVisible,"restore");
 }
 var f2=new FocusWidget(new Tracker(Disk.Root));var d2=new Deadline();
 f2.Restore();d2.Restore();await Task.Delay(300);
 Check(Math.Abs(f2.Left-f.Left)<2&&Math.Abs(f2.Top-f.Top)<2&&Math.Abs(d2.Left-d.Left)<2&&Math.Abs(d2.Top-d.Top)<2,"both positions reloaded");
 f2.Hide();d2.Hide();
 Call(d,typeof(Deadline),"ToggleCalendar");Hover(d,false);await Task.Delay(650);
 Console.WriteLine("Dimensions "+d.Width+" "+d.Height+" actual "+d.ActualWidth+" "+d.ActualHeight);
 Check(Math.Abs(d.ActualWidth-420)<2&&Math.Abs(d.ActualHeight-512)<2,"calendar expanded");
 Shot(d,"live-range");
 var scroll=(ScrollViewer)Get(d,"scroll");
 Func<DateTime,Button> card=date=>Children<Button>(scroll).Single(b=>b.Tag is DateTime && (DateTime)b.Tag==date);
 var today=DateTime.Today;
 var sample=(DeadlineData)Get(d,"data");
 Check(Children<Button>(scroll).Count(b=>b.Tag is DateTime)==14,"exactly 14 date cards");
 Check(card(today).Width>card(today.AddDays(1)).Width,"today emphasis");
 Check(!card(today.AddDays(1)).IsHitTestVisible,"muted future day protected");
 Check(((TextBlock)Get(d,"unmarked")).Text.EndsWith("0/0"),"initial unmarked 0/0");
 foreach(int value in new[]{1,-1,0}){
 Click(card(today));await Task.Delay(60);
 Check(Disk.Load<DeadlineData>(Path.Combine(Disk.Root,"deadline.xml")).Mark(today)==value,"calendar cycle "+value);
 string field=value==1?"positive":value==-1?"negative":"unmarked";
 Check(((TextBlock)Get(d,field)).Text.EndsWith(value==0?"0/0":"1/1"),"immediate "+field);
 }
 d.RefreshAt(new DateTimeOffset(today.AddDays(1)));d.UpdateLayout();
 Check(card(today.AddDays(1)).Width>card(today).Width && ((TextBlock)Get(d,"unmarked")).Text.EndsWith("1/1"),"simulated midnight highlight and stats");
 d.RefreshAt(DateTimeOffset.Now);
 sample.Start=today.AddDays(-10);sample.Local=today.AddDays(40);
 for(int i=1;i<=9;i++){sample.Cycle(today.AddDays(-i),today);if(i>7)sample.Cycle(today.AddDays(-i),today);}
 Call(d,typeof(Deadline),"Rebuild");await Task.Delay(320);Shot(d,"live-summary");
 Check(((TextBlock)Get(d,"positive")).Text.EndsWith("7/10")&&((TextBlock)Get(d,"negative")).Text.EndsWith("2/10")&&((TextBlock)Get(d,"unmarked")).Text.EndsWith("1/10"),"example summary rendered");
 sample.Start=today.AddYears(-50);sample.Local=today.AddYears(50);
 var watch=System.Diagnostics.Stopwatch.StartNew();
 Call(d,typeof(Deadline),"Rebuild");d.UpdateLayout();watch.Stop();
 Console.WriteLine("100 year rebuild and layout ms "+watch.Elapsed.TotalMilliseconds);
 await Task.Delay(450);
 Check(scroll.VerticalOffset>0&&card(today).Width==91,"automatic today positioning");
 Click((Button)Get(d,"goStart"));await Task.Delay(340);
 Check(scroll.VerticalOffset==0&&card(sample.Start.Value)!=null,"jump to start");
 var header=((TextBlock)Get(d,"clock")).PointToScreen(new Point());
 scroll.ScrollToVerticalOffset(215);await Task.Delay(350);
 Check(scroll.VerticalOffset==215 && header==((TextBlock)Get(d,"clock")).PointToScreen(new Point()),"vertical scroll with fixed header");
 Click((Button)Get(d,"goEnd"));await Task.Delay(350);
 Check(Math.Abs(scroll.ScrollableHeight-scroll.VerticalOffset)<1&&card(sample.Local)!=null,"jump to deadline");
 Shot(d,"live-end");
 Click((Button)Get(d,"goToday"));await Task.Delay(350);
 int cards=Children<Button>(scroll).Count(b=>b.Tag is DateTime);
 Check(card(today)!=null&&cards<70,"today jump with "+cards+" live cards over 100 years");
 sample.Start=today;sample.Local=today.AddDays(13);sample.Marks.Clear();
 sample.SuggestedStart=true;
 Call(d,typeof(Deadline),"Rebuild");
 Call(d,typeof(Deadline),"ToggleCalendar");
 await Task.Delay(380);
 var openEditor=app.Dispatcher.BeginInvoke(new Action(delegate{
 var editor=app.Windows.OfType<Window>().Single(x=>x.Title=="Deadline");
 Click(Children<Button>(editor).First(b=>b.Content.ToString()=="Calendar"));
 editor.UpdateLayout();
 app.Dispatcher.BeginInvoke(new Action(delegate{
 Shot(editor,"live-editor");
 Children<TextBox>(editor).First().Text="Updated review";
 Children<TextBox>(editor).Last().Text=today.AddDays(-3).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
 Click(Children<Button>(editor).Single(b=>b.Content.ToString()=="Save"));
 }),DispatcherPriority.ApplicationIdle);
 }),DispatcherPriority.ApplicationIdle);
 Call(d,typeof(Deadline),"Edit");
 await openEditor.Task;
 Check(Disk.Load<DeadlineData>(Path.Combine(Disk.Root,"deadline.xml")).Name=="Updated review","editor save");
 var reopened=DeadlineData.Load(Path.Combine(Disk.Root,"deadline.xml"),today);
 Check(reopened.Start==today.AddDays(-3)&&!reopened.SuggestedStart,"corrected start saved by date editor");
 int fired=0;t.Reached+=()=>fired++;t.Start(TimeSpan.FromMilliseconds(700));f.Wander();await Task.Delay(1700);
 Check(t.Active.Wanders==1&&fired==1&&t.Active.Overtime.TotalSeconds>0,"click, target notification and sound calls, overtime");
 var s=t.Finish();t.Rename(s,"Live test");// Create a full previous week in the isolated QA folder.
 var monday=DateTime.Today.AddDays(-7-((int)DateTime.Today.DayOfWeek+6)%7).AddHours(8);
 for(int i=0;i<7;i++){
 var day=monday.AddDays(i);
 var run=new Session{Id=Guid.NewGuid().ToString("N"),Start=day,End=day.AddHours(8),LastSample=day.AddHours(8),ElapsedTicks=TimeSpan.FromHours(8).Ticks};
 Disk.Save(Path.Combine(Disk.Root,"master","sessions",run.Id+".xml"),run);
 var work=new Session{Id=Guid.NewGuid().ToString("N"),Name="Project review",Start=day,End=day.AddHours(5+i%3),LastSample=day.AddHours(5+i%3),ElapsedTicks=TimeSpan.FromHours(5+i%3).Ticks,Wanders=2,Breaks=1,ClosedAwayTicks=TimeSpan.FromMinutes(30).Ticks,RestTicks=TimeSpan.FromMinutes(10).Ticks};
 int[] minutes={0,37,50,60,92,122,158};
 var kinds=new[]{Activity.Start,Activity.Wander,Activity.Rest,Activity.Work,Activity.Leave,Activity.Return,Activity.Wander};
 for(int z=0;z<minutes.Length;z++)work.Events.Add(new Entry{Kind=kinds[z],At=day.AddMinutes(minutes[z]),OffsetTicks=minutes[z]*TimeSpan.TicksPerMinute});
 Disk.Save(Path.Combine(Disk.Root,"sessions",work.Id+".xml"),work);
 }
 menu.Items[2].PerformClick();menu.Items[3].PerformClick();await Task.Delay(450);
 Check(app.Windows.Count>=4,"history and settings opened");
 var journal=app.Windows.OfType<Window>().Single(x=>x.Title.Contains("History"));
 foreach(string tab in new[]{"Sessions","Daily","Weekly"}){
 Click(Children<Button>(journal).First(b=>b.Content.ToString()==tab));await Task.Delay(120);Shot(journal,"history-"+tab);
 }
 var settings=app.Windows.OfType<Window>().Single(x=>x.Title.Contains("Settings"));
 Shot(settings,"live-settings");
 settings.WindowState=WindowState.Minimized;await Task.Delay(170);
 menu.Items[3].PerformClick();await Task.Delay(230);
 Check(settings.WindowState==WindowState.Normal,"restore minimized settings");
 var list=Children<TextBox>(settings).ToArray();list[0].Text="Ctrl+Alt+7";
 Click(Children<Button>(settings).Single(b=>b.Content.ToString()=="Save shortcuts"));
 await Task.Delay(180);
 Check(Disk.Load<ShortcutPreferences>(Path.Combine(Disk.Root,"Shortcuts.xml")).Keys[0]=="Ctrl+Alt+7","shortcut remap");
 menu.Items[4].PerformClick();
 }catch(Exception e){Console.WriteLine(e);Environment.Exit(1);}
 }
 [STAThread] static void Main(){
 Shell.Testing=true;Disk.Root=Path.GetFullPath("Tests/Live-"+Guid.NewGuid().ToString("N"));
 Disk.Save(Path.Combine(Disk.Root,"deadline.xml"),new DeadlineData{Name="Review",Start=DateTime.Today,Local=DateTime.Today.AddDays(13)});
 Disk.Save(Path.Combine(Disk.Root,"Shortcuts.xml"),new ShortcutPreferences{Keys=new[]{"Ctrl+Alt+Shift+J","Ctrl+Alt+Shift+Q","Ctrl+Alt+Shift+K","Ctrl+Alt+Shift+P","Ctrl+Alt+Shift+L","Ctrl+Alt+Shift+B","Ctrl+Alt+Shift+V"}});
 var a=new Aware{ShutdownMode=ShutdownMode.OnExplicitShutdown};a.Startup+=delegate{Run(a);};
 a.Exit+=delegate{((Shell)Get(a,"shell")).Dispose();};a.Run();
 }
}
