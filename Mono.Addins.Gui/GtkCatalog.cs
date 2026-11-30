using System;
using System.Runtime.InteropServices;

namespace Mono.Addins.Gui
{
  internal static class GtkCatalog
  {
    [UnmanagedFunctionPointer (CallingConvention.Cdecl)]
    delegate IntPtr GetText (IntPtr domain, IntPtr text);

    [UnmanagedFunctionPointer (CallingConvention.Cdecl)]
    delegate IntPtr GetPluralText (IntPtr domain, IntPtr singular, IntPtr plural, nuint count);

    static readonly GetText Translate;
    static readonly GetPluralText TranslatePlural;

    static GtkCatalog ()
    {
      // GLib looks up translations in the process's default gettext domain.
      string library = OperatingSystem.IsWindows () ? "libglib-2.0-0.dll"
        : OperatingSystem.IsMacOS () ? "libglib-2.0.0.dylib"
        : "libglib-2.0.so.0";
      IntPtr handle = NativeLibrary.Load (library);
      Translate = Marshal.GetDelegateForFunctionPointer<GetText> (NativeLibrary.GetExport (handle, "g_dgettext"));
      TranslatePlural = Marshal.GetDelegateForFunctionPointer<GetPluralText> (NativeLibrary.GetExport (handle, "g_dngettext"));
    }

    internal static string GetString (string text)
    {
      IntPtr message = Marshal.StringToCoTaskMemUTF8 (text);
      try {
        return Marshal.PtrToStringUTF8 (Translate (IntPtr.Zero, message));
      } finally {
        Marshal.FreeCoTaskMem (message);
      }
    }

    internal static string GetPluralString (string singular, string plural, int count)
    {
      IntPtr singularMessage = Marshal.StringToCoTaskMemUTF8 (singular);
      IntPtr pluralMessage = IntPtr.Zero;
      try {
        pluralMessage = Marshal.StringToCoTaskMemUTF8 (plural);
        return Marshal.PtrToStringUTF8 (TranslatePlural (IntPtr.Zero, singularMessage, pluralMessage, (nuint)count));
      } finally {
        Marshal.FreeCoTaskMem (singularMessage);
        Marshal.FreeCoTaskMem (pluralMessage);
      }
    }
  }
}
