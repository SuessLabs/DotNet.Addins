
using System;
using Lite.Addins;

namespace TextEditor
{
  [TypeExtensionPoint ("/TextEditor/StartupCommands")]
  public interface ICommand
  {
    void Run ();
  }
}
