# robbiblubber.org Spellbook Controls Tests for Eto.Forms

This NUnit test project covers the Spellbook Controls Library for Eto.Forms:
themes, theme stores and images, auto completion and signature help models,
window layout and recent list stores, docking layouts, the exception handler,
texts, text direction, accessibility, password rating and the undo history of
text fields. It targets .NET 10 and uses the Eto platform of the operating
system: WPF on Windows and GTK elsewhere. On Linux without a desktop, run it
with a virtual display such as Xvfb.

Run the suite from the repository root:

```sh
dotnet test Robbiblubber.Spellbook.Controls.Eto.UnitTests/Robbiblubber.Spellbook.Controls.Eto.UnitTests.csproj
```

Tests that use the platform run through `TestPlatform.Run`; the platform is
created once on the test thread, without a message loop.
