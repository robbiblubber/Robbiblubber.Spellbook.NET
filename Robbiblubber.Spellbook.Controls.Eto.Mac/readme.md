# Spellbook Controls for Eto.Forms: macOS Platform Library

macOS support for the Eto.Forms controls: self-drawn controls, native appearance,
VoiceOver accessibility, right-to-left layout and exception handling on .NET 10.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Spellbook.Controls.Eto.Mac)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Spellbook.Controls.Eto.Mac)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Mac/license.txt)

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Spellbook.Controls.Eto
dotnet add package Robbiblubber.Spellbook.Controls.Eto.Mac
```

No code is needed: the theme manager loads this library on `Eto.Platform.Mac64`.
Controls and themes are described in the
[main package](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto).


## Overview

The robbiblubber.org Spellbook Controls Library for Eto.Forms: macOS Platform
Library adds the macOS support of the Spellbook Controls Library for Eto.Forms
(`Robbiblubber.Spellbook.Controls.Eto`) on the Eto.Forms macOS platform
(`Eto.Platform.Mac64`). If the assembly is present, the theme manager loads it
on macOS; no code is needed, referencing the package is enough.

The library targets .NET 10 and runs on macOS.


## Self-drawn controls and themes

Self-drawn controls (tab strips, tree views, dock strips and the color dialog)
need this library on macOS, because the Eto handler cannot be created for them
before their widget exists.

Buttons keep their native bezel and follow the dark or light appearance that
the theme manager sets for the application. The menu bar stays native.


## Accessibility

Self-drawn controls implement NSAccessibility with roles, values, states and
actions, and tree nodes, tabs and swatches are child elements, so VoiceOver can
read and operate them. Native controls get the accessible names, descriptions
and labels that are set with `Accessibility`.


## Right-to-left layout

Eto does not mirror layouts on macOS, so the library replaces the handler of
`TableLayout` (which stack and dynamic layouts consist of) with one that
mirrors right-to-left layouts. The handler is registered when the library is
loaded, which happens when the application first uses the Spellbook controls,
for example `ThemeManager` or `ExceptionHandler.Install()`; tables created
before are not mirrored.

The handler of `TabControl` is replaced as well: a Cocoa tab view always shows
its tabs from the left, so the handler keeps the native tabs in reverse order
while the control flows from right to left. Indices in the API of the control
stay in logical order.


## Message boxes and recent files

Error and warning message boxes play the alert sound. Recent file lists get
file icons from the workspace and add files to the recent documents of the
application.


## Threads and exceptions

Eto installs no synchronization context on macOS. The library installs one on
the main thread, so code after an `await` in an event handler continues on the
main thread, as on Windows and Linux.

An exception that leaves an event handler cannot be caught on macOS: it passes
through native code, which ends the application. `ExceptionHandler` still logs
it and shows it, but only with Exit (`CanContinue` is false). Catch exceptions
in event handlers that may fail and pass them to `ExceptionHandler.Handle`,
which shows them with Continue.

```csharp
private void _ButtonOpen_Click(object? sender, EventArgs e)
{
	try
	{
		_Open(_TextFile.Text);
	}
	catch(Exception ex) { ExceptionHandler.Handle(ex, "Open file", this); }
}
```


## Related packages

| Package                                                        | Purpose                                                     |
|----------------------------------------------------------------|-------------------------------------------------------------|
| [`Robbiblubber.Spellbook`](https://www.nuget.org/packages/Robbiblubber.Spellbook) | Core: ddn, encoding, hashing, encryption, utilities |
| [`Robbiblubber.Spellbook.Backpack`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack) | Appends a payload to a carrier file |
| [`Robbiblubber.Spellbook.Windows`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Windows) | Windows support: shortcuts, file types, ini files |
| [`Robbiblubber.Spellbook.Controls`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls) | Windows Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf) | Eto platform library for Windows (WPF) |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk) | Eto platform library for Linux (GTK) |
| [`Robbiblubber.Spellbook.Controls.Eto.Mac`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac) | Eto platform library for macOS (this package) |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Mac/license.txt)
