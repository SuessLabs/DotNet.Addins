
using System;
using Lite.Addins.Gui;

namespace TextEditor
{
  public class SetupCommand: ICommand
  {
    public void Run ()
    {
      AddinManagerWindow.Run (TextEditorApp.MainWindow);
    }
  }
}
