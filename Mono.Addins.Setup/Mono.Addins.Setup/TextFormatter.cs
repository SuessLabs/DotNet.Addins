//
// TextFormatter.cs
//
// Author:
//       Lluis Sanchez Gual <lluis@novell.com>
//
// Copyright (c) 2009 Novell, Inc (http://www.novell.com)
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
using System.Text;

namespace Mono.Addins.Setup
{
  enum WrappingType
  {
    None,
    Char,
    Word,
    WordChar
  }

  class TextFormatter
  {
    string _indentString = "";
    string _formattedIndentString;
    int _indentColumnWidth;
    string _paragFormattedIndentString;
    int _paragIndentColumnWidth;
    int _leftMargin;
    int _paragraphStartMargin;
    WrappingType _wrap;
    int _tabWidth;
    bool _tabsAsSpaces;

    public int MaxColumns { get; set; }

    StringBuilder _builder = new StringBuilder ();
    StringBuilder _currentWord = new StringBuilder ();
    int _curCol;
    bool _lineStart = true;
    bool _lastWasSeparator;
    bool _paragraphStart = true;
    int _wordLevel;

    public TextFormatter ()
    {
      MaxColumns = 80;
      TabWidth = 4;
    }

    public int TabWidth {
      get { return _tabWidth; }
      set {
        _tabWidth = value;
        _formattedIndentString = null;
      }
    }

    public string IndentString {
      get { return _indentString; }
      set {
        if (value == null)
          throw new ArgumentNullException (nameof (value));
        _indentString = value;
        _formattedIndentString = null;
      }
    }

    public int LeftMargin {
      get {
        return _leftMargin;
      }
      set {
        _leftMargin = value;
        _formattedIndentString = null;
      }
    }

    public int ParagraphStartMargin {
      get { return _paragraphStartMargin; }
      set {
        _paragraphStartMargin = value;
        _formattedIndentString = null;
      }
    }

    public WrappingType Wrap {
      get {
        return _wrap;
      }
      set {
        if (_wrap != value) {
          AppendCurrentWord ('x');
          _wrap = value;
        }
      }
    }

    public bool TabsAsSpaces {
      get { return _tabsAsSpaces; }
      set {
        _tabsAsSpaces = value;
        _formattedIndentString = null;
      }
    }

    string FormattedIndentString {
      get {
        if (_formattedIndentString == null)
          CreateIndentString ();
        return _formattedIndentString;
      }
    }

    int IndentColumnWidth {
      get {
        if (_formattedIndentString == null)
          CreateIndentString ();
        return _indentColumnWidth;
      }
    }

    string ParagFormattedIndentString {
      get {
        if (_formattedIndentString == null)
          CreateIndentString ();
        return _paragFormattedIndentString;
      }
    }

    int ParagIndentColumnWidth {
      get {
        if (_formattedIndentString == null)
          CreateIndentString ();
        return _paragIndentColumnWidth;
      }
    }

    public void Clear ()
    {
      _builder = new StringBuilder ();
      _currentWord = new StringBuilder ();
      _curCol = 0;
      _lineStart = true;
      _paragraphStart = true;
      _lastWasSeparator = false;
    }

    public void AppendWord (string text)
    {
      BeginWord ();
      Append (text);
      EndWord ();
    }

    public void Append (string text)
    {
      if (string.IsNullOrEmpty (text))
        return;

      if (_builder.Length == 0) {
        _curCol = IndentColumnWidth;
        _lineStart = true;
        _paragraphStart = true;
      }

      if (Wrap == WrappingType.None || Wrap == WrappingType.Char) {
        AppendChars (text, Wrap == WrappingType.Char);
        return;
      }

      int n = 0;

      while (n < text.Length)
      {
        int sn = n;
        bool foundSpace = false;
        while (n < text.Length && !foundSpace) {
          if ((char.IsWhiteSpace (text [n]) && _wordLevel == 0) || text [n] == '\n')
            foundSpace = true;
          else
            n++;
        }

        if (n != sn)
          _currentWord.Append (text, sn, n - sn);
        if (foundSpace) {
          AppendCurrentWord (text[n]);
          n++;
        }
      }
    }

    public void AppendLine ()
    {
      AppendCurrentWord ('x');
      AppendChar ('\n', false);
    }

    public void BeginWord ()
    {
      _wordLevel++;
    }

    public void EndWord ()
    {
      if (_wordLevel == 0)
        throw new InvalidOperationException ("Missing BeginWord call");
      _wordLevel--;

      char lastChar = 'x';
      if (_currentWord.Length > 0) {
        lastChar = _currentWord [_currentWord.Length - 1];
        if (char.IsWhiteSpace (lastChar))
          _currentWord.Remove (_currentWord.Length - 1, 1);
      }
      AppendCurrentWord (lastChar);
    }

    public void FlushWord ()
    {
      AppendCurrentWord ('x');
      if (_curCol > MaxColumns)
        AppendSoftBreak ();
    }

    public override string ToString ()
    {
      if (_currentWord.Length > 0)
        AppendCurrentWord ('x');
      return _builder.ToString ();
    }

    void AppendChars (string s, bool wrapChars)
    {
      foreach (char c in s)
        AppendChar (c, wrapChars);
    }

    void AppendSoftBreak ()
    {
      AppendChar ('\n', true);
      _paragraphStart = false;
      _curCol = IndentColumnWidth;
    }

    void AppendChar (char c, bool wrapChars)
    {
      if (c == '\n') {
        _lineStart = true;
        _paragraphStart = true;
        _builder.Append (c);
        _curCol = ParagIndentColumnWidth;
        _lastWasSeparator = false;
        return;
      }
      else if (_lineStart) {
        if (_paragraphStart)
          _builder.Append (ParagFormattedIndentString);
        else
          _builder.Append (FormattedIndentString);
        _lineStart = false;
        _paragraphStart = false;
        _lastWasSeparator = false;
      }
      if (wrapChars && _curCol >= MaxColumns) {
        AppendSoftBreak ();
        if (!char.IsWhiteSpace (c))
          AppendChar (c, false);
        return;
      }

      if (c == '\t') {
        int tw = GetTabWidth (_curCol);
        if (TabsAsSpaces)
          _builder.Append (' ', tw);
        else
          _builder.Append (c);
        _curCol += tw;
      }
      else {
        _builder.Append (c);
        _curCol++;
      }
    }

    void AppendCurrentWord (char separatorChar)
    {
      if (_currentWord.Length == 0)
        return;
      if (Wrap == WrappingType.Word || Wrap == WrappingType.WordChar) {
        if (_curCol + _currentWord.Length > MaxColumns) {
          // If the last char was a word separator, remove it
          if (_lastWasSeparator)
            _builder.Remove (_builder.Length - 1, 1);
          if (!_lineStart)
            AppendSoftBreak ();
        }
      }
      AppendChars (_currentWord.ToString (), Wrap == WrappingType.WordChar);
      if (char.IsWhiteSpace (separatorChar) || (separatorChar == '\n' && !_lineStart)) {
        _lastWasSeparator = true;
        AppendChar (separatorChar, true);
      } else
        _lastWasSeparator = false;
      _currentWord = new StringBuilder ();
    }

    int GetTabWidth (int startCol)
    {
      int res = startCol % TabWidth;
      if (res == 0)
        return TabWidth;
      else
        return TabWidth - res;
    }

    void CreateIndentString ()
    {
      StringBuilder sb = new StringBuilder ();
      _indentColumnWidth = AddIndentString (sb, _indentString);

      _paragFormattedIndentString = sb.ToString () + new string (' ', _paragraphStartMargin);
      _paragIndentColumnWidth = _indentColumnWidth + _paragraphStartMargin;

      if (LeftMargin > 0) {
        sb.Append (' ', LeftMargin);
        _indentColumnWidth += LeftMargin;
      }
      _formattedIndentString = sb.ToString ();

      if (_paragraphStart)
        _curCol = _paragIndentColumnWidth;
      else if (_lineStart)
        _curCol = _indentColumnWidth;
    }

    int AddIndentString (StringBuilder sb, string txt)
    {
      if (string.IsNullOrEmpty (txt))
        return 0;
      int count = 0;
      foreach (char c in txt) {
        if (c == '\t') {
          int tw = GetTabWidth (count);
          count += tw;
          if (TabsAsSpaces)
            sb.Append (' ', tw);
          else
            sb.Append (c);
        }
        else {
          sb.Append (c);
          count++;
        }
      }
      return count;
    }
  }
}
