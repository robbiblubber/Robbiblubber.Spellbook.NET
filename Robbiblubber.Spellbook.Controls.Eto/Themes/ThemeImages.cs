namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Reflection;
using System.Runtime.CompilerServices;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class provides the images for themes.</summary>
/// <remarks><para>For dark themes, an image is resolved in this order: a dark variant that has been registered for it (see
///          <see cref="SetDarkVariant(Image, Image?)"/>), otherwise an automatically lightened copy (see <see cref="AutoLighten"/>),
///          and finally the <see cref="ThemeManager.ResolveImage"/> event, which can replace the result. Light themes show the
///          original image unless the event replaces it.</para>
///          <para><see cref="Load(Assembly, string)"/> and <see cref="Load(string)"/> load an image together with its variants: a file
///          or resource <c>name_dark.png</c> becomes the dark variant of <c>name.png</c>, and <c>name@2x.png</c> (or
///          <c>name_dark@2x.png</c>) is added as the frame for twice the size, so the image stays sharp on displays with scaling.</para>
///          <code>Image save = ThemeImages.Load(typeof(MainWindow).Assembly, "DocWelder.Icons.save.png");
///saveButton.Image = save;
///ThemeManager.Apply(mainWindow);</code>
///          <para><see cref="ThemeManager.Apply(Control, Theme?)"/> resolves the images of buttons, image views, tab pages, menu items,
///          tool bar items and context menus, and switches them back when the theme changes. Images that are drawn by the application
///          itself, or that come from data (for example in grids and tree views), are resolved with
///          <see cref="Resolve(Image, Theme?, object?)"/>.</para></remarks>
public static class ThemeImages
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Overlay                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class holds the parts of an image that has been composed of an image and an overlay.</summary>
	private sealed class _Overlay
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="image">Image.</param>
		/// <param name="overlay">Overlay drawn over the image.</param>
		public _Overlay(Image image, Image overlay)
		{
			Image = image;
			Overlay = overlay;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the image.</summary>
		public Image Image
		{
			get;
		}


		/// <summary>Gets the overlay.</summary>
		public Image Overlay
		{
			get;
		}


		/// <summary>Gets or sets the resolved image the cached composition has been made of.</summary>
		public Image? ResolvedImage
		{
			get; set;
		}


		/// <summary>Gets or sets the resolved overlay the cached composition has been made of.</summary>
		public Image? ResolvedOverlay
		{
			get; set;
		}


		/// <summary>Gets or sets the cached composition of the resolved parts.</summary>
		public Image? Composition
		{
			get; set;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum average saturation of a single-colored image.</summary>
	private const float _MAX_SATURATION = 0.2f;

	/// <summary>Maximum average lightness of a dark image.</summary>
	private const float _MAX_LIGHTNESS = 0.45f;

	/// <summary>Maximum lightness of an outline pixel.</summary>
	private const float _OUTLINE_LIGHTNESS = 0.5f;

	/// <summary>Maximum saturation of a gray outline pixel.</summary>
	private const float _OUTLINE_SATURATION = 0.3f;

	/// <summary>Maximum lightness of a colored outline pixel.</summary>
	private const float _OUTLINE_DARK = 0.2f;

	/// <summary>Lightness of a black outline pixel in the light variant.</summary>
	private const float _OUTLINE_BASE = 0.72f;

	/// <summary>Factor of the lightness of an outline pixel that is added to its lightness in the light variant.</summary>
	private const float _OUTLINE_FACTOR = 0.3f;

	/// <summary>Factor of the opacity of an outline pixel in the light variant.</summary>
	private const float _OUTLINE_OPACITY = 1.4f;

	/// <summary>Maximum size of images that are processed.</summary>
	private const int _MAX_SIZE = 256;

	/// <summary>Suffix of dark variants.</summary>
	private const string _DARK_SUFFIX = "_dark";

	/// <summary>Suffix of images for twice the size.</summary>
	private const string _SCALE_SUFFIX = "@2x";

	/// <summary>Extension of icon files, which contain the sizes of an image themselves.</summary>
	private const string _ICON_EXTENSION = ".ico";

	/// <summary>Size of the header of an icon file.</summary>
	private const int _ICON_HEADER = 6;

	/// <summary>Size of a directory entry of an icon file.</summary>
	private const int _ICON_ENTRY = 16;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Light images by original image; the original image itself if it does not need a light variant.</summary>
	private static readonly ConditionalWeakTable<Image, Image> _LightImages = new();

	/// <summary>Registered dark variants by original image.</summary>
	private static readonly ConditionalWeakTable<Image, Image> _DarkVariants = new();

	/// <summary>Original images by resolved image.</summary>
	private static readonly ConditionalWeakTable<Image, Image> _Originals = new();

	/// <summary>Icons that have been converted for windows, by the icon they have been converted from.</summary>
	private static readonly ConditionalWeakTable<Icon, Icon> _WindowIcons = new();

	/// <summary>Parts of composed images by composed image.</summary>
	private static readonly ConditionalWeakTable<Image, _Overlay> _Overlays = new();

	/// <summary>Determines if dark images are lightened automatically for dark themes.</summary>
	private static bool _AutoLighten = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the light variant of an image.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns the light variant, or the image itself if it is neither a single-colored dark image nor has dark outlines.</returns>
	private static Image _CreateLightImage(Image image)
	{
		try
		{
			if(image is Icon icon)
			{
				List<IconFrame> frames = new();
				bool changed = false;
				foreach(IconFrame i in icon.Frames)
				{
					Bitmap? light = _CreateLightBitmap(i.Bitmap);
					frames.Add((light is null) ? i : new IconFrame(i.Scale, light));
					changed |= (light is not null);
				}
				return (changed ? new Icon(frames) : image);
			}

			Bitmap source = ((image is Bitmap bitmap) ? bitmap : new Bitmap(image, image.Width, image.Height, ImageInterpolation.High));
			return ((Image?) _CreateLightBitmap(source) ?? image);
		}
		catch(Exception) { return image; }
	}


	/// <summary>Creates the light variant of a bitmap.</summary>
	/// <param name="image">Bitmap.</param>
	/// <returns>Returns the light variant, or NULL if the bitmap is neither a single-colored dark image nor has dark outlines.</returns>
	private static Bitmap? _CreateLightBitmap(Bitmap image)
	{
		if((image.Width > _MAX_SIZE) || (image.Height > _MAX_SIZE) || (image.Width == 0) || (image.Height == 0)) { return null; }

		Bitmap rval = new(image.Width, image.Height, PixelFormat.Format32bppRgba);
		using(Graphics g = new(rval)) { g.DrawImage(image, 0, 0, image.Width, image.Height); }

		bool changed;
		using(BitmapData data = rval.Lock())
		{
			float saturation = 0, lightness = 0;
			int count = 0;
			for(int y = 0; y < rval.Height; y++)
			{
				for(int x = 0; x < rval.Width; x++)
				{
					Color c = data.GetPixel(x, y);
					if(c.A < 0.25f) { continue; }

					ColorHSL hsl = new(c);
					saturation += hsl.S;
					lightness += hsl.L;
					count++;
				}
			}

			if(count == 0)
			{
				changed = false;
			}
			else if(((saturation / count) > _MAX_SATURATION) || ((lightness / count) > _MAX_LIGHTNESS))
			{
				changed = _LightenOutlines(data, rval.Width, rval.Height);
			}
			else
			{
				for(int y = 0; y < rval.Height; y++)
				{
					for(int x = 0; x < rval.Width; x++)
					{
						Color c = data.GetPixel(x, y);
						if(c.A == 0) { continue; }

						data.SetPixel(x, y, _Invert(c));
					}
				}
				changed = true;
			}
		}

		if(changed) { return rval; }

		rval.Dispose();
		return null;
	}


	/// <summary>Lightens the dark outlines of a bitmap.</summary>
	/// <param name="data">Bitmap data, changed in place.</param>
	/// <param name="width">Width.</param>
	/// <param name="height">Height.</param>
	/// <returns>Returns TRUE if pixels have been changed, otherwise FALSE.</returns>
	private static bool _LightenOutlines(BitmapData data, int width, int height)
	{
		bool rval = false;

		for(int y = 0; y < height; y++)
		{
			for(int x = 0; x < width; x++)
			{
				Color c = data.GetPixel(x, y);
				ColorHSL hsl = new(c);
				if((c.A == 0) || (hsl.L >= _OUTLINE_LIGHTNESS) || ((hsl.S >= _OUTLINE_SATURATION) && (hsl.L >= _OUTLINE_DARK))) { continue; }

				float alpha = Math.Min(1f, c.A * _OUTLINE_OPACITY);
				data.SetPixel(x, y, new ColorHSL(hsl.H, hsl.S, _OUTLINE_BASE + (_OUTLINE_FACTOR * hsl.L), alpha).ToColor());
				rval = true;
			}
		}
		return rval;
	}


	/// <summary>Inverts the lightness of a color and keeps its hue and saturation.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the color with inverted lightness.</returns>
	private static Color _Invert(Color color)
	{
		ColorHSL hsl = new(color);
		return new ColorHSL(hsl.H, hsl.S, 1f - hsl.L, color.A).ToColor();
	}


	/// <summary>Returns the light variant of an image for dark themes.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns a lightened copy if the image is single-colored and dark or has dark outlines, otherwise the image itself.
	///          Copies are cached.</returns>
	private static Image _GetLightImage(Image image)
	{
		lock(_LightImages)
		{
			if(_LightImages.TryGetValue(image, out Image? rval)) { return rval; }

			rval = _CreateLightImage(image);
			_LightImages.AddOrUpdate(image, rval);
			return rval;
		}
	}


	/// <summary>Resolves a composed image for a theme.</summary>
	/// <param name="overlay">Parts of the composed image.</param>
	/// <param name="composition">Composed image.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="source">Object that shows the image.</param>
	/// <returns>Returns the image to show.</returns>
	private static Image _ResolveOverlay(_Overlay overlay, Image composition, Theme theme, object? source)
	{
		Image image = Resolve(overlay.Image, theme, source);
		Image top = Resolve(overlay.Overlay, theme, source);

		lock(_Overlays)
		{
			if((image == overlay.Image) && (top == overlay.Overlay)) { return composition; }
			if((overlay.Composition is not null) && (image == overlay.ResolvedImage) && (top == overlay.ResolvedOverlay)) { return overlay.Composition; }

			overlay.Composition = _Compose(image, top, composition.Size);
			overlay.ResolvedImage = image;
			overlay.ResolvedOverlay = top;
			return overlay.Composition;
		}
	}


	/// <summary>Draws an overlay over an image.</summary>
	/// <param name="image">Image.</param>
	/// <param name="overlay">Overlay.</param>
	/// <param name="size">Size of the result.</param>
	/// <returns>Returns the composed image.</returns>
	private static Bitmap _Compose(Image image, Image overlay, Size size)
	{
		Bitmap rval = new(size.Width, size.Height, PixelFormat.Format32bppRgba);
		using(Graphics g = new(rval))
		{
			g.DrawImage(image, 0, 0, size.Width, size.Height);
			g.DrawImage(overlay, 0, 0, size.Width, size.Height);
		}
		return rval;
	}


	/// <summary>Loads an image and its variants.</summary>
	/// <param name="open">Function that opens a stream by name, returns NULL if there is none.</param>
	/// <param name="name">Name of the image.</param>
	/// <returns>Returns the image.</returns>
	/// <exception cref="FileNotFoundException">Thrown when the image does not exist.</exception>
	private static Image _Load(Func<string, Stream?> open, string name)
	{
		Image rval = (_LoadScaled(open, name) ?? throw new FileNotFoundException("The image does not exist.", name));
		Image? dark = _LoadScaled(open, _InsertSuffix(name, _DARK_SUFFIX));
		if(dark is not null) { SetDarkVariant(rval, dark); }

		return rval;
	}


	/// <summary>Loads an image and its frame for twice the size.</summary>
	/// <param name="open">Function that opens a stream by name, returns NULL if there is none.</param>
	/// <param name="name">Name of the image.</param>
	/// <returns>Returns a bitmap, or an icon with two frames if there is an image for twice the size; NULL if the image does not
	///          exist.</returns>
	private static Image? _LoadScaled(Func<string, Stream?> open, string name)
	{
		if(Path.GetExtension(name).Equals(_ICON_EXTENSION, StringComparison.OrdinalIgnoreCase))
		{
			using Stream? stream = open(name);
			if(stream is null) { return null; }

			using MemoryStream buffer = new();
			stream.CopyTo(buffer);
			return _LoadIcon(buffer.ToArray());
		}

		Bitmap? image = _LoadBitmap(open, name);
		if(image is null) { return null; }

		Bitmap? large = _LoadBitmap(open, _InsertSuffix(name, _SCALE_SUFFIX));
		if(large is null) { return image; }

		return new Icon(new IconFrame(1f, image), new IconFrame(2f, large));
	}


	/// <summary>Loads a bitmap.</summary>
	/// <param name="open">Function that opens a stream by name, returns NULL if there is none.</param>
	/// <param name="name">Name of the bitmap.</param>
	/// <returns>Returns the bitmap, NULL if it does not exist.</returns>
	private static Bitmap? _LoadBitmap(Func<string, Stream?> open, string name)
	{
		using Stream? stream = open(name);
		return ((stream is null) ? null : new Bitmap(stream));
	}


	/// <summary>Loads an icon file.</summary>
	/// <param name="data">Content of the file.</param>
	/// <returns>Returns the icon with all sizes of the file.</returns>
	/// <remarks>The platform loads the file if it can. GTK cannot read the PNG compressed images that icon files usually contain for
	///          256 pixels, so the sizes are then read one by one: PNG images directly, the others as an icon file of their own.</remarks>
	/// <exception cref="InvalidDataException">Thrown when the file does not contain a readable image.</exception>
	private static Icon _LoadIcon(byte[] data)
	{
		try
		{
			return new Icon(new MemoryStream(data, false));
		}
		catch(Exception) {}

		List<(int Size, Bitmap Bitmap)> frames = new();
		int count = ((data.Length >= _ICON_HEADER) ? BitConverter.ToUInt16(data, 4) : 0);

		for(int i = 0; i < count; i++)
		{
			int entry = _ICON_HEADER + (i * _ICON_ENTRY);
			if((entry + _ICON_ENTRY) > data.Length) { break; }

			int size = ((data[entry] == 0) ? 256 : data[entry]);
			int length = BitConverter.ToInt32(data, entry + 8);
			int offset = BitConverter.ToInt32(data, entry + 12);
			if((length <= 0) || (offset < 0) || ((long) offset + length > data.Length)) { continue; }

			try
			{
				if((length > 4) && (data[offset] == 0x89) && (data[offset + 1] == (byte) 'P') && (data[offset + 2] == (byte) 'N') && (data[offset + 3] == (byte) 'G'))
				{
					frames.Add((size, new Bitmap(new MemoryStream(data, offset, length, false))));
					continue;
				}

				byte[] single = new byte[_ICON_HEADER + _ICON_ENTRY + length];
				Array.Copy(data, 0, single, 0, 4);
				single[4] = 1;
				Array.Copy(data, entry, single, _ICON_HEADER, 12);
				BitConverter.GetBytes(_ICON_HEADER + _ICON_ENTRY).CopyTo(single, _ICON_HEADER + 12);
				Array.Copy(data, offset, single, _ICON_HEADER + _ICON_ENTRY, length);
				frames.Add((size, new Bitmap(new MemoryStream(single, false))));
			}
			catch(Exception) {}
		}

		if(frames.Count == 0) { throw new InvalidDataException("The icon file does not contain a readable image."); }
		return new Icon(frames.OrderBy(m => m.Size).Select(m => new IconFrame(1f, m.Bitmap)));
	}


	/// <summary>Converts a loaded image into an icon.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns the image if it is an icon, otherwise an icon with the image as its only frame; the dark variant is converted
	///          as well.</returns>
	private static Icon _ToIcon(Image image)
	{
		Icon rval = ((image is Icon icon) ? icon : new Icon(new IconFrame(1f, (Bitmap) image)));

		Image? dark = GetDarkVariant(image);
		if(rval != image) { SetDarkVariant(image, null); }
		if(dark is not null) { SetDarkVariant(rval, ((dark is Icon) ? dark : new Icon(new IconFrame(1f, (Bitmap) dark)))); }

		return rval;
	}


	/// <summary>Inserts a suffix before the extension of a name.</summary>
	/// <param name="name">Name.</param>
	/// <param name="suffix">Suffix.</param>
	/// <returns>Returns the name with the suffix.</returns>
	private static string _InsertSuffix(string name, string suffix)
	{
		string extension = Path.GetExtension(name);
		return name[..(name.Length - extension.Length)] + suffix + extension;
	}


	/// <summary>Resolves the image of a property.</summary>
	/// <param name="target">Object that has the property.</param>
	/// <param name="property">Property.</param>
	/// <param name="theme">Theme.</param>
	private static void _ApplyProperty(object target, PropertyInfo property, Theme theme)
	{
		if(property.GetValue(target) is not Image current) { return; }

		Image rval = Resolve(current, theme, target);
		if((rval != current) && property.PropertyType.IsInstanceOfType(rval)) { property.SetValue(target, rval); }
	}


	/// <summary>Restores the original image of a property.</summary>
	/// <param name="target">Object that has the property.</param>
	/// <param name="property">Property.</param>
	private static void _RestoreProperty(object target, PropertyInfo property)
	{
		if(property.GetValue(target) is not Image current) { return; }

		Image original = GetOriginal(current);
		if(original != current) { property.SetValue(target, original); }
	}


	/// <summary>Resolves the image of an object that has an Image property.</summary>
	/// <param name="target">Object.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the control the object belongs to.</param>
	private static void _ApplyImage(object target, Theme theme, ThemeAdapterState state)
	{
		PropertyInfo? property = target.GetType().GetProperty("Image", BindingFlags.Instance | BindingFlags.Public);
		if((property is null) || !property.CanRead || !property.CanWrite || !typeof(Image).IsAssignableFrom(property.PropertyType)) { return; }

		_ApplyProperty(target, property, theme);
		state.OnRestore("image-" + RuntimeHelpers.GetHashCode(target).ToString(), () => _RestoreProperty(target, property));
	}


	/// <summary>Writes the frames of an icon as an icon file.</summary>
	/// <param name="icon">Icon.</param>
	/// <returns>Returns the content of the icon file with one PNG image per size, NULL if the icon has no frames.</returns>
	private static byte[]? _ToIconFile(Icon icon)
	{
		List<(int Size, byte[] Data)> frames = new();
		foreach(IconFrame i in icon.Frames.OrderBy(m => m.PixelSize.Width))
		{
			int size = Math.Min(i.PixelSize.Width, 256);
			if(frames.Any(m => m.Size == size)) { continue; }
			frames.Add((size, i.Bitmap.ToByteArray(ImageFormat.Png)));
		}
		if(frames.Count == 0) { return null; }

		using MemoryStream rval = new();
		using(BinaryWriter writer = new(rval, System.Text.Encoding.UTF8, true))
		{
			writer.Write((ushort) 0);
			writer.Write((ushort) 1);
			writer.Write((ushort) frames.Count);

			int offset = _ICON_HEADER + (frames.Count * _ICON_ENTRY);
			foreach((int size, byte[] data) in frames)
			{
				writer.Write((byte) ((size >= 256) ? 0 : size));
				writer.Write((byte) ((size >= 256) ? 0 : size));
				writer.Write((byte) 0);
				writer.Write((byte) 0);
				writer.Write((ushort) 1);
				writer.Write((ushort) 32);
				writer.Write(data.Length);
				writer.Write(offset);
				offset += data.Length;
			}
			foreach((int _, byte[] data) in frames) { writer.Write(data); }
		}
		return rval.ToArray();
	}


	/// <summary>Resolves the icon of a window.</summary>
	/// <param name="window">Window.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the window; the original icon is restored with it.</param>
	private static void _ApplyWindowIcon(Window window, Theme theme, ThemeAdapterState state)
	{
		if(window.Icon is not Icon current) { return; }

		Icon rval = _ForWindow((Resolve(current, theme, window) as Icon) ?? current);
		if(rval != current) { window.Icon = rval; }

		state.OnRestore("icon", () =>
		{
			if(window.IsDisposed || (window.Icon is not Icon shown)) { return; }

			Icon original = _ForWindow((GetOriginal(shown) as Icon) ?? shown);
			if(original != shown) { window.Icon = original; }
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Resolves the images of a control for a theme.</summary>
	/// <param name="control">Control.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the control; the original images are restored with it.</param>
	/// <remarks>The images of buttons, image views and tab pages, the icon, menu and tool bar of windows and the context menu are
	///          resolved.</remarks>
	internal static void _Apply(Control control, Theme theme, ThemeAdapterState state)
	{
		if(control is Button or ImageView or TabPage) { _ApplyImage(control, theme, state); }

		if(control is Window window)
		{
			_ApplyWindowIcon(window, theme, state);
			if(window.Menu is MenuBar menu) { _ApplyMenu(menu.Items, theme, state); }
			if(window.ToolBar is ToolBar toolBar)
			{
				foreach(ToolItem i in toolBar.Items) { _ApplyImage(i, theme, state); }
			}
		}

		if(control.ContextMenu is ContextMenu context) { _ApplyMenu(context.Items, theme, state); }
	}


	/// <summary>Returns an icon that a window can show.</summary>
	/// <param name="icon">Icon.</param>
	/// <returns>Returns the icon itself if the platform has created it natively, otherwise an icon that is loaded from an icon file
	///          with the frames of the icon.</returns>
	/// <remarks>On WPF, Eto does not create a native image for icons that are made of frames, so windows would show no icon. The
	///          converted icon has the same original as the icon, so it is resolved like it.</remarks>
	internal static Icon _ForWindow(Icon icon)
	{
		if(icon.ControlObject is not null) { return icon; }

		lock(_WindowIcons)
		{
			if(_WindowIcons.TryGetValue(icon, out Icon? cached)) { return cached; }
		}

		byte[]? file = _ToIconFile(icon);
		if(file is null) { return icon; }

		Icon rval;
		try
		{
			rval = new Icon(new MemoryStream(file, false));
		}
		catch(Exception) { return icon; }

		Image original = GetOriginal(icon);
		lock(_Originals) { _Originals.AddOrUpdate(rval, original); }
		lock(_WindowIcons) { _WindowIcons.AddOrUpdate(icon, rval); }
		return rval;
	}


	/// <summary>Resolves the images of menu items and their sub items.</summary>
	/// <param name="items">Menu items.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the control the menu belongs to.</param>
	internal static void _ApplyMenu(IEnumerable<MenuItem> items, Theme theme, ThemeAdapterState state)
	{
		foreach(MenuItem i in items)
		{
			_ApplyImage(i, theme, state);
			if(i is ISubmenu submenu) { _ApplyMenu(submenu.Items, theme, state); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if dark images are lightened automatically for dark themes.</summary>
	/// <remarks><para>Single-colored dark images are inverted; in colored images, dark outlines (dark gray or black pixels and very dark
	///          colors) are lightened, so that they stay visible on a dark background. Images that have a registered dark variant are
	///          not changed. The default is <c>true</c>.</para>
	///          <para>Changes take effect when the theme is applied again.</para></remarks>
	public static bool AutoLighten
	{
		get { return _AutoLighten; }
		set { _AutoLighten = value; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads an image and its variants from an embedded resource.</summary>
	/// <param name="assembly">Assembly that contains the resource.</param>
	/// <param name="resourceName">Name of the resource, for example <c>DocWelder.Icons.save.png</c>.</param>
	/// <returns>Returns the image; an icon with two frames if there is a resource for twice the size.</returns>
	/// <remarks>A resource <c>save_dark.png</c> is registered as the dark variant, <c>save@2x.png</c> and <c>save_dark@2x.png</c> are
	///          used as frames for twice the size.</remarks>
	/// <exception cref="FileNotFoundException">Thrown when the resource does not exist.</exception>
	public static Image Load(Assembly assembly, string resourceName)
	{
		ArgumentNullException.ThrowIfNull(assembly);
		return _Load(m => assembly.GetManifestResourceStream(m), resourceName);
	}


	/// <summary>Loads an image and its variants from a file.</summary>
	/// <param name="fileName">File name, for example <c>icons/save.png</c>.</param>
	/// <returns>Returns the image; an icon with two frames if there is a file for twice the size.</returns>
	/// <remarks>A file <c>save_dark.png</c> in the same directory is registered as the dark variant, <c>save@2x.png</c> and
	///          <c>save_dark@2x.png</c> are used as frames for twice the size.</remarks>
	/// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
	public static Image Load(string fileName)
	{
		return _Load(m => (File.Exists(m) ? File.OpenRead(m) : null), fileName);
	}


	/// <summary>Loads a window icon and its dark variant from an embedded resource.</summary>
	/// <param name="assembly">Assembly that contains the resource.</param>
	/// <param name="resourceName">Name of the resource, for example <c>DocWelder.Icons.app.ico</c>.</param>
	/// <returns>Returns the icon.</returns>
	/// <remarks><para>An <c>.ico</c> resource keeps all the sizes it contains, so the title bar, the task bar and the window switcher
	///          each get a sharp image. A resource <c>app_dark.ico</c> is registered as the dark variant.</para>
	///          <para>PNG resources are loaded like <see cref="Load(Assembly, string)"/> and converted into an icon.</para></remarks>
	/// <exception cref="FileNotFoundException">Thrown when the resource does not exist.</exception>
	public static Icon LoadIcon(Assembly assembly, string resourceName)
	{
		return _ToIcon(Load(assembly, resourceName));
	}


	/// <summary>Loads a window icon and its dark variant from a file.</summary>
	/// <param name="fileName">File name, for example <c>icons/app.ico</c>.</param>
	/// <returns>Returns the icon.</returns>
	/// <remarks><para>An <c>.ico</c> file keeps all the sizes it contains, so the title bar, the task bar and the window switcher each
	///          get a sharp image. A file <c>app_dark.ico</c> in the same directory is registered as the dark variant.</para>
	///          <para>PNG files are loaded like <see cref="Load(string)"/> and converted into an icon.</para></remarks>
	/// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
	public static Icon LoadIcon(string fileName)
	{
		return _ToIcon(Load(fileName));
	}


	/// <summary>Sets the dark variant of an image.</summary>
	/// <param name="image">Image.</param>
	/// <param name="dark">Image that is shown instead in dark themes, NULL to remove the dark variant.</param>
	/// <remarks>Images that are shown in the title bar of windows should have an <see cref="Icon"/> as dark variant.</remarks>
	public static void SetDarkVariant(Image image, Image? dark)
	{
		ArgumentNullException.ThrowIfNull(image);

		lock(_DarkVariants)
		{
			if(dark is null)
			{
				_DarkVariants.Remove(image);
			}
			else { _DarkVariants.AddOrUpdate(image, dark); }
		}
	}


	/// <summary>Returns the dark variant of an image.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns the registered dark variant, NULL if there is none.</returns>
	public static Image? GetDarkVariant(Image image)
	{
		ArgumentNullException.ThrowIfNull(image);
		lock(_DarkVariants) { return (_DarkVariants.TryGetValue(image, out Image? rval) ? rval : null); }
	}


	/// <summary>Composes an image of an image and an overlay.</summary>
	/// <param name="image">Image.</param>
	/// <param name="overlay">Overlay that is drawn over the image, for example a small state symbol.</param>
	/// <returns>Returns the composed image.</returns>
	/// <remarks>When the composed image is resolved for a theme, both parts are resolved on their own (including their dark variants)
	///          and composed again.</remarks>
	public static Image Compose(Image image, Image overlay)
	{
		ArgumentNullException.ThrowIfNull(image);
		ArgumentNullException.ThrowIfNull(overlay);

		Bitmap rval = _Compose(image, overlay, image.Size);
		lock(_Overlays) { _Overlays.AddOrUpdate(rval, new _Overlay(image, overlay)); }
		return rval;
	}


	/// <summary>Returns the original image of a resolved image.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns the image that has been resolved to this image, or the image itself if it is an original image.</returns>
	public static Image GetOriginal(Image image)
	{
		ArgumentNullException.ThrowIfNull(image);
		lock(_Originals) { return (_Originals.TryGetValue(image, out Image? rval) ? rval : image); }
	}


	/// <summary>Resolves an image for a theme.</summary>
	/// <param name="image">Image; an image that has been resolved before is resolved from its original.</param>
	/// <param name="theme">Theme, NULL for the theme of the application.</param>
	/// <param name="source">Object that shows the image, passed to the <see cref="ThemeManager.ResolveImage"/> event.</param>
	/// <returns>Returns the image to show.</returns>
	public static Image Resolve(Image image, Theme? theme = null, object? source = null)
	{
		Image original = GetOriginal(image);
		theme ??= ThemeManager.Theme;

		_Overlay? overlay;
		lock(_Overlays) { _Overlays.TryGetValue(original, out overlay); }

		Image themed;
		if(overlay is not null)
		{
			themed = _ResolveOverlay(overlay, original, theme, source);
		}
		else if(theme.IsDark)
		{
			themed = (GetDarkVariant(original) ?? (_AutoLighten ? _GetLightImage(original) : original));
		}
		else { themed = original; }

		Image rval = ThemeManager._OnResolveImage(source, original, theme, themed);
		if(rval != original)
		{
			lock(_Originals) { _Originals.AddOrUpdate(rval, original); }
		}
		return rval;
	}
}
