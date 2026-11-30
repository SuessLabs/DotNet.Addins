
using System;
using Lite.Addins;

namespace SystemInfoExtension
{
  public class ModuleExtensionNode: ExtensionNode
  {
    // Not using NodeAttribute here to avoid caching localized strings
    string _name;

    [NodeAttribute (Required=false)]
    protected string version;

    public string Name {
      get { return Addin.Localizer.GetString (_name); }
    }

    public string Version {
      get { return version; }
    }

    public override string ToString ()
    {
      return _name;
    }

    protected override void Read (INodeElement elem)
    {
      base.Read (elem);
      _name = elem.GetAttribute ("name");
    }

  }
}
