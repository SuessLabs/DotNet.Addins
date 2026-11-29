
using System;
using Mono.Addins;

namespace WriterService
{
  public class FlagsCondition: ConditionType
  {
    string[] _flags;

    public FlagsCondition (string[] flags)
    {
      this._flags = flags;
    }

    public override bool Evaluate (INodeElement attributes)
    {
      string flag = attributes.GetAttribute ("value");
      return Array.IndexOf (_flags, flag) != -1;
    }
  }
}
