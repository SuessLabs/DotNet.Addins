//
// ErrorDialog.cs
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
using UI = Gtk.Builder.ObjectAttribute;

namespace Mono.Addins.GuiGtk3
{
  class ErrorDialog : Dialog
  {
    //From UI File
    [UI] Button _okButton;
    [UI] Expander _expander;
    [UI] Label _descriptionLabel;
    [UI] TextView _detailsTextView;

    TextTag _tagNoWrap;
    TextTag _tagWrap;

    public ErrorDialog (Builder builder, IntPtr handle): base (handle)
    {
      builder.Autoconnect (this);
//      TransientFor = parent;
      _okButton.Clicked += new EventHandler (OnClose);
      _expander.Activated += new EventHandler (OnExpanded);
      _descriptionLabel.ModifyBg (StateType.Normal, new Gdk.Color (255,0,0));

      _tagNoWrap = new TextTag ("nowrap");
      _tagNoWrap.WrapMode = WrapMode.None;
      _detailsTextView.Buffer.TagTable.Add (_tagNoWrap);

      _tagWrap = new TextTag ("wrap");
      _tagWrap.WrapMode = WrapMode.Word;
      _detailsTextView.Buffer.TagTable.Add (_tagWrap);

      _expander.Visible = false;

      ShowAll ();
    }

    public string Message {
      get { return _descriptionLabel.Text; }
      set {
        string message = value;
        while (message.EndsWith ("\r") || message.EndsWith ("\n"))
          message = message.Substring (0, message.Length - 1);
        if (!message.EndsWith (".")) message += ".";
        _descriptionLabel.Text = message;
      }
    }

    public void AddDetails (string text, bool wrapped)
    {
      TextIter it = _detailsTextView.Buffer.EndIter;
      if (wrapped)
        _detailsTextView.Buffer.InsertWithTags (ref it, text, _tagWrap);
      else
        _detailsTextView.Buffer.InsertWithTags (ref it, text, _tagNoWrap);
      _expander.Visible = true;
    }

    void OnClose (object sender, EventArgs args)
    {
      Destroy ();
    }

    void OnExpanded (object sender, EventArgs args)
    {
      GLib.Timeout.Add (100, new GLib.TimeoutHandler (UpdateSize));
    }

    bool UpdateSize ()
    {
      int w, h;
      GetSize (out w, out h);
      Resize (w, 1);
      return false;
    }
  }
}
