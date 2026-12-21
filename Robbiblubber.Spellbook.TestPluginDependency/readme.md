# Spellbook Test Plug-in Dependency

Library that the Spellbook test plug-in depends on, used to test dependency
loading of the plug-in loader on .NET 10.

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

The library provides the `Reverser` class, which is used by the
[test plug-in](../Robbiblubber.Spellbook.TestPlugin/readme.md). It lies next to
the plug-in, so the tests can check that each plug-in finds its own
dependencies. It is for testing only and is not distributed as a package.


## Related projects

| Project                                                           | Purpose                    |
|-------------------------------------------------------------------|----------------------------|
| [`Robbiblubber.Spellbook.TestPlugin`](../Robbiblubber.Spellbook.TestPlugin) | Test plug-in     |
| [`Robbiblubber.Spellbook.UnitTests`](../Robbiblubber.Spellbook.UnitTests)   | Unit tests       |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook/license.txt)
