//
// GettextDomain.cs: Wrappers for the libintl library.
//
// Authors:
//   Edd Dumbill (edd@usefulinc.com)
//   Jonathan Pryor (jonpryor@vt.edu)
//   Lluis Sanchez Gual (lluis@novell.com)
//
// (C) 2004 Edd Dumbill
// (C) 2005-2006 Jonathan Pryor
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
using System.Runtime.InteropServices;
using System.IO;
using System.Text;

namespace Lite.Addins.Localization
{
  class GettextDomain
  {
    static class NativeMethods
    {
      [UnmanagedFunctionPointer (CallingConvention.Cdecl)]
      internal delegate IntPtr GettextFunction (IntPtr domainName, IntPtr value);

      [UnmanagedFunctionPointer (CallingConvention.Cdecl)]
      internal delegate IntPtr GettextPluralFunction (IntPtr domainName, IntPtr singular, IntPtr plural, int count);

      internal static readonly GettextFunction BindTextDomain;
      internal static readonly GettextFunction BindTextDomainCodeset;
      internal static readonly GettextFunction DGettext;
      internal static readonly GettextPluralFunction DNGettext;

      static NativeMethods ()
      {
        var assembly = typeof(GettextDomain).Assembly;
        // Prefer the current Windows filename over the legacy intl.dll.
        if (!OperatingSystem.IsWindows () || !NativeLibrary.TryLoad ("libintl-8.dll", assembly, null, out IntPtr library))
          library = NativeLibrary.Load ("intl", assembly, null);

        try
        {
          BindTextDomain = Bind<GettextFunction> ("bindtextdomain");
          BindTextDomainCodeset = Bind<GettextFunction> ("bind_textdomain_codeset");
          DGettext = Bind<GettextFunction> ("dgettext");
          DNGettext = Bind<GettextPluralFunction> ("dngettext");
        }
        catch
        {
          NativeLibrary.Free (library);
          throw;
        }

        // Keep the library loaded while these delegates are in use.
        T Bind<T> (string name) where T: Delegate
        {
          return Marshal.GetDelegateForFunctionPointer<T> (NativeLibrary.GetExport (library, name));
        }
      }
    }

    IntPtr _ipackage;

    public void Init (String package, string localedir)
    {
      if (localedir == null) {
        var assemblyPath = System.Reflection.Assembly.GetEntryAssembly ()?.Location;
        FileInfo f = new FileInfo (string.IsNullOrEmpty (assemblyPath)
          ? Path.Combine (AppContext.BaseDirectory, AppDomain.CurrentDomain.FriendlyName)
          : assemblyPath);
        string prefix = f.Directory.Parent.Parent.Parent.ToString ();
        prefix = Path.Combine (Path.Combine (prefix, "share"), "locale");
      }

      _ipackage = StringToPtr (package);
      IntPtr ilocaledir = StringToPtr (localedir);
      IntPtr iutf8 = StringToPtr ("UTF-8");

      try
      {
        if (NativeMethods.BindTextDomain (_ipackage, ilocaledir) == IntPtr.Zero)
          throw new InvalidOperationException ("Gettext localizer: bindtextdomain failed");

        if (NativeMethods.BindTextDomainCodeset (_ipackage, iutf8) == IntPtr.Zero)
          throw new InvalidOperationException ("Gettext localizer: bind_textdomain_codeset failed");
      }
      finally
      {
        Marshal.FreeHGlobal (ilocaledir);
        Marshal.FreeHGlobal (iutf8);
      }
    }

    ~GettextDomain ()
    {
      Marshal.FreeHGlobal (_ipackage);
    }

    public String GetString (String s)
    {
      IntPtr ints = StringToPtr (s);
      try {
        // gettext(3) returns the input pointer if no translation is found
        IntPtr r = NativeMethods.DGettext (_ipackage, ints);
        if (r != ints)
          return PtrToString (r);
        return s;
      }
      finally {
        Marshal.FreeHGlobal (ints);
      }
    }

    public String GetPluralString (String singular, String defaultPlural, int n)
    {
      IntPtr ints = StringToPtr (singular);
      IntPtr intp = StringToPtr (defaultPlural);
      try {
        // gettext(3) returns the input pointer if no translation is found
        IntPtr r = NativeMethods.DNGettext (_ipackage, ints, intp, n);
        if (r == ints)
          return singular;
        if (r == intp)
          return defaultPlural;
        return PtrToString (r);
      }
      finally {
        Marshal.FreeHGlobal (ints);
        Marshal.FreeHGlobal (intp);
      }
    }

    static IntPtr StringToPtr (string s)
    {
      if (s == null)
        return IntPtr.Zero;
            byte[] marshal = Encoding.UTF8.GetBytes (s);
            IntPtr mem = Marshal.AllocHGlobal (marshal.Length + 1);
            Marshal.Copy (marshal, 0, mem, marshal.Length);
            Marshal.WriteByte (mem, marshal.Length, 0);
            return mem;
    }

    static string PtrToString (IntPtr ptr)
    {
            if (ptr == IntPtr.Zero)
                return null;
      int sz = 0;
      while (Marshal.ReadByte (ptr, sz) != 0)
        sz++;
            byte[] bytes = new byte [sz];
            Marshal.Copy (ptr, bytes, 0, sz);
            return Encoding.UTF8.GetString (bytes);
    }
  }
}
