using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Threading;
[assembly:System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly:System.Reflection.AssemblyProduct("Aware")]
public class Aware:Application {
 public static bool Exiting;
 Tracker tracker;
 FocusWidget focus;
 Deadline deadline;
 Shell shell;
 DispatcherTimer timer;
 [STAThread] public static void Main(string[] args){
 AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges",false);
 bool fresh;
 Shell.Testing=args.Length==1&&args[0]=="--test";
 if(Shell.Testing)Disk.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TestData");
 using(var mutex=new Mutex(true,@"Local\Aware.V1"+(Shell.Testing?".QA":""),out fresh)){
 if(!fresh)return;
 var app=new Aware{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 app.Exit+=delegate{if(app.shell!=null)app.shell.Dispose();};
 app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;app.Fail(e.Exception);};
 try{app.Startup+=delegate{app.Init();};app.Run();}
 catch(Exception ex){app.Fail(ex);}
 finally{if(app.shell!=null)app.shell.Dispose();GC.KeepAlive(mutex);}
 }
 }
 void Fail(Exception e){
 if(Exiting)return;
 Exiting=true;if(timer!=null)timer.Stop();
 if(Shell.Testing){Directory.CreateDirectory(Disk.Root);File.WriteAllText(Path.Combine(Disk.Root,"error.log"),e.ToString());Shutdown(1);return;}
 MessageBox.Show("Aware stopped. Check the data folder before restarting.\n"+Disk.Root+"\n"+e.GetBaseException().Message,"Aware");
 Shutdown(1);
 }
 void Toggle(Widget w){
 if(w.IsVisible&&w.WindowState!=WindowState.Minimized)w.Hide();
 else{w.WindowState=WindowState.Normal;w.Show();w.Refresh();}
 w.Save();
 }
 void Recover(Journal journal){
 var s=tracker.Active;
 var panel=new System.Windows.Controls.StackPanel();
 panel.Children.Add(UI.Label("Interrupted session",20));
 panel.Children.Add(UI.Label("Saved "+s.LastSample.ToString("g")+"   ·   "+(s.Distracted?"Away":"Focusing"),13,true));
 var info=UI.Label("Focus  "+UI.Time(s.Focus)+"       Away  "+UI.Time(s.Away)+"\nTime since this checkpoint has been excluded.");
 info.Margin=new Thickness(0,16,0,16);panel.Children.Add(info);
 var prompt=UI.Dialog("Aware   /   Recovery",410,panel);
 prompt.Topmost=true;
 bool decided=false;
 panel.Children.Add(UI.Row(UI.Button("Resume",()=>{decided=true;prompt.DialogResult=true;}),
 UI.Button("Finish at checkpoint",()=>{decided=true;prompt.DialogResult=false;})));

 var result=prompt.ShowDialog();
 if(!decided||Exiting){Exiting=true;Shutdown();return;}
 if(result.Value)tracker.Resume();
 else journal.NameSession(tracker.Finish());
 focus.Refresh();
 }
 void Init(){
 UI.Init();
 tracker=new Tracker(Disk.Root);
 var journal=new Journal(tracker);
 focus=new FocusWidget(tracker);deadline=new Deadline();
 focus.NameSession=journal.NameSession;focus.History=journal.Open;focus.Settings=()=>shell.Settings();
 focus.Restore();deadline.Restore();
 if(tracker.Recovered)Recover(journal);
 if(tracker.Master.Recovered)tracker.Master.Finish();
 if(Exiting)return;
 shell=new Shell(focus,deadline,new Action[]{focus.Wander,focus.Toggle,focus.StartEnd,tracker.Undo,journal.Open,()=>Toggle(focus),()=>Notify(tracker.MealShortcut()),()=>Toggle(deadline),Quit},tracker);
 tracker.Reached+=delegate{shell.Notify("Target reached. Focus continues in overtime.");Tone.Bell.Play();};
 tracker.Alert+=Notify;
 SessionEnding+=delegate{Persist();Exiting=true;};
 timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
 timer.Tick+=delegate{tracker.Tick();
 if(tracker.Active!=null&&tracker.Active.Complete){
 var done=tracker.Finish();
 Notify("Plan complete · "+done.Plan.Rounds+" rounds · "+UI.Time(done.Focus)+" focused. Saved in History.");
 }
 if(focus.IsVisible)focus.Refresh();if(deadline.IsVisible)deadline.Refresh();};
 timer.Start();
 }
 void Notify(string text){shell.Notify(text);Tone.Bell.Play();}
 void Persist(){tracker.Checkpoint();focus.Save();deadline.Save();}
 void Quit(){Persist();Exiting=true;if(timer!=null)timer.Stop();Shutdown();}
}
