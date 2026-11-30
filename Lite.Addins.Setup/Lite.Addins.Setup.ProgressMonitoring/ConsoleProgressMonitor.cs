//
// ConsoleProgressMonitor.cs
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
using System.IO;

namespace Lite.Addins.Setup.ProgressMonitoring
{
  internal class ConsoleProgressMonitor: NullProgressMonitor
  {
    int _columns = 80;
    bool _indent = true;
    bool _wrap = true;
    int _ilevel = 0;
    int _isize = 3;
    int _col = -1;
    int _logLevel;
    LogTextWriter _logger;

    public ConsoleProgressMonitor (): this (1)
    {
    }

    public ConsoleProgressMonitor (int logLevel)
    {
      this._logLevel = logLevel;
      _logger = new LogTextWriter ();
      _logger.TextWritten += new LogTextEventHandler (WriteLog);
    }

    public bool WrapText {
      get { return _wrap; }
      set { _wrap = value; }
    }

    public int WrapColumns {
      get { return _columns; }
      set { _columns = value; }
    }

    public bool IndentTasks {
      get { return _indent; }
      set { _indent = value; }
    }

    public override int LogLevel {
      get { return _logLevel; }
    }

    public override void BeginTask (string name, int totalWork)
    {
      WriteText (name);
      Indent ();
    }

    public override void BeginStepTask (string name, int totalWork, int stepSize)
    {
      BeginTask (name, totalWork);
    }

    public override void EndTask ()
    {
      Unindent ();
    }

    void WriteLog (string text)
    {
      WriteText (text);
    }

    public override TextWriter Log {
      get { return _logger; }
    }

    public override void ReportSuccess (string message)
    {
      WriteText (message);
    }

    public override void ReportWarning (string message)
    {
      if (_logLevel != 0)
        WriteText ("WARNING: " + message + "\n");
    }

    public override void ReportError (string message, Exception ex)
    {
      if (_logLevel == 0)
        return;

      if (message != null && ex != null) {
        WriteText ("ERROR: " + message + "\n");
        if (_logLevel > 1)
          WriteText (ex + "\n");
      }
      if (message != null)
        WriteText ("ERROR: " + message + "\n");
      else if (ex != null) {
        if (_logLevel > 1)
          WriteText ("ERROR: " + ex + "\n");
        else
          WriteText ("ERROR: " + ex.Message + "\n");
      }
    }

    void WriteText (string text)
    {
      if (_indent)
        WriteText (text, _ilevel);
      else
        WriteText (text, 0);
    }

    void WriteText (string text, int leftMargin)
    {
      if (text == null || text.Length == 0)
        return;

      int n = 0;
      int maxCols = _wrap ? _columns : int.MaxValue;

      while (n < text.Length)
      {
        if (_col == -1) {
          Console.Write (new String (' ', leftMargin));
          _col = leftMargin;
        }

        int lastWhite = -1;
        int sn = n;
        bool eol = false;

        while (_col < maxCols && n < text.Length) {
          char c = text [n];
          if (c == '\r') {
            n++;
            continue;
          }
          if (c == '\n') {
            eol = true;
            break;
          }
          if (char.IsWhiteSpace (c))
            lastWhite = n;
          _col++;
          n++;
        }

        if (lastWhite == -1 || _col < maxCols)
          lastWhite = n;
        else if (_col >= maxCols)
          n = lastWhite + 1;

        Console.Write (text.Substring (sn, lastWhite - sn));

        if (eol || _col >= maxCols) {
          _col = -1;
          Console.WriteLine ();
          if (eol) n++;
        }
      }
    }

    void Indent ()
    {
      _ilevel += _isize;
      if (_col != -1) {
        Console.WriteLine ();
        _col = -1;
      }
    }

    void Unindent ()
    {
      _ilevel -= _isize;
      if (_ilevel < 0) _ilevel = 0;
      if (_col != -1) {
        Console.WriteLine ();
        _col = -1;
      }
    }
  }
}
