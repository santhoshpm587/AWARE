using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Screen=System.Windows.Forms.Screen;
public class Placement {public int X,Y; public bool Collapsed; public bool Visible=true;}
public abstract class Widget:Window {
 protected StackPanel Body=new StackPanel();
 protected bool Pinned{get;private set;}
 readonly double compact,hover;
 readonly double normalWidth;
 double pinnedHeight,pinnedWidth;
 readonly string path;
 readonly DispatcherTimer delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};
 IntPtr hwnd;
 protected virtual bool DesktopOnly {get{return false;}}
 protected virtual void RestorePanel(bool collapsed){}
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string name,string title);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 readonly DispatcherTimer desktopWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
 IntPtr desktopHost;
 IntPtr DesktopSlot(){
 // Explorer raises the icon host on Show Desktop. Stay just above that host.
 if(desktopHost==IntPtr.Zero||!IsWindowVisible(desktopHost)||FindWindowEx(desktopHost,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero){
 desktopHost=GetShellWindow();
 if(FindWindowEx(desktopHost,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero){
 IntPtr worker=IntPtr.Zero;
 while((worker=FindWindowEx(IntPtr.Zero,worker,"WorkerW",null))!=IntPtr.Zero)
 if(IsWindowVisible(worker)&&FindWindowEx(worker,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero){desktopHost=worker;break;}
 }
 }
 if(desktopHost==IntPtr.Zero)return new IntPtr(1);
 return GetWindow(desktopHost,3);
 }
 void Lower(){
 if(!DesktopOnly||!IsVisible||Aware.Exiting)return;
 if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
 var slot=DesktopSlot();
 if(slot!=hwnd)SetWindowPos(hwnd,slot,0,0,0,0,19|0x200);
 }
 bool moving,inside;
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RectI r);
 struct RectI {public int X,Y,R,B;}
 protected Widget(string key,double width,double compactHeight,double hoverHeight,bool topmost){
 path=System.IO.Path.Combine(Disk.Root,key+".position.xml");
 Title="Aware · "+key; Width=normalWidth=width; Height=compact=compactHeight; hover=hoverHeight;
 WindowStyle=WindowStyle.None; AllowsTransparency=true; Background=Brushes.Transparent;
 ShowInTaskbar=false; ShowActivated=false; Topmost=topmost; ResizeMode=ResizeMode.NoResize;
 UseLayoutRounding=true; FontSize=13; Foreground=UI.Ink;
 Content=new Border{Background=UI.Back,BorderBrush=UI.Brush("#454548"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(12),Child=Body,ClipToBounds=true};
 delay.Tick+=delegate{delay.Stop();if(!Pinned&&!moving&&IsVisible)Animate(inside?hover:compact);};
 MouseEnter+=Schedule;MouseLeave+=Schedule;
 MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
   if(e.LeftButton!=MouseButtonState.Pressed)return;
   moving=true;delay.Stop();
   try{DragMove();}finally{moving=false;Fit();Save();Schedule(null,null);}
 };
 Closing+=(s,e)=>{if(!Aware.Exiting){e.Cancel=true;Hide();Save();}};
 IsVisibleChanged+=delegate{
 if(!IsVisible&&!Pinned)Animate(compact);
 if(IsVisible){Fit();Lower();if(DesktopOnly)desktopWatch.Start();}else desktopWatch.Stop();
 };
 desktopWatch.Tick+=delegate{if(!moving)Lower();};
 Activated+=delegate{if(DesktopOnly)Dispatcher.BeginInvoke(new Action(Lower));};
 StateChanged+=delegate{if(DesktopOnly&&WindowState==WindowState.Minimized)Dispatcher.BeginInvoke(new Action(Lower));if(WindowState==WindowState.Normal)Fit();};
 }
 void Schedule(object s,MouseEventArgs e){
 inside=e==null?IsMouseOver:e.RoutedEvent==MouseEnterEvent;
 delay.Stop();if(!Pinned)delay.Start();
 }
 public void Restore(){
 var p=Disk.Load<Placement>(path);
 hwnd=new WindowInteropHelper(this).EnsureHandle();
 HwndSource.FromHwnd(hwnd).AddHook(DisplayChanged);
 if(DesktopOnly)SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x08000080);
 var a=Screen.PrimaryScreen.WorkingArea;
 SetWindowPos(hwnd,IntPtr.Zero,p==null?a.Left+32:p.X,p==null?a.Top+(Topmost?48:360):p.Y,0,0,21);
 Clamp(compact);
 RestorePanel(p!=null&&p.Collapsed);
 if(p==null||p.Visible){Show();Lower();}
 }
 public void Save(){
 RectI r;if(GetWindowRect(hwnd,out r)){
 if(WindowState==WindowState.Minimized){
 var last=Disk.Load<Placement>(path);
 if(last==null)return;
 r.X=last.X;r.Y=last.Y;
 }
 Disk.Save(path,new Placement{X=r.X,Y=r.Y,Visible=IsVisible,Collapsed=DesktopOnly&&!Pinned});
 }
 }
 IntPtr DisplayChanged(IntPtr handle,int msg,IntPtr wp,IntPtr lp,ref bool handled){
 if(DesktopOnly){
 if(msg==0x21){handled=true;return new IntPtr(3);} // MA_NOACTIVATE
 if(msg==0x112 && (wp.ToInt64()&0xfff0)==0xf020){handled=true;return IntPtr.Zero;}
 if(msg==0x46 && lp!=IntPtr.Zero){
 // WINDOWPOS: keep this window below applications even during a drag.
 int flags=Marshal.ReadInt32(lp,2*IntPtr.Size+16);
 if((flags&4)==0){
 var slot=DesktopSlot();
 if(slot==hwnd)Marshal.WriteInt32(lp,2*IntPtr.Size+16,flags|4);
 else Marshal.WriteIntPtr(lp,IntPtr.Size,slot);
 }
 }
 }
 // Re-evaluate after WPF has processed DPI, work area and topology changes.
 if(msg==0x02E0||msg==0x007E||msg==0x001A)
 Dispatcher.BeginInvoke(new Action(Fit),DispatcherPriority.Background);
 return IntPtr.Zero;
 }
 void Fit(){
 if(!IsVisible||WindowState!=WindowState.Normal||moving||Aware.Exiting)return;
 if(!Pinned){Clamp(Height);return;}
 var area=Screen.FromHandle(hwnd).WorkingArea;
 double dpi=GetDpiForWindow(hwnd)/96.0;
 double factor=Math.Min(1,Math.Min((area.Width/dpi-26)/(pinnedWidth-26),(area.Height/dpi-26)/(pinnedHeight-26)));
 factor=Math.Max(.1,factor);
 Body.LayoutTransform=new ScaleTransform(factor,factor);
 Width=26+(pinnedWidth-26)*factor;
 Animate(26+(pinnedHeight-26)*factor);
 }
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 void Clamp(double height){
 if(hwnd==IntPtr.Zero)return;
 RectI r;GetWindowRect(hwnd,out r);
 var a=Screen.FromHandle(hwnd).WorkingArea;
 var scale=GetDpiForWindow(hwnd)/96.0;
 int x=Math.Max(a.Left,Math.Min(r.X,a.Right-(int)Math.Ceiling(Width*scale)));
 int y=Math.Max(a.Top,Math.Min(r.Y,a.Bottom-(int)Math.Ceiling(height*scale)));
 if(x!=r.X||y!=r.Y)SetWindowPos(hwnd,IntPtr.Zero,x,y,0,0,21);
 }
 protected void Pin(double height){
 delay.Stop();Pinned=height>0;
 if(Pinned){
 pinnedWidth=Width;pinnedHeight=height;
 if(IsVisible)Fit();else Animate(height);
 }else{
 Body.LayoutTransform=Transform.Identity;Width=normalWidth;
 Animate(IsMouseOver?hover:compact);
 }
 }
 void Animate(double h){
 double oldTop=Top;
 Clamp(h);
 double from=Height;
 if(!double.IsNaN(oldTop) && oldTop>Top)from=Math.Min(h,from+oldTop-Top);
 BeginAnimation(HeightProperty,null);Height=h;
 if(IsVisible&&Math.Abs(from-h)>1){
 var motion=new DoubleAnimation(from,h,TimeSpan.FromMilliseconds(175)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
 motion.Completed+=delegate{BeginAnimation(HeightProperty,null);Height=h;};
 BeginAnimation(HeightProperty,motion);
 }
 }
 public virtual void Refresh(){}
}
