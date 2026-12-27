using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

using NUnit.Framework;



[assembly: AssemblyTitle("Robbiblubber.Spellbook.Controls.UnitTests")]
[assembly: AssemblyDescription("robbiblubber.org Spellbook Controls Library for Eto.Forms Unit Tests")]
[assembly: AssemblyConfiguration("")]

[assembly: ComVisible(false)]

[assembly: Guid("225A3B5B-9AA9-42AA-90C6-EC0A71881690")]

#if WINDOWS
// WPF controls can be created on an STA thread only. All tests use the same one, see TestPlatform. NUnit skips the tests if the
// attribute is set on other systems.
[assembly: Apartment(ApartmentState.STA)]
#endif
