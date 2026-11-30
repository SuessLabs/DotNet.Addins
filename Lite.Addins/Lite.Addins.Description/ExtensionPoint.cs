//
// ExtensionPoint.cs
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
using System.Collections;
using System.Xml;
using Lite.Addins.Serialization;
using System.Collections.Specialized;
using System.Collections.Generic;

namespace Lite.Addins.Description
{
  /// <summary>
  /// An extension point definition.
  /// </summary>
  public sealed class ExtensionPoint: ObjectDescription
  {
    string _path;
    string _name;
    string _description;
    ExtensionNodeSet _nodeSet;
    ConditionTypeDescriptionCollection _conditions;
    string _defaultInsertBefore;
    string _defaultInsertAfter;

    // Information gathered from others addins:

    List<string> _addins;  // Add-ins which extend this extension point
    string _rootAddin;     // Add-in which defines this extension point

    internal ExtensionPoint (XmlElement elem): base (elem)
    {
      _path = elem.GetAttribute ("path");
      _name = elem.GetAttribute ("name");
      _defaultInsertBefore = elem.GetAttribute ("defaultInsertBefore");
      _defaultInsertAfter = elem.GetAttribute ("defaultInsertAfter");
      _description = ReadXmlDescription ();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Lite.Addins.Description.ExtensionPoint"/> class.
    /// </summary>
    public ExtensionPoint ()
    {
    }

    /// <summary>
    /// Copies another extension point.
    /// </summary>
    /// <param name='ep'>
    /// Extension point from which to copy.
    /// </param>
    public void CopyFrom (ExtensionPoint ep)
    {
      _path = ep._path;
      _name = ep._name;
      _defaultInsertBefore = ep._defaultInsertBefore;
      _defaultInsertAfter = ep._defaultInsertAfter;
      _description = ep._description;
      NodeSet.CopyFrom (ep.NodeSet);
      Conditions.Clear ();
      foreach (ConditionTypeDescription cond in ep.Conditions) {
        ConditionTypeDescription cc = new ConditionTypeDescription ();
        cc.CopyFrom (cond);
        Conditions.Add (cc);
      }
      Addins.Clear ();
      foreach (string s in ep.Addins)
        Addins.Add (s);
      _rootAddin = ep._rootAddin;
    }

    internal override void Verify (string location, StringCollection errors)
    {
      VerifyNotEmpty (location + "ExtensionPoint", errors, Path, "path");
      NodeSet.Verify (location + "ExtensionPoint (" + Path + ")/", errors);
      Conditions.Verify (location + "ExtensionPoint (" + Path + ")/", errors);
    }

    internal void SetExtensionsAddinId (string addinId)
    {
      NodeSet.SetExtensionsAddinId (addinId);
      foreach (ConditionTypeDescription cond in Conditions)
        cond.AddinId = addinId;
      Addins.Add (addinId);
    }

    internal void MergeWith (string thisAddinId, ExtensionPoint ep)
    {
      NodeSet.MergeWith (thisAddinId, ep.NodeSet);

      foreach (ConditionTypeDescription cond in ep.Conditions) {
        if (cond.AddinId != thisAddinId && !Conditions.Contains (cond))
          Conditions.Add (cond);
      }
      foreach (string s in ep.Addins) {
        if (!Addins.Contains (s))
          Addins.Add (s);
      }
    }

    internal void UnmergeExternalData (string thisAddinId, Hashtable addinsToUnmerge)
    {
      NodeSet.UnmergeExternalData (thisAddinId, addinsToUnmerge);

      var todel = new List<ConditionTypeDescription> ();
      foreach (ConditionTypeDescription cond in Conditions) {
        if (cond.AddinId != thisAddinId && (addinsToUnmerge == null || addinsToUnmerge.Contains (cond.AddinId)))
          todel.Add (cond);
      }
      foreach (ConditionTypeDescription cond in todel)
        Conditions.Remove (cond);

      if (addinsToUnmerge == null)
        Addins.Clear ();
      else {
        foreach (string s in addinsToUnmerge.Keys)
          Addins.Remove (s);
      }
      if (thisAddinId != null && !Addins.Contains (thisAddinId))
        Addins.Add (thisAddinId);
    }

    internal void Clear ()
    {
      NodeSet.Clear ();
      Conditions.Clear ();
      Addins.Clear ();
    }

    internal override void SaveXml (XmlElement parent)
    {
      CreateElement (parent, "ExtensionPoint");

      Element.SetAttribute ("path", Path);

      if (Name.Length > 0)
        Element.SetAttribute ("name", Name);
      else
        Element.RemoveAttribute ("name");

      if (DefaultInsertBefore.Length > 0)
        Element.SetAttribute ("defaultInsertBefore", DefaultInsertBefore);
      else
        Element.RemoveAttribute ("defaultInsertBefore");

      if (DefaultInsertAfter.Length > 0)
        Element.SetAttribute ("defaultInsertAfter", DefaultInsertAfter);
      else
        Element.RemoveAttribute ("defaultInsertAfter");

      SaveXmlDescription (Description);

      if (_nodeSet != null) {
        _nodeSet.Element = Element;
        _nodeSet.SaveXml (parent);
      }
    }

    /// <summary>
    /// Gets or sets the path that identifies the extension point.
    /// </summary>
    /// <value>
    /// The path.
    /// </value>
    public string Path {
      get { return _path != null ? _path : string.Empty; }
      set { _path = value; }
    }

    /// <summary>
    /// Gets or sets the display name of the extension point.
    /// </summary>
    /// <value>
    /// The name.
    /// </value>
    public string Name {
      get { return _name != null ? _name : string.Empty; }
      set { _name = value; }
    }

    /// <summary>
    /// Gets or sets the description of the extension point.
    /// </summary>
    /// <value>
    /// The description.
    /// </value>
    public string Description {
      get { return _description != null ? _description : string.Empty; }
      set { _description = value; }
    }

    /// <summary>
    /// Gets a list of add-ins that extend this extension point.
    /// </summary>
    /// <remarks>
    /// This value is only available when the add-in description is loaded from an add-in registry.
    /// </remarks>
    public string[] ExtenderAddins {
      get {
        return Addins.ToArray ();
      }
    }

    internal List<string> Addins {
      get {
        if (_addins == null)
          _addins = new List<string> ();
        return _addins;
      }
    }

    internal string RootAddin {
      get { return _rootAddin; }
      set { _rootAddin = value; }
    }

    /// <summary>
    /// A node set which specifies the node types allowed in this extension point.
    /// </summary>
    /// <value>
    /// The node set.
    /// </value>
    public ExtensionNodeSet NodeSet {
      get {
        if (_nodeSet == null) {
          if (Element != null)
            _nodeSet = new ExtensionNodeSet (Element);
          else
            _nodeSet = new ExtensionNodeSet ();
          _nodeSet.SetParent (this);
        }
        return _nodeSet;
      }
    }

    internal void SetNodeSet (ExtensionNodeSet nset)
    {
      // Used only by the addin updater
      _nodeSet = nset;
      _nodeSet.SetParent (this);
    }

    /// <summary>
    /// Gets the conditions available in this node set.
    /// </summary>
    /// <value>
    /// The conditions.
    /// </value>
    public ConditionTypeDescriptionCollection Conditions {
      get {
        if (_conditions == null) {
          _conditions = new ConditionTypeDescriptionCollection (this);
          if (Element != null) {
            foreach (XmlElement elem in Element.SelectNodes ("ConditionType"))
              _conditions.Add (new ConditionTypeDescription (elem));
          }
        }
        return _conditions;
      }
    }

    /// <summary>
    /// Adds an extension node type.
    /// </summary>
    /// <returns>
    /// The extension node type.
    /// </returns>
    /// <param name='name'>
    /// Name of the node
    /// </param>
    /// <param name='typeName'>
    /// Name of the type that implements the extension node.
    /// </param>
    /// <remarks>
    /// This method can be used to register a new allowed node type for the extension point.
    /// </remarks>
    public ExtensionNodeType AddExtensionNode (string name, string typeName)
    {
      ExtensionNodeType ntype = new ExtensionNodeType();
      ntype.Id = name;
      ntype.TypeName = typeName;
      NodeSet.NodeTypes.Add(ntype);
      return ntype;

    }

    /// <summary>
    /// The id of the extension before which new extensions will be added, unless the extension defines its own InsertBefore value
    /// </summary>
    /// <value>The default insert before.</value>
    public string DefaultInsertBefore {
      get { return _defaultInsertBefore ?? ""; }
      set { _defaultInsertBefore = value; }
    }

    /// <summary>
    /// The id of the extension after which new extensions will be added, unless the extension defines its own InsertAfter value
    /// </summary>
    /// <value>The default insert before.</value>
    public string DefaultInsertAfter {
      get { return _defaultInsertAfter ?? ""; }
      set { _defaultInsertAfter = value; }
    }

    internal override void Write (BinaryXmlWriter writer)
    {
      writer.WriteValue ("path", _path);
      writer.WriteValue ("name", _name);
      writer.WriteValue ("description", Description);
      writer.WriteValue ("rootAddin", _rootAddin);
      writer.WriteValue ("addins", Addins);
      writer.WriteValue ("NodeSet", NodeSet);
      writer.WriteValue ("Conditions", Conditions);
      writer.WriteValue ("defaultInsertBefore", _defaultInsertBefore);
      writer.WriteValue ("defaultInsertAfter", _defaultInsertAfter);
    }

    internal override void Read (BinaryXmlReader reader)
    {
      _path = reader.ReadStringValue ("path");
      _name = reader.ReadStringValue ("name");
      if (!reader.IgnoreDescriptionData)
        _description = reader.ReadStringValue ("description");
      _rootAddin = reader.ReadStringValue ("rootAddin");
      _addins = (List<string>) reader.ReadValue ("addins", new List<string> ());
      _nodeSet = (ExtensionNodeSet) reader.ReadValue ("NodeSet");
      _conditions = (ConditionTypeDescriptionCollection) reader.ReadValue ("Conditions", new ConditionTypeDescriptionCollection (this));
      _defaultInsertBefore = reader.ReadStringValue ("defaultInsertBefore");
      _defaultInsertAfter = reader.ReadStringValue ("defaultInsertAfter");
      if (_nodeSet != null)
        _nodeSet.SetParent (this);
    }
  }
}
