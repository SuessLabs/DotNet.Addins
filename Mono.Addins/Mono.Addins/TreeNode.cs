//
// TreeNode.cs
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
using System.Text;
using System.Collections;
using Mono.Addins.Description;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;

namespace Mono.Addins
{
  class TreeNode
  {
    ImmutableArray<TreeNode> _children;

    ImmutableArray<TreeNode>.Builder _childrenBuilder;
    ExtensionContextTransaction _buildTransaction;

    ExtensionNode _extensionNode;
    bool _childrenFromExtensionsLoaded;
    string _id;
    TreeNode _parent;
    ExtensionNodeSet _nodeTypes;
    ExtensionPoint _extensionPoint;
    BaseCondition _condition;
    protected AddinEngine addinEngine;

    public TreeNode (AddinEngine addinEngine, string id)
    {
      this._id = id;
      this.addinEngine = addinEngine;

      _children = ImmutableArray<TreeNode>.Empty;

      // Root node
      if (id.Length == 0)
        _childrenFromExtensionsLoaded = true;
    }

    public AddinEngine AddinEngine {
      get { return addinEngine; }
    }

    internal void AttachExtensionNode (ExtensionNode enode)
    {
      if (Interlocked.CompareExchange (ref _extensionNode, enode, null) != null) {
        // Another thread already assigned the node
        return;
      }

      if (_extensionNode != null)
        _extensionNode.SetTreeNode (this);
    }

    public string Id {
      get { return _id; }
    }

    public ExtensionNode ExtensionNode {
      get {
        if (_extensionNode == null && _extensionPoint != null) {
          var newNode = new ExtensionNode ();
          newNode.SetData (addinEngine, _extensionPoint.RootAddin, null, null);
          AttachExtensionNode (newNode);
        }
        return _extensionNode;
      }
    }

    public void NotifyAddinUnloaded ()
    {
      _extensionNode?.NotifyAddinUnloaded ();
    }

    public void NotifyAddinLoaded ()
    {
      _extensionNode?.NotifyAddinLoaded ();
    }

    public bool HasExtensionNode {
      get {
        return _extensionNode != null || _extensionPoint != null;
      }
    }

    public string AddinId {
      get {
        return _extensionNode != null ? _extensionNode.AddinId : _extensionPoint?.RootAddin;
      }
    }

    public ExtensionPoint ExtensionPoint {
      get { return _extensionPoint; }
      set { _extensionPoint = value; }
    }

    public ExtensionNodeSet ExtensionNodeSet {
      get { return _nodeTypes; }
      set { _nodeTypes = value; }
    }

    public TreeNode Parent {
      get { return _parent; }
    }

    public BaseCondition Condition {
      get { return _condition; }
      set {
        _condition = value;
      }
    }

    public virtual ExtensionContext Context {
      get {
        if (_parent != null)
          return _parent.Context;
        else
          return null;
      }
    }

    public bool IsEnabled {
      get {
        if (_condition == null)
          return true;
        ExtensionContext ctx = Context;
        if (ctx == null)
          return true;
        else
          return _condition.Evaluate (ctx);
      }
    }

    public bool ChildrenFromExtensionsLoaded {
      get { return _childrenFromExtensionsLoaded; }
    }

    public void AddChildNode (ExtensionContextTransaction transaction, TreeNode node)
    {
      node.SetParent(transaction, this);

      if (_childrenBuilder != null)
        _childrenBuilder.Add (node);
      else
        _children = _children.Add (node);

      transaction.ReportChildrenChanged (this);
    }

    public void InsertChild (ExtensionContextTransaction transaction, int n, TreeNode node)
    {
      node.SetParent (transaction, this);

      if (_childrenBuilder != null)
        _childrenBuilder.Insert (n, node);
      else
        _children = _children.Insert (n, node);

      transaction.ReportChildrenChanged (this);
    }

    public void RemoveChild (ExtensionContextTransaction transaction, TreeNode node)
    {
      node.SetParent (transaction, null);

      if (_childrenBuilder != null)
        _childrenBuilder.Remove (node);
      else
        _children = _children.Remove (node);

      transaction.ReportChildrenChanged (this);
    }

    void SetParent (ExtensionContextTransaction transaction, TreeNode newParent)
    {
      if (_parent == newParent)
        return;

      if (this._parent != null && newParent != null)
        throw new InvalidOperationException ("Node already has a parent");

      var currentCtx = Context;
      if (currentCtx != null && currentCtx != transaction.Context)
        throw new InvalidOperationException ("Invalid context");

      this._parent = newParent;

      if (newParent != null) {
        if (newParent.Context != null)
          OnAttachedToContext (transaction);
      } else {
        if (currentCtx != null)
          OnDetachedFromContext (transaction);
      }
    }

    void OnAttachedToContext (ExtensionContextTransaction transaction)
    {
      // Once the node is part of a context, let's register the condition
      if (Condition != null)
        transaction.RegisterNodeCondition (this, Condition);

      // Propagate event to children
      foreach (var child in GetLoadedChildren ())
        child.OnAttachedToContext (transaction);
    }

    void OnDetachedFromContext (ExtensionContextTransaction transaction)
    {
      // Node being removed, unregister from context
      if (Condition != null)
        transaction.UnregisterNodeCondition (this, Condition);

      // Propagate event to children
      foreach (var child in GetLoadedChildren ())
        child.OnDetachedFromContext (transaction);
    }

    public ExtensionNode GetExtensionNode (string path, string childId)
    {
      TreeNode node = GetNode (path, childId);
      return node != null ? node.ExtensionNode : null;
    }

    public ExtensionNode GetExtensionNode (string path)
    {
      TreeNode node = GetNode (path);
      return node != null ? node.ExtensionNode : null;
    }

    public TreeNode GetNode (string path, string childId)
    {
      if (childId == null || childId.Length == 0)
        return GetNode (path);
      else
        return GetNode (path + "/" + childId);
    }

    public TreeNode GetNode (string path)
    {
      return GetNode (path, false);
    }

    public TreeNode GetNode(string path, bool buildPath)
    {
      return GetNode(path, buildPath, null);
    }

    public TreeNode GetNode (string path, bool buildPath, ExtensionContextTransaction transaction)
    {
      if (path.StartsWith ("/"))
        path = path.Substring (1);

      string[] parts = path.Split ('/');
      TreeNode curNode = this;

      foreach (string part in parts) {
        curNode.EnsureChildrenLoaded(transaction);
        var node = curNode.GetChildNode (part);
        if (node != null) {
          curNode = node;
          continue;
        }

        if (buildPath) {
          transaction = BeginContextTransaction (transaction, out var dispose);
          try {
            // Check again inside the lock, just in case
            curNode.EnsureChildrenLoaded(transaction);
            node = curNode.GetChildNode (part);
            if (node != null) {
              curNode = node;
              continue;
            }

            TreeNode newNode = new TreeNode (addinEngine, part);
            curNode.AddChildNode (transaction, newNode);
            curNode = newNode;
          } finally {
            if (dispose)
              transaction.Dispose ();
          }
        } else
          return null;
      }
      return curNode;
    }

    public TreeNode GetChildNode (string id)
    {
      var childrenList = Children;
      foreach (var node in childrenList) {
        if (node.Id == id)
          return node;
      }
      return null;
    }

    public int IndexOfChild (string id)
    {
      var childrenList = Children;
      for (int n = 0; n < childrenList.Count; n++) {
        if (childrenList [n].Id == id)
          return n;
      }
      return -1;
    }

    public IReadOnlyList<TreeNode> Children {
      get {
        if (IsInChildrenUpdateTransaction) {
          return _childrenBuilder;
        }
        EnsureChildrenLoaded(null);
        return (IReadOnlyList<TreeNode>)_childrenBuilder ?? (IReadOnlyList<TreeNode>)_children;
      }
    }

    void EnsureChildrenLoaded(ExtensionContextTransaction transaction)
    {
      if (IsInChildrenUpdateTransaction)
        return;

      if (!_childrenFromExtensionsLoaded)
      {
        transaction = BeginContextTransaction(transaction, out var disposeTransaction);
        try
        {
          if (!_childrenFromExtensionsLoaded)
          {
            if (_extensionPoint != null)
            {
              BeginChildrenUpdateTransaction(transaction);
              Context.LoadExtensions(transaction, GetPath(), this);
              // We have to keep the reference to the extension point, since add-ins may be loaded/unloaded
            }
          }
        }
        finally
        {
          _childrenFromExtensionsLoaded = true;
          if (disposeTransaction)
            transaction.Dispose();
        }
      }
    }

    IReadOnlyList<TreeNode> GetLoadedChildren ()
    {
      if (IsInChildrenUpdateTransaction)
        return _childrenBuilder;
      else
        return _children;
    }

    /// <summary>
    /// Returns true if the tree node has a child update transaction in progress,
    /// and the current thread is the one that created the transaction.
    /// </summary>
    bool IsInChildrenUpdateTransaction => _childrenBuilder != null && Context.IsCurrentThreadInTransaction;

    ExtensionContextTransaction BeginContextTransaction (ExtensionContextTransaction currentTransaction, out bool dispose)
    {
      if (currentTransaction != null)
      {
        dispose = false;
        return currentTransaction;
      }
      else if (IsInChildrenUpdateTransaction) {
        dispose = false;
        return _buildTransaction;
      } else {
        dispose = true;
        return Context.BeginTransaction ();
      }
    }

    public void BeginChildrenUpdateTransaction (ExtensionContextTransaction transaction)
    {
      // If a transaction already started, just reuse it
      if (_buildTransaction != null)
        return;

      _childrenBuilder = _children.ToBuilder ();
      this._buildTransaction = transaction;

      transaction.RegisterChildrenUpdateTransaction (this);
    }

    internal void CommitChildrenUpdateTransaction ()
    {
      if (_buildTransaction == null)
        throw new InvalidOperationException ("No transaction started");

      _children = _childrenBuilder.ToImmutable ();

      var transaction = _buildTransaction;

      _childrenBuilder = null;
      _buildTransaction = null;

      transaction.ReportChildrenChanged (this);
    }

    public string GetPath ()
    {
      int num=0;
      TreeNode node = this;
      while (node != null) {
        num++;
        node = node._parent;
      }

      string[] ids = new string [num];

      node = this;
      while (node != null) {
        ids [--num] = node._id;
        node = node._parent;
      }
      return string.Join ("/", ids);
    }

    public void NotifyAddinLoaded (RuntimeAddin ad, bool recursive)
    {
      if (_extensionNode != null && _extensionNode.AddinId == ad.Addin.Id)
        _extensionNode.NotifyAddinLoaded ();
      if (recursive && _childrenFromExtensionsLoaded) {
        foreach (TreeNode node in Children)
          node.NotifyAddinLoaded (ad, true);
      }
    }

    public ExtensionPoint FindLoadedExtensionPoint (string path)
    {
      if (path.StartsWith ("/"))
        path = path.Substring (1);

      string[] parts = path.Split ('/');
      TreeNode curNode = this;

      foreach (string part in parts) {
        var node = curNode.GetChildNode (part);
        if (node != null) {
          curNode = node;
          if (!curNode.ChildrenFromExtensionsLoaded)
            return null;
          if (curNode.ExtensionPoint != null)
            return curNode.ExtensionPoint;
          continue;
        }
        return null;
      }
      return null;
    }

    public void FindAddinNodes (string id, List<TreeNode> nodes)
    {
      if (id != null && _extensionPoint != null && _extensionPoint.RootAddin == id) {
        // It is an extension point created by the add-in. All nodes below this
        // extension point will be added to the list, even if they come from other add-ins.
        id = null;
      }

      if (_childrenFromExtensionsLoaded) {
        // Deep-first search, to make sure children are removed before the parent.
        foreach (TreeNode node in Children)
          node.FindAddinNodes (id, nodes);
      }

      if (id == null || AddinId == id)
        nodes.Add (this);
    }

    public bool NotifyChildrenChanged ()
    {
      if (_extensionNode != null)
        return _extensionNode.NotifyChildChanged ();
      else
        return false;
    }

    public void ResetCachedData (ExtensionContextTransaction transaction)
    {
      if (_extensionPoint != null) {
        string aid = Addin.GetIdName (_extensionPoint.ParentAddinDescription.AddinId);
        RuntimeAddin ad = addinEngine.GetAddin (transaction.GetAddinEngineTransaction(), aid);
        if (ad != null)
          _extensionPoint = ad.Addin.Description.ExtensionPoints [GetPath ()];
      }
      if (_childrenBuilder != null) {
        foreach (TreeNode cn in _childrenBuilder)
          cn.ResetCachedData (transaction);
      }

      foreach (TreeNode cn in _children)
        cn.ResetCachedData (transaction);
    }
  }
}
