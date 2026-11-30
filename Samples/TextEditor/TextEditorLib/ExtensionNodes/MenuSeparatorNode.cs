
using System;
using Lite.Addins;

namespace TextEditor
{
  [ExtensionNode ("MenuSeparator")]
  public class MenuSeparatorNode: MenuNode
  {
    public override Gtk.MenuItem GetMenuItem ()
    {
      return new Gtk.SeparatorMenuItem ();
    }
  }
}
