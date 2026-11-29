//
// ConditionTypeDescription.cs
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
using System.Collections.Specialized;
using Mono.Addins.Serialization;

namespace Mono.Addins.Description
{
  /// <summary>
  /// A condition type definition.
  /// </summary>
  public sealed class ConditionTypeDescription: ObjectDescription
  {
    string _id;
    string _typeName;
    string _addinId;
    string _description;

    /// <summary>
    /// Initializes a new instance of the <see cref="Mono.Addins.Description.ConditionTypeDescription"/> class.
    /// </summary>
    public ConditionTypeDescription ()
    {
    }

    internal ConditionTypeDescription (XmlElement elem): base (elem)
    {
      _id = elem.GetAttribute ("id");
      _typeName = elem.GetAttribute ("type");
      _description = ReadXmlDescription ();
    }

    /// <summary>
    /// Copies data from another condition type definition
    /// </summary>
    /// <param name='cond'>
    /// Condition from which to copy
    /// </param>
    public void CopyFrom (ConditionTypeDescription cond)
    {
      _id = cond._id;
      _typeName = cond._typeName;
      _addinId = cond.AddinId;
      _description = cond._description;
    }

    internal override void Verify (string location, StringCollection errors)
    {
      VerifyNotEmpty (location + "ConditionType", errors, Id, "id");
      VerifyNotEmpty (location + "ConditionType (" + Id + ")", errors, TypeName, "type");
    }

    /// <summary>
    /// Gets or sets the identifier of the condition type
    /// </summary>
    /// <value>
    /// The identifier.
    /// </value>
    public string Id {
      get { return _id != null ? _id : string.Empty; }
      set { _id = value; }
    }

    /// <summary>
    /// Gets or sets the name of the type that implements the condition
    /// </summary>
    /// <value>
    /// The name of the type.
    /// </value>
    public string TypeName {
      get { return _typeName != null ? _typeName : string.Empty; }
      set { _typeName = value; }
    }

    /// <summary>
    /// Gets or sets the description of the condition.
    /// </summary>
    /// <value>
    /// The description.
    /// </value>
    public string Description {
      get { return _description != null ? _description : string.Empty; }
      set { _description = value; }
    }

    internal string AddinId {
      get { return _addinId; }
      set { _addinId = value; }
    }

    internal override void SaveXml (XmlElement parent)
    {
      CreateElement (parent, "ConditionType");
      Element.SetAttribute ("id", _id);
      Element.SetAttribute ("type", _typeName);
      SaveXmlDescription (_description);
    }

    internal override void Write (BinaryXmlWriter writer)
    {
      writer.WriteValue ("Id", Id);
      writer.WriteValue ("TypeName", TypeName);
      writer.WriteValue ("Description", Description);
      writer.WriteValue ("AddinId", AddinId);
    }

    internal override void Read (BinaryXmlReader reader)
    {
      Id = reader.ReadStringValue ("Id");
      TypeName = reader.ReadStringValue ("TypeName");
      if (!reader.IgnoreDescriptionData)
        Description = reader.ReadStringValue ("Description");
      AddinId = reader.ReadStringValue ("AddinId");
    }
  }
}
