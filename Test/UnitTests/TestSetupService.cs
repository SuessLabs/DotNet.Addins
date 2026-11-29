//
// TestSetupService.cs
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
using System.Linq;
using NUnit.Framework;
using Mono.Addins.Setup;
using Mono.Addins;
using System.IO;
using System.Globalization;

namespace UnitTests
{
  [TestFixture]
  public class TestSetupService: TestBase
  {
    SetupService _setup;
    string _addinsDir;
    string _repoDir;
    string _repoExtrasDir;
    string _baseDir;
    ConsoleProgressStatus _monitor;
    bool _repoBuilt;
    string _repoUrl;
    string _repoBaseUrl;

    [SetUp]
    public void TestSetup ()
    {
      _setup = new SetupService ();
      _baseDir = Path.GetDirectoryName (new Uri (typeof(TestBase).Assembly.CodeBase).LocalPath);
      _addinsDir = new DirectoryInfo (_baseDir).Parent.Parent.Parent.Parent.FullName;
      _addinsDir = Path.Combine (_addinsDir, "lib");

      _repoDir = Path.Combine (TempDir, "repo");
      _repoExtrasDir = Path.Combine (_repoDir,"extras");
      _monitor = new ConsoleProgressStatus (true);

      _repoBaseUrl = new Uri (_repoDir).ToString ();
      _repoUrl = new Uri (Path.Combine (_repoDir, "main.mrep")).ToString ();
    }

    [Test]
    public void AddinPackageCreation ()
    {
      _repoBuilt = false;
      if (Directory.Exists (_repoDir))
        Directory.Delete (_repoDir, true);
      Directory.CreateDirectory (_repoDir);
      Directory.CreateDirectory (_repoExtrasDir);

      string asm = Path.Combine (_baseDir, "SimpleApp.addin.xml");
      string[] p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      asm = Path.Combine (_addinsDir, "HelloWorldExtension.dll");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      asm = Path.Combine (_addinsDir, "CommandExtension.addin.xml");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      asm = Path.Combine (_addinsDir, "SystemInfoExtension.addin.xml");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      asm = Path.Combine (_addinsDir, "MultiAssemblyAddin.dll");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      string extras = Path.Combine (_addinsDir, "extras");
      asm = Path.Combine (extras, "ExtraExtender.addin.xml");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));

      asm = Path.Combine (extras, "FileContentExtension.addin.xml");
      p = _setup.BuildPackage (_monitor, _repoDir, asm);
      Assert.IsTrue (File.Exists (p[0]));
    }

    public void InitRepository ()
    {
      if (_repoBuilt)
        return;

      if (Directory.Exists (_repoDir))
        Directory.Delete (_repoDir, true);
      Directory.CreateDirectory (_repoDir);
      Directory.CreateDirectory (_repoExtrasDir);

      string asm = Path.Combine (_baseDir, "SimpleApp.addin.xml");
      _setup.BuildPackage (_monitor, _repoDir, asm);

      asm = Path.Combine (_addinsDir, "HelloWorldExtension.dll");
      _setup.BuildPackage (_monitor, _repoDir, asm);

      asm = Path.Combine (_addinsDir, "CommandExtension.addin.xml");
      _setup.BuildPackage (_monitor, _repoDir, asm);

      asm = Path.Combine (_addinsDir, "SystemInfoExtension.addin.xml");
      _setup.BuildPackage (_monitor, _repoDir, asm);

      asm = Path.Combine (_addinsDir, "MultiAssemblyAddin.dll");
      _setup.BuildPackage (_monitor, _repoDir, asm);

      string extras = Path.Combine (_addinsDir, "extras");
      asm = Path.Combine (extras, "ExtraExtender.addin.xml");
      _setup.BuildPackage (_monitor, _repoExtrasDir, asm);

      asm = Path.Combine (extras, "FileContentExtension.addin.xml");
      _setup.BuildPackage (_monitor, _repoExtrasDir, asm);

      _repoBuilt = true;
    }

    [Test]
    public void BuildRepository ()
    {
      InitRepository ();
      _setup.BuildRepository (_monitor, _repoDir);

      Assert.IsTrue (File.Exists (Path.Combine (_repoDir, "main.mrep")));
      Assert.IsTrue (File.Exists (Path.Combine (_repoDir, "root.mrep")));
      Assert.IsTrue (File.Exists (Path.Combine (_repoExtrasDir, "main.mrep")));
    }

    [Test]
    public void ManageRepository ()
    {
      // Register without .mrep reference
      var ar = _setup.Repositories.RegisterRepository (_monitor, _repoBaseUrl, false);
      Assert.IsTrue (ar.Enabled);
      Assert.AreEqual (_repoUrl, ar.Url);
      Assert.IsTrue (_setup.Repositories.ContainsRepository (_repoUrl));

      _setup.Repositories.RemoveRepository (_repoUrl);
      Assert.IsFalse (_setup.Repositories.ContainsRepository (_repoUrl));

      // Register with .mrep reference
      ar = _setup.Repositories.RegisterRepository (_monitor, _repoUrl, false);
      Assert.IsTrue (ar.Enabled);
      Assert.AreEqual (_repoUrl, ar.Url);
      Assert.IsTrue (_setup.Repositories.ContainsRepository (_repoUrl));

      var reps = _setup.Repositories.GetRepositories ();
      Assert.AreEqual (1, reps.Length);
      Assert.IsTrue (reps[0].Enabled);
      Assert.AreEqual (_repoUrl, reps[0].Url);

      _setup.Repositories.RemoveRepository (_repoUrl);
      Assert.IsFalse (_setup.Repositories.ContainsRepository (_repoUrl));
    }

    [Test]
    public void QueryRepository ()
    {
      InitRepository ();
      _setup.BuildRepository (_monitor, _repoDir);
      _setup.Repositories.RegisterRepository (_monitor, _repoUrl, true);

      var addins = _setup.Repositories.GetAvailableAddins ();
      Assert.AreEqual (7, addins.Length);

      var oldc = System.Threading.Thread.CurrentThread.CurrentCulture;
      System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ca-ES");

//      CheckAddin (addins, "", "", "0.0.0.0", "", "", "", "", "", "");
      CheckAddin (addins, "SimpleApp.CommandExtension,0.1.0", "SimpleApp", "0.1.0", "", "CommandExtension", "SimpleApp/Extensions", "Lluis Sanchez", "GPL", "CommandExtension");
      CheckAddin (addins, "SimpleApp.Core,0.1.0", "SimpleApp", "0.1.0", "", "Una aplicació simple", "SimpleApp", "Lluis Sanchez", "GPL", "SimpleApp description");
      CheckProperties (addins, "SimpleApp.Core,0.1.0", "Prop1", "Val1Cat", "Prop2", "Val2Cat");
      CheckAddin (addins, "SimpleApp.HelloWorldExtension,0.1.0", "SimpleApp", "0.1.0", "", "SimpleApp.HelloWorldExtension", "", "", "", "");
      CheckAddin (addins, "SimpleApp.SystemInfoExtension,0.1.0", "SimpleApp", "0.1.0", "", "SystemInfoExtension", "SimpleApp/Extensions", "Lluis Sanchez", "GPL", "SystemInfoExtension");
      CheckAddin (addins, "SimpleApp.ExtraExtender,0.1.0", "SimpleApp", "0.1.0", "", "SimpleApp.ExtraExtender", "", "", "", "");
      CheckAddin (addins, "SimpleApp.FileContentExtension,0.1.0", "SimpleApp", "0.1.0", "", "FileContentExtension", "SimpleApp/Extensions", "Lluis Sanchez", "GPL", "FileContentExtension");

      System.Threading.Thread.CurrentThread.CurrentCulture = oldc;
      _setup.Repositories.RemoveRepository (_repoUrl);
    }

    void CheckAddin (IAddinRepositoryEntry[] areps, string id, string ns, string version, string compat, string name, string category, string author, string copyright, string desc)
    {
      IAddinRepositoryEntry arep = areps.FirstOrDefault (a => a.Addin.Id == id);
      Assert.IsNotNull (arep, "Add-in " + id + " not found");
      Assert.AreEqual (id, arep.Addin.Id);
      Assert.AreEqual (ns, arep.Addin.Namespace);
      Assert.AreEqual (version, arep.Addin.Version);
      Assert.AreEqual (compat, arep.Addin.BaseVersion);
      Assert.AreEqual (name, arep.Addin.Name);
      Assert.AreEqual (category, arep.Addin.Category);
      Assert.AreEqual (author, arep.Addin.Author);
      Assert.AreEqual (copyright, arep.Addin.Copyright);
      Assert.AreEqual (desc, arep.Addin.Description);
    }

    void CheckProperties (IAddinRepositoryEntry[] areps, string id, params string[] props)
    {
      IAddinRepositoryEntry arep = areps.FirstOrDefault (a => a.Addin.Id == id);
      for (int n=0; n<props.Length; n+=2)
        Assert.AreEqual (props[n+1], arep.Addin.Properties.GetPropertyValue (props[n]));
    }

    [Test]
    public void GetSupportFile ()
    {
      InitRepository ();
      _setup.BuildRepository (_monitor, _repoDir);
      _setup.Repositories.RegisterRepository (_monitor, _repoUrl, true);

      IAddinRepositoryEntry arep = _setup.Repositories.GetAvailableAddin ("SimpleApp.Core", "0.1.0")[0];
      IAsyncResult res = arep.BeginDownloadSupportFile (arep.Addin.Properties.GetPropertyValue ("Prop3"), null, null);
      Stream s = arep.EndDownloadSupportFile (res);
      StreamReader sr = new StreamReader (s);
      Assert.AreEqual ("Some support file", sr.ReadToEnd ());
      sr.Close ();

      _setup.Repositories.RemoveRepository (_repoUrl);
    }

    [Test]
    public void UpgradeCoreAddin ()
    {
      InitRepository ();
      CreateTestPackage ("10.3");
      CreateTestPackage ("10.4");

      ExtensionNodeList list = AddinManager.GetExtensionNodes ("/SimpleApp/InstallUninstallTest");
      Assert.AreEqual (1, list.Count);
      Assert.AreEqual ("10.2", ((ItemSetNode)list[0]).Label);

      Addin adn = AddinManager.Registry.GetAddin ("SimpleApp.AddRemoveTest,10.2");
      Assert.IsTrue (adn.Enabled);
      Assert.IsFalse (adn.Description.CanUninstall); // Core add-in can't be uninstalled

      _setup.Repositories.RegisterRepository (_monitor, _repoUrl, true);

      var pkg = _setup.Repositories.GetAvailableAddinUpdates ("SimpleApp.AddRemoveTest", RepositorySearchFlags.LatestVersionsOnly).FirstOrDefault ();
      Assert.IsNotNull (pkg);
      Assert.AreEqual ("SimpleApp.AddRemoveTest,10.4", pkg.Addin.Id);

      // Install the add-in

      _setup.Install (new ConsoleProgressStatus (true), pkg);

      adn = AddinManager.Registry.GetAddin ("SimpleApp.AddRemoveTest,10.2");
      Assert.IsFalse (adn.Enabled);

      list = AddinManager.GetExtensionNodes ("/SimpleApp/InstallUninstallTest");
      Assert.AreEqual (1, list.Count);
      Assert.AreEqual ("10.4", ((ItemSetNode)list[0]).Label);

      adn = AddinManager.Registry.GetAddin ("SimpleApp.AddRemoveTest");
      Assert.IsTrue (adn.Enabled);
      Assert.IsTrue (adn.Description.CanUninstall);

      // Uninstall the add-in

      _setup.Uninstall (new ConsoleProgressStatus (true), "SimpleApp.AddRemoveTest,10.4");

      list = AddinManager.GetExtensionNodes ("/SimpleApp/InstallUninstallTest");
      Assert.AreEqual (0, list.Count);

      adn = AddinManager.Registry.GetAddin ("SimpleApp.AddRemoveTest");
      Assert.IsFalse (adn.Enabled);

      adn.Enabled = true;

      list = AddinManager.GetExtensionNodes ("/SimpleApp/InstallUninstallTest");
      Assert.AreEqual (1, list.Count);
      Assert.AreEqual ("10.2", ((ItemSetNode)list[0]).Label);
    }

    void CreateTestPackage (string newVersion)
    {
      string file = AddinManager.CurrentAddin.GetFilePath (Path.Combine ("SampleAddins","AddRemoveTest1.addin.xml"));
      string txt = File.ReadAllText (file);
      txt = txt.Replace ("10.1", newVersion);

      string tmpFile = Path.Combine (TempDir, "AddRemoveTest_" + newVersion + ".addin.xml");
      File.WriteAllText (tmpFile, txt);

      _setup.BuildPackage (_monitor, _repoDir, tmpFile);
      _setup.BuildRepository (_monitor, _repoDir);
    }
  }
}

