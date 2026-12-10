namespace Robbiblubber.Spellbook;

using System.Globalization;
using System.Text;



/// <summary>This class writes errors to a text file per day.</summary>
/// <remarks><para>The files are named <c>&lt;name&gt;-yyyy-MM-dd.log</c> and are written in UTF-8. Each entry starts with a line
///          with the local time, the process and thread ids and the context, followed by the exception with its inner exceptions and
///          stack traces (<see cref="Exception.ToString"/>) and an empty line.</para>
///          <para>Files older than <see cref="RetentionDays"/> days are deleted when the first entry is written. A file stops growing
///          when it reaches <see cref="MaxFileSize"/>; the last line then says so. The class is thread-safe; several processes may
///          write to the same directory. Errors while writing are ignored.</para></remarks>
public sealed class FileErrorLog: IErrorLog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>File name extension.</summary>
	private const string _EXTENSION = ".log";

	/// <summary>Format of the date in the file name.</summary>
	private const string _DATE_FORMAT = "yyyy-MM-dd";

	/// <summary>Default number of days files are kept.</summary>
	private const int _DEFAULT_RETENTION = 14;

	/// <summary>Default maximum size of a file in bytes.</summary>
	private const long _DEFAULT_MAX_SIZE = 1048576;

	/// <summary>Smallest allowed maximum size of a file in bytes.</summary>
	private const long _MIN_SIZE = 1024;

	/// <summary>Number of attempts to open a file that another process is writing.</summary>
	private const int _ATTEMPTS = 5;

	/// <summary>Text written when a file has reached its maximum size.</summary>
	private const string _LIMIT_TEXT = "*** The log file has reached its maximum size; further entries of this day are discarded. ***";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Lock object.</summary>
	private readonly object _Lock = new();

	/// <summary>Determines if old files have been deleted.</summary>
	private bool _Cleaned = false;

	/// <summary>Path of the file that has reached its maximum size, NULL if none.</summary>
	private string? _FullFile = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="directory">Directory of the log files; it is created with the first entry.</param>
	/// <param name="name">Name of the log files, for example the name of the application.</param>
	/// <param name="retentionDays">Number of days files are kept.</param>
	/// <param name="maxFileSize">Maximum size of a file in bytes.</param>
	/// <exception cref="ArgumentException">Thrown when the directory or the name is empty, or the name contains characters that are
	///                                     not allowed in file names.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="retentionDays"/> is less than 1 or
	///                                               <paramref name="maxFileSize"/> is less than 1024.</exception>
	public FileErrorLog(string directory, string name, int retentionDays = _DEFAULT_RETENTION, long maxFileSize = _DEFAULT_MAX_SIZE)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(directory);
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		if(name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
		{
			throw new ArgumentException("The name " + name + " contains characters that are not allowed in file names.", nameof(name));
		}
		ArgumentOutOfRangeException.ThrowIfLessThan(retentionDays, 1);
		ArgumentOutOfRangeException.ThrowIfLessThan(maxFileSize, _MIN_SIZE);

		Directory = Path.GetFullPath(directory);
		Name = name;
		RetentionDays = retentionDays;
		MaxFileSize = maxFileSize;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the path of the file for a day.</summary>
	/// <param name="time">Time.</param>
	/// <returns>Returns the path.</returns>
	private string _GetFile(DateTime time)
	{
		return Path.Combine(Directory, Name + "-" + time.ToString(_DATE_FORMAT, CultureInfo.InvariantCulture) + _EXTENSION);
	}


	/// <summary>Appends an entry to a file.</summary>
	/// <param name="path">Path.</param>
	/// <param name="entry">Entry.</param>
	/// <remarks>Another process may write to the file at the same time; then the method tries again a few times.</remarks>
	private void _Append(string path, string entry)
	{
		if(path == _FullFile) return;
		byte[] data = Encoding.UTF8.GetBytes(entry);

		for(int i = 0; i < _ATTEMPTS; i++)
		{
			try
			{
				using FileStream stream = new(path, FileMode.Append, FileAccess.Write, FileShare.Read);
				long length = stream.Length;
				if((length + data.Length) > MaxFileSize)
				{
					_FullFile = path;
					if(length >= MaxFileSize) return;
					data = Encoding.UTF8.GetBytes(_LIMIT_TEXT + Environment.NewLine);
				}
				stream.Write(data, 0, data.Length);
				return;
			}
			catch(IOException) when (i < (_ATTEMPTS - 1)) { Thread.Sleep(20); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the clock that the log uses; tests replace it.</summary>
	internal Func<DateTime> _Clock
	{
		get; set;
	} = () => DateTime.Now;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the directory of the log files.</summary>
	public string Directory
	{
		get;
	}


	/// <summary>Gets the name of the log files.</summary>
	public string Name
	{
		get;
	}


	/// <summary>Gets the number of days files are kept.</summary>
	public int RetentionDays
	{
		get;
	}


	/// <summary>Gets the maximum size of a file in bytes.</summary>
	public long MaxFileSize
	{
		get;
	}


	/// <summary>Gets the path of the file that is written today.</summary>
	public string CurrentFile
	{
		get { return _GetFile(_Clock()); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Formats a log entry.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the error has occurred, NULL if unknown.</param>
	/// <param name="time">Time of the entry.</param>
	/// <returns>Returns the entry, ending with an empty line.</returns>
	public static string Format(Exception exception, string? context, DateTime time)
	{
		ArgumentNullException.ThrowIfNull(exception);

		StringBuilder rval = new();
		rval.Append(time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
		rval.Append(" [").Append(Environment.ProcessId).Append('/').Append(Environment.CurrentManagedThreadId).Append(']');
		if(!string.IsNullOrWhiteSpace(context)) { rval.Append(' ').Append(context.Trim()); }
		rval.Append(Environment.NewLine);
		rval.Append(exception.ToString()).Append(Environment.NewLine).Append(Environment.NewLine);

		return rval.ToString();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Deletes log files that are older than <see cref="RetentionDays"/> days.</summary>
	/// <remarks>The age is taken from the date in the file name. Files that cannot be deleted are kept.</remarks>
	public void Cleanup()
	{
		DateTime limit = _Clock().Date.AddDays(-RetentionDays);
		string prefix = Name + "-";

		try
		{
			if(!System.IO.Directory.Exists(Directory)) return;

			foreach(string i in System.IO.Directory.EnumerateFiles(Directory, prefix + "*" + _EXTENSION))
			{
				string date = Path.GetFileNameWithoutExtension(i)[prefix.Length..];
				if(!DateTime.TryParseExact(date, _DATE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)) continue;
				if(day >= limit) continue;

				try
				{
					File.Delete(i);
				}
				catch(Exception ex) when (ex is IOException or UnauthorizedAccessException) {}
			}
		}
		catch(Exception ex) when (ex is IOException or UnauthorizedAccessException) {}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IErrorLog                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Write(Exception exception, string? context = null)
	{
		ArgumentNullException.ThrowIfNull(exception);

		DateTime now = _Clock();
		string entry = Format(exception, context, now);

		lock(_Lock)
		{
			try
			{
				if(!_Cleaned)
				{
					_Cleaned = true;
					Cleanup();
				}

				System.IO.Directory.CreateDirectory(Directory);
				_Append(_GetFile(now), entry);
			}
			catch(Exception) {} // the log cannot write its own errors
		}
	}
}
