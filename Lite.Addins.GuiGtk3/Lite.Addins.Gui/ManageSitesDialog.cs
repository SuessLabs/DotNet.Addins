//
// ManageSitesDialog.cs
//
// Author:
//   Lluis Sanchez Gual
//   Robert Nordan <rpvn@robpvn.net> (Ported to GTK#3)
//
// Copyright (c) 2007 Novell, Inc (http://www.novell.com)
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
using Catalog = Lite.Addins.Gui.GtkCatalog;
using System.Threading;

using Lite.Addins.Setup;
using Gtk;
using UI = Gtk.Builder.ObjectAttribute;


namespace Lite.Addins.GuiGtk3
{
  class ManageSitesDialog : Dialog
  {
    //From UI File
    [UI] TreeView _repoTree;
    [UI] Button _btnRemove;
    [UI] Button _btnAdd;

    ListStore _treeStore;
    SetupService _service;

    public ManageSitesDialog (SetupService service, Builder builder, IntPtr handle): base (handle)
    {
      builder.Autoconnect (this);
//      TransientFor = parent;
//      Services.PlaceDialog (this, parent);
      this._service = service;
      _treeStore = new Gtk.ListStore (typeof (string), typeof (string), typeof(bool));
      _repoTree.Model = _treeStore;
      _repoTree.HeadersVisible = false;
      var crt = new Gtk.CellRendererToggle ();
      crt.Toggled += HandleRepoToggled;
      _repoTree.AppendColumn ("", crt, "active", 2);
      _repoTree.AppendColumn ("", new Gtk.CellRendererText (), "markup", 1);
      _repoTree.Selection.Changed += new EventHandler(OnSelect);

      IAddinRepository[] reps = service.Repositories.GetRepositories ();
      foreach (IAddinRepository rep in reps)
        AppendRepository (rep);

      _btnRemove.Sensitive = false;

      //Wire buttons
      _btnRemove.Clicked += OnRemove;
      _btnAdd.Clicked += OnAdd;

      ShowAll ();
    }

//    public override void Dispose ()
//    {
//      base.Dispose ();
//      Destroy ();
//    }

    void AppendRepository (IAddinRepository rep)
    {
      string txt = GLib.Markup.EscapeText (rep.Title) + "\n<span color='darkgray'>" + GLib.Markup.EscapeText (rep.Url) + "</span>";
      _treeStore.AppendValues (rep.Url, txt, rep.Enabled);
    }

    protected void OnAdd (object sender, EventArgs e)
    {
      Gtk.Builder builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.NewSiteDialog.ui", null);
      NewSiteDialog dlg = new NewSiteDialog (builder, builder.GetRawOwnedObject ("NewSiteDialog"));
      try {
        if (dlg.Run ()) {
          string url = dlg.Url;
          if (!url.StartsWith ("http://") && !url.StartsWith ("https://") && !url.StartsWith ("file://")) {
            url = "http://" + url;
          }

          try {
            new Uri (url);
          } catch {
            Services.ShowError (null, "Invalid url: " + url, null, true);
          }

          if (!_service.Repositories.ContainsRepository (url)) {
            builder = new Gtk.Builder (null, "Lite.Addins.GuiGtk3.interfaces.ProgressDialog.ui", null);
            ProgressDialog pdlg = new ProgressDialog (builder, builder.GetRawOwnedObject ("ProgressDialog"));
            pdlg.Show ();
            pdlg.SetMessage (AddinManager.CurrentLocalizer.GetString ("Registering repository"));

            bool done = false;
            IAddinRepository rr = null;
            Exception error = null;

            ThreadPool.QueueUserWorkItem (delegate {
              try {
                rr = _service.Repositories.RegisterRepository (pdlg, url, true);
              } catch (System.Exception ex) {
                error = ex;
              } finally {
                done = true;
              }
            });

            while (!done) {
              if (Gtk.Application.EventsPending ())
                Gtk.Application.RunIteration ();
              else
                Thread.Sleep (100);
            }

            pdlg.Destroy ();

            if (pdlg.HadError) {
              if (rr != null)
                _service.Repositories.RemoveRepository (rr.Url);
              return;
            }

            if (error != null) {
              Services.ShowError (error, "The repository could not be registered", null, true);
              return;
            }

            AppendRepository (rr);
          }
        }
      } finally {
        dlg.Destroy ();
      }
    }

    protected void OnRemove (object sender, EventArgs e)
    {
      Gtk.ITreeModel foo;
      Gtk.TreeIter iter;
      if (!_repoTree.Selection.GetSelected (out foo, out iter))
        return;

      string rep = (string) _treeStore.GetValue (iter, 0);
      _service.Repositories.RemoveRepository (rep);

      _treeStore.Remove (ref iter);
    }

    void HandleRepoToggled (object o, ToggledArgs args)
    {
      Gtk.TreeIter iter;
      if (!_treeStore.GetIterFromString (out iter, args.Path))
        return;

      bool newVal = !(bool) _treeStore.GetValue (iter, 2);
      string rep = (string) _treeStore.GetValue (iter, 0);
      _service.Repositories.SetRepositoryEnabled (rep, newVal);

      _treeStore.SetValue (iter, 2, newVal);
    }

    protected void OnSelect(object sender, EventArgs e)
    {
      _btnRemove.Sensitive = _repoTree.Selection.CountSelectedRows() > 0;
    }
  }
}
