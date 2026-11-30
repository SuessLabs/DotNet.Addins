using System;
using System.IO;
using System.Diagnostics;
using System.Xml.Linq;
using Lite.Addins;
using TextEditor.CompilerService;

[assembly:Addin]
[assembly:AddinDependency ("TextEditor.CompilerService", "1.0")]

namespace TextEditor.CompilerService.CSharp
{
  [Extension]
  public class CSharpCompiler: ICompiler
  {
    public bool CanCompile (string file)
    {
      return Path.GetExtension (file) == ".cs";
    }

    public string Compile (string file, string outFile)
    {
      string outputPath = Path.GetFullPath (outFile);
      string assemblyName = Path.GetFileNameWithoutExtension (outputPath);
      var work = Directory.CreateTempSubdirectory ("mono-addins-compiler-");
      try {
        string source = Path.Combine (work.FullName, "Program.cs");
        File.Copy (file, source);
        var project = new XElement ("Project", new XAttribute ("Sdk", "Microsoft.NET.Sdk"),
          new XElement ("PropertyGroup",
            new XElement ("TargetFramework", "net10.0"),
            new XElement ("OutputType", "Exe"),
            new XElement ("UseAppHost", "false"),
            new XElement ("AssemblyName", assemblyName)));
        string projectFile = Path.Combine (work.FullName, "CompilerSample.csproj");
        project.Save (projectFile);

        string outputDirectory = Path.Combine (work.FullName, "output");
        var startInfo = new ProcessStartInfo ("dotnet") {
          WorkingDirectory = work.FullName,
          UseShellExecute = false,
          CreateNoWindow = true,
          RedirectStandardOutput = true,
          RedirectStandardError = true,
        };
        foreach (string argument in new [] { "build", projectFile, "--output", outputDirectory, "--nologo" })
          startInfo.ArgumentList.Add (argument);

        using var compiler = Process.Start (startInfo);
        var output = compiler.StandardOutput.ReadToEndAsync ();
        var errors = compiler.StandardError.ReadToEndAsync ();
        compiler.WaitForExit ();
        if (compiler.ExitCode == 0) {
          File.Copy (Path.Combine (outputDirectory, assemblyName + ".dll"), outputPath, true);
          foreach (string extension in new [] { ".deps.json", ".runtimeconfig.json" }) {
            string name = assemblyName + extension;
            File.Copy (Path.Combine (outputDirectory, name), Path.Combine (Path.GetDirectoryName (outputPath), name), true);
          }
        }
        return (output.GetAwaiter ().GetResult () + errors.GetAwaiter ().GetResult ()).Replace (source, file);
      } finally {
        work.Delete (true);
      }
    }
  }
}
