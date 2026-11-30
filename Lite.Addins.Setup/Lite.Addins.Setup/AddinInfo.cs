//
// AddinInfo.cs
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
using System.IO;
using System.Collections;
using System.Xml;
using System.Xml.Serialization;
using Lite.Addins.Description;

namespace Lite.Addins.Setup
{
  public class AddinInfo: IAddinHeader
  {
    string _id = "";
    string _namspace = "";
    string _name = "";
    string _version = "";
    string _baseVersion = "";
    string _author = "";
    string _copyright = "";
    string _url = "";
    string _description = "";
    string _category = "";
    DependencyCollection _dependencies;
    DependencyCollection _optionalDependencies;
    AddinPropertyCollectionImpl _properties;

    public AddinInfo ()
    {
      _dependencies = new DependencyCollection ();
      _optionalDependencies = new DependencyCollection ();
      _properties = new AddinPropertyCollectionImpl ();
    }

    public string Id {
      get { return Addin.GetFullId (_namspace, _id, _version); }
    }

    [XmlElement ("Id")]
    public string LocalId {
      get { return _id; }
      set { _id = value; }
    }

    public string Namespace {
      get { return _namspace; }
      set { _namspace = value; }
    }

    public string Name {
      get {
        string s = Properties.GetPropertyValue ("Name");
        if (s.Length > 0)
          return s;
        if (_name != null && _name.Length > 0)
          return _name;
        string sid = _id;
        if (sid.StartsWith ("__"))
          sid = sid.Substring (2);
        return Addin.GetFullId (_namspace, sid, null);
      }
      set { _name = value; }
    }

    public string Version {
      get { return _version; }
      set { _version = value; }
    }

    public string BaseVersion {
      get { return _baseVersion; }
      set { _baseVersion = value; }
    }

    public string Author {
      get {
        string s = Properties.GetPropertyValue ("Author");
        if (s.Length > 0)
          return s;
        return _author;
      }
      set { _author = value; }
    }

    public string Copyright {
      get {
        string s = Properties.GetPropertyValue ("Copyright");
        if (s.Length > 0)
          return s;
        return _copyright;
      }
      set { _copyright = value; }
    }

    public string Url {
      get {
        string s = Properties.GetPropertyValue ("Url");
        if (s.Length > 0)
          return s;
        return _url;
      }
      set { _url = value; }
    }

    public string Description {
      get {
        string s = Properties.GetPropertyValue ("Description");
        if (s.Length > 0)
          return s;
        return _description;
      }
      set { _description = value; }
    }

    public string Category {
      get {
        string s = Properties.GetPropertyValue ("Category");
        if (s.Length > 0)
          return s;
        return _category;
      }
      set { _category = value; }
    }

    #pragma warning disable CS0612 // Type or member is obsolete

    [XmlArrayItem ("AddinDependency", typeof(AddinDependency))]
    [XmlArrayItem ("NativeDependency", typeof(NativeDependency))]
    [XmlArrayItem ("AssemblyDependency", typeof(AssemblyDependency))]
    public DependencyCollection Dependencies {
      get { return _dependencies; }
    }

    [XmlArrayItem ("AddinDependency", typeof(AddinDependency))]
    [XmlArrayItem ("NativeDependency", typeof(NativeDependency))]
    [XmlArrayItem ("AssemblyDependency", typeof(AssemblyDependency))]
    public DependencyCollection OptionalDependencies {
      get { return _optionalDependencies; }
    }

    #pragma warning restore CS0612 // Type or member is obsolete

    [XmlArrayItem ("Property", typeof(AddinProperty))]
    public AddinPropertyCollectionImpl Properties {
      get { return _properties; }
    }

    IAddinPropertyCollection IAddinHeader.Properties {
      get { return _properties; }
    }

    public static AddinInfo ReadFromAddinFile (StreamReader r)
    {
      XmlDocument doc = new XmlDocument ();
      doc.Load (r);
      r.Close ();

      AddinInfo info = new AddinInfo ();
      info._id = doc.DocumentElement.GetAttribute ("id");
      info._namspace = doc.DocumentElement.GetAttribute ("namespace");
      info._name = doc.DocumentElement.GetAttribute ("name");
      if (info._id == "") info._id = info._name;
      info._version = doc.DocumentElement.GetAttribute ("version");
      info._author = doc.DocumentElement.GetAttribute ("author");
      info._copyright = doc.DocumentElement.GetAttribute ("copyright");
      info._url = doc.DocumentElement.GetAttribute ("url");
      info._description = doc.DocumentElement.GetAttribute ("description");
      info._category = doc.DocumentElement.GetAttribute ("category");
      info._baseVersion = doc.DocumentElement.GetAttribute ("compatVersion");
      AddinPropertyCollectionImpl props = new AddinPropertyCollectionImpl ();
      info._properties = props;
      ReadHeader (info, props, doc.DocumentElement);
      ReadDependencies (info.Dependencies, info.OptionalDependencies, doc.DocumentElement);
      return info;
    }

    static void ReadDependencies (DependencyCollection deps, DependencyCollection opDeps, XmlElement elem)
    {
      foreach (XmlElement dep in elem.SelectNodes ("Dependencies/Addin")) {
        AddinDependency adep = new AddinDependency ();
        adep.AddinId = dep.GetAttribute ("id");
        string v = dep.GetAttribute ("version");
        if (v.Length != 0)
          adep.Version = v;
        deps.Add (adep);
      }

      foreach (XmlElement dep in elem.SelectNodes ("Dependencies/Assembly")) {
        AssemblyDependency adep = new AssemblyDependency ();
        adep.FullName = dep.GetAttribute ("name");
        adep.Package = dep.GetAttribute ("package");
        deps.Add (adep);
      }

      foreach (XmlElement mod in elem.SelectNodes ("Module"))
        ReadDependencies (opDeps, opDeps, mod);
    }

    static void ReadHeader (AddinInfo info, AddinPropertyCollectionImpl properties, XmlElement elem)
    {
      elem = elem.SelectSingleNode ("Header") as XmlElement;
      if (elem == null)
        return;
      foreach (XmlNode xprop in elem.ChildNodes) {
        XmlElement prop = xprop as XmlElement;
        if (prop != null) {
          switch (prop.LocalName) {
          case "Id": info._id = prop.InnerText; break;
          case "Namespace": info._namspace = prop.InnerText; break;
          case "Version": info._version = prop.InnerText; break;
          case "CompatVersion": info._baseVersion = prop.InnerText; break;
          default: {
            AddinProperty aprop = new AddinProperty ();
            aprop.Name = prop.LocalName;
            if (prop.HasAttribute ("locale"))
              aprop.Locale = prop.GetAttribute ("locale");
            aprop.Value = prop.InnerText;
            properties.Add (aprop);
            break;
          }}
        }
      }
    }

    internal static AddinInfo ReadFromDescription (AddinDescription description)
    {
      AddinInfo info = new AddinInfo ();
      info._id = description.LocalId;
      info._namspace = description.Namespace;
      info._name = description.Name;
      info._version = description.Version;
      info._author = description.Author;
      info._copyright = description.Copyright;
      info._url = description.Url;
      info._description = description.Description;
      info._category = description.Category;
      info._baseVersion = description.CompatVersion;
      info._properties = new AddinPropertyCollectionImpl (description.Properties);

      foreach (Dependency dep in description.MainModule.Dependencies)
        info.Dependencies.Add (dep);

      foreach (ModuleDescription mod in description.OptionalModules) {
        foreach (Dependency dep in mod.Dependencies)
          info.OptionalDependencies.Add (dep);
      }
      return info;
    }

    public bool SupportsVersion (string version)
    {
      if (Addin.CompareVersions (Version, version) > 0)
        return false;
      if (_baseVersion == "")
        return true;
      return Addin.CompareVersions (BaseVersion, version) >= 0;
    }

    public int CompareVersionTo (IAddinHeader other)
    {
      return Addin.CompareVersions (this._version, other.Version);
    }
  }

  /// <summary>
  /// Basic add-in information
  /// </summary>
  public interface IAddinHeader
  {
    /// <summary>
    /// Full identifier of the add-in
    /// </summary>
    string Id {
      get;
    }

    /// <summary>
    /// Display name of the add-in
    /// </summary>
    string Name {
      get;
    }

    /// <summary>
    /// Namespace of the add-in
    /// </summary>
    string Namespace {
      get;
    }

    /// <summary>
    /// Version of the add-in
    /// </summary>
    string Version {
      get;
    }

    /// <summary>
    /// Version with which this add-in is compatible
    /// </summary>
    string BaseVersion {
      get;
    }

    /// <summary>
    /// Add-in author
    /// </summary>
    string Author {
      get;
    }

    /// <summary>
    /// Add-in copyright
    /// </summary>
    string Copyright {
      get;
    }

    /// <summary>
    /// Web page URL with more information about the add-in
    /// </summary>
    string Url {
      get;
    }

    /// <summary>
    /// Description of the add-in
    /// </summary>
    string Description {
      get;
    }

    /// <summary>
    /// Category of the add-in
    /// </summary>
    string Category {
      get;
    }

    /// <summary>
    /// Dependencies of the add-in
    /// </summary>
    DependencyCollection Dependencies {
      get;
    }

    /// <summary>
    /// Optional dependencies of the add-in
    /// </summary>
    DependencyCollection OptionalDependencies {
      get;
    }

    /// <summary>
    /// Custom properties specified in the add-in header
    /// </summary>
    IAddinPropertyCollection Properties {
      get;
    }

    /// <summary>
    /// Compares the versions of two add-ins
    /// </summary>
    /// <param name="other">
    /// Another add-in
    /// </param>
    /// <returns>
    /// Result of comparison
    /// </returns>
    int CompareVersionTo (IAddinHeader other);
  }
}
