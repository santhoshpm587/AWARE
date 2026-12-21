using System;
using System.Windows.Forms;
// Separate empty text editor for cross-process shortcut tests.
class ShortcutTarget {
 [STAThread] static void Main(){
 var win=new Form{Text="Shortcut QA editor",Width=380,Height=160,StartPosition=FormStartPosition.CenterScreen};
 win.Controls.Add(new TextBox{Multiline=true,Dock=DockStyle.Fill,Text="Testing shortcuts in an independent editor."});
 Application.Run(win);
 }
}
