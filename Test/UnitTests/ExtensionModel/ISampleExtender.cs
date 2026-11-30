
using System;
using Lite.Addins;

namespace SimpleApp
{
  [TypeExtensionPoint]
  public interface ISampleExtender
  {
    string Text { get; }
  }
}
