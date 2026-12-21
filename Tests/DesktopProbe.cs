using System;
using System.IO;
using System.Windows;
using System.Threading.Tasks;
using System.Reflection;
class DesktopProbe {
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
 static bool Behind(Window d,Window other){
 var wanted=new System.Windows.Interop.WindowInteropHelper(other).Handle;
 var h=new System.Windows.Interop.WindowInteropHelper(d).Handle;
 for(int i=0;i<2000&&h!=IntPtr.Zero;i++){h=GetWindow(h,3);if(h==wanted)return true;}
 return false;
 }
 [STAThread] static void Main(){
 Disk.Root=Path.GetFullPath("Tests/Probe-"+Guid.NewGuid());
 Disk.Save(Path.Combine(Disk.Root,"deadline.xml"),new DeadlineData{Name="Test",Start=DateTime.Today,Local=DateTime.Today.AddDays(13)});
 var a=new Application();UI.Init();
 a.Startup+=async delegate{
 var d=new Deadline();d.Restore();await Task.Delay(400);
 if(d.Width<350)typeof(Deadline).GetMethod("ToggleCalendar",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(d,null);
 await Task.Delay(400);d.Save();d.Hide();
 d=new Deadline();d.Restore();await Task.Delay(400);
 Console.WriteLine("Reopened width "+d.Width);
 var other=new Window{Width=150,Height=100,Title="Stack test"};other.Show();
 d.Activate();await Task.Delay(150);Console.WriteLine("Behind app after Activate "+Behind(d,other));
 d.WindowState=WindowState.Minimized;await Task.Delay(400);Console.WriteLine("After minimize "+d.WindowState+" behind app "+Behind(d,other));
 if(Environment.GetCommandLineArgs().Length>1){
 other.Left=d.Left;other.Top=d.Top;other.Width=300;other.Height=240;
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"--control")>=0)d.Hide();
 other.Activate();await Task.Delay(600);
 var shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 Action toggle=()=>shell.GetType().InvokeMember("ToggleDesktop",BindingFlags.InvokeMethod,null,shell,null);
 var h=new System.Windows.Interop.WindowInteropHelper(d).Handle;
 var pt=other.PointToScreen(new Point(50,80));
 var pixel=new System.Drawing.Point((int)pt.X,(int)pt.Y);
 var app=new System.Windows.Interop.WindowInteropHelper(other).Handle;
 Console.WriteLine("Covered before toggle="+(WindowFromPoint(pixel)==app));
 toggle();
 try{
 await Task.Delay(1300);
 if(WindowFromPoint(pixel)==app){toggle();await Task.Delay(1200);}
 Console.WriteLine("Show Desktop hit="+(WindowFromPoint(pixel)==h)+" state="+d.WindowState+" visible="+d.IsVisible+" other="+other.WindowState);
 }finally{toggle();}
 await Task.Delay(1500);
 Console.WriteLine("Behind after return "+Behind(d,other)+" other="+other.WindowState+" hit="+(WindowFromPoint(pixel)==h));
 other.WindowState=WindowState.Normal;other.Activate();await Task.Delay(500);
 Console.WriteLine("Covered after restore="+(WindowFromPoint(pixel)==app)+" Behind restored app "+Behind(d,other)+" other="+other.WindowState);
 }
 Aware.Exiting=true;a.Shutdown();
 };a.Run();
 }
}
