using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
class Visual {
 static void Render(Widget w,string file,double height){
 w.Height=height;
 var v=(FrameworkElement)w.Content;
 var size=new Size(w.Width,height);
 v.Measure(size);v.Arrange(new Rect(size));v.UpdateLayout();
 var bmp=new RenderTargetBitmap((int)w.Width,(int)height,96,96,PixelFormats.Pbgra32);
 bmp.Render(v);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create("Tests/"+file+".png"))png.Save(f);
 }
 [STAThread] static int Main(){
 try{
 new Application();UI.Init();Disk.Root=Path.GetFullPath("Tests/VisualData");var t=new Tracker(Disk.Root);
 if(t.Active!=null)t.Finish();
 var f=new FocusWidget(t);
 Render(f,"compact",60);Render(f,"setup",248);t.Start(TimeSpan.FromMinutes(15));t.Wander();t.Toggle();f.Refresh();Render(f,"active",248);t.Finish();
 long mins=0;var now=DateTime.Now;
 var sim=new Tracker(Path.Combine(Disk.Root,Guid.NewGuid().ToString()),()=>mins*TimeSpan.TicksPerMinute,()=>now.AddMinutes(mins));
 var widget=new FocusWidget(sim);sim.StartMaster(new Rhythm());widget.StartEnd();
 if(sim.Active==null)throw new Exception("early end");
 mins=55;sim.MealShortcut();widget.Refresh();Render(widget,"master",248);
 var data=new DeadlineData{Name="Final review",Start=DateTime.Today.AddDays(-10),Local=DateTime.Today.AddDays(13)};data.Cycle(DateTime.Today.AddDays(-1),DateTime.Today);Disk.Save(Path.Combine(Disk.Root,"deadline.xml"),data);
 var d=new Deadline();Render(d,"deadline",60);Render(d,"hover",124);
 typeof(Deadline).GetMethod("ToggleCalendar",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(d,null);Render(d,"range",512);
 return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
