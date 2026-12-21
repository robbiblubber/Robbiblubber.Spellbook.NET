# Spellbook Unit Tests

NUnit tests for the Spellbook libraries on .NET 10 (Windows).

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

Run the suite from the repository root:

```
dotnet test Robbiblubber.Spellbook.UnitTests/Robbiblubber.Spellbook.UnitTests.csproj
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects) ·
[License](#license)


## Overview

The project covers:

- the **Core Library**: ddn (parser, writer, serializer, elements, values,
  specification), encoding, hashing (including Argon2), encryption (AES-GCM,
  Funnel Cake), file and path operations, string operations and readers,
  collections, calendar, versions, tasks, error log, single instance, class
  operations, disposal and the plug-in loader,
- the **Backpack Library**: `Packer`,
- the **Windows Support Library**: shortcuts, file associations, application
  registration and ini files,
- the **Controls Library**: themes, themed controls and combo box, auto
  completion, signature help, edit commands and adapters, recent lists, window
  layouts, the exception handler, the multi form application context, password
  strength and progress meter.

The plug-in loader tests use the [test plug-in](../Robbiblubber.Spellbook.TestPlugin).
The tests of the Controls Library for Eto.Forms are in the
[Eto test project](../Robbiblubber.Spellbook.Controls.Eto.UnitTests/readme.md).
The project is not distributed as a package.


## Related projects

| Project                                                                     | Purpose                                      |
|-----------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Spellbook`](../Robbiblubber.Spellbook)                       | Core: ddn, encoding, hashing, encryption     |
| [`Robbiblubber.Spellbook.Backpack`](../Robbiblubber.Spellbook.Backpack)     | Appends a payload to a carrier file          |
| [`Robbiblubber.Spellbook.Windows`](../Robbiblubber.Spellbook.Windows)       | Windows support                              |
| [`Robbiblubber.Spellbook.Controls`](../Robbiblubber.Spellbook.Controls)     | Windows Forms controls                       |
| [`Robbiblubber.Spellbook.Controls.Eto.UnitTests`](../Robbiblubber.Spellbook.Controls.Eto.UnitTests) | Tests for the Eto.Forms controls |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook/license.txt)
