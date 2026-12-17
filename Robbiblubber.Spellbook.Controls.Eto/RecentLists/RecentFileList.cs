namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class manages a list of recently used files and folders and shows it in a menu.</summary>
/// <remarks><para>Keys are full paths. The menu shows the file name or the shortened path (see <see cref="DisplayStyle"/>) with the
///          system icon of the file type; the full path is shown as tool tip. Paths are compared case-insensitively on Windows and
///          macOS and case-sensitively on Linux.</para>
///          <para><see cref="RecentItemEventArgs.Available"/> tells if the file exists. For files on network drives the list does not
///          check this, so it is NULL.</para></remarks>
public class RecentFileList: RecentItemList
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public constants                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default list name for files.</summary>
	public const string DEFAULT_FILE_LIST_NAME = "files";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Icons by extension.</summary>
	private static readonly Dictionary<string, Image?> _Icons = new();

	/// <summary>Lock for the icons.</summary>
	private static readonly object _IconLock = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public RecentFileList(): base()
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shortens a path in the middle.</summary>
	/// <param name="path">Path.</param>
	/// <param name="maxLength">Maximum length.</param>
	/// <returns>Returns the shortened path.</returns>
	internal static string _CompactPath(string path, int maxLength)
	{
		string root;
		string[] parts;
		string rval;

		if(path.Length <= maxLength) { return path; }

		root = (Path.GetPathRoot(path) ?? string.Empty);
		parts = path.Substring(root.Length).Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
		if(parts.Length == 0) { return path; }

		rval = parts[^1];
		for(int i = parts.Length - 2; i >= 0; i--)
		{
			string candidate = parts[i] + Path.DirectorySeparatorChar + rval;
			if((root.Length + 2 + candidate.Length) > maxLength) { break; }
			rval = candidate;
		}

		return (root + "…" + Path.DirectorySeparatorChar + rval);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if a path is on a network drive.</summary>
	/// <param name="path">Path.</param>
	/// <returns>Returns TRUE if the path is on a network drive, FALSE if it is not and NULL if this is unknown.</returns>
	private static bool? _IsNetworkPath(string path)
	{
		string? root = Path.GetPathRoot(path);

		try
		{
			if(string.IsNullOrEmpty(root)) { return null; }

			if(OperatingSystem.IsWindows())
			{
				if(root.StartsWith(@"\\", StringComparison.Ordinal)) { return true; }
				return (new DriveInfo(root).DriveType == DriveType.Network);
			}

			DriveInfo? drive = DriveInfo.GetDrives().Where(m => _IsBelow(path, m.RootDirectory.FullName)).OrderByDescending(m => m.RootDirectory.FullName.Length).FirstOrDefault();
			return ((drive is null) ? null : (drive.DriveType == DriveType.Network));
		}
		catch(Exception ex) when ((ex is ArgumentException) || (ex is IOException) || (ex is UnauthorizedAccessException)) { return null; }
	}


	/// <summary>Returns if a path is a directory or below it.</summary>
	/// <param name="path">Path.</param>
	/// <param name="directory">Directory.</param>
	/// <returns>Returns TRUE if the path is the directory or below it.</returns>
	private static bool _IsBelow(string path, string directory)
	{
		directory = directory.TrimEnd(Path.DirectorySeparatorChar);

		if(directory.Length == 0) { return true; }
		if(!path.StartsWith(directory, StringComparison.Ordinal)) { return false; }

		return ((path.Length == directory.Length) || (path[directory.Length] == Path.DirectorySeparatorChar));
	}


	/// <summary>Returns if a path is a folder.</summary>
	/// <param name="path">Path.</param>
	/// <returns>Returns TRUE if the path is a folder.</returns>
	/// <remarks>Paths on network drives are not accessed; they are folders if they have no extension.</remarks>
	private static bool _IsFolder(string path)
	{
		bool local = (_IsNetworkPath(path) == false);

		if(local && Directory.Exists(path)) { return true; }
		if(local && File.Exists(path)) { return false; }

		return (!Path.HasExtension(path));
	}


	/// <summary>Gets the system icon for a file type or for folders.</summary>
	/// <param name="path">Path.</param>
	/// <param name="folder">Determines if the path is a folder.</param>
	/// <returns>Returns the icon, NULL if there is none.</returns>
	private static Image? _GetSystemIcon(string path, bool folder)
	{
		string key = (folder ? "<folder>" : Path.GetExtension(path).ToLowerInvariant());
		Image? rval;

		lock(_IconLock)
		{
			if(_Icons.TryGetValue(key, out rval)) { return rval; }

			try
			{
				rval = _PlatformServices._Current._GetFileIcon(path, folder);
			}
			catch(Exception) { rval = null; }

			_Icons[key] = rval;
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected properties                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override string _DefaultListName
	{
		get { return DEFAULT_FILE_LIST_NAME; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the comparer for keys; it ignores the case except on Linux.</summary>
	public override IEqualityComparer<string> KeyComparer
	{
		get { return (OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase); }
	}


	/// <summary>Gets or sets if the file name or the full (shortened) path is shown.</summary>
	public RecentFileDisplayStyle DisplayStyle
	{
		get; set;
	} = RecentFileDisplayStyle.FILE_NAME;


	/// <summary>Gets or sets the maximum length of paths shown as full path; longer paths are shortened in the middle.</summary>
	public int MaxPathLength
	{
		get; set;
	} = 60;


	/// <summary>Gets or sets if added files are passed to the recently used documents of the system.</summary>
	/// <remarks>On Windows, the files appear in the recent documents and the jump list; on GTK, they are added to the recently used
	///          files of the desktop.</remarks>
	public bool AddToSystemRecent
	{
		get; set;
	} = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] RecentItemList                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override string? _Normalize(string key)
	{
		string rval;

		key = key.Trim().Trim('"');
		if(key.Length == 0) { return null; }

		try
		{
			rval = Path.GetFullPath(key);
		}
		catch(Exception ex) when ((ex is ArgumentException) || (ex is NotSupportedException) || (ex is PathTooLongException) || (ex is System.Security.SecurityException)) { return null; }

		if((rval.Length > 1) && (rval != Path.GetPathRoot(rval))) { rval = rval.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
		return rval;
	}


	/// <inheritdoc/>
	protected override string _GetText(RecentItem item)
	{
		string name;

		if(item.Text is not null) { return item.Text; }
		if(DisplayStyle == RecentFileDisplayStyle.FULL_PATH) { return _CompactPath(item.Key, MaxPathLength); }

		name = Path.GetFileName(item.Key);
		return ((name.Length == 0) ? item.Key : name);
	}


	/// <inheritdoc/>
	protected override string? _GetToolTip(RecentItem item)
	{
		return item.Key;
	}


	/// <inheritdoc/>
	protected override bool? _IsAvailable(RecentItem item)
	{
		if(_IsNetworkPath(item.Key) != false) { return null; }

		try
		{
			return (File.Exists(item.Key) || Directory.Exists(item.Key));
		}
		catch(Exception ex) when ((ex is IOException) || (ex is UnauthorizedAccessException)) { return null; }
	}


	/// <inheritdoc/>
	protected override Image? _GetImage(RecentItem item)
	{
		return _GetSystemIcon(item.Key, _IsFolder(item.Key));
	}


	/// <inheritdoc/>
	protected override void _OnAdded(RecentItem item)
	{
		if(AddToSystemRecent && File.Exists(item.Key)) { _PlatformServices._Current._AddToRecentDocuments(item.Key); }
	}
}
