
using System;
using System.IO;
using NUnit.Framework;
using Lite.Addins;
using SimpleApp;

namespace UnitTests
{
  [SetUpFixture]
  public class AddinTestManifest
  {
    static readonly string OutputDirectory = Path.GetDirectoryName (typeof(AddinTestManifest).Assembly.Location);
    static readonly string ManifestPath = Path.Combine (OutputDirectory, "test.addins");

    [OneTimeSetUp]
    public void InstallManifest ()
    {
      // NUnit scans .addins files for its own extensions before running this setup.
      File.Copy (Path.Combine (OutputDirectory, "test-addins.xml"), ManifestPath, true);
    }

    [OneTimeTearDown]
    public void RemoveManifest ()
    {
      File.Delete (ManifestPath);
    }
  }

  public class TestBase
  {
    public static string TempDir {
      get {
        string dir = typeof(TestBase).Assembly.Location;
        return Path.Combine (Path.GetDirectoryName (dir), "temp");
      }
    }

    [OneTimeSetUp]
    public virtual void Setup ()
    {
      AddinManager.AddinLoadError += OnLoadError;
      AddinManager.AddinLoaded += OnLoad;
      AddinManager.AddinUnloaded += OnUnload;

      if (Directory.Exists (TempDir))
        Directory.Delete (TempDir, true);
      Directory.CreateDirectory (TempDir);

      var configDir = Path.Combine(TempDir, "config");
      Directory.CreateDirectory(configDir);

      // Provide the current assembly as startup assembly, otherwise it will pick the
      // unit test runner as startup assembly

      AddinManager.AddinEngine.Initialize (GetType().Assembly, null, configDir, null, null);

      AddinManager.Registry.Update (new ConsoleProgressStatus (true));
    }

    [OneTimeTearDown]
    public virtual void Teardown ()
    {
      AddinManager.AddinLoadError -= OnLoadError;
      AddinManager.AddinLoaded -= OnLoad;
      AddinManager.AddinUnloaded -= OnUnload;
      AddinManager.Shutdown ();
    }

    void OnLoadError (object s, AddinErrorEventArgs args)
    {
      Console.WriteLine ("Add-in error (" + args.AddinId + "): " + args.Message);
      Console.WriteLine (args.Exception);
    }

    void OnLoad (object s, AddinEventArgs args)
    {
      Console.WriteLine ("Add-in loaded: " + args.AddinId);
    }

    void OnUnload (object s, AddinEventArgs args)
    {
      Console.WriteLine ("Add-in unloaded: " + args.AddinId);
    }
  }
}
