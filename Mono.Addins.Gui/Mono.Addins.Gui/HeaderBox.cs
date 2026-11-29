//
// HeaderBox.cs
//
// Author:
//       Lluis Sanchez Gual <lluis@novell.com>
//
// Copyright (c) 2011 Novell, Inc (http://www.novell.com)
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
using Gtk;

namespace Mono.Addins.Gui
{
  class HeaderBox: Bin
  {
    Gtk.Widget _child;
    int _topMargin;
    int _bottomMargin;
    int _leftMargin;
    int _rightMargin;

    int _topPadding;
    int _bottomPadding;
    int _leftPadding;
    int _rightPadding;

    bool _useCustomColor;
    Gdk.Color _customColor;

    public HeaderBox ()
    {
    }

    public HeaderBox (int topMargin, int bottomMargin, int leftMargin, int rightMargin)
    {
      SetMargins (topMargin, bottomMargin, leftMargin, rightMargin);
    }

    public void Replace (Gtk.Bin parent)
    {
      Gtk.Widget c = parent.Child;
      parent.Remove (c);
      Add (c);
      parent.Add (this);
    }

    public void SetMargins (int topMargin, int bottomMargin, int leftMargin, int rightMargin)
    {
      this._topMargin = topMargin;
      this._bottomMargin = bottomMargin;
      this._leftMargin = leftMargin;
      this._rightMargin = rightMargin;
    }

    public void SetPadding (int topPadding, int bottomPadding, int leftPadding, int rightPadding)
    {
      this._topPadding = topPadding;
      this._bottomPadding = bottomPadding;
      this._leftPadding = leftPadding;
      this._rightPadding = rightPadding;
    }

    public bool GradientBackround { get; set; }

    public Gdk.Color BackgroundColor {
      get { return _customColor; }
      set { _customColor = value; _useCustomColor = true; }
    }

    public void ResetBackgroundColor ()
    {
      _useCustomColor = false;
    }

    protected override void OnAdded (Widget widget)
    {
      base.OnAdded (widget);
      _child = widget;
    }

    protected override void OnSizeRequested (ref Requisition requisition)
    {
      if (_child != null) {
        requisition = _child.SizeRequest ();
        requisition.Width += _leftMargin + _rightMargin + _leftPadding + _rightPadding;
        requisition.Height += _topMargin + _bottomMargin + _topPadding + _bottomPadding;
      } else {
        requisition.Width = 0;
        requisition.Height = 0;
      }
    }

    protected override void OnSizeAllocated (Gdk.Rectangle allocation)
    {
      base.OnSizeAllocated (allocation);
      if (allocation.Width > _leftMargin + _rightMargin + _leftPadding + _rightPadding) {
        allocation.X += _leftMargin + _leftPadding;
        allocation.Width -= _leftMargin + _rightMargin + _leftPadding + _rightPadding;
      }
      if (allocation.Height > _topMargin + _bottomMargin + _topPadding + _bottomPadding) {
        allocation.Y += _topMargin + _topPadding;
        allocation.Height -= _topMargin + _bottomMargin + _topPadding + _bottomPadding;
      }
      if (_child != null)
        _child.SizeAllocate (allocation);
    }

    protected override bool OnExposeEvent (Gdk.EventExpose evnt)
    {
      Gdk.Rectangle rect;

      if (GradientBackround) {
        rect = new Gdk.Rectangle (Allocation.X, Allocation.Y, Allocation.Width, Allocation.Height);
        HslColor gcol = _useCustomColor ? _customColor : Parent.Style.Background (Gtk.StateType.Normal);

        using (Cairo.Context cr = Gdk.CairoHelper.Create (GdkWindow)) {
          cr.NewPath ();
          cr.MoveTo (rect.X, rect.Y);
          cr.RelLineTo (rect.Width, 0);
          cr.RelLineTo (0, rect.Height);
          cr.RelLineTo (-rect.Width, 0);
          cr.RelLineTo (0, -rect.Height);
          cr.ClosePath ();
          using (Cairo.Gradient pat = new Cairo.LinearGradient (rect.X, rect.Y, rect.X, rect.Y + rect.Height - 1)) {
            Cairo.Color color1 = gcol;
            pat.AddColorStop (0, color1);
            gcol.L -= 0.1;
            if (gcol.L < 0)
              gcol.L = 0;
            pat.AddColorStop (1, gcol);
            cr.SetSource (pat);
            cr.FillPreserve ();
          }
        }
      }

      bool res = base.OnExposeEvent (evnt);

      Gdk.GC borderColor = Parent.Style.DarkGC (Gtk.StateType.Normal);

      rect = Allocation;
      for (int n=0; n<_topMargin; n++)
        GdkWindow.DrawLine (borderColor, rect.X, rect.Y + n, rect.Left + rect.Width - 1, rect.Y + n);

      for (int n=0; n<_bottomMargin; n++)
        GdkWindow.DrawLine (borderColor, rect.X, rect.Top + rect.Height - 1 - n, rect.Left + rect.Width - 1, rect.Top + rect.Height - 1 - n);

      for (int n=0; n<_leftMargin; n++)
        GdkWindow.DrawLine (borderColor, rect.X + n, rect.Y, rect.X + n, rect.Top + rect.Height - 1);

      for (int n=0; n<_rightMargin; n++)
        GdkWindow.DrawLine (borderColor, rect.Left + rect.Width - 1 - n, rect.Y, rect.Left + rect.Width - 1 - n, rect.Top + rect.Height - 1);

      return res;
    }
  }
}

