//
// AddinInfoView.cs
//
// Author:
//       Lluis Sanchez Gual <lluis@novell.com>
//       Robert Nordan <rpvn@robpvn.net> (Ported to GTK#3)
//
// Copyright (c) 2011 Novell, Inc (http://www.novell.com)
// Copyright (c) 2013 Robert Nordan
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
using System.Collections.Generic;
using Mono.Addins.Setup;
using System.Text;
using Catalog = Mono.Addins.Gui.GtkCatalog;
using System.Linq;
using UI = Gtk.Builder.ObjectAttribute;
using Gtk;

namespace Mono.Addins.GuiGtk3
{
  [System.ComponentModel.ToolboxItem(true)]
  class AddinInfoView : Gtk.Bin
  {
    //From UI files
    [UI] EventBox _eboxButs;
    [UI] Label _labelName;
    [UI] Label _labelDesc;
    [UI] Button _urlButton;
    [UI] HBox _boxTitle;
    [UI] EventBox _boxHeader;
    [UI] HBox _headerBox;
    [UI] Button _btnDisable;
    [UI] Button _btnInstall;
    [UI] Button _btnUninstall;
    [UI] Button _btnUpdate;
    [UI] Label _labelHeader;
    [UI] Image _imageHeader;
    [UI] Label _labelVersion;
    [UI] EventBox _ebox;
    [UI] EventBox _ebox2;
    [UI] Box _vboxDesc;
    [UI] ScrolledWindow _scrolledwindow;

    List<IAddinRepositoryEntry> _selectedEntry = new List<IAddinRepositoryEntry> ();
    List<Addin> _selectedAddin = new List<Addin> ();
    SetupService _service;
    HeaderBox _topHeaderBox;
    List<Gtk.Widget> _previewImages = new List<Gtk.Widget> ();
    ImageContainer _titleIcon;
    int _titleWidth;
    string _infoUrl;

    public event EventHandler InstallClicked;
    public event EventHandler UninstallClicked;
    public event EventHandler UpdateClicked;
    public event EventHandler EnableDisableClicked;

    public AddinInfoView ()
    {
      Builder builder = new Gtk.Builder (null, "Mono.Addins.GuiGtk3.interfaces.AddinInfoView.ui", null);
      builder.Autoconnect (this);
      Add ((Box) builder.GetObject ("AddinInfoView"));
      AllowInstall = true;
      _titleWidth = _labelName.SizeRequest ().Width;

      HeaderBox hb = new HeaderBox (1,1,1,1);
      hb.Show ();
      hb.Replace (this);

      hb = new HeaderBox (1,0,0,0);
      hb.SetPadding (6,6,6,6);
      hb.Show ();
      hb.GradientBackround = true;
      hb.Replace (_eboxButs);

      hb = new HeaderBox (0,1,0,0);
      hb.SetPadding (6,6,6,6);
      hb.Show ();
      hb.GradientBackround = true;
      hb.Replace (_boxHeader);
      _topHeaderBox = hb;

      //Enable our buttons for clicking
      _btnDisable.Clicked += OnBtnDisableClicked;
      _btnInstall.Clicked += OnBtnInstallClicked;
      _btnUninstall.Clicked += OnBtnUninstallClicked;
      _btnUpdate.Clicked += OnBtnUpdateClicked;
      _urlButton.Clicked += OnUrlButtonClicked;

      ShowAll ();
    }

    public void Init (SetupService service)
    {
      this._service = service;
    }

    public bool AllowInstall { get; set; }

    public List<IAddinRepositoryEntry> SelectedEntries {
      get {
        return this._selectedEntry;
      }
    }

    public List<Addin> SelectedAddins {
      get {
        return this._selectedAddin;
      }
    }

    public void ShowAddins (object[] data)
    {
      _selectedEntry.Clear ();
      _selectedAddin.Clear ();
      _eboxButs.Visible = true;
      _topHeaderBox.Hide ();
      _urlButton.Hide ();

      if (_titleIcon != null) {
        _boxTitle.Remove (_titleIcon);
        _titleIcon.Destroy ();
        _titleIcon = null;
      }

      foreach (var img in _previewImages) {
        ((Gtk.Container)img.Parent).Remove (img);
        img.Destroy ();
      }
      _previewImages.Clear ();

      if (data.Length == 1) {
        _headerBox.Show ();
        ShowAddin (data[0]);
      }
      else if (data.Length > 1) {
        _headerBox.Hide ();
        StringBuilder sb = new StringBuilder ();
        sb.Append (Catalog.GetString ("Multiple selection:\n\n"));
        bool allowUpdate = AllowInstall;
        bool allowInstall = true;
        bool allowUninstall = AllowInstall;
        bool allowEnable = true;
        bool allowDisable = true;

        foreach (object o in data) {
          Addin installed;
          if (o is Addin) {
            Addin a = (Addin)o;
            installed = a;
            _selectedAddin.Add (a);
            sb.Append (a.Name);
          }
          else {
            IAddinRepositoryEntry entry = (IAddinRepositoryEntry) o;
            _selectedEntry.Add (entry);
            sb.Append (entry.Addin.Name);
            installed = AddinManager.Registry.GetAddin (Addin.GetIdName (entry.Addin.Id));
          }
          if (installed != null) {
            if (GetUpdate (installed) == null)
              allowUpdate = false;
            allowInstall = false;
            if (installed.Enabled)
              allowEnable = false;
            else
              allowDisable = false;
          } else
            allowEnable = allowDisable = allowUninstall = allowUpdate = false;

          sb.Append ('\n');
          _labelDesc.Text = sb.ToString ();

          if (allowEnable) {
            _btnDisable.Visible = true;
            _btnDisable.Label = Catalog.GetString ("Enable");
          } else if (allowDisable) {
            _btnDisable.Visible = true;
            _btnDisable.Label = Catalog.GetString ("Disable");
          } else
            _btnDisable.Visible = false;
          _btnInstall.Visible = allowInstall;
          _btnUninstall.Visible = allowUninstall;
          _btnUpdate.Visible = allowUpdate;
        }
      }
      else {
        _headerBox.Hide ();
        _btnDisable.Visible = false;
        _btnInstall.Visible = false;
        _btnUninstall.Visible = false;
        _btnUpdate.Visible = false;
        _eboxButs.Visible = false;
        _labelDesc.Text = Catalog.GetString ("No selection");
      }
    }


    void ShowAddin (object data)
    {
      IAddinHeader sinfo = null;
      Addin installed = null;
      IAddinHeader updateInfo = null;
      string repo = "";
      string downloadSize = null;

      _topHeaderBox.Hide ();

      if (data is Addin) {
        installed = (Addin) data;
        sinfo = SetupService.GetAddinHeader (installed);
        var entry = GetUpdate (installed);
        if (entry != null) {
          updateInfo = entry.Addin;
          _selectedEntry.Add (entry);
        }
        foreach (var prop in sinfo.Properties) {
          if (prop.Name.StartsWith ("PreviewImage"))
            _previewImages.Add (new ImageContainer (installed, prop.Value));
        }
        string icon32 = sinfo.Properties.GetPropertyValue ("Icon32");
        if (icon32.Length > 0)
          _titleIcon = new ImageContainer (installed, icon32);
      }
      else if (data is IAddinRepositoryEntry) {
        IAddinRepositoryEntry entry = (IAddinRepositoryEntry) data;
        sinfo = entry.Addin;
        installed = AddinManager.Registry.GetAddin (Addin.GetIdName (sinfo.Id));
        if (installed != null && Addin.CompareVersions (installed.Version, sinfo.Version) > 0)
          updateInfo = sinfo;
        _selectedEntry.Add (entry);
        string rname = !string.IsNullOrEmpty (entry.RepositoryName) ? entry.RepositoryName : entry.RepositoryUrl;
        repo = "<small><b>" + Catalog.GetString ("Available in repository:") + "</b>\n" + GLib.Markup.EscapeText (rname) + "\n\n</small>";
        foreach (var prop in sinfo.Properties) {
          if (prop.Name.StartsWith ("PreviewImage"))
            _previewImages.Add (new ImageContainer (entry, prop.Value));
        }
        string icon32 = sinfo.Properties.GetPropertyValue ("Icon32");
        if (icon32.Length > 0)
          _titleIcon = new ImageContainer (entry, icon32);
        int size;
        if (int.TryParse (sinfo.Properties.GetPropertyValue ("DownloadSize"), out size)) {
          float fs = ((float)size) / 1048576f;
          downloadSize = fs.ToString ("0.00 MB");
        }
      } else
        _selectedEntry.Clear ();

      if (installed != null)
        _selectedAddin.Add (installed);

      string missingDepsTxt = null;

      if (sinfo == null) {
        _btnDisable.Visible = false;
        _btnUninstall.Visible = false;
        _btnUpdate.Visible = false;
      } else {
        string version;
        string newVersion = null;
        if (installed != null) {
          _btnInstall.Visible = false;
          _btnUpdate.Visible = updateInfo != null && AllowInstall;
          _btnDisable.Visible = true;
          _btnDisable.Label = installed.Enabled ? Catalog.GetString ("Disable") : Catalog.GetString ("Enable");
          _btnDisable.Visible = installed.Description.CanDisable;
          _btnUninstall.Visible = installed.Description.CanUninstall;
          version = installed.Version;
          var missingDeps = Services.GetMissingDependencies (installed);
          if (updateInfo != null) {
            newVersion = updateInfo.Version;
            _labelHeader.Markup = "<b><span color='black'>" + Catalog.GetString ("Update available") + "</span></b>";
//            topHeaderBox.BackgroundColor = new Gdk.Color (0, 132, 208);
            _imageHeader.Pixbuf = Gdk.Pixbuf.LoadFromResource ("update-16.png");
            _topHeaderBox.BackgroundColor = new Gdk.Color (255, 176, 0);
            _topHeaderBox.Show ();
          }
          else if (missingDeps.Any ()) {
            _labelHeader.Markup = "<b><span color='black'>" + Catalog.GetString ("This extension package can't be loaded due to missing dependencies") + "</span></b>";
            _topHeaderBox.BackgroundColor = new Gdk.Color (255, 176, 0);
            _imageHeader.SetFromStock (Gtk.Stock.DialogWarning, Gtk.IconSize.Menu);
            _topHeaderBox.Show ();
            missingDepsTxt = "";
            foreach (var mdep in missingDeps) {
              if (mdep.Found != null)
                missingDepsTxt += "\n" + string.Format (Catalog.GetString ("Required: {0} v{1}, found v{2}"), mdep.Addin, mdep.Required, mdep.Found);
              else
                missingDepsTxt += "\n" + string.Format (Catalog.GetString ("Missing: {0} v{1}"), mdep.Addin, mdep.Required);
            }
          }
        } else {
          _btnInstall.Visible = AllowInstall;
          _btnUpdate.Visible = false;
          _btnDisable.Visible = false;
          _btnUninstall.Visible = false;
          version = sinfo.Version;
        }
        _labelName.Markup = "<b><big>" + GLib.Markup.EscapeText(sinfo.Name) + "</big></b>";

        string ver;
        if (newVersion != null) {
          ver =  "<small><b>" + Catalog.GetString ("Installed version") + ":</b> " + version + "</small>\n";
          ver += "<small><b>" + Catalog.GetString ("Repository version") + ":</b> " + newVersion + "</small>";
        }
        else
          ver = "<small><b>" + Catalog.GetString ("Version") + " " + version + "</b></small>";

        if (downloadSize != null)
          ver += "\n<small><b>" + Catalog.GetString ("Download size") + ":</b> " + downloadSize + "</small>";
        if (missingDepsTxt != null)
          ver += "\n\n" + GLib.Markup.EscapeText (Catalog.GetString ("The following dependencies required by this extension package are not available:")) + missingDepsTxt;
        _labelVersion.Markup = ver;

        string desc = GLib.Markup.EscapeText (sinfo.Description);
        _labelDesc.Markup = repo + GLib.Markup.EscapeText (desc);

        foreach (var img in _previewImages)
          _vboxDesc.PackStart (img, false, false, 0);

        _urlButton.Visible = !string.IsNullOrEmpty (sinfo.Url);
        _infoUrl = sinfo.Url;

        if (_titleIcon != null) {
          _boxTitle.PackEnd (_titleIcon, false, false, 0);
          _labelName.WidthRequest = _titleWidth - 32;
          _labelVersion.WidthRequest = _titleWidth - 32;
        } else {
          _labelName.WidthRequest = _titleWidth;
          _labelVersion.WidthRequest = _titleWidth;
        }

        if (IsRealized)
          SetComponentsBg ();
      }
    }

    public IAddinRepositoryEntry GetUpdate (Addin a)
    {
      IAddinRepositoryEntry[] updates = _service.Repositories.GetAvailableAddinUpdates (Addin.GetIdName (a.Id));
      IAddinRepositoryEntry best = null;
      string bestVersion = a.Version;
      foreach (IAddinRepositoryEntry e in updates) {
        if (Addin.CompareVersions (bestVersion, e.Addin.Version) > 0) {
          best = e;
          bestVersion = e.Addin.Version;
        }
      }
      return best;
    }

    protected virtual void OnBtnInstallClicked (object sender, System.EventArgs e)
    {
      if (InstallClicked != null)
        InstallClicked (this, e);
    }

    protected virtual void OnBtnDisableClicked (object sender, System.EventArgs e)
    {
      if (EnableDisableClicked != null)
        EnableDisableClicked (this, e);
    }

    protected virtual void OnBtnUpdateClicked (object sender, System.EventArgs e)
    {
      if (UpdateClicked != null)
        UpdateClicked (this, e);
    }

    protected virtual void OnBtnUninstallClicked (object sender, System.EventArgs e)
    {
      if (UninstallClicked != null)
        UninstallClicked (this, e);
    }

    protected override void OnRealized ()
    {
      base.OnRealized ();
      HslColor gcol = _ebox.StyleContext.GetBackgroundColor (Gtk.StateFlags.Normal);
      gcol.L -= 0.03;
      _ebox.ModifyBg (Gtk.StateType.Normal, gcol);
      _ebox2.ModifyBg (Gtk.StateType.Normal, gcol);
      _scrolledwindow.ModifyBg (Gtk.StateType.Normal, gcol);
      SetComponentsBg ();
    }

    void SetComponentsBg ()
    {
      HslColor gcol = _ebox.StyleContext.GetBackgroundColor (Gtk.StateFlags.Normal);
      //gcol.L -= 0.03;
      if (_titleIcon != null)
        _titleIcon.ModifyBg (Gtk.StateType.Normal, gcol);
      foreach (var i in _previewImages)
        i.ModifyBg (Gtk.StateType.Normal, gcol);
    }

    protected virtual void OnUrlButtonClicked (object sender, System.EventArgs e)
    {
      System.Diagnostics.Process.Start (new System.Diagnostics.ProcessStartInfo (_infoUrl) { UseShellExecute = true });
    }
  }

  class ImageContainer: Gtk.EventBox
  {
    IAddinRepositoryEntry _aentry;
    IAsyncResult _aresult;
    Gtk.Image _image;
    bool _destroyed;

    ImageContainer ()
    {
      _image = new Gtk.Image ();
      Add (_image);
      _image.SetAlignment (0.5f, 0f);
      Show ();
    }

    public ImageContainer (IAddinRepositoryEntry aentry, string fileName): this ()
    {
      this._aentry = aentry;
      _aresult = aentry.BeginDownloadSupportFile (fileName, ImageDownloaded, null);
    }

    public ImageContainer (Addin addin, string fileName): this ()
    {
      string path = System.IO.Path.Combine (addin.Description.BasePath, fileName);
      LoadImage (File.OpenRead (path));
    }

    void ImageDownloaded (object state)
    {
      Gtk.Application.Invoke (delegate {
        if (_destroyed)
          return;
        try {
          LoadImage (_aentry.EndDownloadSupportFile (_aresult));
        } catch {
          // ignore
        }
      });
    }

    void LoadImage (Stream s)
    {
      using (s) {
        Gdk.PixbufLoader loader = new Gdk.PixbufLoader (s);
        Gdk.Pixbuf pix = _image.Pixbuf = loader.Pixbuf;
        loader.Dispose ();
        if (pix.Width > 250) {
          Gdk.Pixbuf spix = pix.ScaleSimple (250, (250 * pix.Height) / pix.Width, Gdk.InterpType.Hyper);
          pix.Dispose ();
          pix = spix;
        }
        _image.Pixbuf = pix;
        _image.Show ();
      }
    }

    protected override void OnDestroyed ()
    {
      _destroyed = true;
      base.OnDestroyed ();
    }
  }
}

