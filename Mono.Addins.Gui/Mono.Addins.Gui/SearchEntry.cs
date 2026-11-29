//
// SearchEntry.cs
//
// Author:
//   Aaron Bockover <abockover@novell.com>
//   Gabriel Burt <gburt@novell.com>
//
// Copyright 2007-2010 Novell, Inc.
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

namespace Mono.Addins.Gui
{
  [System.ComponentModel.ToolboxItem(true)]
  class SearchEntry : EventBox
  {
    HBox _box = new HBox ();
    Gtk.Entry _entry = new Gtk.Entry ();
    HoverImageButton _iconFind;
    HoverImageButton _iconClean;
    const int NotifyDelay = 50;
    bool _notifying;

    public SearchEntry ()
    {
      _entry.HasFrame = false;
      _box.PackStart (_entry, true, true, 0);

      _iconFind = new HoverImageButton (IconSize.Menu, Gtk.Stock.Find);
      _box.PackStart (_iconFind, false, false, 0);
      _iconClean = new HoverImageButton (IconSize.Menu, Gtk.Stock.Clear);
      _box.PackStart (_iconClean, false, false, 0);
      _box.BorderWidth = 1;


      HeaderBox hbox = new HeaderBox (1,1,1,1);
      hbox.Show ();
      hbox.Add (_box);
      Add (hbox);

      UpdateStyle ();
      _entry.StyleSet += UpdateStyle;

      _iconClean.BorderWidth = 1;
      _iconFind.BorderWidth = 1;

      _iconClean.Clicked += delegate {
        _entry.Text = string.Empty;
      };

      _iconFind.Clicked += delegate {
        FireSearch ();
      };

      _entry.Activated += delegate {
        FireSearch ();
      };

      ShowAll ();
      UpdateIcon ();

      _entry.Changed += delegate {
        UpdateIcon ();
        FireSearch ();
      };
    }

    public event EventHandler TextChanged;

    public Gtk.Entry Entry {
      get {
        return this._entry;
      }
      set {
        if (_entry != null)
          _entry.StyleSet -= UpdateStyle;
        _entry = value;
        _entry.StyleSet += UpdateStyle;
      }
    }

    public string Text {
      get { return _entry.Text; }
    }

    void UpdateIcon ()
    {
      if (_entry.Text.Length > 0) {
        _iconFind.Hide ();
        _iconClean.Show ();
      }
      else {
        _iconFind.Show ();
        _iconClean.Hide ();
      }
    }

    void FireSearch ()
    {
      if (!_notifying) {
        _notifying = true;
        GLib.Timeout.Add (NotifyDelay, delegate {
          _notifying = false;
          if (TextChanged != null)
            TextChanged (this, EventArgs.Empty);
          return false;
        });
      }
    }

    void UpdateStyle (object o = null, StyleSetArgs args = null)
    {
      if (_entry != null) {
        OverrideBackgroundColor (StateFlags.Normal, _entry.StyleContext.GetBackgroundColor (StateFlags.Normal));
        _iconClean.OverrideBackgroundColor (StateFlags.Normal, _entry.StyleContext.GetBackgroundColor (StateFlags.Normal));
        _iconFind.OverrideBackgroundColor (StateFlags.Normal, _entry.StyleContext.GetBackgroundColor (StateFlags.Normal));
      }
    }

    protected override void OnRealized ()
    {
      base.OnRealized ();
      UpdateStyle ();
    }
  }
}
