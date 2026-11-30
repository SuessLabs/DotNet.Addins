
using System;
using Lite.Addins;

namespace TextEditor
{
  public abstract class ToolbarNode: ExtensionNode
  {
    public abstract Gtk.ToolItem GetToolItem ();
  }
}
