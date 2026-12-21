using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

public class ShortcutPreferences {
    public string[] Keys = {"Ctrl+Alt+1","Ctrl+Alt+2","Ctrl+Alt+3","Ctrl+Alt+Z","Ctrl+Alt+H","Ctrl+Alt+M","Ctrl+Alt+B"};
    public bool Startup = true;
    public string LastPath;
}

internal static class SignIn {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Aware";
    internal static string Command(string path) { return "\""+path+"\""; }
    internal static bool Matches(object value,string path) {
        return !String.IsNullOrWhiteSpace(path) &&
            String.Equals(value as string,Command(path),StringComparison.OrdinalIgnoreCase);
    }
    internal static void CheckOwner(object value,string exe,string previous) {
        if(value!=null && !Matches(value,exe) && !Matches(value,previous))
            throw new InvalidOperationException("Another startup item uses the name Aware. Windows has kept it unchanged.");
    }
    internal static void Apply(ShortcutPreferences prefs,string file,string exe,bool enabled) {
        var updated=new ShortcutPreferences {Keys=prefs.Keys, Startup=enabled, LastPath=exe};
        if(Shell.Testing) Disk.Save(file,updated);
        else using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
            object previous=key.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            CheckOwner(previous,exe,prefs.LastPath);
            if(enabled) key.SetValue(Name,Command(exe));
            else key.DeleteValue(Name,false);
            try {Disk.Save(file,updated);}
            catch {
                if(previous==null) key.DeleteValue(Name,false);
                else key.SetValue(Name,previous);
                throw;
            }
        }
        prefs.Startup=enabled;
        prefs.LastPath=exe;
    }
    internal static bool Enabled(string exe) {
        using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
            return key!=null && Matches(key.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames),exe);
    }
}

internal static class Shortcuts {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window,int id,int flags,int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
    internal const int FirstId = 820;
    internal static readonly string[] Titles = {
        "Mind wander","Start / end distraction","Start / end session","Undo recording","History","Show / hide focus","Meal during break"
    };

    static int Parse(string chord) {
        if(String.IsNullOrWhiteSpace(chord)) return 0;
        string[] parts = chord.ToUpperInvariant().Split('+');
        int flags = 0;
        for(int i=0;i<parts.Length-1;i++) {
            int bit;
            switch(parts[i].Trim()) {
                case "ALT": bit=1; break;
                case "CTRL": case "CONTROL": bit=2; break;
                case "SHIFT": bit=4; break;
                default: return 0;
            }
            if((flags & bit)!=0) return 0;
            flags |= bit;
        }
        string key = parts[parts.Length-1].Trim();
        if(flags==0 || key.Length!=1) return 0;
        if((key[0]<'A'||key[0]>'Z') && (key[0]<'0'||key[0]>'9')) return 0;
        return flags | (key[0]<<16);
    }

    public static void Clear(IntPtr window) {
        for(int i=0;i<Titles.Length;i++) UnregisterHotKey(window,FirstId+i);
    }
    // Keep independent bindings available even if one was claimed by another app.
    public static string Bind(IntPtr window,string[] keys) {
        Clear(window);
        var seen = new System.Collections.Generic.HashSet<int>();
        string errors = "";
        for(int i=0;i<Titles.Length;i++) {
            int chord = Parse(keys[i]);
            string reason = null;
            if(chord==0) reason="invalid shortcut";
            else if(!seen.Add(chord)) reason="duplicate shortcut";
            else if(!RegisterHotKey(window,FirstId+i,(chord & 7)|0x4000,chord>>16))
                reason="shortcut unavailable";
            if(reason!=null) errors += Titles[i]+" — "+reason+"\n";
        }
        return errors.TrimEnd();
    }
}

public sealed class Shell : IDisposable {
    public static bool Testing;
    readonly string file = Path.Combine(Disk.Root,"Shortcuts.xml");
    readonly string exe = System.Reflection.Assembly.GetEntryAssembly().Location;
    readonly HwndSource source;
    readonly Action[] actions;
    readonly Tracker tracker;
    readonly bool sessionNotifications;

    [DllImport("wtsapi32.dll")]
    static extern bool WTSRegisterSessionNotification(IntPtr window, int flags);
    [DllImport("wtsapi32.dll")]
    static extern bool WTSUnRegisterSessionNotification(IntPtr window);

    internal static void SessionChange(Tracker timer, int reason) {
        switch (reason) {
            case 1: case 3: // Console or remote connect
                timer.SetUnavailable(Tracker.Disconnected, false);
                break;
            case 2: case 4:
                timer.SetUnavailable(Tracker.Disconnected, true);
                break;
            case 7: case 8:
                timer.SetUnavailable(Tracker.Locked, reason == 7);
                break;
        }
    }
    readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
    readonly Drawing.Icon icon;
    ShortcutPreferences prefs;
    Window settings;
    bool disposed;
    string warning="";
    const int TrayMessage=0x8000+33;
    readonly int taskbarCreated = RegisterWindowMessage("TaskbarCreated");

    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct TrayData {
        public int size;
        public IntPtr window;
        public int id, flags, callback;
        public IntPtr icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string tooltip;
        public int state, mask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string message;
        public int timeout;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string title;
        public int options;
        public Guid guid;
        public IntPtr balloon;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern bool Shell_NotifyIcon(int code,ref TrayData data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    static Drawing.Icon MakeIcon() {
        using(var bitmap=new Drawing.Bitmap(32,32))
        using(var g=Drawing.Graphics.FromImage(bitmap))
        using(var outline=new Drawing.Pen(Drawing.Color.WhiteSmoke,3)) {
            g.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Drawing.Brushes.Black,2,2,28,28);
            g.DrawEllipse(outline,3,3,26,26);
            g.FillEllipse(Drawing.Brushes.WhiteSmoke,11,11,10,10);
            IntPtr h=bitmap.GetHicon();
            try { return (Drawing.Icon)Drawing.Icon.FromHandle(h).Clone(); }
            finally { DestroyIcon(h); }
        }
    }
    bool Tray(int code,string message) {
        var data=new TrayData {
            size=Marshal.SizeOf(typeof(TrayData)), window=source.Handle, id=1, flags=message==null?7:16,
            icon=icon.Handle, callback=TrayMessage, tooltip="Aware", title="Aware", message=message,
            options=0x10 // NIIF_NOSOUND. The tracker supplies its own cue.
        };
        return Shell_NotifyIcon(code,ref data);
    }
    public void Notify(string text) {
        if(!disposed) Tray(1,text);
    }

    void Add(string name,Action action) {
        var item=menu.Items.Add(name);
        item.Click+=delegate { source.Dispatcher.BeginInvoke(action); };
    }
    IntPtr Message(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
        if(disposed) return IntPtr.Zero;
        if (msg == 0x02B1) SessionChange(tracker, wp.ToInt32()); // WM_WTSSESSION_CHANGE
        if (msg == 0x218) { // WM_POWERBROADCAST
            int reason = wp.ToInt32();
            if (reason == 4 || reason == 7 || reason == 18)
                tracker.SetUnavailable(Tracker.Suspended, reason == 4);
        }
        if(msg==0x312) {
            int index=(int)wp-Shortcuts.FirstId;
            if(index>=0 && index<Shortcuts.Titles.Length) {
                handled=true;
                source.Dispatcher.BeginInvoke(actions[index]);
            }
        } else if(msg==TrayMessage) {
            handled=true;
            if((int)lp==0x205 || (int)lp==0x202 || (int)lp==0x400) {
                SetForegroundWindow(h);
                menu.Show(Forms.Cursor.Position);
                PostMessage(h,0,IntPtr.Zero,IntPtr.Zero);
            }
        } else if(msg==taskbarCreated) Tray(0,null);
        return IntPtr.Zero;
    }

    // Keep both text and hover surfaces readable in light and dark Windows themes.
    sealed class MenuRenderer : Forms.ToolStripSystemRenderer {
        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e) {
            e.Graphics.Clear(e.ToolStrip.BackColor);
        }
        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e) {
            if(e.Item.Selected)
                e.Graphics.FillRectangle(Drawing.Brushes.DimGray,0,0,e.Item.Width,e.Item.Height);
        }
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e) {
            e.TextColor=Drawing.Color.WhiteSmoke;
            base.OnRenderItemText(e);
        }
    }

    public Shell(Window focus,Window deadline,Action[] actions, Tracker tracker) {
        this.actions=actions;
        this.tracker=tracker;
        prefs=Disk.Load<ShortcutPreferences>(file)??new ShortcutPreferences();
        if(prefs.Keys==null||prefs.Keys.Length!=7){
            var keys=new ShortcutPreferences().Keys;
            if(prefs.Keys!=null)Array.Copy(prefs.Keys,keys,Math.Min(6,prefs.Keys.Length));
            prefs.Keys=keys;
        }
        source=new HwndSource(new HwndSourceParameters("Aware tray") {
            WindowStyle=0,ExtendedWindowStyle=0x80, Width=1,Height=1
        });
        source.AddHook(Message);
        sessionNotifications = WTSRegisterSessionNotification(source.Handle, 0);
        if (!sessionNotifications) warning = "Windows user switch detection unavailable.";
        icon=MakeIcon();
        menu.ShowImageMargin=false;
        menu.Renderer=new MenuRenderer();
        menu.BackColor=Drawing.Color.FromArgb(34,34,34);
        menu.ForeColor=Drawing.Color.WhiteSmoke;
        Add("Focus widget",actions[5]);
        Add("Deadline widget",actions[7]);
        Add("History",actions[4]);
        Add("Settings",Settings);
        Add("Exit Aware",actions[8]);
        menu.Opening+=delegate {
            menu.Items[0].Text=(focus.IsVisible?"Hide":"Show")+" focus widget";
            menu.Items[1].Text=(deadline.IsVisible?"Hide":"Show")+" deadline widget";
        };
        if(!Tray(0,null)) {
            warning="Windows could not add the tray icon.";
            focus.Show();
        }
        string error=Shortcuts.Bind(source.Handle,prefs.Keys);
        if(error!="") warning+="\n"+error;
        try {
            if(!String.Equals(prefs.LastPath,exe,StringComparison.OrdinalIgnoreCase))
                SignIn.Apply(prefs,file,exe,prefs.Startup);
            else if(!Testing) prefs.Startup=SignIn.Enabled(exe);
        } catch(Exception ex) {
            prefs.Startup=false;
            warning+="\nStartup setting unavailable. "+ex.Message;
        }
        warning=warning.Trim();
        if(warning!="") source.Dispatcher.BeginInvoke(new Action(Settings));
    }

    public void Settings() {
        if(disposed) return;
        if(settings!=null) {
            settings.WindowState=WindowState.Normal;
            settings.Activate();
            return;
        }
        var panel=new StackPanel();
        panel.Children.Add(UI.Label("Global shortcuts",20));
        var help=UI.Label("Type Ctrl, Alt or Shift plus a letter or digit.\nCombine modifiers with + as in Ctrl+Alt+1.",13,true);
        help.Margin=new Thickness(0,6,0,14);
        panel.Children.Add(help);
        TextBox[] inputs=new TextBox[Shortcuts.Titles.Length];
        for(int i=0;i<inputs.Length;i++) {
            var caption=UI.Label(Shortcuts.Titles[i]);
            caption.Width=174;
            caption.VerticalAlignment=VerticalAlignment.Center;
            inputs[i]=new TextBox {Text=prefs.Keys[i],Width=150, MaxLength=30, Margin=new Thickness(0,3,0,3)};
            panel.Children.Add(UI.Row(caption,inputs[i]));
        }
        var toggle=new CheckBox { IsChecked=prefs.Startup, Content="Start Aware with Windows",
            Foreground=System.Windows.Media.Brushes.WhiteSmoke, Margin=new Thickness(0,14,0,8) };
        panel.Children.Add(toggle);
        var startupStatus=UI.Label("Startup changes apply immediately.",12,true);
        startupStatus.TextWrapping=TextWrapping.Wrap;
        panel.Children.Add(startupStatus);
        toggle.Click+=delegate {
            try {
                SignIn.Apply(prefs,file,exe,toggle.IsChecked==true);
                startupStatus.Text=prefs.Startup?"Startup enabled.":"Startup disabled.";
            } catch(Exception ex) {
                toggle.IsChecked=prefs.Startup;
                startupStatus.Text="Could not change startup. "+ex.Message;
            }
        };
        var status=UI.Label(warning);
        status.TextWrapping=TextWrapping.Wrap;
        status.Margin=new Thickness(0,0,0,8);
        panel.Children.Add(status);
        settings=UI.Dialog("Aware   /   Settings",410,panel);
        settings.Closed+=delegate {settings=null;};
        panel.Children.Add(UI.Row(UI.Button("Save shortcuts",delegate {
            var proposed=new ShortcutPreferences {Startup=prefs.Startup, LastPath=prefs.LastPath};
            for(int i=0;i<inputs.Length;i++) proposed.Keys[i]=inputs[i].Text.Trim();
            string error=Shortcuts.Bind(source.Handle,proposed.Keys);
            if(error!="") {
                Shortcuts.Bind(source.Handle,prefs.Keys);
                status.Text=error;
                return;
            }
            try {
                Disk.Save(file,proposed);
            } catch(Exception ex) {
                Shortcuts.Bind(source.Handle,prefs.Keys);
                status.Text="Could not save settings. "+ex.Message;
                return;
            }
            warning="";
            prefs=proposed;
            settings.Close();
        }),UI.Button("Defaults",delegate {
            var defaults=new ShortcutPreferences();
            for(int i=0;i<inputs.Length;i++) inputs[i].Text=defaults.Keys[i];
        }),UI.Button("Close",delegate {settings.Close();})));
        settings.Show();
        settings.Activate();
    }

    public void Dispose() {
        if(disposed) return;
        disposed=true;
        Shortcuts.Clear(source.Handle);
        Tray(2,null);
        menu.Dispose();
        icon.Dispose();
        if (sessionNotifications) WTSUnRegisterSessionNotification(source.Handle);
        source.RemoveHook(Message);
        source.Dispose();
    }
}
