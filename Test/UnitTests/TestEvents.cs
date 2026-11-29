
using System;
using System.Collections;
using NUnit.Framework;
using Mono.Addins;
using SimpleApp;

namespace UnitTests
{
  [TestFixture()]
  public class TestEvents: TestBase
  {
    int _notifyCount;
    int _addCount;
    int _removeCount;
    int _eventCount;

    Counter[] _counters = new Counter [3];

    class Counter
    {
      public int notifyCount;
      public int addCount;
      public int removeCount;
      public int eventCount;

      public void Reset ()
      {
        notifyCount = 0;
        addCount = 0;
        removeCount = 0;
        eventCount = 0;
      }

      public void Check (string test, int notifyCount, int addCount, int removeCount, int eventCount)
      {
        Assert.AreEqual (notifyCount, this.notifyCount, test + " (notifyCount)");
        Assert.AreEqual (addCount, this.addCount, test + " (addCount)");
        Assert.AreEqual (removeCount, this.removeCount, test + " (removeCount)");
        Assert.AreEqual (eventCount, this.eventCount, test + " (eventCount)");
        Reset ();
      }

      public void Update (ExtensionNodeEventArgs args)
      {
        notifyCount++;
        if (args.Change == ExtensionChange.Add)
          addCount++;
        else
          removeCount++;
      }

      public void Update (ExtensionEventArgs args)
      {
        eventCount++;
      }
    }

    string _errorTag;

    [Test()]
    public void TestLoadEvents()
    {
      _errorTag = "";
      _notifyCount = _addCount = _removeCount = _eventCount = 0;

      Assert.AreEqual (4, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 1");

      AddinManager.Registry.DisableAddin ("SimpleApp.HelloWorldExtension,0.1.0");
      AddinManager.Registry.DisableAddin ("SimpleApp.FileContentExtension,0.1.0");

      Assert.AreEqual (2, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 2");

      string[] addinExtensions = new string[] {
        "/SimpleApp/Writers",
        "/SimpleApp/ConditionedWriters",
        "/SimpleApp.Core/TypeExtensions/SimpleApp.ISampleExtender",
        "/SimpleApp.Core/TypeExtensions/SimpleApp.IWriterWithMetadata",
        "/SimpleApp/NodesWithAttribute",
        "/SimpleApp/DataExtensionWithAttribute",
      };

      InitChangedExtensionEvent (addinExtensions);

      AddinManager.ExtensionChanged += OnExtensionChangedHandler;
      AddinManager.AddExtensionNodeHandler ("/SimpleApp/Writers", OnExtensionChange);

      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (2, _notifyCount, "notifyCount 1");
      Assert.AreEqual (2, _addCount, "addCount 1");
      Assert.AreEqual (0, _removeCount, "removeCount 1");
      Assert.AreEqual (0, _eventCount, "eventCount 1");

      _notifyCount = _addCount = _removeCount = _eventCount = 0;
      AddinManager.Registry.EnableAddin ("SimpleApp.HelloWorldExtension,0.1.0");

      Assert.AreEqual (3, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 3");

      CheckChangedExtensionEvent ("events check 3");
      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (1, _notifyCount, "notifyCount 2");
      Assert.AreEqual (1, _addCount, "addCount 2");
      Assert.AreEqual (0, _removeCount, "removeCount 2");
      Assert.AreEqual (addinExtensions.Length, _eventCount, "eventCount 2"); // 1 for each extension of HelloWorldExtension, not only /SimpleApp/Writers

      // Now unregister

      _notifyCount = _addCount = _removeCount = _eventCount = 0;
      AddinManager.ExtensionChanged -= OnExtensionChangedHandler;
      AddinManager.RemoveExtensionNodeHandler ("/SimpleApp/Writers", OnExtensionChange);

      AddinManager.Registry.EnableAddin ("SimpleApp.FileContentExtension,0.1.0");

      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (0, _notifyCount, "notifyCount 3");
      Assert.AreEqual (0, _addCount, "addCount 3");
      Assert.AreEqual (0, _removeCount, "removeCount 3");
      Assert.AreEqual (0, _eventCount, "eventCount 3");

      Assert.AreEqual (4, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 4");
    }

    void OnExtensionChange (object s, ExtensionNodeEventArgs args)
    {
      _notifyCount++;

      TypeExtensionNode nod = args.ExtensionNode as TypeExtensionNode;
      if (nod == null)
        _errorTag += "t1 ";

      if (args.Change == ExtensionChange.Add) {
        _addCount++;

        IWriter w = ((TypeExtensionNode)args.ExtensionNode).CreateInstance () as IWriter;
        if (w == null)
          _errorTag += "t2 ";
      }
      if (args.Change == ExtensionChange.Remove) {
        _removeCount++;
      }
    }

    ArrayList _expectedPathsEvent = new ArrayList ();
    void OnExtensionChangedHandler (object s, ExtensionEventArgs args)
    {
      _eventCount++;
      if (_expectedPathsEvent.Contains (args.Path))
        _expectedPathsEvent.Remove (args.Path);
      else
        _errorTag += "t4 (" + args.Path + ") ";
    }

    void InitChangedExtensionEvent (params string[] expectedPaths)
    {
      _expectedPathsEvent.Clear ();
      _expectedPathsEvent.AddRange (expectedPaths);
    }

    void CheckChangedExtensionEvent (string tag)
    {
      Assert.IsTrue (_expectedPathsEvent.Count == 0, tag + ": Event not fired for paths: " + string.Join (", ", (string[])_expectedPathsEvent.ToArray (typeof(string))));
    }


    [Test()]
    public void TestUnloadEvents()
    {
      _errorTag = "";
      _notifyCount = _addCount = _removeCount = _eventCount = 0;

      // All addins are enabled

      Assert.AreEqual (4, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 1");
      AddinManager.GetExtensionNodes ("/SimpleApp/ItemTree");

      string[] addinExtensions = new string[] {
        "/SimpleApp/Writers",
        "/SimpleApp/ConditionedWriters",
        "/SimpleApp.Core/TypeExtensions/SimpleApp.ISampleExtender",
        "/SimpleApp.Core/TypeExtensions/SimpleApp.IWriterWithMetadata",
        "/SimpleApp/NodesWithAttribute",
        "/SimpleApp/DataExtensionWithAttribute"
      };

      InitChangedExtensionEvent (addinExtensions);

      AddinManager.ExtensionChanged += OnExtensionChangedHandler;
      AddinManager.AddExtensionNodeHandler ("/SimpleApp/Writers", OnExtensionChange);

      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (4, _notifyCount, "notifyCount 1");
      Assert.AreEqual (4, _addCount, "addCount 1");
      Assert.AreEqual (0, _removeCount, "removeCount 1");
      Assert.AreEqual (0, _eventCount, "eventCount 1");

      _notifyCount = _addCount = _removeCount = _eventCount = 0;
      AddinManager.Registry.DisableAddin ("SimpleApp.HelloWorldExtension,0.1.0");

      Assert.AreEqual (3, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 2");

      CheckChangedExtensionEvent ("events check 2");
      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (1, _notifyCount, "notifyCount 2");
      Assert.AreEqual (0, _addCount, "addCount 2");
      Assert.AreEqual (1, _removeCount, "removeCount 2");
      Assert.AreEqual (addinExtensions.Length, _eventCount, "eventCount 2"); // 1 for each extension of HelloWorldExtension, not only /SimpleApp/Writers

      InitChangedExtensionEvent ("/SimpleApp/Writers",
                                 "/SimpleApp.Core/TypeExtensions/SimpleApp.ISampleExtender",
                                 "/SimpleApp/NodeWithChildren",
                                 "/SystemInformation/Modules",
                                 "/SimpleApp/DefaultInsertAfter",
                                 "/SimpleApp/DefaultInsertBefore",
                     "/SimpleApp/ItemTree");
      _notifyCount = _addCount = _removeCount = _eventCount = 0;
      AddinManager.Registry.DisableAddin ("SimpleApp.FileContentExtension,0.1.0");

      Assert.AreEqual (2, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 3");

      CheckChangedExtensionEvent ("events check 3");
      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (1, _notifyCount, "notifyCount 3");
      Assert.AreEqual (0, _addCount, "addCount 3");
      Assert.AreEqual (1, _removeCount, "removeCount 3");
      Assert.AreEqual (7, _eventCount, "eventCount 3");

      // Now unregister

      AddinManager.ExtensionChanged -= OnExtensionChangedHandler;
      AddinManager.RemoveExtensionNodeHandler ("/SimpleApp/Writers", OnExtensionChange);

      _notifyCount = _addCount = _removeCount = _eventCount = 0;
      AddinManager.Registry.DisableAddin ("SimpleApp.CommandExtension,0.1.0");

      Assert.AreEqual (0, AddinManager.GetExtensionNodes ("/SimpleApp/Writers").Count, "count 4");

      Assert.IsTrue (_errorTag == "", _errorTag);
      Assert.AreEqual (0, _notifyCount, "notifyCount 4");
      Assert.AreEqual (0, _addCount, "addCount 4");
      Assert.AreEqual (0, _removeCount, "removeCount 4");
      Assert.AreEqual (0, _eventCount, "eventCount 4");
    }

    [Test]
    public void TestExtensionContextEvents ()
    {
      AddinManager.Registry.EnableAddin ("SimpleApp.SystemInfoExtension,0.1.0");

      _counters [0] = new Counter ();
      _counters [1] = new Counter ();
      _counters [2] = new Counter ();

      GlobalInfoCondition.Value = "";

      ExtensionContext c1 = AddinManager.CreateExtensionContext ();
      ExtensionContext c2 = AddinManager.CreateExtensionContext ();

      ParameterInfoCondition pinfo1 = new ParameterInfoCondition ();
      ParameterInfoCondition pinfo2 = new ParameterInfoCondition ();

      pinfo1.Value = "";
      pinfo2.Value = "";

      c1.RegisterCondition ("InputParameter", pinfo1);
      c2.RegisterCondition ("InputParameter", pinfo2);

      // Test registering

      c1.GetExtensionNode ("/SimpleApp/ExtraWriters").ExtensionNodeChanged += NodeListener_1;
      c2.AddExtensionNodeHandler ("/SimpleApp/ExtraWriters", NodeListener_2);
      AddinManager.AddExtensionNodeHandler ("/SimpleApp/Writers2", NodeListener_g);

      _counters[0].Check ("t1.0", 2, 2, 0, 0);
      _counters[1].Check ("t1.1", 2, 2, 0, 0);
      _counters[2].Check ("t1.2", 2, 2, 0, 0);

      c1.AddExtensionNodeHandler ("/SimpleApp/Writers2", NodeListener_1);
      c2.AddExtensionNodeHandler ("/SimpleApp/Writers2", NodeListener_2);

      _counters[1].Check ("t2.1", 2, 2, 0, 0);
      _counters[2].Check ("t2.2", 2, 2, 0, 0);

      c1.ExtensionChanged += ExtensionListener_1;
      c2.ExtensionChanged += ExtensionListener_2;
      AddinManager.ExtensionChanged += ExtensionListener_g;

      _counters[0].Check ("t3.0", 0, 0, 0, 0);
      _counters[1].Check ("t3.1", 0, 0, 0, 0);
      _counters[2].Check ("t3.2", 0, 0, 0, 0);

      CheckWriters ("t4.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t4.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t4.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t4.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");
      CheckWriters ("t4.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");

      // Test change global var

      GlobalInfoCondition.Value = "yes2";

      _counters[0].Check ("t5.0", 2, 2, 0, 1);
      _counters[1].Check ("t5.1", 2, 2, 0, 1);
      _counters[2].Check ("t5.2", 2, 2, 0, 1);

      CheckWriters ("t6.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2", "cmd:cw1", "cmd:cw2");
      CheckWriters ("t6.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2", "cmd:cw1", "cmd:cw2");
      CheckWriters ("t6.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2", "cmd:cw1", "cmd:cw2");
      CheckWriters ("t6.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");
      CheckWriters ("t6.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");

      // Test change global var

      GlobalInfoCondition.Value = "no";

      _counters[0].Check ("t7.0", 2, 0, 2, 1);
      _counters[1].Check ("t7.1", 5, 3, 2, 2);
      _counters[2].Check ("t7.2", 5, 3, 2, 2);

      CheckWriters ("t7.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t7.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t7.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t7.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:cn1", "cmd:cn2", "cmd:cn3");
      CheckWriters ("t7.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:cn1", "cmd:cn2", "cmd:cn3");

      // Test reset global var

      GlobalInfoCondition.Value = "";

      _counters[0].Check ("t8.0", 0, 0, 0, 0);
      _counters[1].Check ("t8.1", 3, 0, 3, 1);
      _counters[2].Check ("t8.2", 3, 0, 3, 1);

      CheckWriters ("t8.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t8.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t8.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t8.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");
      CheckWriters ("t8.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");

      // Test local var

      pinfo1.Value = "simple";

      _counters[0].Check ("t9.0", 0, 0, 0, 0);
      _counters[1].Check ("t9.1", 2, 2, 0, 1);
      _counters[2].Check ("t9.2", 0, 0, 0, 0);

      CheckWriters ("t9.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t9.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t9.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t9.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:sim1", "cmd:sim2");
      CheckWriters ("t9.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");

      // Test local var

      pinfo2.Value = "simple";

      _counters[0].Check ("t10.0", 0, 0, 0, 0);
      _counters[1].Check ("t10.1", 0, 0, 0, 0);
      _counters[2].Check ("t10.2", 2, 2, 0, 1);

      CheckWriters ("t10.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:sim1", "cmd:sim2");
      CheckWriters ("t10.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:sim1", "cmd:sim2");

      // Test unset local var

      pinfo2.Value = "";

      _counters[0].Check ("t10.0", 0, 0, 0, 0);
      _counters[1].Check ("t10.1", 0, 0, 0, 0);
      _counters[2].Check ("t10.2", 2, 0, 2, 1);

      CheckWriters ("t10.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t10.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:sim1", "cmd:sim2");
      CheckWriters ("t10.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2");

      // Combined global/local var change

      GlobalInfoCondition.Value = "yes1";
      pinfo2.Value = "x1";

      _counters[0].Check ("t11.0", 0, 0, 0, 0);
      _counters[1].Check ("t11.1", 0, 0, 0, 0);
      _counters[2].Check ("t11.2", 2, 2, 0, 1);

      CheckWriters ("t11.1", null, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t11.2", c1, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t11.3", c2, "/SimpleApp/Writers2", "cmd:w1", "cmd:w2");
      CheckWriters ("t11.4", c1, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:sim1", "cmd:sim2");
      CheckWriters ("t11.5", c2, "/SimpleApp/ExtraWriters", "cmd:ca1", "cmd:ca2", "cmd:c3 x1 and yes1", "cmd:c4 x1 and yes1");

      GlobalInfoCondition.Value = "";
    }

    void CheckWriters (string test, ExtensionContext ctx, string path, params string[] values)
    {
      IWriter[] nodes;
      if (ctx != null)
        nodes = (IWriter[]) ctx.GetExtensionObjects (path, typeof(IWriter));
      else
        nodes = (IWriter[]) AddinManager.GetExtensionObjects (path, typeof(IWriter));

      Assert.AreEqual (nodes.Length, values.Length, test + " (count)");
      for (int n=0; n<values.Length; n++) {
        Assert.AreEqual (values[n], nodes[n].Write(), test + " (result #" + n + ")");
      }
    }

    void NodeListener_1 (object s, ExtensionNodeEventArgs args)
    {
      _counters[1].Update (args);
    }

    void NodeListener_2 (object s, ExtensionNodeEventArgs args)
    {
      _counters[2].Update (args);
    }

    void NodeListener_g (object s, ExtensionNodeEventArgs args)
    {
      _counters[0].Update (args);
    }

    void ExtensionListener_1 (object s, ExtensionEventArgs args)
    {
      _counters[1].Update (args);
    }

    void ExtensionListener_2 (object s, ExtensionEventArgs args)
    {
      _counters[2].Update (args);
    }

    void ExtensionListener_g (object s, ExtensionEventArgs args)
    {
      _counters[0].Update (args);
    }

    [Test()]
    public void TestUnloadedNode()
    {
      try
      {
                AddinManager.AddinLoadError += AddinManager_AddinLoadError;
        Assert.AreEqual(4, AddinManager.GetExtensionNodes("/SimpleApp/Writers").Count, "count 1");
        AddinManager.AddExtensionNodeHandler("/SimpleApp/Writers", OnExtensionChange2);
        AddinManager.Registry.DisableAddin("SimpleApp.FileContentExtension,0.1.0");
        Assert.AreEqual(3, AddinManager.GetExtensionNodes("/SimpleApp/Writers").Count, "count 2");
      }
      finally
      {
        AddinManager.RemoveExtensionNodeHandler("/SimpleApp/Writers", OnExtensionChange2);
        AddinManager.AddinLoadError -= AddinManager_AddinLoadError;
        AddinManager.Registry.EnableAddin("SimpleApp.FileContentExtension,0.1.0");
      }
    }

        private void AddinManager_AddinLoadError (object sender, AddinErrorEventArgs args)
        {
      throw new Exception(args.Message);
        }

        void OnExtensionChange2(object s, ExtensionNodeEventArgs args)
    {
      if (args.Change == ExtensionChange.Add)
      {
        args.ExtensionNode.ExtensionNodeChanged += ExtensionNode_ExtensionNodeChanged;
      }
      else
      {
        args.ExtensionNode.ExtensionNodeChanged -= ExtensionNode_ExtensionNodeChanged;
      }
    }

        private void ExtensionNode_ExtensionNodeChanged (object sender, ExtensionNodeEventArgs args)
        {
        }

    [Test]
    public void TestSubscriptionWithinHandler()
    {
      _nestedEventSubscriptionSet = false;
      _nestedEventSubscriptionHandled = false;
      try
      {
        AddinManager.AddExtensionNodeHandler("/SimpleApp/Writers", OnExtensionChange3);
      }
      finally
      {
        AddinManager.RemoveExtensionNodeHandler("/SimpleApp/Writers", OnExtensionChange3);
        AddinManager.RemoveExtensionNodeHandler("/SystemInformation/Modules", OnExtensionChange4);
      }
    }

    bool _nestedEventSubscriptionSet;
    bool _nestedEventSubscriptionHandled;

    void OnExtensionChange3(object s, ExtensionNodeEventArgs args)
    {
      if (args.Change == ExtensionChange.Add)
      {
        if (!_nestedEventSubscriptionSet)
        {
          _nestedEventSubscriptionSet = true;

          // The OnExtensionChange4 handler should be invoked immediately for existing nodes.
          AddinManager.AddExtensionNodeHandler("/SystemInformation/Modules", OnExtensionChange4);
          Assert.IsTrue(_nestedEventSubscriptionHandled);
        }
      }
    }

    void OnExtensionChange4(object s, ExtensionNodeEventArgs args)
    {
      _nestedEventSubscriptionHandled = true;
    }

    int _conditionedWriterCount = 0;

    [Test]
    public void TestSubscriptionWithinHandler2()
    {
      try
      {
        AddinManager.GetExtensionNodes("/SimpleApp/ConditionedWriters");
        _nestedEventSubscriptionSet = false;
        GlobalInfoCondition.Value = "";

        AddinManager.ExtensionChanged += ExtensionChanged6;

        AddinManager.Registry.DisableAddin("SimpleApp.FileContentExtension,0.1.0");

        Assert.AreEqual(1, _conditionedWriterCount);
      }
      finally
      {
        AddinManager.Registry.EnableAddin("SimpleApp.FileContentExtension,0.1.0");
      }
    }

        private void ExtensionChanged6 (object sender, ExtensionEventArgs args)
        {
      if (_nestedEventSubscriptionSet)
        return;

      _nestedEventSubscriptionSet = true;

      GlobalInfoCondition.Value = "foo";

      _nestedEventSubscriptionSet = true;
      AddinManager.AddExtensionNodeHandler("/SimpleApp/ConditionedWriters", OnConditionedWritersChanged);
      Assert.AreEqual(1, _conditionedWriterCount);
    }

    void OnConditionedWritersChanged(object s, ExtensionNodeEventArgs args)
    {
      if (args.Change == ExtensionChange.Add)
        _conditionedWriterCount++;
      else
        _conditionedWriterCount--;
    }
  }
}
