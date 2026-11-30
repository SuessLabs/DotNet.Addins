
using System;
using Lite.Addins;

namespace FileContentExtension
{
  [TypeExtensionPoint]
  public interface IExtraFileContent
  {
    string Content { get; }
  }
}
