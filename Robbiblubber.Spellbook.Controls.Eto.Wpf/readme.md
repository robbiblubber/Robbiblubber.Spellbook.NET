# Spellbook Controls for Eto.Forms: WPF Platform Library

Windows support for the Eto.Forms controls: native theming, dark title bars, UI
Automation accessibility and exception handling on .NET 10.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Spellbook.Controls.Eto.Wpf)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Spellbook.Controls.Eto.Wpf)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Wpf/license.txt)

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Spellbook.Controls.Eto
dotnet add package Robbiblubber.Spellbook.Controls.Eto.Wpf
```

No code is needed: the theme manager loads this library on `Eto.Platform.Wpf`.
Controls and themes are described in the
[main package](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto).


## Overview

The robbiblubber.org Spellbook Controls Library for Eto.Forms: WPF Platform
Library adds the Windows support of the Spellbook Controls Library for
Eto.Forms (`Robbiblubber.Spellbook.Controls.Eto`) on the Eto.Forms WPF platform
(`Eto.Platform.Wpf`). If the assembly is present, the theme manager loads it on
WPF; no code is needed, referencing the package is enough.

The library targets .NET 10 on Windows.


## Themes

The theme adapters of the library theme the native WPF controls directly:
windows, text boxes, text areas, list boxes, splitters, the grid lines, column
headers and selection colors of grids, and the menu bar and context menus. Like
the Windows Forms library, windows get a dark title bar in dark themes, and on
Windows 11 custom themes also color the title bar.


## Exceptions and message boxes

The library lets the application continue after an exception on the user
interface thread (`ExceptionHandler`), which Eto.Forms alone does not allow,
and plays the system sounds of message boxes.


## Recent files

Recent file lists show the shell icons of the file types and can add files to
the recent documents and the jump list of Windows; their context menu opens
over the open menu.


## Accessibility and right-to-left layout

Self-drawn controls get UI Automation peers with control types and patterns
(invoke, toggle, expand and collapse, selection, value), and tree nodes and
tabs are automation children, so Narrator and other screen readers can read and
operate them. Native controls get the accessible names, descriptions and labels
that are set with `Accessibility`.

Right-to-left layout uses the `FlowDirection` of WPF; self-drawn controls keep
a left-to-right canvas and mirror their drawing themselves.


## Related packages

| Package                                                        | Purpose                                                     |
|----------------------------------------------------------------|-------------------------------------------------------------|
| [`Robbiblubber.Spellbook`](https://www.nuget.org/packages/Robbiblubber.Spellbook) | Core: ddn, encoding, hashing, encryption, utilities |
| [`Robbiblubber.Spellbook.Backpack`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack) | Appends a payload to a carrier file |
| [`Robbiblubber.Spellbook.Windows`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Windows) | Windows support: shortcuts, file types, ini files |
| [`Robbiblubber.Spellbook.Controls`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls) | Windows Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf) | Eto platform library for Windows (WPF) (this package) |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk) | Eto platform library for Linux (GTK) |
| [`Robbiblubber.Spellbook.Controls.Eto.Mac`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac) | Eto platform library for macOS |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Wpf/license.txt)
