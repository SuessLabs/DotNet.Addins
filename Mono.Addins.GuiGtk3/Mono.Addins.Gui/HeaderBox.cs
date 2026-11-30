//
// HeaderBox.cs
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
using Gtk;

namespace Lite.Addins.GuiGtk3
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

    protected override void OnGetPreferredWidth (out int minimum, out int natural)
    {
      base.OnGetPreferredWidth (out minimum, out natural);
      int extraWidth = _leftMargin + _rightMargin + _leftPadding + _rightPadding;
      minimum += extraWidth;
      natural += extraWidth;
    }

    protected override void OnGetPreferredHeight (out int minimum, out int natural)
    {
      base.OnGetPreferredHeight (out minimum, out natural);
      int extraHeight = _topMargin + _bottomMargin + _topPadding + _bottomPadding;
      minimum += extraHeight;
      natural += extraHeight;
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

    protected override bool OnDrawn (Cairo.Context context)
    {
      int width = Allocation.Width;
      int height = Allocation.Height;
      if (GradientBackround && width > 0 && height > 0) {
        HslColor color = _customColor;
        if (!_useCustomColor)
          color = (Parent ?? this).StyleContext.GetBackgroundColor (StateFlags.Normal);

        using (var gradient = new Cairo.LinearGradient (0, 0, 0, height)) {
          gradient.AddColorStop (0, (Cairo.Color)color);
          color.L = System.Math.Max (0, color.L - 0.1);
          gradient.AddColorStop (1, (Cairo.Color)color);
          context.SetSource (gradient);
          context.Rectangle (0, 0, width, height);
          context.Fill ();
        }
      }

      bool handled = base.OnDrawn (context);
      var border = (Parent ?? this).StyleContext.GetBorderColor (StateFlags.Normal);
      context.SetSourceRGBA (border.Red, border.Green, border.Blue, border.Alpha);
      context.Rectangle (0, 0, width, _topMargin);
      context.Rectangle (0, height - _bottomMargin, width, _bottomMargin);
      context.Rectangle (0, 0, _leftMargin, height);
      context.Rectangle (width - _rightMargin, 0, _rightMargin, height);
      context.Fill ();
      return handled;
    }
  }
}
