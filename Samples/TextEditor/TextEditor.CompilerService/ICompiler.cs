
using System;
using Lite.Addins;

namespace TextEditor.CompilerService
{
  [TypeExtensionPoint]
  public interface ICompiler
  {
    bool CanCompile (string file);
    string Compile (string file, string outFile);
  }
}
