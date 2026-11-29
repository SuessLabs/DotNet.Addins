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
using Mono.Addins.Description;
using System.Collections.Immutable;
using System.Linq;

namespace Mono.Addins
{
  internal class AddinInfo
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
    bool _defaultEnabled = true;
    bool _isroot;
    ImmutableArray<Dependency> _dependencies;
    ImmutableArray<Dependency> _optionalDependencies;
    IAddinPropertyCollection _properties;

    private AddinInfo ()
    {
      _dependencies = ImmutableArray<Dependency>.Empty;
      _optionalDependencies = ImmutableArray<Dependency>.Empty;
    }

    public string Id {
      get { return Addin.GetFullId (_namspace, _id, _version); }
    }

    public string LocalId {
      get { return _id; }
    }

    public string Namespace {
      get { return _namspace; }
    }

    public bool IsRoot {
      get { return _isroot; }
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
    }

    public string Version {
      get { return _version; }
    }

    public string BaseVersion {
      get { return _baseVersion; }
    }

    public string Author {
      get {
        string s = Properties.GetPropertyValue ("Author");
        if (s.Length > 0)
          return s;
        return _author;
      }
    }

    public string Copyright {
      get {
        string s = Properties.GetPropertyValue ("Copyright");
        if (s.Length > 0)
          return s;
        return _copyright;
      }
    }

    public string Url {
      get {
        string s = Properties.GetPropertyValue ("Url");
        if (s.Length > 0)
          return s;
        return _url;
      }
    }

    public string Description {
      get {
        string s = Properties.GetPropertyValue ("Description");
        if (s.Length > 0)
          return s;
        return _description;
      }
    }

    public string Category {
      get {
        string s = Properties.GetPropertyValue ("Category");
        if (s.Length > 0)
          return s;
        return _category;
      }
    }

    public bool EnabledByDefault {
      get { return _defaultEnabled; }
    }

    public ImmutableArray<Dependency> Dependencies {
      get { return _dependencies; }
    }

    public ImmutableArray<Dependency> OptionalDependencies {
      get { return _optionalDependencies; }
    }

    public IAddinPropertyCollection Properties {
      get { return _properties; }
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
      info._isroot = description.IsRoot;
      info._defaultEnabled = description.EnabledByDefault;

      info._dependencies = ImmutableArray<Dependency>.Empty.AddRange (description.MainModule.Dependencies);
      info._optionalDependencies = ImmutableArray<Dependency>.Empty.AddRange (description.OptionalModules.SelectMany(module => module.Dependencies));
      info._properties = description.Properties;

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

    public int CompareVersionTo (AddinInfo other)
    {
      return Addin.CompareVersions (this._version, other.Version);
    }
  }
}
