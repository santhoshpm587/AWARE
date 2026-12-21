using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Runtime.InteropServices;

public static class UI {
 public static Brush Ink=Brush("#F1F1F2"), Dim=Brush("#ACACB1"), Back=Brush("#171719");
 public static Brush Brush(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 public static void Init(){
 Application.Current.Resources=(ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Style TargetType='Button'>
 <Setter Property='Background' Value='#303033'/><Setter Property='Foreground' Value='#EEEEEF'/>
 <Setter Property='Padding' Value='10,6'/><Setter Property='Margin' Value='0,2,4,2'/>
 <Setter Property='Cursor' Value='Hand'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
 <Border x:Name='b' CornerRadius='5' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
 <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.76'/></Trigger>
 <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.5'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 <Style TargetType='TextBox'><Setter Property='Background' Value='#242427'/><Setter Property='Foreground' Value='White'/><Setter Property='CaretBrush' Value='White'/><Setter Property='BorderBrush' Value='#49494C'/><Setter Property='Padding' Value='6,4'/><Setter Property='VerticalContentAlignment' Value='Center'/></Style>
 <Style TargetType='CheckBox'><Setter Property='Foreground' Value='White'/></Style></ResourceDictionary>");
 }
 public static TextBlock Label(string text,double size=13,bool muted=false){
 return new TextBlock{Text=text,FontSize=size,Foreground=muted?Dim:Ink,VerticalAlignment=VerticalAlignment.Center};
 }
 public static Button Button(string text,Action click){
 var b=new Button{Content=text}; b.Click+=(s,e)=>click(); return b;
 }
 public static StackPanel Row(params UIElement[] items){
 var p=new StackPanel{Orientation=Orientation.Horizontal}; foreach(var i in items)p.Children.Add(i); return p;
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int key,ref int val,int size);
 public static Window Dialog(string title,double width,StackPanel content){
 var w=new Window{Title=title,Width=width,Background=Back,Foreground=Ink,FontSize=13,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.CanMinimize,WindowStartupLocation=WindowStartupLocation.CenterScreen,MaxHeight=SystemParameters.WorkArea.Height,Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=new Border{Padding=new Thickness(18),Child=content}}};
 w.SourceInitialized+=delegate{int on=1;DwmSetWindowAttribute(new WindowInteropHelper(w).Handle,20,ref on,4);};return w;
 }
 public static string Time(TimeSpan t){return string.Format("{0:00}:{1:00}:{2:00}",(long)t.TotalHours,t.Minutes,t.Seconds);}
}
