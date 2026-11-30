//
// AddinInstallerDialog.cs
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
using System.Threading;
using System.Collections;
using Mono.Addins.Setup;
using Mono.Addins.Description;
using Catalog = Mono.Addins.Gui.GtkCatalog;

namespace Mono.Addins.Gui
{
  internal partial class AddinInstallerDialog : Gtk.Dialog, IProgressStatus
  {
    PackageCollection _entries = new PackageCollection ();
    string[] _addinIds;
    bool _addinsNotFound;
    string _errMessage;
    SetupService _setup;

    public AddinInstallerDialog (AddinRegistry reg, string message, string[] addinIds)
    {
      this.Build();

      this._addinIds = addinIds;
      _setup = new SetupService (reg);

      if (!CheckAddins (true))
        UpdateRepos ();
    }

    bool CheckAddins (bool updating)
    {
      string txt = "";
      _entries.Clear ();
      bool addinsNotFound = false;
      foreach (string id in _addinIds) {
        string name = Addin.GetIdName (id);
        string version = Addin.GetIdVersion (id);
        IAddinRepositoryEntry[] ares = _setup.Repositories.GetAvailableAddin (name, version);
        if (ares.Length == 0) {
          addinsNotFound = true;
          if (updating)
            txt += "<span foreground='grey'><b>" + name + " " + version + "</b> (searching extension packages)</span>\n";
          else
            txt += "<span foreground='red'><b>" + name + " " + version + "</b> (not found)</span>\n";
        } else {
          _entries.Add (Package.FromRepository (ares[0]));
          txt += "<b>" + ares[0].Addin.Name + " " + ares[0].Addin.Version + "</b>\n";
        }
      }
      PackageCollection toUninstall;
      DependencyCollection unresolved;
      if (!_setup.ResolveDependencies (this, _entries, out toUninstall, out unresolved)) {
        foreach (Dependency dep in unresolved) {
          txt += "<span foreground='red'><b>" + dep.Name + "</b> (not found)</span>\n";
        }
        addinsNotFound = true;
      }
      addinList.Markup = txt;
      return !addinsNotFound;
    }

    void UpdateRepos ()
    {
      progressBar.Show ();
      _setup.Repositories.UpdateAllRepositories (this);
      progressBar.Hide ();
      _addinsNotFound = CheckAddins (false);
      if (_errMessage != null) {
        Services.ShowError (null, _errMessage, this, true);
        _errMessage = null;
      }
    }

    public int LogLevel {
      get {
        return 1;
      }
    }

    public bool IsCanceled {
      get {
        return false;
      }
    }

    public bool AddinsNotFound {
      get {
        return _addinsNotFound;
      }
    }

    public string ErrMessage {
      get {
        return _errMessage;
      }
    }

    public void SetMessage (string msg)
    {
      progressBar.Text = msg;
      while (Gtk.Application.EventsPending ())
        Gtk.Application.RunIteration ();
    }

    public void SetProgress (double progress)
    {
      progressBar.Fraction = progress;
      while (Gtk.Application.EventsPending ())
        Gtk.Application.RunIteration ();
    }

    public void Log (string msg)
    {
    }

    public void ReportWarning (string message)
    {
    }

    public void ReportError (string message, System.Exception exception)
    {
      _errMessage = message;
    }

    public void Cancel ()
    {
    }

    protected virtual void OnButtonOkClicked (object sender, System.EventArgs e)
    {
      if (_addinsNotFound) {
        _errMessage = Catalog.GetString ("Some of the required extension packages were not found");
        Respond (Gtk.ResponseType.Ok);
      }
      else {
        _errMessage = null;
        progressBar.Show ();
        progressBar.Fraction = 0;
        progressBar.Text = "";
        bool res = _setup.Install (this, _entries);
        if (!res) {
          buttonCancel.Sensitive = buttonOk.Sensitive = false;
          if (_errMessage == null)
            _errMessage = Catalog.GetString ("Installation failed");
          Services.ShowError (null, _errMessage, this, true);
        }
      }
      Respond (Gtk.ResponseType.Ok);
    }
  }
}
