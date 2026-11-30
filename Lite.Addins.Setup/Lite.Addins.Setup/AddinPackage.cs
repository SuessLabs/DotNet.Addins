//
// AddinPackage.cs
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
using System.Reflection;
using System.Diagnostics;
using System.Collections.Specialized;
using System.Net;

using ICSharpCode.SharpZipLib.Zip;
using Lite.Addins;
using Lite.Addins.Description;
using System.Collections.Generic;
using System.Linq;
using Lite.Addins.Database;

namespace Lite.Addins.Setup
{
  internal class AddinPackage: Package
  {
    AddinInfo _info;
    string _packFile;
    string _url;
    string _tempFolder;
    bool _disablingOnUninstall;
    bool _uninstallingLoaded;
    string _configFile;
    bool _installed;
    Addin _iaddin;

    public IAddinHeader Addin {
      get { return _info; }
    }

    public override string Name {
      get { return _info.Name + " v" + _info.Version; }
    }

    public static AddinPackage PackageFromRepository (IAddinRepositoryEntry repAddin)
    {
      AddinPackage pack = new AddinPackage ();
      pack._info = (AddinInfo) repAddin.Addin;
      pack._url = new Uri (new Uri (repAddin.RepositoryUrl), repAddin.Url).ToString ();
      return pack;
    }

    public static AddinPackage PackageFromFile (string file)
    {
      AddinPackage pack = new AddinPackage ();
      pack._info = ReadAddinInfo (file);
      pack._packFile = file;
      return pack;
    }

    public static AddinPackage FromInstalledAddin (Addin sinfo)
    {
      AddinPackage pack = new AddinPackage ();
      pack._info = AddinInfo.ReadFromDescription (sinfo.Description);
      return pack;
    }

    internal static AddinInfo ReadAddinInfo (string file)
    {
      ZipFile zfile = new ZipFile (file);
      try {
        foreach (ZipEntry ze in zfile) {
          if (ze.Name == "addin.info") {
            using (Stream s = zfile.GetInputStream (ze)) {
              return AddinInfo.ReadFromAddinFile (new StreamReader (s));
            }
          }
        }
      } finally {
        zfile.Close ();
      }
      throw new InstallException ("Addin configuration file not found in package.");
    }

    internal override bool IsUpgradeOf (Package p)
    {
      AddinPackage ap = p as AddinPackage;
      if (ap == null) return false;
      return _info.SupportsVersion (ap._info.Version);
    }

    public override bool Equals (object ob)
    {
      AddinPackage ap = ob as AddinPackage;
      if (ap == null) return false;
      return ap._info.Id == _info.Id && ap._info.Version == _info.Version;
    }

    public override int GetHashCode ()
    {
      return (_info.Id + _info.Version).GetHashCode ();
    }

    internal override void PrepareInstall (IProgressMonitor monitor, AddinStore service)
    {
      if (service.Registry.IsRegisteredForUninstall (_info.Id))
        throw new InstallException ("The addin " + _info.Name + " v" + _info.Version + " is scheduled for uninstallation. Please restart the application before trying to install it again.");
      if (service.Registry.GetAddin (Lite.Addins.Addin.GetFullId (_info.Namespace, _info.Id, _info.Version), true) != null)
        throw new InstallException ("The addin " + _info.Name + " v" + _info.Version + " is already installed.");

      if (_url != null)
        _packFile = service.DownloadFile (monitor, _url);

      _tempFolder = CreateTempFolder ();

      // Extract the files
      using (FileStream fs = new FileStream (_packFile, FileMode.Open, FileAccess.Read)) {
        ZipFile zip = new ZipFile (fs);
        try {
          foreach (ZipEntry entry in zip) {
            string name;
            if (Path.PathSeparator == '\\')
              name = entry.Name.Replace ('/', '\\');
            else
              name = entry.Name.Replace ('\\', '/');
            string path = Path.Combine (_tempFolder, name);
            string dir = Path.GetDirectoryName (path);
            if (!Directory.Exists (dir))
              Directory.CreateDirectory (dir);

            byte [] buffer = new byte [8192];
            int n = 0;
            Stream inStream = zip.GetInputStream (entry);
            Stream outStream = null;
            try {
              outStream = File.Create (path);
              while ((n = inStream.Read (buffer, 0, buffer.Length)) > 0)
                outStream.Write (buffer, 0, n);
            } finally {
              inStream.Close ();
              if (outStream != null)
                outStream.Close ();
            }
          }
        } finally {
          zip.Close ();
        }
       }

      foreach (string s in Directory.GetFiles (_tempFolder)) {
        if (Path.GetFileName (s) == "addin.info") {
          _configFile = s;
          break;
        }
      }

      if (_configFile == null)
        throw new InstallException ("Add-in information file not found in package.");
    }

    internal override void CommitInstall (IProgressMonitor monitor, AddinStore service)
    {
      service.RegisterAddin (monitor, _info, _tempFolder);
      _installed = true;
    }

    internal override void RollbackInstall (IProgressMonitor monitor, AddinStore service)
    {
      if (_installed) {
        _iaddin = service.Registry.GetAddin (_info.Id);
        if (_iaddin != null)
          CommitUninstall (monitor, service);
      }
    }

    internal override void EndInstall (IProgressMonitor monitor, AddinStore service)
    {
      if (_url != null && _packFile != null)
        File.Delete (_packFile);
      if (_tempFolder != null)
        Directory.Delete (_tempFolder, true);
    }

    internal override void Resolve (IProgressMonitor monitor, AddinStore service, PackageCollection toInstall, PackageCollection toUninstall, PackageCollection installedRequired, DependencyCollection unresolved)
    {
      Addin ia = service.Registry.GetAddin (Lite.Addins.Addin.GetIdName (_info.Id));

      if (ia != null) {
        Package p = AddinPackage.FromInstalledAddin (ia);
        if (!toUninstall.Contains (p))
          toUninstall.Add (p);

        if (!_info.SupportsVersion (ia.Version)) {

          // This addin breaks the api of the currently installed one,
          // it has to be removed, together with all dependencies

          Addin[] ainfos = service.GetDependentAddins (_info.Id, true);
          foreach (Addin ainfo in ainfos) {
            p = AddinPackage.FromInstalledAddin (ainfo);
            if (!toUninstall.Contains (p))
              toUninstall.Add (p);
          }
        }
      }

      foreach (Dependency dep in _info.Dependencies) {
        service.ResolveDependency (monitor, dep, this, toInstall, toUninstall, installedRequired, unresolved);
      }
    }

    internal override void PrepareUninstall (IProgressMonitor monitor, AddinStore service)
    {
      _iaddin = service.Registry.GetAddin (_info.Id, true);
      if (_iaddin == null)
        throw new InstallException (string.Format ("The add-in '{0}' is not installed.", _info.Name));

      AddinDescription conf = _iaddin.Description;

      if (!File.Exists (_iaddin.AddinFile)) {
        monitor.ReportWarning (string.Format ("The add-in '{0}' is scheduled for uninstalling, but the add-in file could not be found.", _info.Name));
        return;
      }

      // The add-in is a core application add-in. It can't be uninstalled, so it will be disabled.
      if (!service.IsUserAddin (_iaddin.AddinFile)) {
        _disablingOnUninstall = true;
        return;
      }

      // If the add-in assemblies are loaded, or if there is any file with a write lock, delay the uninstallation
      HashSet<string> files = new HashSet<string> (GetInstalledFiles (conf));
      if (AddinManager.CheckAssembliesLoaded (files) || files.Any (f => HasWriteLock (f))) {
        _uninstallingLoaded = true;
        return;
      }

      if (!service.HasWriteAccess (_iaddin.AddinFile))
        throw new InstallException (AddinStore.GetUninstallErrorNoRoot (_info));

      foreach (string path in GetInstalledFiles (conf)) {
        if (!service.HasWriteAccess (path))
          throw new InstallException (AddinStore.GetUninstallErrorNoRoot (_info));
      }

      _tempFolder = CreateTempFolder ();
      CopyAddinFiles (monitor, conf, _iaddin.AddinFile, _tempFolder);
    }

    bool HasWriteLock (string file)
    {
      if (!File.Exists (file))
        return false;
      try {
        File.OpenWrite (file).Close ();
        return false;
      } catch {
        return true;
      }
    }

    IEnumerable<string> GetInstalledFiles (AddinDescription conf)
    {
      string basePath = Path.GetDirectoryName (conf.AddinFile);
      foreach (string relPath in conf.AllFiles) {
        string afile = Path.Combine (basePath, Util.NormalizePath (relPath));
        if (File.Exists (afile))
          yield return afile;
      }
      foreach (var p in conf.Properties) {
        string file;
        try {
          file = Path.Combine (basePath, p.Value);
          if (!File.Exists (file))
            file = null;
        } catch {
          file = null;
        }
        if (file != null)
          yield return file;
      }
    }

    internal override void CommitUninstall (IProgressMonitor monitor, AddinStore service)
    {
      if (_disablingOnUninstall) {
        _disablingOnUninstall = false;
        service.Registry.DisableAddin (_info.Id, true);
        return;
      }

      AddinDescription conf = _iaddin.Description;

      string basePath = Path.GetDirectoryName (conf.AddinFile);

      if (_uninstallingLoaded) {
        List<string> files = new List<string> ();
        files.Add (_iaddin.AddinFile);
        foreach (string f in GetInstalledFiles (conf))
          files.Add (f);
        service.Registry.RegisterForUninstall (_info.Id, files);
        return;
      }

      if (_tempFolder == null)
        return;

      monitor.Log.WriteLine ("Uninstalling " + _info.Name + " v" + _info.Version);

      foreach (string path in GetInstalledFiles (conf))
        File.Delete (path);

      File.Delete (_iaddin.AddinFile);

      RecDeleteDir (monitor, basePath);

      monitor.Log.WriteLine ("Done");
    }

    void RecDeleteDir (IProgressMonitor monitor, string path)
    {
      if (Directory.GetFiles (path).Length != 0)
        return;

      foreach (string dir in Directory.GetDirectories (path))
        RecDeleteDir (monitor, dir);

      try {
        Directory.Delete (path);
      } catch {
        monitor.ReportWarning ("Directory " + path + " could not be deleted.");
      }
    }

    internal override void RollbackUninstall (IProgressMonitor monitor, AddinStore service)
    {
      _disablingOnUninstall = false;
      if (_tempFolder != null) {
        AddinDescription conf = _iaddin.Description;
        string configFile = Path.Combine (_tempFolder, Path.GetFileName (_iaddin.AddinFile));

        string addinDir = Path.GetDirectoryName (_iaddin.AddinFile);
        CopyAddinFiles (monitor, conf, configFile, addinDir);
      }
    }

    internal override void EndUninstall (IProgressMonitor monitor, AddinStore service)
    {
      if (_tempFolder != null)
        Directory.Delete (_tempFolder, true);
      _tempFolder = null;
    }

    void CopyAddinFiles (IProgressMonitor monitor, AddinDescription conf, string configFile, string destPath)
    {
      if (!Directory.Exists (destPath))
        Directory.CreateDirectory (destPath);

      string dfile = Path.Combine (destPath, Path.GetFileName (configFile));
      if (File.Exists (dfile))
        File.Delete (dfile);

      File.Copy (configFile, dfile);

      string basePath = Path.GetDirectoryName (configFile);

      foreach (string relPath in conf.AllFiles) {
        string path = Path.Combine (basePath, Util.NormalizePath (relPath));
        if (!File.Exists (path))
          continue;

        string destf = Path.Combine (destPath, Path.GetDirectoryName (relPath));
        if (!Directory.Exists (destf))
          Directory.CreateDirectory (destf);

        dfile = Path.Combine (destPath, relPath);
        if (File.Exists (dfile))
          File.Delete (dfile);

        File.Copy (path, dfile);
      }
    }


  }
}
