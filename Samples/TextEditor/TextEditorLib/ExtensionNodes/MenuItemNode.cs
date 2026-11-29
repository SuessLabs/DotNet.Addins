
using System;
using Mono.Addins;

namespace TextEditor
{
  [ExtensionNode ("MenuItem")]
  public class MenuItemNode: MenuNode
  {
    [NodeAttribute ("label")]
    string _label;

    [NodeAttribute ("icon")]
    string _icon;

    [NodeAttribute ("commandType")]
    string _commandType;

    static Gtk.AccelGroup _accelGroup = new Gtk.AccelGroup ();

    public override Gtk.MenuItem GetMenuItem ()
    {
      Gtk.MenuItem item;
      if (_icon != null)
        item = new Gtk.ImageMenuItem (_icon, _accelGroup);
      else
        item = new Gtk.MenuItem (_label);
      item.Activated += OnClicked;
      return item;
    }

    void OnClicked (object s, EventArgs a)
    {
      ICommand command = (ICommand) Addin.CreateInstance (_commandType);
      command.Run ();
    }
  }
}
