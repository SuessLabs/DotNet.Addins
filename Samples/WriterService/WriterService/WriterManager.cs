
using System;
using Mono.Addins;

namespace WriterService
{
  public class WriterManager
  {
    ExtensionContext _ctx;
    public event EventHandler Changed;

    public WriterManager (string[] flags)
    {
      // Create a new extension context
      _ctx = AddinManager.CreateExtensionContext ();

      // Register the flags condition in the new context
      FlagsCondition condition = new FlagsCondition (flags);
      _ctx.RegisterCondition ("HasFlag", condition);

      _ctx.AddExtensionNodeHandler ("/WriterService/Writers", delegate {
        if (Changed != null)
          Changed (this, EventArgs.Empty);
      });
    }

    public IWriter[] GetWriters ()
    {
      // Returns the IWriter objects registered in the Writers path
      return (IWriter[]) _ctx.GetExtensionObjects ("/WriterService/Writers", typeof(IWriter));
    }
  }
}

