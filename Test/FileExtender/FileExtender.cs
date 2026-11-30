using FileContentExtension;
using Lite.Addins;

namespace FileExtender
{
  [Extension]
  class ExtraFileContent: IExtraFileContent
  {
    public string Content {
      get { return "extended content"; }
    }

  }
}
