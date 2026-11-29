
using System;
using Mono.Addins;

namespace TextEditor
{
  public class TemplateCategoryNode: ExtensionNode
  {
    [NodeAttribute ("name")]
    string _name;

    public string Name {
      get {
        if (_name != null && _name.Length > 0)
          return _name;
        else
          return Id;
      }
    }
  }
}
