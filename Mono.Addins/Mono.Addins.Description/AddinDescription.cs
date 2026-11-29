//
// AddinDescription.cs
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
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Collections.Specialized;
using Mono.Addins.Serialization;
using Mono.Addins.Database;
using System.Text;

namespace Mono.Addins.Description
{
  /// <summary>
  /// An add-in description
  /// </summary>
  /// <remarks>
  /// This class represent an add-in manifest. It has properties for getting
  /// all information, and methods for loading and saving files.
  ///  </remarks>
  public class AddinDescription: IBinaryXmlElement
  {
    XmlDocument _configDoc;
    string _configFile;
    AddinDatabase _ownerDatabase;

    string _id;
    string _name;
    string _ns;
    string _version;
    string _compatVersion;
    string _author;
    string _url;
    string _copyright;
    string _description;
    string _category;
    string _basePath;
    string _sourceAddinFile;
    bool _isroot;
    bool _hasUserId;
    bool _canWrite = true;
    bool _defaultEnabled = true;
    AddinFlags _flags = AddinFlags.None;
    string _domain;

    ModuleDescription _mainModule;
    ModuleCollection _optionalModules;
    ExtensionNodeSetCollection _nodeSets;
    ConditionTypeDescriptionCollection _conditionTypes;
    ExtensionPointCollection _extensionPoints;
    ExtensionNodeDescription _localizer;
    object[] _fileInfo;

    AddinPropertyCollectionImpl _properties;
    Dictionary<string,string> _variables;

    internal static BinaryXmlTypeMap typeMap;

    static AddinDescription ()
    {
      typeMap = new BinaryXmlTypeMap ();
      typeMap.RegisterType (typeof(AddinDescription), "AddinDescription");
      typeMap.RegisterType (typeof(Extension), "Extension");
      typeMap.RegisterType (typeof(ExtensionNodeDescription), "Node");
      typeMap.RegisterType (typeof(ExtensionNodeSet), "NodeSet");
      typeMap.RegisterType (typeof(ExtensionNodeType), "NodeType");
      typeMap.RegisterType (typeof(ExtensionPoint), "ExtensionPoint");
      typeMap.RegisterType (typeof(ModuleDescription), "ModuleDescription");
      typeMap.RegisterType (typeof(ConditionTypeDescription), "ConditionType");
      typeMap.RegisterType (typeof(Condition), "Condition");
      typeMap.RegisterType (typeof(AddinDependency), "AddinDependency");
      typeMap.RegisterType (typeof(AssemblyDependency), "AssemblyDependency");
      typeMap.RegisterType (typeof(NodeTypeAttribute), "NodeTypeAttribute");
      typeMap.RegisterType (typeof(AddinFileInfo), "FileInfo");
      typeMap.RegisterType (typeof(AddinProperty), "Property");
    }

    internal AddinDatabase OwnerDatabase {
      get { return _ownerDatabase; }
      set { _ownerDatabase = value; }
    }

    /// <summary>
    /// Gets or sets the path to the main addin file.
    /// </summary>
    /// <value>
    /// The addin file.
    /// </value>
    /// <remarks>
    /// The add-in file can be either the main assembly of an add-in or an xml manifest.
    /// </remarks>
    public string AddinFile {
      get { return _sourceAddinFile; }
      set { _sourceAddinFile = value; }
    }

    /// <summary>
    /// Gets the addin identifier.
    /// </summary>
    /// <value>
    /// The addin identifier.
    /// </value>
    public string AddinId {
      get { return Addin.GetFullId (Namespace, LocalId, Version); }
    }

    /// <summary>
    /// Gets or sets the local identifier.
    /// </summary>
    /// <value>
    /// The local identifier.
    /// </value>
    public string LocalId {
      get { return _id != null ? ParseString (_id) : string.Empty; }
      set { _id = value; _hasUserId = true; }
    }

    /// <summary>
    /// Gets or sets the namespace.
    /// </summary>
    /// <value>
    /// The namespace.
    /// </value>
    public string Namespace {
      get { return _ns != null ? ParseString (_ns) : string.Empty; }
      set { _ns = value; }
    }

    /// <summary>
    /// Gets or sets the display name of the add-in.
    /// </summary>
    /// <value>
    /// The name.
    /// </value>
    public string Name {
      get {
        string val = Properties.GetPropertyValue ("Name");
        if (val.Length > 0)
          return val;
        if (_name != null && _name.Length > 0)
          return ParseString (_name);
        if (HasUserId)
          return AddinId;
        else if (_sourceAddinFile != null)
          return Path.GetFileNameWithoutExtension (_sourceAddinFile);
        else
          return string.Empty;
      }
      set { _name = value; }
    }

    /// <summary>
    /// Gets or sets the version.
    /// </summary>
    /// <value>
    /// The version.
    /// </value>
    public string Version {
      get { return _version != null ? ParseString (_version) : string.Empty; }
      set { _version = value; }
    }

    /// <summary>
    /// Gets or sets the version of the add-in with which this add-in is backwards compatible.
    /// </summary>
    /// <value>
    /// The compat version.
    /// </value>
    public string CompatVersion {
      get { return _compatVersion != null ? ParseString (_compatVersion) : string.Empty; }
      set { _compatVersion = value; }
    }

    /// <summary>
    /// Gets or sets the author.
    /// </summary>
    /// <value>
    /// The author.
    /// </value>
    public string Author {
      get {
        string val = Properties.GetPropertyValue ("Author");
        if (val.Length > 0)
          return val;
        return ParseString (_author) ?? string.Empty;
      }
      set { _author = value; }
    }

    /// <summary>
    /// Gets or sets the Url where more information about the add-in can be found.
    /// </summary>
    /// <value>
    /// The URL.
    /// </value>
    public string Url {
      get {
        string val = Properties.GetPropertyValue ("Url");
        if (val.Length > 0)
          return val;
        return ParseString (_url) ?? string.Empty;
      }
      set { _url = value; }
    }

    /// <summary>
    /// Gets or sets the copyright.
    /// </summary>
    /// <value>
    /// The copyright.
    /// </value>
    public string Copyright {
      get {
        string val = Properties.GetPropertyValue ("Copyright");
        if (val.Length > 0)
          return val;
        return ParseString (_copyright) ?? string.Empty;
      }
      set { _copyright = value; }
    }

    /// <summary>
    /// Gets or sets the description of the add-in.
    /// </summary>
    /// <value>
    /// The description.
    /// </value>
    public string Description {
      get {
        string val = Properties.GetPropertyValue ("Description");
        if (val.Length > 0)
          return val;
        return ParseString (_description) ?? string.Empty;
      }
      set { _description = value; }
    }

    /// <summary>
    /// Gets or sets the category of the add-in.
    /// </summary>
    /// <value>
    /// The category.
    /// </value>
    public string Category {
      get {
        string val = Properties.GetPropertyValue ("Category");
        if (val.Length > 0)
          return val;
        return ParseString (_category) ?? string.Empty;
      }
      set { _category = value; }
    }

    /// <summary>
    /// Gets the base path for locating external files relative to the add-in.
    /// </summary>
    /// <value>
    /// The base path.
    /// </value>
    public string BasePath {
      get { return _basePath != null ? _basePath : string.Empty; }
    }

    internal void SetBasePath (string path)
    {
      _basePath = path;
    }

    /// <summary>
    /// Gets or sets a value indicating whether this instance is an add-in root.
    /// </summary>
    /// <value>
    /// <c>true</c> if this instance is an add-in root; otherwise, <c>false</c>.
    /// </value>
    public bool IsRoot {
      get { return _isroot; }
      set { _isroot = value; }
    }

    /// <summary>
    /// Gets or sets a value indicating whether this add-in is enabled by default.
    /// </summary>
    /// <value>
    /// <c>true</c> if enabled by default; otherwise, <c>false</c>.
    /// </value>
    public bool EnabledByDefault {
      get { return _defaultEnabled; }
      set { _defaultEnabled = value; }
    }

    /// <summary>
    /// Gets or sets the add-in flags.
    /// </summary>
    /// <value>
    /// The flags.
    /// </value>
    public AddinFlags Flags {
      get { return _flags; }
      set { _flags = value; }
    }

    internal bool HasUserId {
      get { return _hasUserId; }
      set { _hasUserId = value; }
    }

    /// <summary>
    /// Gets a value indicating whether this add-in can be disabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if this add-in can be disabled; otherwise, <c>false</c>.
    /// </value>
    public bool CanDisable {
      get { return (_flags & AddinFlags.CantDisable) == 0 && !IsHidden; }
    }

    /// <summary>
    /// Gets a value indicating whether this add-in can be uninstalled.
    /// </summary>
    /// <value>
    /// <c>true</c> if this instance can be uninstalled; otherwise, <c>false</c>.
    /// </value>
    public bool CanUninstall {
      get { return (_flags & AddinFlags.CantUninstall) == 0 && !IsHidden; }
    }

    /// <summary>
    /// Gets a value indicating whether this add-in is hidden.
    /// </summary>
    /// <value>
    /// <c>true</c> if this add-in is hidden; otherwise, <c>false</c>.
    /// </value>
    public bool IsHidden {
      get { return (_flags & AddinFlags.Hidden) != 0; }
    }

    internal bool SupportsVersion (string ver)
    {
      return Addin.CompareVersions (ver, Version) >= 0 &&
           (CompatVersion.Length == 0 || Addin.CompareVersions (ver, CompatVersion) <= 0);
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
        foreach (string s in MainModule.AllFiles)
          col.Add (s);

        foreach (ModuleDescription mod in OptionalModules) {
          foreach (string s in mod.AllFiles)
            col.Add (s);
        }
        return col;
      }
    }

    /// <summary>
    /// Gets all paths to be ignored by the add-in scanner.
    /// </summary>
    /// <value>
    /// All paths to be ignored.
    /// </value>
    public StringCollection AllIgnorePaths {
      get {
        StringCollection col = new StringCollection ();
        foreach (string s in MainModule.IgnorePaths)
          col.Add (s);

        foreach (ModuleDescription mod in OptionalModules) {
          foreach (string s in mod.IgnorePaths)
            col.Add (s);
        }
        return col;
      }
    }

    /// <summary>
    /// Gets the main module.
    /// </summary>
    /// <value>
    /// The main module.
    /// </value>
    public ModuleDescription MainModule {
      get {
        if (_mainModule == null) {
          if (RootElement == null)
            _mainModule = new ModuleDescription ();
          else
            _mainModule = new ModuleDescription (RootElement);
          _mainModule.SetParent (this);
        }
        return _mainModule;
      }
    }

    /// <summary>
    /// Gets the optional modules.
    /// </summary>
    /// <value>
    /// The optional modules.
    /// </value>
    /// <remarks>
    /// Optional modules can be used to declare extensions which will be registered only if some specified
    /// add-in dependencies can be satisfied. Dependencies specified in optional modules are 'soft dependencies',
    /// which means that they don't need to be satisfied in order to load the add-in.
    /// </remarks>
    public ModuleCollection OptionalModules {
      get {
        if (_optionalModules == null) {
          _optionalModules = new ModuleCollection (this);
          if (RootElement != null) {
            foreach (XmlElement mod in RootElement.SelectNodes ("Module"))
              _optionalModules.Add (new ModuleDescription (mod));
          }
        }
        return _optionalModules;
      }
    }

    /// <summary>
    /// Gets all modules (including the main module and all optional modules)
    /// </summary>
    /// <value>
    /// All modules.
    /// </value>
    public ModuleCollection AllModules {
      get {
        ModuleCollection col = new ModuleCollection (this);
        col.Add (MainModule);
        foreach (ModuleDescription mod in OptionalModules)
          col.Add (mod);
        return col;
      }
    }

    /// <summary>
    /// Gets the extension node sets.
    /// </summary>
    /// <value>
    /// The extension node sets.
    /// </value>
    public ExtensionNodeSetCollection ExtensionNodeSets {
      get {
        if (_nodeSets == null) {
          _nodeSets = new ExtensionNodeSetCollection (this);
          if (RootElement != null) {
            foreach (XmlElement elem in RootElement.SelectNodes ("ExtensionNodeSet"))
              _nodeSets.Add (new ExtensionNodeSet (elem));
          }
        }
        return _nodeSets;
      }
    }

    /// <summary>
    /// Gets the extension points.
    /// </summary>
    /// <value>
    /// The extension points.
    /// </value>
    public ExtensionPointCollection ExtensionPoints {
      get {
        if (_extensionPoints == null) {
          _extensionPoints = new ExtensionPointCollection (this);
          if (RootElement != null) {
            foreach (XmlElement elem in RootElement.SelectNodes ("ExtensionPoint"))
              _extensionPoints.Add (new ExtensionPoint (elem));
          }
        }
        return _extensionPoints;
      }
    }

    /// <summary>
    /// Gets the condition types.
    /// </summary>
    /// <value>
    /// The condition types.
    /// </value>
    public ConditionTypeDescriptionCollection ConditionTypes {
      get {
        if (_conditionTypes == null) {
          _conditionTypes = new ConditionTypeDescriptionCollection (this);
          if (RootElement != null) {
            foreach (XmlElement elem in RootElement.SelectNodes ("ConditionType"))
              _conditionTypes.Add (new ConditionTypeDescription (elem));
          }
        }
        return _conditionTypes;
      }
    }

    /// <summary>
    /// Gets or sets the add-in localizer.
    /// </summary>
    /// <value>
    /// The description of the add-in localizer for this add-in.
    /// </value>
    public ExtensionNodeDescription Localizer {
      get { return _localizer; }
      set { _localizer = value; }
    }

    /// <summary>
    /// Custom properties specified in the add-in header
    /// </summary>
    public IAddinPropertyCollection Properties {
      get {
        if (_properties == null)
          _properties = new AddinPropertyCollectionImpl (this);
        return _properties;
      }
    }

    /// <summary>
    /// Adds an extension point.
    /// </summary>
    /// <returns>
    /// The extension point.
    /// </returns>
    /// <param name='path'>
    /// Path that identifies the new extension point.
    /// </param>
    public ExtensionPoint AddExtensionPoint (string path)
    {
      ExtensionPoint ep = new ExtensionPoint ();
      ep.Path = path;
      ExtensionPoints.Add (ep);
      return ep;
    }

    internal ExtensionNodeDescription FindExtensionNode (string path, bool lookInDeps)
    {
      // Look in the extensions of this add-in

      foreach (Extension ext in MainModule.Extensions) {
        if (path.StartsWith (ext.Path + "/")) {
          string subp = path.Substring (ext.Path.Length).Trim ('/');
          ExtensionNodeDescriptionCollection nodes = ext.ExtensionNodes;
          ExtensionNodeDescription node = null;
          foreach (string p in subp.Split ('/')) {
            if (p.Length == 0) continue;
            node = nodes [p];
            if (node == null)
              break;
            nodes = node.ChildNodes;
          }
          if (node != null)
            return node;
        }
      }

      if (!lookInDeps || OwnerDatabase == null)
        return null;

      // Look in dependencies

      foreach (Dependency dep in MainModule.Dependencies) {
        AddinDependency adep = dep as AddinDependency;
        if (adep == null) continue;
        Addin ad = OwnerDatabase.GetInstalledAddin (Domain, adep.FullAddinId);
        if (ad != null && ad.Description != null) {
          ExtensionNodeDescription node = ad.Description.FindExtensionNode (path, false);
          if (node != null)
            return node;
        }
      }
      return null;
    }

    XmlElement RootElement {
      get {
        if (_configDoc != null)
          return _configDoc.DocumentElement;
        else
          return null;
      }
    }

    internal void ResetXmlDoc ()
    {
      _configDoc = null;
    }

    /// <summary>
    /// Gets or sets file where this description is stored
    /// </summary>
    /// <value>
    /// The file path.
    /// </value>
    public string FileName {
      get { return _configFile; }
      set { _configFile = value; }
    }

    internal string Domain {
      get { return _domain; }
      set { _domain = value; }
    }

    internal void StoreFileInfo ()
    {
      var allFiles = AllFiles;
      var list = new List<AddinFileInfo> (allFiles.Count);
      foreach (string f in allFiles) {
        string file = Path.Combine (this.BasePath, f);
        AddinFileInfo fi = new AddinFileInfo ();
        fi.FileName = f;
        fi.Timestamp = File.GetLastWriteTime (file);
        list.Add (fi);
      }
      _fileInfo = list.ToArray ();
    }

    internal bool FilesChanged ()
    {
      // Checks if the files of the add-in have changed.
      if (_fileInfo == null)
        return true;

      foreach (AddinFileInfo f in _fileInfo) {
        string file = Path.Combine (this.BasePath, f.FileName);
        if (!File.Exists (file))
          return true;
        if (f.Timestamp != File.GetLastWriteTime (file))
          return true;
      }

      return false;
    }

    void TransferCoreProperties (bool removeProperties)
    {
      if (_properties == null)
        return;

      string val = _properties.ExtractCoreProperty ("Id", removeProperties);
      if (val != null)
        _id = val;

      val = _properties.ExtractCoreProperty ("Namespace", removeProperties);
      if (val != null)
        _ns = val;

      val = _properties.ExtractCoreProperty ("Version", removeProperties);
      if (val != null)
        _version = val;

      val = _properties.ExtractCoreProperty ("CompatVersion", removeProperties);
      if (val != null)
        _compatVersion = val;

      val = _properties.ExtractCoreProperty ("DefaultEnabled", removeProperties);
      if (val != null)
        _defaultEnabled = GetBool (val, true);

      val = _properties.ExtractCoreProperty ("IsRoot", removeProperties);
      if (val != null)
        _isroot = GetBool (val, true);

      val = _properties.ExtractCoreProperty ("Flags", removeProperties);
      if (val != null)
        _flags = (AddinFlags) Enum.Parse (typeof(AddinFlags), val);
    }

    bool TryGetVariableValue (string name, out string value)
    {
      if (_variables != null && _variables.TryGetValue (name, out value))
        return true;

      switch (name) {
        case "Id": value = _id; return true;
        case "Namespace": value = _ns; return true;
        case "Version": value = _version; return true;
        case "CompatVersion": value = _compatVersion; return true;
        case "DefaultEnabled": value = _defaultEnabled.ToString (); return true;
        case "IsRoot": value = _isroot.ToString (); return true;
        case "Flags": value = _flags.ToString (); return true;
      }
      if (_properties != null && _properties.HasProperty (name)) {
        value = _properties.GetPropertyValue (name);
        return true;
      }
      value = null;
      return false;
    }

    /// <summary>
    /// Saves the add-in description.
    /// </summary>
    /// <param name='fileName'>
    /// File name where to save this instance
    /// </param>
    /// <remarks>
    /// Saves the add-in description to the specified file and sets the FileName property.
    /// </remarks>
    public void Save (string fileName)
    {
      _configFile = fileName;
      Save ();
    }

    /// <summary>
    /// Saves the add-in description.
    /// </summary>
    /// <exception cref='InvalidOperationException'>
    /// It is thrown if FileName is not set
    /// </exception>
    /// <remarks>
    /// The description is saved to the file specified in the FileName property.
    /// </remarks>
    public void Save ()
    {
      if (_configFile == null)
        throw new InvalidOperationException ("File name not specified.");

      SaveXml ();

      using (StreamWriter sw = new StreamWriter (_configFile)) {
        XmlTextWriter tw = new XmlTextWriter (sw);
        tw.Formatting = Formatting.Indented;
        _configDoc.Save (tw);
      }
    }

    /// <summary>
    /// Generates an XML representation of the add-in description
    /// </summary>
    /// <returns>
    /// An XML manifest.
    /// </returns>
    public XmlDocument SaveToXml ()
    {
      SaveXml ();
      return _configDoc;
    }

    void SaveXml ()
    {
      if (!_canWrite)
        throw new InvalidOperationException ("Can't write incomplete description.");

      XmlElement elem;

      if (_configDoc == null) {
        _configDoc = new XmlDocument ();
        _configDoc.AppendChild (_configDoc.CreateElement ("Addin"));
      }

      elem = _configDoc.DocumentElement;

      SaveCoreProperty (elem, HasUserId ? _id : null, "id", "Id");
      SaveCoreProperty (elem, _version, "version", "Version");
      SaveCoreProperty (elem, _ns, "namespace", "Namespace");
      SaveCoreProperty (elem, _isroot ? "true" : null, "isroot", "IsRoot");

      // Name will return the file name when HasUserId=false
      if (!string.IsNullOrEmpty (_name))
        elem.SetAttribute ("name", _name);
      else
        elem.RemoveAttribute ("name");

      SaveCoreProperty (elem, _compatVersion, "compatVersion", "CompatVersion");
      SaveCoreProperty (elem, _defaultEnabled ? null : "false", "defaultEnabled", "DefaultEnabled");
      SaveCoreProperty (elem, _flags != AddinFlags.None ? _flags.ToString () : null, "flags", "Flags");

      if (_author != null && _author.Length > 0)
        elem.SetAttribute ("author", _author);
      else
        elem.RemoveAttribute ("author");

      if (_url != null && _url.Length > 0)
        elem.SetAttribute ("url", _url);
      else
        elem.RemoveAttribute ("url");

      if (_copyright != null && _copyright.Length > 0)
        elem.SetAttribute ("copyright", _copyright);
      else
        elem.RemoveAttribute ("copyright");

      if (_description != null && _description.Length > 0)
        elem.SetAttribute ("description", _description);
      else
        elem.RemoveAttribute ("description");

      if (_category != null && _category.Length > 0)
        elem.SetAttribute ("category", _category);
      else
        elem.RemoveAttribute ("category");

      if (_localizer == null || _localizer.Element == null) {
        // Remove old element if it exists
        XmlElement oldLoc = (XmlElement) elem.SelectSingleNode ("Localizer");
        if (oldLoc != null)
          elem.RemoveChild (oldLoc);
      }
      if (_localizer != null)
        _localizer.SaveXml (elem);

      if (_mainModule != null) {
        _mainModule.Element = elem;
        _mainModule.SaveXml (elem);
      }

      if (_optionalModules != null)
        _optionalModules.SaveXml (elem);

      if (_nodeSets != null)
        _nodeSets.SaveXml (elem);

      if (_extensionPoints != null)
        _extensionPoints.SaveXml (elem);

      XmlElement oldHeader = (XmlElement) elem.SelectSingleNode ("Header");
      if (_properties == null || _properties.Count == 0) {
        if (oldHeader != null)
          elem.RemoveChild (oldHeader);
      } else {
        if (oldHeader == null) {
          oldHeader = elem.OwnerDocument.CreateElement ("Header");
          if (elem.FirstChild != null)
            elem.InsertBefore (oldHeader, elem.FirstChild);
          else
            elem.AppendChild (oldHeader);
        }
        else
          oldHeader.RemoveAll ();
        foreach (var prop in _properties) {
          XmlElement propElem = elem.OwnerDocument.CreateElement (prop.Name);
          if (!string.IsNullOrEmpty (prop.Locale))
            propElem.SetAttribute ("locale", prop.Locale);
          propElem.InnerText = prop.Value ?? string.Empty;
          oldHeader.AppendChild (propElem);
        }
      }

      XmlElement oldVars = (XmlElement) elem.SelectSingleNode ("Variables");
      if (_variables == null || _variables.Count == 0) {
        if (oldVars != null)
          elem.RemoveChild (oldVars);
      } else {
        if (oldVars == null) {
          oldVars = elem.OwnerDocument.CreateElement ("Variables");
          if (elem.FirstChild != null)
            elem.InsertBefore (oldVars, elem.FirstChild);
          else
            elem.AppendChild (oldVars);
        }
        else
          oldVars.RemoveAll ();
        foreach (var prop in _variables) {
          XmlElement propElem = elem.OwnerDocument.CreateElement (prop.Key);
          propElem.InnerText = prop.Value ?? string.Empty;
          oldVars.AppendChild (propElem);
        }
      }
    }

    public XmlDocument SaveToVsixXml ()
    {
      if (!_canWrite)
        throw new InvalidOperationException ("Can't write incomplete description.");

      XmlElement packageManifestEl;

      var vsixDoc = new XmlDocument ();
      vsixDoc.AppendChild (vsixDoc.CreateElement ("PackageManifest"));

      packageManifestEl = vsixDoc.DocumentElement;
      packageManifestEl.SetAttribute ("Version", "2.0.0");
      packageManifestEl.SetAttribute ("xmlns", "http://schemas.microsoft.com/developer/vsx-schema/2011");

      var metadata = vsixDoc.CreateElement ("Metadata");
      var identity = vsixDoc.CreateElement ("Identity");
      identity.SetAttribute ("Language", "en-US");
      identity.SetAttribute ("Id", LocalId);
      identity.SetAttribute ("Version", Version);
      identity.SetAttribute ("Publisher", Properties.GetPropertyValue ("VisualStudio.Publisher"));
      metadata.AppendChild (identity);

      var displayNameEl = vsixDoc.CreateElement ("DisplayName");
      displayNameEl.InnerText = Name;
      metadata.AppendChild (displayNameEl);

      var descriptionEl = vsixDoc.CreateElement ("Description");
      descriptionEl.SetAttribute ("xml:space", "preserve");
      descriptionEl.InnerText = Description;
      metadata.AppendChild (descriptionEl);

      var moreInfoEl = vsixDoc.CreateElement ("MoreInfo");
      moreInfoEl.InnerText = Url;
      metadata.AppendChild (moreInfoEl);

      var tagsEl = vsixDoc.CreateElement ("Tags");
      if (!string.IsNullOrEmpty (Properties.GetPropertyValue ("VisualStudio.Tags")))
        tagsEl.InnerText = Properties.GetPropertyValue ("VisualStudio.Tags");
      metadata.AppendChild (tagsEl);

      var categoriesEl = vsixDoc.CreateElement ("Categories");
      categoriesEl.InnerText = Category;
      metadata.AppendChild (categoriesEl);

      var galleryFlagsEl = vsixDoc.CreateElement ("GalleryFlags");
      var galleryFlags = Properties.GetPropertyValue ("VisualStudio.GalleryFlags");
      if (string.IsNullOrEmpty (galleryFlags))
        galleryFlags = "Public";
      galleryFlagsEl.InnerText = galleryFlags;
      metadata.AppendChild (galleryFlagsEl);

      var badgesEl = vsixDoc.CreateElement ("Badges");
      //TODO:Add Badges support
      metadata.AppendChild (badgesEl);

      var icon = Properties.GetPropertyValue ("Icon32");
      if (!string.IsNullOrEmpty (icon)) {
        var iconEl = vsixDoc.CreateElement ("Icon");
        iconEl.InnerText = icon;
        metadata.AppendChild (iconEl);
      }
      var license = Copyright;
      if (!string.IsNullOrEmpty (license)) {
        var licenseEl = vsixDoc.CreateElement ("License");
        licenseEl.InnerText = license;
        metadata.AppendChild (licenseEl);
      }

      packageManifestEl.AppendChild (metadata);

      var installationEl = vsixDoc.CreateElement ("Installation");
      var installationTargetEl = vsixDoc.CreateElement ("InstallationTarget");
      installationTargetEl.SetAttribute ("Id", "Microsoft.VisualStudio.Mac");
      installationEl.AppendChild (installationTargetEl);
      packageManifestEl.AppendChild (installationEl);

      packageManifestEl.AppendChild (vsixDoc.CreateElement ("Dependencies"));

      var assetsEl = vsixDoc.CreateElement ("Assets");
      var addinInfoAsset = vsixDoc.CreateElement ("Asset");
      addinInfoAsset.SetAttribute ("Type", "Microsoft.VisualStudio.Mac.AddinInfo");
      addinInfoAsset.SetAttribute ("Path", "addin.info");
      addinInfoAsset.SetAttribute ("Addressable", "true");
      assetsEl.AppendChild (addinInfoAsset);

      if (!string.IsNullOrEmpty (icon)) {
        var iconAsset = vsixDoc.CreateElement ("Asset");
        iconAsset.SetAttribute ("Type", "Microsoft.VisualStudio.Services.Icons.Default");
        iconAsset.SetAttribute ("Path", icon);
        iconAsset.SetAttribute ("Addressable", "true");
        assetsEl.AppendChild (iconAsset);
      }

      var propertyToAssetTypeMappings = new Dictionary<string, string>{
        {"VisualStudio.License", "Microsoft.VisualStudio.Services.Content.License"},
        {"VisualStudio.Details", "Microsoft.VisualStudio.Services.Content.Details"},
        {"VisualStudio.Changelog", "Microsoft.VisualStudio.Services.Content.Changelog"},
      };

      foreach (var mapping in propertyToAssetTypeMappings) {
        if (!string.IsNullOrEmpty (Properties.GetPropertyValue (mapping.Key))) {
          var asset = vsixDoc.CreateElement ("Asset");
          asset.SetAttribute ("Type", mapping.Value);
          asset.SetAttribute ("Path", icon);
          asset.SetAttribute ("Addressable", "true");
          assetsEl.AppendChild (asset);
        }
      }

      packageManifestEl.AppendChild (assetsEl);

      return vsixDoc;
    }

    void SaveCoreProperty (XmlElement elem, string val, string attr, string prop)
    {
      if (_properties != null && _properties.HasProperty (prop)) {
        elem.RemoveAttribute (attr);
        if (!string.IsNullOrEmpty (val))
          _properties.SetPropertyValue (prop, val);
        else
          _properties.RemoveProperty (prop);
      }
      else if (string.IsNullOrEmpty (val))
        elem.RemoveAttribute (attr);
      else
        elem.SetAttribute (attr, val);
    }


    /// <summary>
    /// Load an add-in description from a file
    /// </summary>
    /// <param name='configFile'>
    /// The file.
    /// </param>
    public static AddinDescription Read (string configFile)
    {
      AddinDescription config;
      using (Stream s = File.OpenRead (configFile)) {
        config = Read (s, Path.GetDirectoryName (configFile));
      }
      config._configFile = configFile;
      return config;
    }

    /// <summary>
    /// Load an add-in description from a stream
    /// </summary>
    /// <param name='stream'>
    /// The stream
    /// </param>
    /// <param name='basePath'>
    /// The path to be used to resolve relative file paths.
    /// </param>
    public static AddinDescription Read (Stream stream, string basePath)
    {
      return Read (new StreamReader (stream), basePath);
    }

    /// <summary>
    /// Load an add-in description from a text reader
    /// </summary>
    /// <param name='reader'>
    /// The text reader
    /// </param>
    /// <param name='basePath'>
    /// The path to be used to resolve relative file paths.
    /// </param>
    public static AddinDescription Read (TextReader reader, string basePath)
    {
      AddinDescription config = new AddinDescription ();

      try {
        config._configDoc = new XmlDocument ();
        config._configDoc.Load (reader);
      } catch (Exception ex) {
        throw new InvalidOperationException ("The add-in configuration file is invalid: " + ex.Message, ex);
      }

      XmlElement elem = config._configDoc.DocumentElement;
      if (elem.LocalName == "ExtensionModel")
        return config;

      XmlElement varsElem = (XmlElement) elem.SelectSingleNode ("Variables");
      if (varsElem != null) {
        foreach (XmlNode node in varsElem.ChildNodes) {
          XmlElement prop = node as XmlElement;
          if (prop == null)
            continue;
          if (config._variables == null)
            config._variables = new Dictionary<string, string> ();
          config._variables [prop.LocalName] = prop.InnerText;
        }
      }

      config._id = elem.GetAttribute ("id");
      config._ns = elem.GetAttribute ("namespace");
      config._name = elem.GetAttribute ("name");
      config._version = elem.GetAttribute ("version");
      config._compatVersion = elem.GetAttribute ("compatVersion");
      config._author = elem.GetAttribute ("author");
      config._url = elem.GetAttribute ("url");
      config._copyright = elem.GetAttribute ("copyright");
      config._description = elem.GetAttribute ("description");
      config._category = elem.GetAttribute ("category");
      config._basePath = elem.GetAttribute ("basePath");
      config._domain = "global";

      string s = elem.GetAttribute ("isRoot");
      if (s.Length == 0) s = elem.GetAttribute ("isroot");
      config._isroot = GetBool (s, false);

      config._defaultEnabled = GetBool (elem.GetAttribute ("defaultEnabled"), true);

      string prot = elem.GetAttribute ("flags");
      if (prot.Length == 0)
        config._flags = AddinFlags.None;
      else
        config._flags = (AddinFlags) Enum.Parse (typeof(AddinFlags), prot);

      XmlElement localizerElem = (XmlElement) elem.SelectSingleNode ("Localizer");
      if (localizerElem != null)
        config._localizer = new ExtensionNodeDescription (localizerElem);

      XmlElement headerElem = (XmlElement) elem.SelectSingleNode ("Header");
      if (headerElem != null) {
        foreach (XmlNode node in headerElem.ChildNodes) {
          XmlElement prop = node as XmlElement;
          if (prop == null)
            continue;
            config.Properties.SetPropertyValue (prop.LocalName, prop.InnerText, prop.GetAttribute ("locale"));
        }
      }

      config.TransferCoreProperties (false);

      if (config._id.Length > 0)
        config._hasUserId = true;

      return config;
    }

    internal string ParseString (string input)
    {
      if (input == null || input.Length < 4)
        return input;

      int i = input.IndexOf ("$(");
      if (i == -1)
        return input;

      StringBuilder result = new StringBuilder (input.Length);
      result.Append (input, 0, i);

      while (i < input.Length) {
        if (input [i] == '$') {
          i++;

          if (i >= input.Length || input[i] != '(') {
            result.Append ('$');
            continue;
          }

          i++;
          int start = i;
          while (i < input.Length && input [i] != ')')
            i++;

          string tag = input.Substring (start, i - start);

          string tagValue;
          if (TryGetVariableValue (tag, out tagValue))
            result.Append (tagValue);
          else {
            result.Append ('$');
            i = start - 1;
          }
        } else {
          result.Append (input [i]);
        }
        i++;
      }
      return result.ToString ();
    }

    static bool GetBool (string s, bool defval)
    {
      if (s.Length == 0)
        return defval;
      else
        return s == "true" || s == "yes";
    }

    internal static AddinDescription ReadBinary (FileDatabase fdb, string configFile)
    {
      AddinDescription description = (AddinDescription) fdb.ReadSharedObject (configFile, typeMap);
      if (description != null) {
        description.FileName = configFile;
        description._canWrite = !fdb.IgnoreDescriptionData;
      }
      return description;
    }

    internal void SaveBinary (FileDatabase fdb, string file)
    {
      _configFile = file;
      SaveBinary (fdb);
    }

    internal void SaveBinary (FileDatabase fdb)
    {
      if (!_canWrite)
        throw new InvalidOperationException ("Can't write incomplete description.");
      fdb.WriteSharedObject (AddinFile, FileName, typeMap, this);
//      BinaryXmlReader.DumpFile (configFile);
    }

    /// <summary>
    /// Verify this instance.
    /// </summary>
    /// <remarks>
    /// This method checks all the definitions in the description and returns a list of errors.
    /// If the returned list is empty, it means that the description is valid.
    /// </remarks>
    public StringCollection Verify ()
    {
      return Verify (new AddinFileSystemExtension ());
    }

    internal StringCollection Verify (AddinFileSystemExtension fs)
    {
      StringCollection errors = new StringCollection ();

      if (IsRoot) {
        if (OptionalModules.Count > 0)
          errors.Add ("Root add-in hosts can't have optional modules.");
      }

      if (AddinId.Length == 0 || Version.Length == 0) {
        if (ExtensionPoints.Count > 0)
          errors.Add ("Add-ins which define new extension points must have an Id and Version.");
      }

      MainModule.Verify ("", errors);
      OptionalModules.Verify ("", errors);
      ExtensionNodeSets.Verify ("", errors);
      ExtensionPoints.Verify ("", errors);
      ConditionTypes.Verify ("", errors);

      foreach (ExtensionNodeSet nset in ExtensionNodeSets) {
        if (nset.Id.Length == 0)
          errors.Add ("Attribute 'id' can't be empty for global node sets.");
      }

      string bp = null;
      if (BasePath.Length > 0)
        bp = BasePath;
      else if (_sourceAddinFile != null && _sourceAddinFile.Length > 0)
        bp = Path.GetDirectoryName (AddinFile);
      else if (_configFile != null && _configFile.Length > 0)
        bp = Path.GetDirectoryName (_configFile);

      if (bp != null) {
        foreach (string file in AllFiles) {
          string asmFile = Path.Combine (bp, Util.NormalizePath (file));
          if (!fs.FileExists (asmFile))
            errors.Add ("The file '" + asmFile + "' referenced in the manifest could not be found.");
        }
      }

      if (_localizer != null && _localizer.GetAttribute ("type").Length == 0) {
        errors.Add ("The attribute 'type' in the Location element is required.");
      }

      // Ensure that there are no duplicated properties

      if (_properties != null) {
        HashSet<string> props = new HashSet<string> ();
        foreach (var prop in _properties) {
          if (!props.Add (prop.Name + " " + prop.Locale))
            errors.Add (string.Format ("Property {0} specified more than once", prop.Name + (prop.Locale != null ? " (" + prop.Locale + ")" : "")));
        }
      }

      return errors;
    }

    internal void SetExtensionsAddinId (string addinId)
    {
      foreach (ExtensionPoint ep in ExtensionPoints)
        ep.SetExtensionsAddinId (addinId);

      foreach (ExtensionNodeSet ns in ExtensionNodeSets)
        ns.SetExtensionsAddinId (addinId);
    }

    internal void UnmergeExternalData (Hashtable addins)
    {
      // Removes extension types and extension sets coming from other add-ins.
      foreach (ExtensionPoint ep in ExtensionPoints)
        ep.UnmergeExternalData (AddinId, addins);

      foreach (ExtensionNodeSet ns in ExtensionNodeSets)
        ns.UnmergeExternalData (AddinId, addins);
    }

    internal void MergeExternalData (AddinDescription other)
    {
      // Removes extension types and extension sets coming from other add-ins.
      foreach (ExtensionPoint ep in other.ExtensionPoints) {
        ExtensionPoint tep = ExtensionPoints [ep.Path];
        if (tep != null)
          tep.MergeWith (AddinId, ep);
      }

      foreach (ExtensionNodeSet ns in other.ExtensionNodeSets) {
        ExtensionNodeSet tns = ExtensionNodeSets [ns.Id];
        if (tns != null)
          tns.MergeWith (AddinId, ns);
      }
    }

    internal bool IsExtensionModel {
      get { return RootElement.LocalName == "ExtensionModel"; }
    }

    internal static AddinDescription Merge (AddinDescription desc1, AddinDescription desc2)
    {
      if (!desc2.IsExtensionModel) {
        AddinDescription tmp = desc1;
        desc1 = desc2; desc2 = tmp;
      }
      ((AddinPropertyCollectionImpl)desc1.Properties).AddRange (desc2.Properties);
      desc1.ExtensionPoints.AddRange (desc2.ExtensionPoints);
      desc1.ExtensionNodeSets.AddRange (desc2.ExtensionNodeSets);
      desc1.ConditionTypes.AddRange (desc2.ConditionTypes);
      desc1.OptionalModules.AddRange (desc2.OptionalModules);
      foreach (string s in desc2.MainModule.Assemblies)
        desc1.MainModule.Assemblies.Add (s);
      foreach (string s in desc2.MainModule.DataFiles)
        desc1.MainModule.DataFiles.Add (s);
      desc1.MainModule.MergeWith (desc2.MainModule);
      return desc1;
    }

    void IBinaryXmlElement.Write (BinaryXmlWriter writer)
    {
      TransferCoreProperties (true);
      writer.WriteValue ("id", ParseString (_id));
      writer.WriteValue ("ns", ParseString (_ns));
      writer.WriteValue ("isroot", _isroot);
      writer.WriteValue ("name", ParseString (_name));
      writer.WriteValue ("version", ParseString (_version));
      writer.WriteValue ("compatVersion", ParseString (_compatVersion));
      writer.WriteValue ("hasUserId", _hasUserId);
      writer.WriteValue ("author", ParseString (_author));
      writer.WriteValue ("url", ParseString (_url));
      writer.WriteValue ("copyright", ParseString (_copyright));
      writer.WriteValue ("description", ParseString (_description));
      writer.WriteValue ("category", ParseString (_category));
      writer.WriteValue ("basePath", _basePath);
      writer.WriteValue ("sourceAddinFile", _sourceAddinFile);
      writer.WriteValue ("defaultEnabled", _defaultEnabled);
      writer.WriteValue ("domain", _domain);
      writer.WriteValue ("MainModule", MainModule);
      writer.WriteValue ("OptionalModules", OptionalModules);
      writer.WriteValue ("NodeSets", ExtensionNodeSets);
      writer.WriteValue ("ExtensionPoints", ExtensionPoints);
      writer.WriteValue ("ConditionTypes", ConditionTypes);
      writer.WriteValue ("FilesInfo", _fileInfo);
      writer.WriteValue ("Localizer", _localizer);
      writer.WriteValue ("flags", (int)_flags);
      writer.WriteValue ("Properties", _properties);
    }

    void IBinaryXmlElement.Read (BinaryXmlReader reader)
    {
      _id = reader.ReadStringValue ("id");
      _ns = reader.ReadStringValue ("ns");
      _isroot = reader.ReadBooleanValue ("isroot");
      _name = reader.ReadStringValue ("name");
      _version = reader.ReadStringValue ("version");
      _compatVersion = reader.ReadStringValue ("compatVersion");
      _hasUserId = reader.ReadBooleanValue ("hasUserId");
      _author = reader.ReadStringValue ("author");
      _url = reader.ReadStringValue ("url");
      _copyright = reader.ReadStringValue ("copyright");
      _description = reader.ReadStringValue ("description");
      _category = reader.ReadStringValue ("category");
      _basePath = reader.ReadStringValue ("basePath");
      _sourceAddinFile = reader.ReadStringValue ("sourceAddinFile");
      _defaultEnabled = reader.ReadBooleanValue ("defaultEnabled");
      _domain = reader.ReadStringValue ("domain");
      _mainModule = (ModuleDescription) reader.ReadValue ("MainModule");
      _optionalModules = (ModuleCollection) reader.ReadValue ("OptionalModules", new ModuleCollection (this));
      _nodeSets = (ExtensionNodeSetCollection) reader.ReadValue ("NodeSets", new ExtensionNodeSetCollection (this));
      _extensionPoints = (ExtensionPointCollection) reader.ReadValue ("ExtensionPoints", new ExtensionPointCollection (this));
      _conditionTypes = (ConditionTypeDescriptionCollection) reader.ReadValue ("ConditionTypes", new ConditionTypeDescriptionCollection (this));
      _fileInfo = (object[]) reader.ReadValue ("FilesInfo", null);
      _localizer = (ExtensionNodeDescription) reader.ReadValue ("Localizer");
      _flags = (AddinFlags) reader.ReadInt32Value ("flags");
      _properties = (AddinPropertyCollectionImpl) reader.ReadValue ("Properties", new AddinPropertyCollectionImpl (this));

      if (_mainModule != null)
        _mainModule.SetParent (this);
    }
  }

  class AddinFileInfo: IBinaryXmlElement
  {
    string _fileName;
    DateTime _timestamp;

    public string FileName {
      get {
        return _fileName;
      }
      set {
        _fileName = value;
      }
    }

    public System.DateTime Timestamp {
      get {
        return _timestamp;
      }
      set {
        _timestamp = value;
      }
    }

    public void Read (BinaryXmlReader reader)
    {
      _fileName = reader.ReadStringValue ("fileName");
      _timestamp = reader.ReadDateTimeValue ("timestamp");
    }

    public void Write (BinaryXmlWriter writer)
    {
      writer.WriteValue ("fileName", _fileName);
      writer.WriteValue ("timestamp", _timestamp);
    }
  }
}
