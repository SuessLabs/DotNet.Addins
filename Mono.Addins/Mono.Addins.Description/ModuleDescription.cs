//
// ModuleDescription.cs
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
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Collections.Specialized;
using Mono.Addins.Serialization;
using Mono.Addins.Database;
using System.Diagnostics;

namespace Mono.Addins.Description
{
  /// <summary>
  /// A module definition.
  /// </summary>
  /// <remarks>
  /// Optional modules can be used to declare extensions which will be registered only if some
  /// specified add-in dependencies can be satisfied.
  /// </remarks>
  public class ModuleDescription: ObjectDescription
  {
    StringCollection _assemblies;
    StringCollection _assemblyNames;
    StringCollection _dataFiles;
    StringCollection _ignorePaths;
    DependencyCollection _dependencies;
    ExtensionCollection _extensions;

    // Used only at run time
    internal RuntimeAddin RuntimeAddin;

    internal ModuleDescription (XmlElement element)
    {
      Element = element;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Mono.Addins.Description.ModuleDescription"/> class.
    /// </summary>
    public ModuleDescription ()
    {
    }

    internal void MergeWith (ModuleDescription module)
    {
      Dependencies.AddRange (module.Dependencies);
      Extensions.AddRange (module.Extensions);
    }

    /// <summary>
    /// Checks if this module depends on the specified add-in.
    /// </summary>
    /// <returns>
    /// <c>true</c> if there is a dependency.
    /// </returns>
    /// <param name='addinId'>
    /// Identifier of the add-in
    /// </param>
    public bool DependsOnAddin (string addinId)
    {
      AddinDescription desc = Parent as AddinDescription;
      if (desc == null)
        throw new InvalidOperationException ();

      foreach (Dependency dep in Dependencies) {
        AddinDependency adep = dep as AddinDependency;
        if (adep == null) continue;
        if (Addin.GetFullId (desc.Namespace, adep.AddinId, adep.Version) == addinId)
          return true;
      }
      return false;
    }

    /// <summary>
    /// Gets the list of paths to be ignored by the add-in scanner.
    /// </summary>
    public StringCollection IgnorePaths {
      get {
        if (_ignorePaths == null)
          _ignorePaths = new StringCollection ();
        return _ignorePaths;
      }
    }

    /// <summary>
    /// Gets all external files
    /// </summary>
    /// <value>
    /// All files.
    /// </value>
    /// <remarks>
    /// External files are data files and assemblies explicitly referenced in the Runtime section of the add-in manifest.
    /// </remarks>
    public StringCollection AllFiles {
      get {
        StringCollection col = new StringCollection ();
        foreach (string s in Assemblies)
          col.Add (s);

        foreach (string d in DataFiles)
          col.Add (d);

        return col;
      }
    }

    /// <summary>
    /// Gets the list of external assemblies used by this module.
    /// </summary>
    public StringCollection Assemblies {
      get {
        if (_assemblies == null) {
          if (Element != null)
            InitCollections ();
          else
            _assemblies = new StringCollection ();
        }
        return _assemblies;
      }
    }

    public StringCollection AssemblyNames {
      get {
        if (_assemblyNames == null) {
          _assemblyNames = new StringCollection ();
        }
        return _assemblyNames;
      }
    }

    /// <summary>
    /// Gets the list of external data files used by this module
    /// </summary>
    public StringCollection DataFiles {
      get {
        if (_dataFiles == null) {
          if (Element != null)
            InitCollections ();
          else
            _dataFiles = new StringCollection ();
        }
        return _dataFiles;
      }
    }

    /// <summary>
    /// Gets the dependencies of this module
    /// </summary>
    public DependencyCollection Dependencies {
      get {
        if (_dependencies == null) {
          _dependencies = new DependencyCollection (this);
          if (Element != null) {
            XmlNodeList elems = Element.SelectNodes ("Dependencies/*");

            foreach (XmlNode node in elems) {
              XmlElement elem = node as XmlElement;
              if (elem == null) continue;

              if (elem.Name == "Addin") {
                AddinDependency dep = new AddinDependency (elem);
                _dependencies.Add (dep);
              } else if (elem.Name == "Assembly") {
                AssemblyDependency dep = new AssemblyDependency (elem);
                _dependencies.Add (dep);
              }
            }
          }
        }
        return _dependencies;
      }
    }

    /// <summary>
    /// Gets the extensions of this module
    /// </summary>
    public ExtensionCollection Extensions {
      get {
        if (_extensions == null) {
          _extensions = new ExtensionCollection (this);
          if (Element != null) {
            foreach (XmlElement elem in Element.SelectNodes ("Extension"))
              _extensions.Add (new Extension (elem));
          }
        }
        return _extensions;
      }
    }

    /// <summary>
    /// Adds an extension node to the module.
    /// </summary>
    /// <returns>
    /// The extension node.
    /// </returns>
    /// <param name='path'>
    /// Path that identifies the extension point.
    /// </param>
    /// <param name='nodeName'>
    /// Node name.
    /// </param>
    /// <remarks>
    /// This method creates a new Extension object for the provided path if none exist.
    /// </remarks>
    public ExtensionNodeDescription AddExtensionNode (string path, string nodeName)
    {
      ExtensionNodeDescription node = new ExtensionNodeDescription (nodeName);
      GetExtension (path).ExtensionNodes.Add (node);
      return node;
    }

    /// <summary>
    /// Gets an extension instance.
    /// </summary>
    /// <returns>
    /// The extension instance.
    /// </returns>
    /// <param name='path'>
    /// Path that identifies the extension point that the extension extends.
    /// </param>
    /// <remarks>
    /// This method creates a new Extension object for the provided path if none exist.
    /// </remarks>
    public Extension GetExtension (string path)
    {
      foreach (Extension e in Extensions) {
        if (e.Path == path)
          return e;
      }
      Extension ex = new Extension (path);
      Extensions.Add (ex);
      return ex;
    }

    internal override void SaveXml (XmlElement parent)
    {
      CreateElement (parent, "Module");

      if (_assemblies != null || _dataFiles != null || _ignorePaths != null) {
        XmlElement runtime = GetRuntimeElement ();

        while (runtime.FirstChild != null)
          runtime.RemoveChild (runtime.FirstChild);

        if (_assemblies != null) {
          foreach (string s in _assemblies) {
            XmlElement asm = Element.OwnerDocument.CreateElement ("Import");
            asm.SetAttribute ("assembly", s);
            runtime.AppendChild (asm);
          }
        }
        if (_dataFiles != null) {
          foreach (string s in _dataFiles) {
            XmlElement asm = Element.OwnerDocument.CreateElement ("Import");
            asm.SetAttribute ("file", s);
            runtime.AppendChild (asm);
          }
        }
        if (_ignorePaths != null) {
          foreach (string s in _ignorePaths) {
            XmlElement asm = Element.OwnerDocument.CreateElement ("ScanExclude");
            asm.SetAttribute ("path", s);
            runtime.AppendChild (asm);
          }
        }
        runtime.AppendChild (Element.OwnerDocument.CreateTextNode ("\n"));
      }

      // Save dependency information

      if (_dependencies != null) {
        XmlElement deps = GetDependenciesElement ();
        _dependencies.SaveXml (deps);
        deps.AppendChild (Element.OwnerDocument.CreateTextNode ("\n"));

        if (_extensions != null)
          _extensions.SaveXml (Element);
      }
    }

    /// <summary>
    /// Adds an add-in reference (there is a typo in the method name)
    /// </summary>
    /// <param name='id'>
    /// Identifier of the add-in.
    /// </param>
    /// <param name='version'>
    /// Version of the add-in.
    /// </param>
    public void AddAssemblyReference (string id, string version)
    {
      XmlElement deps = GetDependenciesElement ();
      if (deps.SelectSingleNode ("Addin[@id='" + id + "']") != null)
        return;

      XmlElement dep = Element.OwnerDocument.CreateElement ("Addin");
      dep.SetAttribute ("id", id);
      dep.SetAttribute ("version", version);
      deps.AppendChild (dep);
    }

    XmlElement GetDependenciesElement ()
    {
      XmlElement de = Element ["Dependencies"];
      if (de != null)
        return de;

      de = Element.OwnerDocument.CreateElement ("Dependencies");
      Element.AppendChild (de);
      return de;
    }

    XmlElement GetRuntimeElement ()
    {
      XmlElement de = Element ["Runtime"];
      if (de != null)
        return de;

      de = Element.OwnerDocument.CreateElement ("Runtime");
      Element.AppendChild (de);
      return de;
    }

    void InitCollections ()
    {
      _dataFiles = new StringCollection ();
      _assemblies = new StringCollection ();

      XmlNodeList elems = Element.SelectNodes ("Runtime/*");
      foreach (XmlElement elem in elems) {
        if (elem.LocalName == "Import") {
          string asm = elem.GetAttribute ("assembly");
          if (asm.Length > 0) {
            _assemblies.Add (asm);
          } else {
            string file = elem.GetAttribute ("file");
            if (file.Length > 0)
              _dataFiles.Add (file);
          }
        } else if (elem.LocalName == "ScanExclude") {
          string path = elem.GetAttribute ("path");
          if (path.Length > 0)
            IgnorePaths.Add (path);
        }
      }
    }

    internal override void Verify (string location, StringCollection errors)
    {
      Dependencies.Verify (location + "Module/", errors);
      Extensions.Verify (location + "Module/", errors);
    }

    internal override void Write (BinaryXmlWriter writer)
    {
      // Normalize assembly and data file paths when saving as binary. Binary files are not supposed to be portable,
      // so it is safe to store platform-specific path separators.

      Debug.Assert (Assemblies.Count == AssemblyNames.Count);

      writer.WriteValue ("Assemblies", NormalizePaths (Assemblies));
      writer.WriteValue ("AssemblyNames", AssemblyNames);
      writer.WriteValue ("DataFiles", NormalizePaths (DataFiles));
      writer.WriteValue ("Dependencies", Dependencies);
      writer.WriteValue ("Extensions", Extensions);
      writer.WriteValue ("IgnorePaths", NormalizePaths (IgnorePaths));
    }

    internal override void Read (BinaryXmlReader reader)
    {
      // We can assume that paths read from a binary files are always normalized

      _assemblies = (StringCollection) reader.ReadValue ("Assemblies", new StringCollection ());
      _assemblyNames = (StringCollection) reader.ReadValue ("AssemblyNames", new StringCollection ());
      _dataFiles = (StringCollection) reader.ReadValue ("DataFiles", new StringCollection ());
      _dependencies = (DependencyCollection) reader.ReadValue ("Dependencies", new DependencyCollection (this));
      _extensions = (ExtensionCollection) reader.ReadValue ("Extensions", new ExtensionCollection (this));
      _ignorePaths = (StringCollection) reader.ReadValue ("IgnorePaths", new StringCollection ());

      Debug.Assert (Assemblies.Count == AssemblyNames.Count);
    }

    StringCollection NormalizePaths (StringCollection collection)
    {
      var list = new StringCollection ();
      foreach (var path in collection)
        list.Add (Util.NormalizePath (path));
      return list;
    }
  }
}
