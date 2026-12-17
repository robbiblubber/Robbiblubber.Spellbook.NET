namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.InteropServices;



/// <summary>This class provides native methods of Windows.</summary>
/// <remarks>The methods must only be called on Windows (<see cref="OperatingSystem.IsWindows"/>).</remarks>
internal static class _NativeMethods
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>All processes may set the foreground window.</summary>
	internal const int _ASFW_ANY = -1;

	/// <summary>SHAddToRecentDocs flag: the parameter is a Unicode path.</summary>
	internal const uint _SHARD_PATHW = 0x00000003;

	/// <summary>SHGetFileInfo flag: get the icon.</summary>
	internal const uint _SHGFI_ICON = 0x00000100;

	/// <summary>SHGetFileInfo flag: get the small icon.</summary>
	internal const uint _SHGFI_SMALLICON = 0x00000001;

	/// <summary>SHGetFileInfo flag: use the file attributes instead of accessing the file.</summary>
	internal const uint _SHGFI_USEFILEATTRIBUTES = 0x00000010;

	/// <summary>File attribute: directory.</summary>
	internal const uint _FILE_ATTRIBUTE_DIRECTORY = 0x00000010;

	/// <summary>File attribute: normal file.</summary>
	internal const uint _FILE_ATTRIBUTE_NORMAL = 0x00000080;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Allows a process to set the foreground window.</summary>
	/// <param name="processId">Process ID, <see cref="_ASFW_ANY"/> for all processes.</param>
	/// <returns>Returns TRUE if the function has succeeded.</returns>
	[DllImport("user32.dll", EntryPoint = "AllowSetForegroundWindow", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool _AllowSetForegroundWindow(int processId);


	/// <summary>Adds a file to the recently used documents of Windows.</summary>
	/// <param name="flags">Flags, <see cref="_SHARD_PATHW"/>.</param>
	/// <param name="path">File path.</param>
	[DllImport("shell32.dll", EntryPoint = "SHAddToRecentDocs", CharSet = CharSet.Unicode)]
	internal static extern void _SHAddToRecentDocs(uint flags, string path);


	/// <summary>Gets information about a file, for example its icon.</summary>
	/// <param name="path">File path.</param>
	/// <param name="fileAttributes">File attributes.</param>
	/// <param name="info">Receives the information.</param>
	/// <param name="infoSize">Size of the information structure.</param>
	/// <param name="flags">Flags.</param>
	/// <returns>Returns a non-zero value on success.</returns>
	[DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)]
	internal static extern IntPtr _SHGetFileInfo(string path, uint fileAttributes, ref _SHFILEINFO info, uint infoSize, uint flags);


	/// <summary>Destroys an icon.</summary>
	/// <param name="hIcon">Icon handle.</param>
	/// <returns>Returns TRUE on success.</returns>
	[DllImport("user32.dll", EntryPoint = "DestroyIcon")]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool _DestroyIcon(IntPtr hIcon);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [struct] _SHFILEINFO                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This struct receives file information from SHGetFileInfo.</summary>
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	internal struct _SHFILEINFO
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public members                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Icon handle.</summary>
		public IntPtr hIcon;

		/// <summary>Icon index.</summary>
		public int iIcon;

		/// <summary>Attributes.</summary>
		public uint dwAttributes;

		/// <summary>Display name.</summary>
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
		public string szDisplayName;

		/// <summary>Type name.</summary>
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
		public string szTypeName;
	}
}
