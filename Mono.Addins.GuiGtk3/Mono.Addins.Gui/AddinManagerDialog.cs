//
// AddinManagerDialog.cs
//
// Author:
//   Lluis Sanchez Gual
//   Robert Nordan <rpvn@robpvn.net> (Ported to GTK#3)
//
// Copyright (c) 2011 Novell, Inc (http://www.novell.com)
// Copyright (c) 2013 Robert Nordan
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
using Gtk;
using Lite.Addins.Setup;
using Lite.Addins;
using Catalog = Lite.Addins.Gui.GtkCatalog;
using System.Threading;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UI = Gtk.Builder.ObjectAttribute;

namespace Lite.Addins.GuiGtk3
{
  class AddinManagerDialog : Dialog, IDisposable
  {
    //Connected from the UI file
    [UI] TreeView _addinTree;
    [UI] TreeView _galleryTreeView;
    [UI] TreeView _updatesTreeView;
    [UI] ComboBox _repoCombo;
    [UI] Box _vboxUpdates;
    [UI] Box _vboxGallery;
    [UI] ScrolledWindow _scrolledUpdates;
    [UI] ScrolledWindow _scrolledGallery;
    [UI] EventBox _eboxRepoUpdates;
    [UI] EventBox _eboxRepo;
    [UI] Label _labelUpdates;
    [UI] Button _buttonUpdateAll;
    [UI] Button _buttonRefreshUpdates;
    [UI] Button _buttonRefresh;
    [UI] Button _buttonInstallFromFile;
    [UI] Notebook _notebook;
    [UI] EventBox _eventbox1;
    [UI] EventBox _eventbox2;
    [UI] EventBox _eventbox3;

    //Manually fill in from the UI File
    AddinInfoView _addininfoInstalled;
    AddinInfoView _addininfoGallery;
    AddinInfoView _addininfoUpdates;

    AddinTreeWidget _tree;
    AddinTreeWidget _galleryTree;
    AddinTreeWidget _updatesTree;

    SetupService _service = new SetupService ();
    ListStore _repoStore;
    int _lastRepoActive;
    SearchEntry _filterEntry;
    Label _installedTabLabel;
    Label _updatesTabLabel;
    Label _galleryTabLabel;

    const string AllRepoMarker = "__ALL";
    const string ManageRepoMarker = "__MANAGE";

    internal bool AllowInstall
    {
      set {
        _addininfoInstalled.AllowInstall = value;
        _addininfoGallery.AllowInstall = value;
        _addininfoUpdates.AllowInstall = value;
      }
    }

    public AddinManagerDialog (Builder builder, IntPtr handle): base (handle)
    {
      builder.Autoconnect (this);
//      TransientFor = parent;
//      HasSeparator = false;
      _addininfoInstalled = new AddinInfoView ();
      _addininfoInstalled.InstallClicked += OnInstallClicked;
      _addininfoInstalled.UninstallClicked += OnUninstallClicked;
      _addininfoInstalled.UpdateClicked += OnUpdateClicked;
      _addininfoInstalled.EnableDisableClicked += OnEnableDisableClicked;
      _eventbox2.Child = _addininfoInstalled;
      _addininfoGallery = new AddinInfoView ();
      _addininfoGallery.InstallClicked += OnInstallClicked;
      _addininfoGallery.UninstallClicked += OnUninstallClicked;
      _addininfoGallery.UpdateClicked += OnUpdateClicked;
      _addininfoGallery.EnableDisableClicked += OnEnableDisableClicked;
      _eventbox1.Child = _addininfoGallery;
      _addininfoUpdates = new AddinInfoView ();
      _addininfoUpdates.InstallClicked += OnInstallClicked;
      _addininfoUpdates.UninstallClicked += OnUninstallClicked;
      _addininfoUpdates.UpdateClicked += OnUpdateClicked;
      _addininfoUpdates.EnableDisableClicked += OnEnableDisableClicked;
      _eventbox3.Child = _addininfoUpdates;

//      Services.PlaceDialog (this, parent);

      _addininfoInstalled.Init (_service);
      _addininfoGallery.Init (_service);

      _addinTree.Selection.Mode = SelectionMode.Multiple;
      _tree = new AddinTreeWidget (_addinTree);
      _addinTree.Selection.Changed += OnSelectionChanged;
      _tree.VersionVisible = false;

      _galleryTreeView.Selection.Mode = SelectionMode.Multiple;
      _galleryTree = new AddinTreeWidget (_galleryTreeView);
      _galleryTree.VersionVisible = false;
      _galleryTree.ShowInstalledMarkers = true;
      _galleryTreeView.Selection.Changed += OnGallerySelectionChanged;

      _updatesTreeView.Selection.Mode = SelectionMode.Multiple;
      _updatesTree = new AddinTreeWidget (_updatesTreeView);
      _updatesTree.VersionVisible = false;
      _updatesTree.ShowCategories = false;
      _updatesTree.ShowInstalledMarkers = true;
      _updatesTreeView.Selection.Changed += OnGallerySelectionChanged;

      //Wiring more buttons
      _buttonUpdateAll.Clicked += OnUpdateAll;
      _buttonRefreshUpdates.Clicked += OnButtonRefreshClicked;
      _buttonRefresh.Clicked += OnButtonRefreshClicked;
      _buttonInstallFromFile.Clicked += OnButtonInstallFromFileClicked;
      _repoCombo.Changed += OnRepoComboChanged;

      _repoStore = new ListStore (typeof(string), typeof(string));
      _repoCombo.Model = _repoStore;
      CellRendererText crt = new CellRendererText ();
      _repoCombo.PackStart (crt, true);
      _repoCombo.AddAttribute (crt, "text", 0);
      _repoCombo.RowSeparatorFunc = delegate(ITreeModel model, TreeIter iter) {
        string val = (string) model.GetValue (iter, 0);
        return val == "---";
      };

      // Make sure the tree has the focus when switching tabs

      _vboxUpdates.FocusChain = new Widget [] { _scrolledUpdates, _eboxRepoUpdates };
      _vboxGallery.FocusChain = new Widget [] { _scrolledGallery, _eboxRepo };

      // Improve the look of the headers

      HBox tab = new HBox (false, 3);
      tab.PackStart (new Image (Gdk.Pixbuf.LoadFromResource ("plugin-22.png")), false, false, 0);
      _installedTabLabel = new Label (Catalog.GetString ("Installed"));
      tab.PackStart (_installedTabLabel, true, true, 0);
      tab.BorderWidth = 3;
      tab.ShowAll ();
      _notebook.SetTabLabel (_notebook.GetNthPage (0), tab);

      tab = new HBox (false, 3);
      tab.PackStart (new Image (Gdk.Pixbuf.LoadFromResource ("plugin-update-22.png")), false, false, 0);
      _updatesTabLabel = new Label (Catalog.GetString ("Updates"));
      tab.PackStart (_updatesTabLabel, true, true, 0);
      tab.BorderWidth = 3;
      tab.ShowAll ();
      _notebook.SetTabLabel (_notebook.GetNthPage (1), tab);

      tab = new HBox (false, 3);
      tab.PackStart (new Image (Gdk.Pixbuf.LoadFromResource ("update-16.png")), false, false, 0);
      _galleryTabLabel = new Label (Catalog.GetString ("Gallery"));
      tab.PackStart (_galleryTabLabel, true, true, 0);
      tab.BorderWidth = 3;
      tab.ShowAll ();
      _notebook.SetTabLabel (_notebook.GetNthPage (2), tab);

      // Gradient header for the updates and gallery tabs

      HeaderBox hb = new HeaderBox (1, 0, 1, 1);
      hb.SetPadding (6,6,6,6);
      hb.GradientBackround = true;
      hb.Show ();
      hb.Replace (_eboxRepo);

      hb = new HeaderBox (1, 0, 1, 1);
      hb.SetPadding (6,6,6,6);
      hb.GradientBackround = true;
      hb.Show ();
      hb.Replace (_eboxRepoUpdates);

      InsertFilterEntry ();

      FillRepos ();
      _repoCombo.Active = 0;

      LoadAll ();

      ShowAll ();
    }

    void InsertFilterEntry ()
    {
      _filterEntry = new SearchEntry ();
      _filterEntry.Entry.SetSizeRequest (200, _filterEntry.Entry.SizeRequest ().Height);
      _filterEntry.Show ();
      _notebook.SizeAllocated += delegate {
        RepositionFilter ();
      };
      _filterEntry.TextChanged += delegate {
        _tree.SetFilter (_filterEntry.Text);
        _galleryTree.SetFilter (_filterEntry.Text);
        _updatesTree.SetFilter (_filterEntry.Text);
        LoadAll ();
        _addinTree.ExpandAll ();
        _galleryTreeView.ExpandAll ();
      };
      RepositionFilter ();
    }

    void RepositionFilter ()
    {
      int w = _filterEntry.SizeRequest ().Width;
      int h = _filterEntry.SizeRequest ().Height;
      var alloc = _notebook.Allocation;
      _filterEntry.SetAllocation (new Gdk.Rectangle (alloc.Left + alloc.Width - 1 - w, alloc.Y, w, h));
    }

    protected override void OnShown ()
    {
      base.OnShown ();
      _filterEntry.Parent = _notebook;
    }

//    public override void Dispose ()
//    {
//      base.Dispose ();
//      Destroy ();
//    }

    internal void OnSelectionChanged (object sender, EventArgs args)
    {
      UpdateAddinInfo ();
    }

    internal void OnManageRepos (object sender, EventArgs e)
    {
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.ManageSitesDialog.ui", null);
      ManageSitesDialog dlg = new ManageSitesDialog (_service, builder, builder.GetRawOwnedObject ("ManageSitesDialog"));
      try {
        dlg.Run ();
      } finally {
        dlg.Destroy ();
      }
    }

    void LoadAll ()
    {
      LoadInstalled ();
      LoadGallery ();
      LoadUpdates ();
      UpdateAddinInfo ();
    }

    void UpdateAddinInfo ()
    {
      _addininfoInstalled.ShowAddins (_tree.ActiveAddinsData);
      _addininfoGallery.ShowAddins (_galleryTree.ActiveAddinsData);
      _addininfoUpdates.ShowAddins (_updatesTree.ActiveAddinsData);
    }

    void LoadInstalled ()
    {
      object s = _tree.SaveStatus ();

      int count = 0;
      _tree.Clear ();
      foreach (Addin ainfo in AddinManager.Registry.GetModules (AddinSearchFlags.IncludeAddins | AddinSearchFlags.LatestVersionsOnly)) {
        if (Services.InApplicationNamespace (_service, ainfo.Id) && !ainfo.Description.IsHidden) {
          IAddinHeader ah = SetupService.GetAddinHeader (ainfo);
          if (IsFiltered (ah))
            continue;
          AddinStatus st = AddinStatus.Installed;
          if (!ainfo.Enabled || Services.GetMissingDependencies (ainfo).Any())
            st |= AddinStatus.Disabled;
          if (_addininfoInstalled.GetUpdate (ainfo) != null)
            st |= AddinStatus.HasUpdate;
          _tree.AddAddin (ah, ainfo, st);
          count++;
        }
      }

      if (count > 0)
        _tree.RestoreStatus (s);
      else
        _tree.ShowEmptyMessage ();

      UpdateAddinInfo ();

      _installedTabLabel.Text = Catalog.GetString ("Installed");

      if (_filterEntry.Text.Length != 0 && count > 0)
        _installedTabLabel.Text += " (" + count + ")";
    }

    void FillRepos ()
    {
      int i = _repoCombo.Active;
      _repoStore.Clear ();

      _repoStore.AppendValues (Catalog.GetString ("All repositories"), AllRepoMarker);

      foreach (IAddinRepository rep in _service.Repositories.GetRepositories ()) {
        if (rep.Enabled)
          _repoStore.AppendValues (rep.Title, rep.Url);
      }
      _repoStore.AppendValues ("---", "");
      _repoStore.AppendValues (Catalog.GetString ("Manage Repositories..."), ManageRepoMarker);
      _repoCombo.Active = i;
    }

    string GetRepoSelection ()
    {
      Gtk.TreeIter iter;
      if (!_repoCombo.GetActiveIter (out iter))
        return null;
      return (string) _repoStore.GetValue (iter, 1);
    }

    void LoadGallery ()
    {
      object s = _galleryTree.SaveStatus ();

      _galleryTree.Clear ();

      string rep = GetRepoSelection ();

      IAddinRepositoryEntry[] reps;
      if (rep == AllRepoMarker)
        reps = _service.Repositories.GetAvailableAddins (RepositorySearchFlags.LatestVersionsOnly);
      else
        reps = _service.Repositories.GetAvailableAddins (rep, RepositorySearchFlags.LatestVersionsOnly);

      int count = 0;

      foreach (IAddinRepositoryEntry arep in reps)
      {
        if (!Services.InApplicationNamespace (_service, arep.Addin.Id))
          continue;

        if (IsFiltered (arep.Addin))
          continue;

        AddinStatus status = AddinStatus.NotInstalled;

        // Find whatever version is installed
        Addin sinfo = AddinManager.Registry.GetAddin (Addin.GetIdName (arep.Addin.Id));

        if (sinfo != null) {
          status |= AddinStatus.Installed;
          if (!sinfo.Enabled || Services.GetMissingDependencies (sinfo).Any())
            status |= AddinStatus.Disabled;
          if (Addin.CompareVersions (sinfo.Version, arep.Addin.Version) > 0)
            status |= AddinStatus.HasUpdate;
        }
        _galleryTree.AddAddin (arep.Addin, arep, status);
        count++;
      }

      if (count > 0)
        _galleryTree.RestoreStatus (s);
      else
        _galleryTree.ShowEmptyMessage ();

      _galleryTabLabel.Text = Catalog.GetString ("Gallery");

      if (_filterEntry.Text.Length != 0 && count > 0)
        _galleryTabLabel.Text += " (" + count + ")";
    }

    void LoadUpdates ()
    {
      object s = _updatesTree.SaveStatus ();

      _updatesTree.Clear ();

      IAddinRepositoryEntry[] reps;
      reps = _service.Repositories.GetAvailableAddins (RepositorySearchFlags.LatestVersionsOnly);

      int count = 0;

      foreach (IAddinRepositoryEntry arep in reps)
      {
        if (!Services.InApplicationNamespace (_service, arep.Addin.Id))
          continue;

        // Find whatever version is installed
        Addin sinfo = AddinManager.Registry.GetAddin (Addin.GetIdName (arep.Addin.Id));
        if (sinfo == null || !sinfo.Enabled || Addin.CompareVersions (sinfo.Version, arep.Addin.Version) <= 0)
          continue;

        if (IsFiltered (arep.Addin))
          continue;

        AddinStatus status = AddinStatus.Installed;
        if (!sinfo.Enabled || Services.GetMissingDependencies (sinfo).Any())
          status |= AddinStatus.Disabled;

        _updatesTree.AddAddin (arep.Addin, arep, status | AddinStatus.HasUpdate);
        count++;
      }

      _labelUpdates.Text = string.Format (Catalog.GetPluralString ("{0} update available", "{0} updates available", count), count);
      _updatesTabLabel.Text = Catalog.GetString ("Updates");
      if (count > 0)
        _updatesTabLabel.Text += " (" + count + ")";

      _buttonUpdateAll.Visible = count > 0;

      if (count > 0)
        _updatesTree.RestoreStatus (s);
      else
        _updatesTree.ShowEmptyMessage ();
    }

    bool IsFiltered (IAddinHeader ah)
    {
      if (_filterEntry.Text.Length == 0)
        return false;
      if (ah.Name.IndexOf (_filterEntry.Text, StringComparison.CurrentCultureIgnoreCase) != -1)
        return false;
      if (ah.Description.IndexOf (_filterEntry.Text, StringComparison.CurrentCultureIgnoreCase) != -1)
        return false;
      if (ah.Id.IndexOf (_filterEntry.Text, StringComparison.CurrentCultureIgnoreCase) != -1)
        return false;
      return true;
    }

    void ManageSites ()
    {
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.ManageSitesDialog.ui", null);
      ManageSitesDialog dlg = new ManageSitesDialog (_service, builder, builder.GetRawOwnedObject ("ManageSitesDialog"));
      try {
        dlg.Run ();
        _repoCombo.Active = _lastRepoActive;
        FillRepos ();
      } finally {
        dlg.Destroy ();
      }
    }

    protected virtual void OnRepoComboChanged (object sender, System.EventArgs e)
    {
      if (GetRepoSelection () == ManageRepoMarker)
        ManageSites ();
      else
        LoadGallery ();
      _lastRepoActive = _repoCombo.Active;
    }

    protected virtual void OnGallerySelectionChanged (object sender, System.EventArgs e)
    {
      UpdateAddinInfo ();
    }

    protected virtual void OnButtonRefreshClicked (object sender, System.EventArgs e)
    {
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.ProgressDialog.ui", null);
      ProgressDialog pdlg = new ProgressDialog (builder, builder.GetRawOwnedObject ("ProgressDialog"));
      pdlg.Show ();
      pdlg.SetMessage (AddinManager.CurrentLocalizer.GetString ("Updating repository"));
      bool updateDone = false;

      Thread t = new Thread (delegate () {
        try {
          _service.Repositories.UpdateAllRepositories (pdlg);
        } finally {
          updateDone = true;
        }
      });
      t.Start ();
      while (!updateDone) {
        while (Gtk.Application.EventsPending ())
          Gtk.Application.RunIteration ();
        Thread.Sleep (50);
      }
      pdlg.Destroy ();
      LoadGallery ();
      LoadUpdates ();
    }

    protected virtual void OnInstallClicked (object sender, System.EventArgs e)
    {
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.InstallDialog.ui", null);
      InstallDialog dlg = new InstallDialog (_service, builder, builder.GetRawOwnedObject ("InstallDialog"));
      try {
        List<IAddinRepositoryEntry> selectedEntry = ((AddinInfoView)sender).SelectedEntries;
        dlg.InitForInstall (selectedEntry.ToArray ());
        if (dlg.Run () == (int) Gtk.ResponseType.Ok)
          LoadAll ();
      } finally {
        dlg.Destroy ();
      }
    }

    protected virtual void OnUninstallClicked (object sender, System.EventArgs e)
    {
      List<Addin> selectedAddin = ((AddinInfoView)sender).SelectedAddins;
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.InstallDialog.ui", null);
      InstallDialog dlg = new InstallDialog (_service, builder, builder.GetRawOwnedObject ("InstallDialog"));
      try {
        dlg.InitForUninstall (selectedAddin.ToArray ());
        if (dlg.Run () == (int) Gtk.ResponseType.Ok) {
          LoadAll ();
        }
      } finally {
        dlg.Destroy ();
      }
    }

    protected virtual void OnUpdateClicked (object sender, System.EventArgs e)
    {
      List<IAddinRepositoryEntry> selectedEntry = ((AddinInfoView)sender).SelectedEntries;
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.InstallDialog.ui", null);
      InstallDialog dlg = new InstallDialog (_service, builder, builder.GetRawOwnedObject ("InstallDialog"));
      try {
        dlg.InitForInstall (selectedEntry.ToArray ());
        if (dlg.Run () == (int) Gtk.ResponseType.Ok)
          LoadAll ();
      } finally {
        dlg.Destroy ();
      }
    }

    protected virtual void OnEnableDisableClicked (object sender, System.EventArgs e)
    {
      try {
        foreach (Addin a in ((AddinInfoView)sender).SelectedAddins) {
          a.Enabled = !a.Enabled;
        }
        LoadAll ();
      }
      catch (Exception ex) {
        Services.ShowError (ex, null, this, true);
      }
    }

    protected virtual void OnUpdateAll (object sender, System.EventArgs e)
    {
      object[] data = _updatesTree.AddinsData;
      IAddinRepositoryEntry[] entries = new IAddinRepositoryEntry [data.Length];
      Array.Copy (data, entries, data.Length);
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.InstallDialog.ui", null);
      InstallDialog dlg = new InstallDialog (_service, builder, builder.GetRawOwnedObject ("InstallDialog"));
      try {
        dlg.InitForInstall (entries);
        if (dlg.Run () == (int) Gtk.ResponseType.Ok)
          LoadAll ();
      } finally {
        dlg.Destroy ();
      }
    }

    static string _lastFolder;

    protected virtual void OnButtonInstallFromFileClicked (object sender, System.EventArgs e)
    {
      string[] files;
      Gtk.FileChooserDialog dlg = new Gtk.FileChooserDialog (Catalog.GetString ("Install Extension Package"), this, FileChooserAction.Open);
      try {
        if (_lastFolder != null)
          dlg.SetCurrentFolder (_lastFolder);
        else
          dlg.SetCurrentFolder (Environment.GetFolderPath (Environment.SpecialFolder.UserProfile));
        dlg.SelectMultiple = true;

        Gtk.FileFilter f = new Gtk.FileFilter ();
        f.AddPattern ("*.mpack");
        f.Name = Catalog.GetString ("Extension packages");
        dlg.AddFilter (f);

        f = new Gtk.FileFilter ();
        f.AddPattern ("*");
        f.Name = Catalog.GetString ("All files");
        dlg.AddFilter (f);

        dlg.AddButton (Gtk.Stock.Cancel, ResponseType.Cancel);
        dlg.AddButton (Gtk.Stock.Open, ResponseType.Ok);
        if (dlg.Run () != (int) Gtk.ResponseType.Ok)
          return;
        files = dlg.Filenames;
        _lastFolder = dlg.CurrentFolder;
      } finally {
        dlg.Destroy ();
      }

      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.InstallDialog.ui", null);
      InstallDialog idlg = new InstallDialog (_service, builder, builder.GetRawOwnedObject ("InstallDialog"));
      try {
        idlg.InitForInstall (files);
        if (idlg.Run () == (int) Gtk.ResponseType.Ok)
          LoadAll ();
      } finally {
        idlg.Destroy ();
      }
    }
  }
}
