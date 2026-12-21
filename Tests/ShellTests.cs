using System;
using System.Runtime.InteropServices;
using System.IO;
class ShellTests {
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,int flags,int key);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UnregisterHotKey(IntPtr h,int id);
    static void Require(bool value,string label) {
        if(!value) throw new Exception(label+" "+Marshal.GetLastWin32Error());
        Console.WriteLine("PASS "+label);
    }
    static void StartupTests() {
        Shell.Testing=true;
        string path=Path.Combine(Path.GetTempPath(),"Aware-"+Guid.NewGuid().ToString("N")+".xml");
        const string exe=@"C:\My Apps\Aware.exe";
        var prefs=new ShortcutPreferences();
        try {
            Require(SignIn.Command(exe)=="\"C:\\My Apps\\Aware.exe\"","quoted startup command");
            SignIn.CheckOwner(null,exe,null);
            SignIn.CheckOwner(SignIn.Command(exe.ToUpperInvariant()),exe,null);
            SignIn.CheckOwner(SignIn.Command(exe),@"D:\Aware.exe",exe);
            bool protectedValue=false;
            try { SignIn.CheckOwner("\"Other.exe\"",exe,null); }
            catch(InvalidOperationException) { protectedValue=true; }
            Require(protectedValue,"protect unrelated startup entries");
            SignIn.Apply(prefs,path,exe,prefs.Startup);
            var first=Disk.Load<ShortcutPreferences>(path);
            Require(first.Startup && first.LastPath==exe,"first-run startup preference");
            first.Keys[1]="Alt+Ctrl+Q";
            SignIn.Apply(first,path,exe,false);
            var saved=Disk.Load<ShortcutPreferences>(path);
            Require(!saved.Startup && saved.Keys[1]=="Alt+Ctrl+Q","startup opt-out and shortcut persistence");
            SignIn.Apply(saved,path,exe,true);
            Require(Disk.Load<ShortcutPreferences>(path).Startup,"startup re-enabled");
        } finally { File.Delete(path); }
    }
    static int Main(string[] args) {
        StartupTests();
        if(args.Length>0 && args[0]=="--logic") return 0;
        System.Windows.Forms.Application.DoEvents(); IntPtr h=IntPtr.Zero;
        string[] keys={"Ctrl+Shift+Alt+J","Ctrl+Shift+Alt+Q","Ctrl+Shift+Alt+K","Ctrl+Shift+Alt+P","Ctrl+Shift+Alt+L","Ctrl+Shift+Alt+B","Ctrl+Alt+Shift+V"};
        try {
            Require(RegisterHotKey(h,812,7,'J'),"reserve competing shortcut");
            Require(Shortcuts.Bind(h,keys).Contains("Mind wander — shortcut unavailable"),"detect OS conflict");
            UnregisterHotKey(h,812);
            Require(Shortcuts.Bind(h,keys)=="","register all seven shortcuts");
            keys[1]="Alt + ctrl + Shift + j";
            Require(Shortcuts.Bind(h,keys).Contains("duplicate"),"normalize and detect duplicate");
            keys[1]="J";
            Require(Shortcuts.Bind(h,keys).Contains("invalid"),"reject plain letters");
            Shortcuts.Clear(h);
            Require(RegisterHotKey(h,812,7,'J'),"release shortcuts");
            return 0;
        } catch(Exception ex) { Console.WriteLine(ex); return 1; }
        finally { Shortcuts.Clear(h); UnregisterHotKey(h,812); }
    }
}
