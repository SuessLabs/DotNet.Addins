[Lite.Addins](https://github.com/SuessLabs/Lite.Addins) is a hard fork of [Mono.Addins](https://github.com/mono/mono-addins), a framework for creating extensible applications, and for creating libraries which extend those applications.

[Lite.Addins](https://github.com/SuessLabs/Lite.Addins) has been redesigned for the latest .NET and still easy to use for a wide range of applications: from simple applications with small extensibility needs, to complex applications which need support for large add-in structures.  It has been deeply integrated in with the [Zero IDE](https://github.com/SuessLabs/ZeroCompiler) for the _Zero programming lanugage_.

The main features of [Lite.Addins](https://github.com/SuessLabs/Lite.Addins) are:

* Supports descriptions of add-ins using custom attributes (for simple and common extensions) or using an xml manifest (for more complex extensibility needs).
* Support for add-in hierarchies, where add-ins may depend on other add-ins.
* Lazy loading of add-ins.
* Provides an API for accessing to add-in descriptions, which will allow building development and documentation tools for handling add-ins.
* Dynamic activation / deactivation of add-ins at run time.
* Allows sharing add-in registries between applications, and defining arbitrary add-in locations.
* Allows implementing extensible libraries.
* Supports add-in localization.
* In addition to the basic add-in engine, it provides a Setup library to be used by applications which want to offer basic add-in management features to users, such as enabling/disabling add-ins, or installing add-ins from on-line repositories.

## License

New [Lite.Addins](https://github.com/SuessLabs/Lite.Addins) contributions are licensed under [Apache 2.0](LICENSE).
Code and documentation inherited from Mono.Addins retain their [upstream
MIT license](COPYING) or the terms stated in the corresponding source files.
See [third-party notices](THIRD-PARTY-NOTICES.txt) for component and package
attributions. The replacement GTK GUI icons are Apache 2.0 contributions.
Their [generation script](scripts/GenerateGtkIcons.ps1) draws them from
geometric shapes.

## Building

* Install the .NET 10 SDK
* Run `dotnet build Lite.Addins.sln`.
* Run the tests with `dotnet test Test/UnitTests/UnitTests.csproj --no-build` after building the solution
  * Also builds the add-ins used by the tests.

Both GUI projects use [GtkSharp 3](https://github.com/gtksharp/gtksharp) and require the native GTK 3 runtime when launched; (_not, [GLibSharp's](https://github.com/glibsharp/gtksharp)_).
See the [GTK installation documentation](https://www.gtk.org/docs/installations/).
The Windows Forms sample targets `net10.0-windows` and runs on Windows.

Applications that reference `Lite.Addins` directly also need
`Lite.Addins.CecilReflector` to scan add-ins.

## Documentation

Extensive documentation is available in this project's [wiki](https://github.com/SuessLabs/Lite.Addins/wiki).
