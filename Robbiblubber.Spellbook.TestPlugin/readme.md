# Spellbook Test Plug-in

Plug-in used by the Spellbook unit tests to test the plug-in loader on .NET 10.

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

The project is built together with the test project; it is not run directly:

```
dotnet test Robbiblubber.Spellbook.UnitTests/Robbiblubber.Spellbook.UnitTests.csproj
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects) ·
[License](#license)


## Overview

The plug-in implements an encoder (`TestEncoders`) of the
[Spellbook Core Library](../Robbiblubber.Spellbook/readme.md) and uses the
[test plug-in dependency](../Robbiblubber.Spellbook.TestPluginDependency/readme.md),
so the tests can check that `PluginLoader` loads plug-ins with their own
dependencies. It is for testing only and is not distributed as a package.


## Related projects

| Project                                                                               | Purpose                                      |
|---------------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Spellbook`](../Robbiblubber.Spellbook)                                 | Core: ddn, encoding, hashing, encryption     |
| [`Robbiblubber.Spellbook.TestPluginDependency`](../Robbiblubber.Spellbook.TestPluginDependency) | Dependency of the test plug-in      |
| [`Robbiblubber.Spellbook.UnitTests`](../Robbiblubber.Spellbook.UnitTests)             | Unit tests                                   |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook/license.txt)
