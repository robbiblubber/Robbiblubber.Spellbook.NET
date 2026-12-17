# Spellbook Backpack Library

Appends a payload to a carrier file and reads it back, for example to attach
data to an executable on .NET 10. No platform-dependent code.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Spellbook.Backpack)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Spellbook.Backpack)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Backpack/license.txt)

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Spellbook.Backpack
```

```csharp
using Robbiblubber.Spellbook.Backpack;

Packer.Append("setup.exe", "data.zip");           // attach a payload
using Stream data = Packer.OpenPayload("setup.exe");   // read it back
```

**Contents:** [Usage](#usage) · [File format](#file-format) ·
[Related packages](#related-packages)


## Overview

The robbiblubber.org Spellbook Backpack Library appends a payload to a carrier
file and reads it back, for example to attach data to an executable that reads
it at runtime. It replaces the Prelude Library from the robbiblubber.org
Utility Suite.

## Usage

```csharp
using Robbiblubber.Spellbook.Backpack;

Packer.Append("setup.exe", "data.zip", "setup-data");          // optional tag

// read the payload of the running executable
string exe = Environment.ProcessPath!;
if(Packer.HasPayload(exe, "setup-data"))
{
    Packer.Extract(exe, Path.Combine(Path.GetTempPath(), "data.zip"), "setup-data");
}

using Stream data = Packer.OpenPayload(exe, "setup-data");     // without a temporary file
```

- `Append()` and `AppendAsync()` append a file, a stream or a byte array. If
  appending fails, the carrier is restored to its original length.
- `HasPayload()` and `GetInfo()` read the footer (length, tag, carrier length,
  hash); `Verify()` checks the payload against its hash.
- `Extract()`, `TryExtract()` and `ExtractAsync()` write the payload to a file
  or a stream. A target file is only replaced when the payload is intact.
- `ReadPayload()` returns the payload as a byte array, `OpenPayload()` as a
  seekable read-only stream.
- `Remove()` removes the payload and restores the carrier.

Files are read with `FileShare.ReadWrite | FileShare.Delete`, so a running
executable can read its own payload.


## File format

A packed file consists of the unchanged carrier, the payload and a footer of
84 bytes at the end of the file:

| Offset | Length | Content                                      |
|-------:|-------:|----------------------------------------------|
|      0 |     32 | SHA-256 hash of the payload                  |
|     32 |      8 | payload length (Int64, little endian)        |
|     40 |     32 | tag (UTF-8, zero padded; all zero = no tag)  |
|     72 |      2 | format version (UInt16, little endian; 1)    |
|     74 |      2 | reserved (0)                                 |
|     76 |      8 | magic `RBBKPACK` (ASCII)                     |

Reading only needs the end of the file, so the size of the carrier does not
matter, and carrier and payload may contain any bytes. A file holds at most one
payload; damaged payloads are detected by the hash.


## Related packages

| Package                                                        | Purpose                                                     |
|----------------------------------------------------------------|-------------------------------------------------------------|
| [`Robbiblubber.Spellbook`](https://www.nuget.org/packages/Robbiblubber.Spellbook) | Core: ddn, encoding, hashing, encryption, utilities |
| [`Robbiblubber.Spellbook.Backpack`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack) | Appends a payload to a carrier file (this package) |
| [`Robbiblubber.Spellbook.Windows`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Windows) | Windows support: shortcuts, file types, ini files |
| [`Robbiblubber.Spellbook.Controls`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls) | Windows Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf) | Eto platform library for Windows (WPF) |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk) | Eto platform library for Linux (GTK) |
| [`Robbiblubber.Spellbook.Controls.Eto.Mac`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac) | Eto platform library for macOS |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Backpack/license.txt)
