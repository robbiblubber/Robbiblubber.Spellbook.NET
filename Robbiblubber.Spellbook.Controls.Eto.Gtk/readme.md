# Spellbook Controls for Eto.Forms: GTK Platform Library

Linux support (GTK 3) for the Eto.Forms controls: native theming, Orca
accessibility, default-button handling and exception handling on .NET 10.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Spellbook.Controls.Eto.Gtk)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Spellbook.Controls.Eto.Gtk)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Gtk/license.txt)

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Spellbook.Controls.Eto
dotnet add package Robbiblubber.Spellbook.Controls.Eto.Gtk
```

No code is needed: the theme manager loads this library on `Eto.Platform.Gtk`.
Controls and themes are described in the
[main package](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto).


## Overview

The robbiblubber.org Spellbook Controls Library for Eto.Forms: GTK Platform
Library adds the Linux support of the Spellbook Controls Library for Eto.Forms
(`Robbiblubber.Spellbook.Controls.Eto`) on the Eto.Forms GTK platform
(`Eto.Platform.Gtk`). If the assembly is present, the theme manager loads it on
GTK; no code is needed, referencing the package is enough.

The library targets .NET 10 and uses GTK 3.


## Themes

The theme adapters of the library theme the native GTK controls (windows,
buttons, drop-downs, list boxes, grids, splitters, menus and context menus)
with a CSS style sheet that is generated from the theme. Text fields inside
themed controls, such as the editor of a `ThemedComboBox` or the text field of
a `ThemedTextBox`, are drawn without the focus outline of the GTK theme,
because the control draws its own border.

Windows get all sizes of their icon, so the window manager does not have to
scale one image for the task bar and the window switcher.


## Keyboard

A GTK text field handles Enter itself, so Eto.Forms does not pass it to the
window. The library connects the text fields of a window to its default button:
a `ThemedButton` with `IsDefault` is clicked when the user presses Enter in a
text field of its window, as on Windows and macOS.


## Exceptions

The library lets the application continue after an exception in an event
handler (`ExceptionHandler`), which Eto.Forms alone does not allow.


## Recent files

Recent file lists get file icons from the icon theme and can add files to the
recently used files of the desktop. GTK cannot keep a menu open while a context
menu is shown, so a right click on a recent entry closes the menu and opens the
context menu at the same position.


## Accessibility and right-to-left layout

Self-drawn controls get ATK objects with roles, states, actions and positions,
and tree nodes and tabs are ATK children, so Orca can read and operate them.
Native controls get the accessible names, descriptions and labels that are set
with `Accessibility`.


## Related packages

| Package                                                        | Purpose                                                     |
|----------------------------------------------------------------|-------------------------------------------------------------|
| [`Robbiblubber.Spellbook`](https://www.nuget.org/packages/Robbiblubber.Spellbook) | Core: ddn, encoding, hashing, encryption, utilities |
| [`Robbiblubber.Spellbook.Backpack`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack) | Appends a payload to a carrier file |
| [`Robbiblubber.Spellbook.Windows`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Windows) | Windows support: shortcuts, file types, ini files |
| [`Robbiblubber.Spellbook.Controls`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls) | Windows Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf) | Eto platform library for Windows (WPF) |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk) | Eto platform library for Linux (GTK) (this package) |
| [`Robbiblubber.Spellbook.Controls.Eto.Mac`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac) | Eto platform library for macOS |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto.Gtk/license.txt)

Right-to-left layout sets the GTK text direction on the native widgets, which
GTK does not inherit by itself.
