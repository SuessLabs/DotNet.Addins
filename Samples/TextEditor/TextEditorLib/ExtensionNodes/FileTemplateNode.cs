
using System;
using System.IO;
using Mono.Addins;

namespace TextEditor
{
  public class FileTemplateNode: ExtensionNode
  {
    [NodeAttribute ("resource")]
    string _resource;

    [NodeAttribute ("name")]
    string _name;

    public string Name {
      get { return _name != null ? _name : Id; }
    }

    public virtual string GetContent ()
    {
      using (StreamReader sr = new StreamReader(Addin.GetResource (_resource))) {
        return sr.ReadToEnd ();
      }
    }
  }
}
