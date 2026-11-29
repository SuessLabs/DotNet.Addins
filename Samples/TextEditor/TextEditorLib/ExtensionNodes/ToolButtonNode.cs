
using System;
using Mono.Addins;

namespace TextEditor
{
  public class ToolButtonNode: ToolbarNode
  {
    [NodeAttribute ("icon")]
    string _icon;

    [NodeAttribute ("commandType")]
    string _commandType;

    public override Gtk.ToolItem GetToolItem ()
    {
      Gtk.ToolButton but = new Gtk.ToolButton (_icon);
      but.Clicked += OnClicked;
      return but;
    }

    void OnClicked (object s, EventArgs a)
    {
      ICommand command = (ICommand) Addin.CreateInstance (_commandType);
      command.Run ();
    }
  }
}
