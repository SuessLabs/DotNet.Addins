//
// ExtensionPointAttribute.cs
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

namespace Mono.Addins
{
  /// <summary>
  /// Declares an extension point.
  /// </summary>
  [AttributeUsage (AttributeTargets.Assembly, AllowMultiple=true)]
  public class ExtensionPointAttribute: Attribute
  {
    string _path;
    Type _nodeType;
    string _nodeTypeName;
    string _nodeName;
    string _desc;
    string _name;
    Type _objectType;
    string _objectTypeName;
    Type _customAttributeType;
    string _customAttributeTypeName;
    string _defaultInsertBefore;
    string _defaultInsertAfter;

    /// <summary>
    /// Initializes a new instance
    /// </summary>
    public ExtensionPointAttribute ()
    {
    }

    /// <summary>
    /// Initializes a new instance
    /// </summary>
    /// <param name="path">
    /// Extension path that identifies the extension point
    /// </param>
    public ExtensionPointAttribute (string path)
    {
      this._path = path;
    }

    /// <summary>
    /// Initializes a new instance
    /// </summary>
    /// <param name="path">
    /// Extension path that identifies the extension point
    /// </param>
    /// <param name="nodeType">
    /// Type of the extension node to be created for extensions
    /// </param>
    public ExtensionPointAttribute (string path, Type nodeType)
    {
      this._path = path;
      this._nodeType = nodeType;
    }

    /// <summary>
    /// Initializes a new instance
    /// </summary>
    /// <param name="path">
    /// Extension path that identifies the extension point
    /// </param>
    /// <param name="nodeName">
    /// Element name to be used when defining an extension in an XML manifest.
    /// </param>
    /// <param name="nodeType">
    /// Type of the extension node to be created for extensions
    /// </param>
    public ExtensionPointAttribute (string path, string nodeName, Type nodeType)
    {
      this._path = path;
      this._nodeType = nodeType;
      this._nodeName = nodeName;
    }

    /// <summary>
    /// Extension path that identifies the extension point
    /// </summary>
    public string Path {
      get { return _path != null ? _path : string.Empty; }
      set { _path = value; }
    }

    /// <summary>
    /// Long description of the extension point.
    /// </summary>
    public string Description {
      get { return _desc != null ? _desc : string.Empty; }
      set { _desc = value; }
    }

    /// <summary>
    /// Type of the extension node to be created for extensions
    /// </summary>
    public Type NodeType {
      get { return _nodeType != null ? _nodeType : typeof(TypeExtensionNode); }
      set { _nodeType = value; _nodeTypeName = value.AssemblyQualifiedName; }
    }

    internal string NodeTypeName
    {
      get { return _nodeTypeName != null ? _nodeTypeName : typeof(TypeExtensionNode).AssemblyQualifiedName; }
      set { _nodeTypeName = value; }
    }

    /// <summary>
    /// Expected extension object type (when nodes are of type TypeExtensionNode)
    /// </summary>
    public Type ObjectType {
      get { return _objectType; }
      set { _objectType = value; _objectTypeName = value.AssemblyQualifiedName; }
    }

    /// <summary>
    /// Element name to be used when defining an extension in an XML manifest. The default name is "Type".
    /// </summary>
    public string NodeName {
      get { return _nodeName != null && _nodeName.Length > 0 ? _nodeName : string.Empty; }
      set { _nodeName = value; }
    }

    /// <summary>
    /// Display name of the extension point.
    /// </summary>
    public string Name {
      get { return _name != null ? _name : string.Empty; }
      set { _name = value; }
    }

    /// <summary>
    /// Type of the custom attribute to be used to specify metadata for the extension point
    /// </summary>
    public Type ExtensionAttributeType {
      get { return this._customAttributeType; }
      set { this._customAttributeType = value; _customAttributeTypeName = value.AssemblyQualifiedName; }
    }

    internal string ExtensionAttributeTypeName {
      get { return this._customAttributeTypeName; }
      set { this._customAttributeTypeName = value; }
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
  }
}
