
using System;
using Mono.Addins;

namespace SimpleApp
{
  public class GlobalInfoCondition: ConditionType
  {
    static string _val;
    public static GlobalInfoCondition Instance;

    public static string Value {
      get { return _val; }
      set { _val = value; if (Instance != null) Instance.NotifyChanged (); }
    }

    public GlobalInfoCondition ()
    {
      Instance = this;
    }

    public override bool Evaluate (INodeElement condition)
    {
      return condition.GetAttribute ("value") == Value;
    }
  }
}
