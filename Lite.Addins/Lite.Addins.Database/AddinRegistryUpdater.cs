//
// AddinRegistryUpdater.cs
//
// Author:
//       Lluis Sanchez <llsan@microsoft.com>
//
// Copyright (c) 2018 Microsoft
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
using System;
using System.IO;
using System.Linq;

namespace Lite.Addins.Database
{
  class AddinRegistryUpdater: AddinFolderVisitor
  {
    AddinDatabase _database;
    AddinScanFolderInfo _currentFolderInfo;
    AddinScanResult _scanResult;

    // Folder info object that already existed. It is usually the same as currentFolderInfo, since
    // folder info objects are reused, but not always.
    AddinScanFolderInfo _oldFolderInfo;

    public AddinRegistryUpdater (AddinDatabase database, AddinScanResult scanResult): base (database)
    {
      this._database = database;
      this._scanResult = scanResult;
      ScanContext = scanResult.ScanContext;
    }

    protected override void OnVisitFolder (IProgressStatus monitor, string path, string domain, bool recursive)
    {
      AddinScanFolderInfo folderInfo;

      AddinScanFolderInfo previousOldFolderInfo = _oldFolderInfo;

      // Don't reset oldFolderInfo here. When scanning a folder that had scan index and now it doesn't,
      // we need to keep the old folder data since the root folder info had the info for all folders
      // in the domain.

      if (!_database.GetFolderInfoForPath (monitor, path, out folderInfo)) {
        // folderInfo file was corrupt.
        // Just in case, we are going to regenerate all relation data.
        if (!FileSystem.DirectoryExists (path))
          _scanResult.RegenerateRelationData = true;
      } else {
        // Directory is included but it doesn't exist. Ignore it.
        if (folderInfo == null && !FileSystem.DirectoryExists (path))
          return;
      }

      // if domain is null it means that a new domain has to be created.

      // Look for an add-in scan data index file. If it is present, it means the folder has been pre-scanned

      var dirScanDataIndex = AddinScanDataIndex.LoadFromFolder (monitor, path);

      if (dirScanDataIndex != null && _scanResult.CleanGeneratedAddinScanDataFiles) {
        // Remove any existing dir.addindata if data is being generated
        dirScanDataIndex.Delete ();
        dirScanDataIndex = null;
      }

      bool sharedFolder = domain == AddinDatabase.GlobalDomain;
      bool isNewFolder = folderInfo == null;
      bool folderHasIndex = dirScanDataIndex != null;

      if (isNewFolder) {
        // No folder info. It is the first time this folder is scanned.
        // There is no need to store this object if the folder does not
        // contain add-ins.
        folderInfo = new AddinScanFolderInfo (path);
        folderInfo.FolderHasScanDataIndex = folderHasIndex;
      } else if (folderInfo.FolderHasScanDataIndex != folderHasIndex) {
        // A scan data index appeared or disappeared. The information in folderInfo is not reliable.
        // Update the folder info and regenerate everything.

        // Keep a copy of the old folder info, to be used to retrieve the old status of the add-ins.
        _oldFolderInfo = folderInfo;
        folderInfo = new AddinScanFolderInfo (_oldFolderInfo);

        _scanResult.RegenerateRelationData = true;
        folderInfo.Reset ();
        _scanResult.RegisterModifiedFolderInfo (folderInfo);
        folderInfo.FolderHasScanDataIndex = folderHasIndex;
      }

      if (!sharedFolder && (folderInfo.SharedFolder || folderInfo.Domain != domain)) {
        // If the folder already has a domain, reuse it
        if (domain == null && folderInfo.RootsDomain != null && folderInfo.RootsDomain != AddinDatabase.GlobalDomain)
          domain = folderInfo.RootsDomain;
        else if (domain == null) {
          folderInfo.Domain = domain = _database.GetUniqueDomainId ();
          _scanResult.RegenerateRelationData = true;
        } else {
          folderInfo.Domain = domain;
          if (!isNewFolder) {
            // Domain has changed. Update the folder info and regenerate everything.
            _scanResult.RegenerateRelationData = true;
            _scanResult.RegisterModifiedFolderInfo (folderInfo);
          }
        }
      } else if (!folderInfo.SharedFolder && sharedFolder) {
        _scanResult.RegenerateRelationData = true;
      }

      folderInfo.SharedFolder = sharedFolder;

      // If there is no domain assigned to the host, get one now
      if (_scanResult.Domain == AddinDatabase.UnknownDomain)
        _scanResult.Domain = domain;

      // Discard folders not belonging to the required domain
      if (_scanResult.Domain != null && domain != _scanResult.Domain && domain != AddinDatabase.GlobalDomain)
        return;

      if (monitor.LogLevel > 1)
        monitor.Log ("Checking: " + path);

      _currentFolderInfo = folderInfo;

      if (dirScanDataIndex != null) {
        // Instead of scanning the folder, just register the files in the index
        if (_oldFolderInfo != null && !_oldFolderInfo.FolderHasScanDataIndex)
        {
          // There was no scan index in the previous scan but there is one in this scan.
          // The old folder info doesn't contain the info for all files, just for the files in this folder.
          // Since the new scan has an index, it can contain references to files not directly in this folder,
          // so for those files we need to find their corresponding old folder info.

          // We group by folder so that we only need to query for folderInfo once per folder
          foreach (var folder in dirScanDataIndex.Files.GroupBy(f => Path.GetDirectoryName(f.FileName)))
          {
            AddinScanFolderInfo oldFolderInfoForIncludedFolder;
            if (folder.Key != path)
            {
              // The file does not belong to this folder, so we need to get the folderInfo from
              // the right folder
              _database.GetFolderInfoForPath(monitor, folder.Key, out oldFolderInfoForIncludedFolder);
            }
            else
            {
              // The file belongs to the folder being visited, so oldFolderInfo is correct
              oldFolderInfoForIncludedFolder = _oldFolderInfo;
            }
            foreach(var file in folder)
              RegisterFileToScan(monitor, file.FileName, file, oldFolderInfoForIncludedFolder);
          }
        }
        else
        {
          foreach (var file in dirScanDataIndex.Files)
            RegisterFileToScan(monitor, file.FileName, file, _oldFolderInfo);
        }
        foreach (var file in dirScanDataIndex.Assemblies)
          _scanResult.AssemblyIndex.AddAssemblyLocation (file);
      } else {

        base.OnVisitFolder (monitor, path, domain, recursive);

        if (!FileSystem.DirectoryExists (path)) {
          // The folder has been deleted. All add-ins defined in that folder should also be deleted.
          _scanResult.RegenerateRelationData = true;
          _scanResult.ChangesFound = true;
          if (_scanResult.CheckOnly)
            return;
          _database.DeleteFolderInfo (monitor, _oldFolderInfo ?? _currentFolderInfo);
        }
      }

      // Look for deleted add-ins.

      UpdateDeletedAddins (monitor, _oldFolderInfo ?? _currentFolderInfo);

      _oldFolderInfo = previousOldFolderInfo;
    }

    protected override void OnVisitAddinManifestFile (IProgressStatus monitor, string file)
    {
      RegisterFileToScan (monitor, file, null, _oldFolderInfo);
    }

    protected override void OnVisitAssemblyFile (IProgressStatus monitor, string file)
    {
      RegisterFileToScan (monitor, file, null, _oldFolderInfo);
      _scanResult.AssemblyIndex.AddAssemblyLocation (file);
    }

    public void UpdateDeletedAddins (IProgressStatus monitor, AddinScanFolderInfo folderInfo)
    {
      var missing = folderInfo.GetMissingAddins (FileSystem);
      if (missing.Count > 0) {
        if (FileSystem.DirectoryExists (folderInfo.Folder))
          _scanResult.RegisterModifiedFolderInfo (folderInfo);
        _scanResult.ChangesFound = true;
        if (_scanResult.CheckOnly)
          return;

        foreach (AddinFileInfo info in missing) {
          _database.UninstallAddin (monitor, info.Domain, info.AddinId, info.File, _scanResult);
        }
      }
    }

    void RegisterFileToScan (IProgressStatus monitor, string file, AddinScanData scanData, AddinScanFolderInfo oldFolderInfo)
    {
      AddinFileInfo finfo = (oldFolderInfo ?? _currentFolderInfo).GetAddinFileInfo (file);
      bool added = false;

      if (finfo != null && (!finfo.IsAddin || finfo.Domain == _currentFolderInfo.GetDomain (finfo.IsRoot)) && !finfo.HasChanged (FileSystem, scanData?.MD5) && !_scanResult.RegenerateAllData) {
        if (finfo.ScanError) {
          // Always schedule the file for scan if there was an error in a previous scan.
          // However, don't set ChangesFound=true, in this way if there isn't any other
          // change in the registry, the file won't be scanned again.
          _scanResult.AddFileToScan (file, _currentFolderInfo, finfo, scanData);
          added = true;
        }

        if (!finfo.IsAddin)
          return;

        if (_database.AddinDescriptionExists (finfo.Domain, finfo.AddinId)) {
          // It is an add-in and it has not changed. Paths in the ignore list
          // are still valid, so they can be used.
          if (finfo.IgnorePaths != null)
            _scanResult.ScanContext.AddPathsToIgnore (finfo.IgnorePaths);
          return;
        }
      }

      _scanResult.ChangesFound = true;

      if (!_scanResult.CheckOnly && !added)
        _scanResult.AddFileToScan (file, _currentFolderInfo, finfo, scanData);
    }
  }
}
