# Spellbook Controls for Eto.Forms: Unit Tests

NUnit tests for the Spellbook Controls Library for Eto.Forms on .NET 10.

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

Run the suite from the repository root:

```
dotnet test Robbiblubber.Spellbook.Controls.Eto.UnitTests/Robbiblubber.Spellbook.Controls.Eto.UnitTests.csproj
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects) ·
[License](#license)


## Overview

The project covers themes, theme stores and images, auto completion and
signature help models, window layout and recent list stores, docking layouts,
the exception handler, texts, text direction, accessibility, password rating
and the undo history of text fields. It uses the Eto platform of the operating
system: WPF on Windows and GTK elsewhere. On Linux without a desktop, run it
with a virtual display such as Xvfb.

Tests that use the platform run through `TestPlatform.Run`; the platform is
created once on the test thread, without a message loop. The project is not
distributed as a package.


## Related projects

| Project                                                                                   | Purpose                              |
|-------------------------------------------------------------------------------------------|--------------------------------------|
| [`Robbiblubber.Spellbook.Controls.Eto`](../Robbiblubber.Spellbook.Controls.Eto)           | Eto.Forms controls                   |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](../Robbiblubber.Spellbook.Controls.Eto.Wpf)   | Eto platform library for Windows     |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](../Robbiblubber.Spellbook.Controls.Eto.Gtk)   | Eto platform library for Linux       |
| [`Robbiblubber.Spellbook.UnitTests`](../Robbiblubber.Spellbook.UnitTests)                 | Unit tests of the other libraries    |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook/license.txt)
