
using System;
using Mono.Addins;

namespace SimpleApp
{
  public class ParameterInfoCondition: ConditionType
  {
    string _val;

    public string Value {
      get { return _val; }
      set { _val = value; NotifyChanged (); }
    }

    public override bool Evaluate (INodeElement condition)
    {
      return _val == condition.GetAttribute ("value");
    }
  }
}
