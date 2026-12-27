namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class loads and keeps the images of a <see cref="MarkdownView"/>.</summary>
/// <remarks>The class itself only reads embedded images and files below a directory that the application has set. It never uses the
///          network, because a Markdown text from an unknown source, for example from an AI model, could send data to a server with the
///          address of an image.</remarks>
internal sealed class _MarkdownImages: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Images by address; NULL while an image is loaded or if it is not available.</summary>
	private readonly Dictionary<string, Image?> _Images = new();

	/// <summary>Images created by this class.</summary>
	private readonly List<Image> _Own = new();

	/// <summary>Number of times the images have been cleared, which makes pending images invalid.</summary>
	private int _Generation = 0;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an image has been loaded later.</summary>
	internal event Action<string>? _Loaded;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the directory of the files, NULL if no files are read.</summary>
	internal string? _BaseDirectory
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the loader of the application, NULL if there is none.</summary>
	internal Func<string, Task<Image?>>? _Loader
	{
		get; set;
	} = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reads an embedded image.</summary>
	/// <param name="url">Address that starts with <c>data:</c>.</param>
	/// <returns>Returns the data, NULL if the address is not valid.</returns>
	private static byte[]? _ReadData(string url)
	{
		int comma = url.IndexOf(',');

		if((comma < 0) || !url.Substring(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)) { return null; }
		return Convert.FromBase64String(Uri.UnescapeDataString(url.Substring(comma + 1)));
	}


	/// <summary>Reads a file.</summary>
	/// <param name="path">Path.</param>
	/// <returns>Returns the data, NULL if the file does not exist.</returns>
	private static byte[]? _ReadFile(string path)
	{
		return (File.Exists(path) ? File.ReadAllBytes(path) : null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates an image.</summary>
	/// <param name="data">Data, NULL for none.</param>
	/// <returns>Returns the image, NULL if there is no data.</returns>
	private Image? _Create(byte[]? data)
	{
		if(data is null) { return null; }

		Image rval = new Bitmap(data);
		_Own.Add(rval);
		return rval;
	}


	/// <summary>Loads an image.</summary>
	/// <param name="url">Address.</param>
	/// <returns>Returns the image, NULL if it is not available.</returns>
	private async Task<Image?> _LoadAsync(string url)
	{
		if((_Loader is not null) && (await _Loader(url) is Image image)) { return image; }
		if(url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) { return _Create(_ReadData(url)); }

		string? path = _GetPath(url);
		if(path is null) { return null; }

		int generation = _Generation;
		byte[]? data = await Task.Run(() => _ReadFile(path));

		return ((generation == _Generation) ? _Create(data) : null);
	}


	/// <summary>Waits for an image and reports it.</summary>
	/// <param name="url">Address.</param>
	/// <param name="task">Loading task.</param>
	private async void _WaitFor(string url, Task<Image?> task)
	{
		int generation = _Generation;
		Image? image = null;

		try { image = await task; }
		catch(Exception) {}

		if(image is null) { return; }
		Application.Instance.AsyncInvoke(() =>
		{
			if(generation != _Generation) { return; }

			_Images[url] = image;
			_Loaded?.Invoke(url);
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the path of an image file.</summary>
	/// <param name="url">Address.</param>
	/// <returns>Returns the path, NULL if the address is not a relative path.</returns>
	internal string? _GetPath(string url)
	{
		string path = Uri.UnescapeDataString(url.Split('?', '#')[0]).Replace('\\', '/');

		// Absolute and network paths are not read, only what belongs to the document.
		if((_BaseDirectory is null) || (path.Length == 0) || path.StartsWith('/') || path.Contains(':')) { return null; }
		return Path.GetFullPath(Path.Combine(_BaseDirectory, path));
	}


	/// <summary>Gets an image and starts loading it if necessary.</summary>
	/// <param name="url">Address.</param>
	/// <returns>Returns the image, NULL if it is not available yet or at all.</returns>
	internal Image? _Get(string url)
	{
		if(_Images.TryGetValue(url, out Image? rval)) { return rval; }

		_Images.Add(url, null);
		Task<Image?> task = _LoadAsync(url);

		if(task.IsCompletedSuccessfully)
		{
			_Images[url] = task.Result;
			return task.Result;
		}
		_WaitFor(url, task);

		return null;
	}


	/// <summary>Discards all images.</summary>
	internal void _Clear()
	{
		_Generation++;
		_Images.Clear();
		foreach(Image i in _Own) { i.Dispose(); }
		_Own.Clear();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Dispose()
	{
		_Clear();
	}
}
