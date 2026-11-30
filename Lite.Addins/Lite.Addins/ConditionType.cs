//
// ConditionType.cs
//
// Author:
//   Lluis Sanchez Gual
//
// Copyright (C) 2007 Novell, Inc (http://www.novell.com)
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//


using System;
using System.Xml;
using Lite.Addins.Description;
using System.Collections;
using System.Collections.Generic;

namespace Lite.Addins
{
  /// <summary>
  /// A condition evaluator.
  /// </summary>
  /// <remarks>
  /// Add-ins may use conditions to register nodes in an extension point which
  /// are only visible under some contexts. For example, an add-in registering
  /// a custom menu option to the main menu of a sample text editor might want
  /// to make that option visible only for some kind of files. To allow add-ins
  /// to do this kind of check, the host application needs to define a new condition.
  /// </remarks>
  public abstract class ConditionType
  {
    internal event EventHandler Changed;
    string _id;

    /// <summary>
    /// Evaluates the condition.
    /// </summary>
    /// <param name="conditionNode">
    /// Condition node information.
    /// </param>
    /// <returns>
    /// 'true' if the condition is satisfied.
    /// </returns>
    public abstract bool Evaluate (INodeElement conditionNode);

    /// <summary>
    /// Notifies that the condition has changed, and that it has to be re-evaluated.
    /// </summary>
    /// This method must be called when there is a change in the state that determines
    /// the result of the evaluation. When this method is called, all node conditions
    /// depending on it are reevaluated and the corresponding events for adding or
    /// removing extension nodes are fired.
    /// <remarks>
    /// </remarks>
    public void NotifyChanged ()
    {
      if (Changed != null)
        Changed (this, EventArgs.Empty);
    }

    internal string Id {
      get { return _id; }
      set { _id = value; }
    }
  }

  internal class BaseCondition
  {
    BaseCondition _parent;

    internal BaseCondition (BaseCondition parent)
    {
      this._parent = parent;
    }

    public virtual bool Evaluate (ExtensionContext ctx)
    {
      return _parent == null || _parent.Evaluate (ctx);
    }

    internal virtual void GetConditionTypes (List<string> listToFill)
    {
    }
  }

  internal class NullCondition: BaseCondition
  {
    public NullCondition (): base (null)
    {
    }

    public override bool Evaluate (ExtensionContext ctx)
    {
      return false;
    }
  }

  class OrCondition: BaseCondition
  {
    BaseCondition[] _conditions;

    public OrCondition (BaseCondition[] conditions, BaseCondition parent): base (parent)
    {
      this._conditions = conditions;
    }

    public override bool Evaluate (ExtensionContext ctx)
    {
      if (!base.Evaluate (ctx))
        return false;
      foreach (BaseCondition cond in _conditions)
        if (cond.Evaluate (ctx))
          return true;
      return false;
    }

    internal override void GetConditionTypes (List<string> listToFill)
    {
      foreach (BaseCondition cond in _conditions)
        cond.GetConditionTypes (listToFill);
    }
  }

  class AndCondition: BaseCondition
  {
    BaseCondition[] _conditions;

    public AndCondition (BaseCondition[] conditions, BaseCondition parent): base (parent)
    {
      this._conditions = conditions;
    }

    public override bool Evaluate (ExtensionContext ctx)
    {
      if (!base.Evaluate (ctx))
        return false;
      foreach (BaseCondition cond in _conditions)
        if (!cond.Evaluate (ctx))
          return false;
      return true;
    }

    internal override void GetConditionTypes (List<string> listToFill)
    {
      foreach (BaseCondition cond in _conditions)
        cond.GetConditionTypes (listToFill);
    }
  }

  class NotCondition: BaseCondition
  {
    BaseCondition _baseCond;

    public NotCondition (BaseCondition baseCond, BaseCondition parent): base (parent)
    {
      this._baseCond = baseCond;
    }

    public override bool Evaluate (ExtensionContext ctx)
    {
      return !_baseCond.Evaluate (ctx);
    }

    internal override void GetConditionTypes (List<string> listToFill)
    {
      _baseCond.GetConditionTypes (listToFill);
    }
  }


  internal sealed class Condition: BaseCondition
  {
    ExtensionNodeDescription _node;
    string _typeId;
    AddinEngine _addinEngine;
    string _addin;

    internal const string SourceAddinAttribute = "__sourceAddin";

    internal Condition (AddinEngine addinEngine, ExtensionNodeDescription element, BaseCondition parent): base (parent)
    {
      this._addinEngine = addinEngine;
      _typeId = element.GetAttribute ("id");
      _addin = element.GetAttribute (SourceAddinAttribute);
      _node = element;
    }

    public override bool Evaluate (ExtensionContext ctx)
    {
      if (!base.Evaluate (ctx))
        return false;

      if (!string.IsNullOrEmpty (_addin)) {
        // Make sure the add-in that implements the condition is loaded
        using var tr = _addinEngine.BeginEngineTransaction();
        _addinEngine.LoadAddin (tr, null, _addin, true);
        _addin = null; // Don't try again
      }

      ConditionType type = ctx.GetCondition (_typeId);

      if (type == null) {
        var parts = string.Join(", ", Array.ConvertAll(_node.Attributes, attr => attr.Name + "=" + attr.Value));
        _addinEngine.ReportError ("Condition '" + _typeId + "' not found in current extension context. [" + parts + "]", _node.ParentAddinDescription.AddinId, null, false);
        return false;
      }

      try {
        return type.Evaluate (_node);
      }
      catch (Exception ex) {
        _addinEngine.ReportError ("Error while evaluating condition '" + _typeId + "'", _node.ParentAddinDescription.AddinId, ex, false);
        return false;
      }
    }

    internal override void GetConditionTypes (List<string> listToFill)
    {
      listToFill.Add (_typeId);
    }
  }
}
