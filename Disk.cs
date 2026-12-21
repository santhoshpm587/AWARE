using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
public static class Disk {
 // XmlSerializer can write control characters as numeric entities its reader rejects.
 // Filter pasted names while retaining valid surrogate pairs, including emoji.
 public static string CleanText(string text){
    if(string.IsNullOrEmpty(text)) return string.Empty;
    var clean=new StringBuilder(text.Length);
    for(int i=0;i<text.Length;i++){
       if(char.IsSurrogatePair(text,i)) clean.Append(text,i++,2);
       else if(XmlConvert.IsXmlChar(text[i])) clean.Append(text[i]);
    }
    return clean.ToString().Trim();
 }
 public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Aware");
 public static T Load<T>(string path) where T:class {
    if(!File.Exists(path)) return null;
    using(var stream=File.OpenRead(path)) return (T)new XmlSerializer(typeof(T)).Deserialize(stream);
 }
 public static void Save<T>(string path,T value){
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
    string tmp=path+".new";
    using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
       new XmlSerializer(typeof(T)).Serialize(stream,value); stream.Flush(true);
    }
    if(File.Exists(path)) File.Replace(tmp,path,null);
    else File.Move(tmp,path);
 }
}
