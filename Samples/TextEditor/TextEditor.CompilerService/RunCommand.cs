
using System;
using TextEditor;
using Lite.Addins;

namespace TextEditor.CompilerService
{
  public class RunCommand: ICommand
  {
    public void Run ()
    {
      CompilerManager.Run (TextEditorApp.OpenFileName);
    }
  }
}
