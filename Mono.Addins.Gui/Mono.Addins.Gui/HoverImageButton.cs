/***************************************************************************
 *  HoverImageButton.cs
 *
 *  Copyright (C) 2007 Novell, Inc.
 *  Written by Aaron Bockover <abockover@novell.com>
 ****************************************************************************/

/*  THIS FILE IS LICENSED UNDER THE MIT LICENSE AS OUTLINED IMMEDIATELY BELOW:
 *
 *  Permission is hereby granted, free of charge, to any person obtaining a
 *  copy of this software and associated documentation files (the "Software"),
 *  to deal in the Software without restriction, including without limitation
 *  the rights to use, copy, modify, merge, publish, distribute, sublicense,
 *  and/or sell copies of the Software, and to permit persons to whom the
 *  Software is furnished to do so, subject to the following conditions:
 *
 *  The above copyright notice and this permission notice shall be included in
 *  all copies or substantial portions of the Software.
 *
 *  THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
 *  IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
 *  FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
 *  AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
 *  LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
 *  FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
 *  DEALINGS IN THE SOFTWARE.
 */

using System;
using Gtk;

namespace Mono.Addins.Gui
{
    class HoverImageButton : EventBox
    {
        private static Gdk.Cursor _handCursor = new Gdk.Cursor(Gdk.CursorType.Hand1);

        private IconSize _iconSize = IconSize.Menu;
        private string [] _iconNames = { "image-missing", Stock.MissingImage };
        private Gdk.Pixbuf _normalPixbuf;
        private Gdk.Pixbuf _activePixbuf;
        private Image _image;
        private bool _isHovering;
        private bool _isPressed;

        private bool _drawFocus = true;

        private event EventHandler ClickedHandlers;

        public event EventHandler Clicked {
            add { ClickedHandlers += value; }
            remove { ClickedHandlers -= value; }
        }

        public HoverImageButton()
        {
            CanFocus = true;

            _image = new Image();
            _image.Show();
            Add(_image);
        }

        public HoverImageButton(IconSize size, string icon_name) : this(size, new string [] { icon_name })
        {
        }

        public HoverImageButton(IconSize size, string [] icon_names) : this()
        {
            this._iconSize = size;
            this._iconNames = icon_names;
        }

        public new void Activate()
        {
            EventHandler handler = ClickedHandlers;
            if(handler != null) {
                handler(this, EventArgs.Empty);
            }
        }

        private bool _changingStyle = false;
        protected override void OnStyleSet(Style previous_style)
        {
            if(_changingStyle) {
                return;
            }

            _changingStyle = true;
      if (_normalPixbuf == null)
              LoadPixbufs();
            _changingStyle = false;
        }

        protected override bool OnEnterNotifyEvent(Gdk.EventCrossing evnt)
        {
            _image.GdkWindow.Cursor = _handCursor;
            _isHovering = true;
            UpdateImage();
            return base.OnEnterNotifyEvent(evnt);
        }

        protected override bool OnLeaveNotifyEvent(Gdk.EventCrossing evnt)
        {
            _isHovering = false;
            UpdateImage();
            return base.OnLeaveNotifyEvent(evnt);
        }

        protected override bool OnFocusInEvent(Gdk.EventFocus evnt)
        {
            bool ret = base.OnFocusInEvent(evnt);
            UpdateImage();
            return ret;
        }

        protected override bool OnFocusOutEvent(Gdk.EventFocus evnt)
        {
            bool ret = base.OnFocusOutEvent(evnt);
            UpdateImage();
            return ret;
        }

        protected override bool OnButtonPressEvent(Gdk.EventButton evnt)
        {
            if(evnt.Button != 1) {
                return base.OnButtonPressEvent(evnt);
            }

            HasFocus = true;
            _isPressed = true;
            QueueDraw();

            return base.OnButtonPressEvent(evnt);
        }

        protected override bool OnButtonReleaseEvent(Gdk.EventButton evnt)
        {
            if(evnt.Button != 1) {
                return base.OnButtonReleaseEvent(evnt);
            }

            _isPressed = false;
            QueueDraw();
            Activate();

            return base.OnButtonReleaseEvent(evnt);
        }

        protected override bool OnExposeEvent(Gdk.EventExpose evnt)
        {
            base.OnExposeEvent(evnt);

            PropagateExpose(Child, evnt);

            if(HasFocus && _drawFocus) {
                Style.PaintFocus(Style, GdkWindow, StateType.Normal, evnt.Area, this, "button",
                    0, 0, Allocation.Width, Allocation.Height);
            }

            return true;
        }

        private void UpdateImage()
        {
            _image.Pixbuf = _isHovering || _isPressed || HasFocus
                ? _activePixbuf : _normalPixbuf;
        }

        private void LoadPixbufs()
        {
            int width, height;
            Icon.SizeLookup(_iconSize, out width, out height);
            IconTheme theme = IconTheme.GetForScreen(Screen);

            if(_normalPixbuf != null) {
                _normalPixbuf.Dispose();
                _normalPixbuf = null;
            }

            if(_activePixbuf != null) {
                _activePixbuf.Dispose();
                _activePixbuf = null;
            }

            for(int i = 0; i < _iconNames.Length; i++) {
                try {
                    _normalPixbuf = RenderIcon(_iconNames[i], _iconSize, null)
                        ?? theme.LoadIcon(_iconNames[i], width, 0);
                    _activePixbuf = ColorShiftPixbuf(_normalPixbuf, 30);
                    break;
                } catch {
                }
            }

            UpdateImage();
        }

    public Gdk.Pixbuf Pixbuf {
      get { return this._normalPixbuf; }
      set {
        this._normalPixbuf = value;
        _activePixbuf = ColorShiftPixbuf(_normalPixbuf, 30);
        UpdateImage();
      }
    }


        private static byte PixelClamp(int val)
        {
            return (byte)System.Math.Max(0, System.Math.Min(255, val));
        }

        private unsafe Gdk.Pixbuf ColorShiftPixbuf(Gdk.Pixbuf src, byte shift)
        {
            Gdk.Pixbuf dest = new Gdk.Pixbuf(src.Colorspace, src.HasAlpha, src.BitsPerSample, src.Width, src.Height);

            byte *src_pixels_orig = (byte *)src.Pixels;
            byte *dest_pixels_orig = (byte *)dest.Pixels;

            for(int i = 0; i < src.Height; i++) {
                byte *src_pixels = src_pixels_orig + i * src.Rowstride;
                byte *dest_pixels = dest_pixels_orig + i * dest.Rowstride;

                for(int j = 0; j < src.Width; j++) {
                    *(dest_pixels++) = PixelClamp(*(src_pixels++) + shift);
                    *(dest_pixels++) = PixelClamp(*(src_pixels++) + shift);
                    *(dest_pixels++) = PixelClamp(*(src_pixels++) + shift);

                    if(src.HasAlpha) {
                        *(dest_pixels++) = *(src_pixels++);
                    }
                }
            }

            return dest;
        }

        public string [] IconNames {
            get { return _iconNames; }
            set {
                _iconNames = value;
                LoadPixbufs();
            }
        }

        public IconSize IconSize {
            get { return _iconSize; }
            set {
                _iconSize = value;
                LoadPixbufs();
            }
        }

        public Image Image {
            get { return _image; }
        }

        public bool DrawFocus {
            get { return _drawFocus; }
            set {
                _drawFocus = value;
                QueueDraw();
            }
        }
    }
}
