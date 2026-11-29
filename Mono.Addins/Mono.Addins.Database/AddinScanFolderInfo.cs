//
// AddinScanFolderInfo.cs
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
using System.Collections.Specialized;
using Mono.Addins.Serialization;
using System.Collections.Generic;

namespace Mono.Addins.Database
{
  class AddinScanFolderInfo: IBinaryXmlElement
  {
    Hashtable _files = new Hashtable ();
    string _folder;
    string _fileName;
    string _domain;
    bool _sharedFolder = true;

    static BinaryXmlTypeMap _typeMap = new BinaryXmlTypeMap (
      typeof(AddinScanFolderInfo),
      typeof(AddinFileInfo)
    );

    internal AddinScanFolderInfo ()
    {
    }

    public AddinScanFolderInfo (string folder)
    {
      this._folder = folder;
    }

    public AddinScanFolderInfo (AddinScanFolderInfo other)
    {
      _files = new Hashtable (other._files);
      _folder = other._folder;
      _fileName = other._fileName;
      _domain = other._domain;
      _sharedFolder = other._sharedFolder;
      FolderHasScanDataIndex = other.FolderHasScanDataIndex;
    }

    public string FileName {
      get { return _fileName; }
    }

    public static AddinScanFolderInfo Read (FileDatabase filedb, string file)
    {
      AddinScanFolderInfo finfo = (AddinScanFolderInfo) filedb.ReadSharedObject (file, _typeMap);
      if (finfo != null)
        finfo._fileName = file;
      return finfo;
    }

    public static AddinScanFolderInfo Read (FileDatabase filedb, string basePath, string folderPath)
    {
      string fileName;
      AddinScanFolderInfo finfo = (AddinScanFolderInfo) filedb.ReadSharedObject (basePath, GetDomain (folderPath), ".data", Path.GetFullPath (folderPath), _typeMap, out fileName);
      if (finfo != null)
        finfo._fileName = fileName;
      return finfo;
    }

    internal static string GetDomain (string path)
    {
      path = Path.GetFullPath (path);
      string s = path.Replace (Path.DirectorySeparatorChar, '_');
      s = s.Replace (Path.AltDirectorySeparatorChar, '_');
      s = s.Replace (Path.VolumeSeparatorChar, '_');
      s = s.Trim ('_');
      if (Util.IsWindows) {
        s = s.ToLowerInvariant();
      }

      return s;
    }

    public void Write (FileDatabase filedb, string basePath)
    {
      filedb.WriteSharedObject (basePath, GetDomain (_folder), ".data", Path.GetFullPath (_folder), _fileName, _typeMap, this);
    }

    public string GetExistingLocalDomain ()
    {
      foreach (AddinFileInfo info in _files.Values) {
        if (info.Domain != null && info.Domain != AddinDatabase.GlobalDomain)
          return info.Domain;
      }
      return AddinDatabase.GlobalDomain;
    }

    public string Folder {
      get { return _folder; }
    }

    public string Domain {
      get {
        if (_sharedFolder)
          return AddinDatabase.GlobalDomain;
        else
          return _domain;
      }
      set {
        _domain = value;
        _sharedFolder = true;
      }
    }

    public string RootsDomain {
      get {
        return _domain;
      }
      set {
        _domain = value;
      }
    }

    public string GetDomain (bool isRoot)
    {
      if (isRoot)
        return RootsDomain;
      else
        return Domain;
    }

    public bool SharedFolder {
      get {
        return _sharedFolder;
      }
      set {
        _sharedFolder = value;
      }
    }

    public bool FolderHasScanDataIndex { get; set; }

    public void Reset ()
    {
      _files.Clear ();
    }

    public DateTime GetLastScanTime (string file)
    {
      AddinFileInfo info = (AddinFileInfo) _files [file];
      if (info == null)
        return DateTime.MinValue;
      else
        return info.LastScan;
    }

    public AddinFileInfo GetAddinFileInfo (string file)
    {
      return (AddinFileInfo) _files [file];
    }

    public AddinFileInfo SetLastScanTime (string file, string addinId, bool isRoot, DateTime time, bool scanError, string scanDataMD5 = null)
    {
      AddinFileInfo info = (AddinFileInfo) _files [file];
      if (info == null) {
        info = new AddinFileInfo ();
        info.File = file;
        _files [file] = info;
      }
      info.LastScan = time;
      info.AddinId = addinId;
      info.IsRoot = isRoot;
      info.ScanError = scanError;
      info.ScanDataMD5 = scanDataMD5;
      if (addinId != null)
        info.Domain = GetDomain (isRoot);
      else
        info.Domain = null;
      return info;
    }

    public List<AddinFileInfo> GetMissingAddins (AddinFileSystemExtension fs)
    {
      var missing = new List<AddinFileInfo> ();

      if (!fs.DirectoryExists (_folder)) {
        // All deleted
        foreach (AddinFileInfo info in _files.Values) {
          if (info.IsAddin)
            missing.Add (info);
        }
        _files.Clear ();
        return missing;
      }
      var toDelete = new List<string> ();
      foreach (AddinFileInfo info in _files.Values) {
        if (!fs.FileExists (info.File)) {
          if (info.IsAddin)
            missing.Add (info);
          toDelete.Add (info.File);
        }
        else if (info.IsAddin && info.Domain != GetDomain (info.IsRoot)) {
          missing.Add (info);
        }
      }
      foreach (string file in toDelete)
        _files.Remove (file);

      return missing;
    }

    void IBinaryXmlElement.Write (BinaryXmlWriter writer)
    {
      if (_files.Count == 0) {
        _domain = null;
        _sharedFolder = true;
      }
      writer.WriteValue ("folder", _folder);
      writer.WriteValue ("files", _files);
      writer.WriteValue ("domain", _domain);
      writer.WriteValue ("sharedFolder", _sharedFolder);
      writer.WriteValue ("folderHasDataIndex", FolderHasScanDataIndex);
    }

    void IBinaryXmlElement.Read (BinaryXmlReader reader)
    {
      _folder = reader.ReadStringValue ("folder");
      reader.ReadValue ("files", _files);
      _domain = reader.ReadStringValue ("domain");
      _sharedFolder = reader.ReadBooleanValue ("sharedFolder");
      FolderHasScanDataIndex = reader.ReadBooleanValue ("folderHasDataIndex");
    }
  }


  class AddinFileInfo: IBinaryXmlElement
  {
    public string File;
    public DateTime LastScan;
    public string AddinId;
    public bool IsRoot;
    public bool ScanError;
    public string Domain;
    public StringCollection IgnorePaths;
    public string ScanDataMD5;

    public bool IsAddin {
      get { return AddinId != null && AddinId.Length != 0; }
    }

    public void AddPathToIgnore (string path)
    {
      if (IgnorePaths == null)
        IgnorePaths = new StringCollection ();
      IgnorePaths.Add (path);
    }

    public bool HasChanged (AddinFileSystemExtension fs, string md5)
    {
      // Special case: if an md5 is stored, this method can only return a valid result
      // if compared with another md5. If no md5 is provided for comparison, then always consider
      // the file to be changed.

      if (ScanDataMD5 != null)
        return md5 != ScanDataMD5;

      return fs.GetLastWriteTime (File) != LastScan;
    }

    void IBinaryXmlElement.Write (BinaryXmlWriter writer)
    {
      writer.WriteValue ("File", File);
      writer.WriteValue ("LastScan", LastScan);
      writer.WriteValue ("AddinId", AddinId);
      writer.WriteValue ("IsRoot", IsRoot);
      writer.WriteValue ("ScanError", ScanError);
      writer.WriteValue ("Domain", Domain);
      writer.WriteValue ("IgnorePaths", IgnorePaths);
      writer.WriteValue ("MD5", ScanDataMD5);
    }

    void IBinaryXmlElement.Read (BinaryXmlReader reader)
    {
      File = reader.ReadStringValue ("File");
      LastScan = reader.ReadDateTimeValue ("LastScan");
      AddinId = reader.ReadStringValue ("AddinId");
      IsRoot = reader.ReadBooleanValue ("IsRoot");
      ScanError = reader.ReadBooleanValue ("ScanError");
      Domain = reader.ReadStringValue ("Domain");
      IgnorePaths = (StringCollection) reader.ReadValue ("IgnorePaths", new StringCollection ());
      ScanDataMD5 = reader.ReadStringValue ("MD5");
    }
  }
}
