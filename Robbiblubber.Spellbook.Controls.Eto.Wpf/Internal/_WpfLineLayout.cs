namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;
using System.Runtime.Versioning;

using Eto.Drawing;
using Eto.Wpf;
using Eto.Wpf.Drawing;

using Wpf = System.Windows;
using WpfMedia = System.Windows.Media;
using WpfText = System.Windows.Media.TextFormatting;



/// <summary>This class lays out lines of an editor with the text formatter of WPF.</summary>
[SupportedOSPlatform("windows")]
internal sealed class _WpfLineLayout: _LineLayout
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text formatter; it renders text on whole pixels, which keeps small fixed-width fonts sharp.</summary>
	[ThreadStatic]
	private static WpfText.TextFormatter? _Formatter;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Rows.</summary>
	private readonly List<WpfText.TextLine> _Lines = new();

	/// <summary>Row starts.</summary>
	private readonly List<int> _Starts = new();

	/// <summary>Format.</summary>
	private readonly _LineFormat _Format;

	/// <summary>Length of the text.</summary>
	private readonly int _Length;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="visual">Element that shows the line.</param>
	/// <param name="text">Text.</param>
	/// <param name="format">Format.</param>
	/// <param name="runs">Colored parts in ascending order.</param>
	internal _WpfLineLayout(WpfMedia.Visual visual, string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		double pixels = WpfMedia.VisualTreeHelper.GetDpi(visual).PixelsPerDip;
		_Source source = new(text, format, runs, pixels);
		_ParagraphProperties properties = new(source._GetProperties(new _TextRun(0, 0, format.Color)), format);
		int position = 0;

		_Formatter ??= WpfText.TextFormatter.Create(WpfMedia.TextFormattingMode.Display);
		_Format = format;
		_Length = text.Length;

		do
		{
			WpfText.TextLine line = _Formatter.FormatLine(source, position, (format.WrapWidth ?? 0f), properties, null);

			_Lines.Add(line);
			_Starts.Add(position);
			position += line.Length;
		}
		while(position < text.Length);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the end of a row.</summary>
	/// <param name="row">Row index.</param>
	/// <returns>Returns the position after the last character of the row.</returns>
	private int _GetRowEnd(int row)
	{
		return ((row < (_Starts.Count - 1)) ? _Starts[row + 1] : _Length);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _LineLayout                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override int _RowCount
	{
		get { return _Lines.Count; }
	}


	/// <inheritdoc/>
	internal override float _Width
	{
		get { return (float) _Lines.Max(m => m.WidthIncludingTrailingWhitespace); }
	}


	/// <inheritdoc/>
	internal override int _GetRowStart(int row)
	{
		return _Starts[row];
	}


	/// <inheritdoc/>
	internal override float _GetX(int row, int index)
	{
		int end = _GetRowEnd(row);

		if((index >= end) && (end > _Starts[row])) { return (float) _Lines[row].GetDistanceFromCharacterHit(new WpfText.CharacterHit(end - 1, 1)); }
		return (float) _Lines[row].GetDistanceFromCharacterHit(new WpfText.CharacterHit(Math.Max(_Starts[row], Math.Min(index, end)), 0));
	}


	/// <inheritdoc/>
	internal override int _GetIndex(int row, float x)
	{
		WpfText.CharacterHit hit = _Lines[row].GetCharacterHitFromDistance(Math.Max(0f, x));
		return Math.Clamp(hit.FirstCharacterIndex + hit.TrailingLength, _Starts[row], _GetRowEnd(row));
	}


	/// <inheritdoc/>
	internal override IEnumerable<(float X, float Width)> _GetAreas(int row, int start, int end)
	{
		if(end <= start) { yield break; }

		foreach(WpfText.TextBounds i in _Lines[row].GetTextBounds(start, end - start)) { yield return ((float) i.Rectangle.X, (float) i.Rectangle.Width); }
	}


	/// <inheritdoc/>
	internal override void _Draw(Graphics g, int row, float x, float y)
	{
		if(g.ControlObject is not WpfMedia.DrawingContext context) { return; }
		_Lines[row].Draw(context, new Wpf.Point(x, y + _Format.Baseline - _Lines[row].Baseline), WpfText.InvertAxes.None);
	}


	/// <inheritdoc/>
	public override void Dispose()
	{
		foreach(WpfText.TextLine i in _Lines) { i.Dispose(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Source                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class provides the text of a line to the text formatter.</summary>
	private sealed class _Source: WpfText.TextSource
	{
		/// <summary>Text.</summary>
		private readonly string _Text;

		/// <summary>Format.</summary>
		private readonly _LineFormat _Format;

		/// <summary>Colored parts.</summary>
		private readonly IReadOnlyList<_TextRun> _Runs;

		/// <summary>Properties by format.</summary>
		private readonly Dictionary<_TextRun, _RunProperties> _Properties = new();


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="text">Text.</param>
		/// <param name="format">Format.</param>
		/// <param name="runs">Colored parts in ascending order.</param>
		/// <param name="pixelsPerDip">Pixels per device-independent pixel.</param>
		internal _Source(string text, _LineFormat format, IReadOnlyList<_TextRun> runs, double pixelsPerDip)
		{
			_Text = text;
			_Format = format;
			_Runs = runs;
			PixelsPerDip = pixelsPerDip;
		}


		/// <summary>Gets the properties for a format.</summary>
		/// <param name="run">Format.</param>
		/// <returns>Returns the properties.</returns>
		internal _RunProperties _GetProperties(_TextRun run)
		{
			run = run with { Start = 0, Length = 0 };
			if(!_Properties.TryGetValue(run, out _RunProperties? rval))
			{
				rval = new _RunProperties((run.Font ?? _Format.Font), run, PixelsPerDip);
				_Properties.Add(run, rval);
			}
			return rval;
		}


		/// <inheritdoc/>
		public override WpfText.TextRun GetTextRun(int textSourceCharacterIndex)
		{
			int end = _Text.Length;

			if(textSourceCharacterIndex >= _Text.Length) { return new WpfText.TextEndOfParagraph(1); }

			foreach(_TextRun i in _Runs)
			{
				if((i.Start + i.Length) <= textSourceCharacterIndex) { continue; }
				if(i.Start > textSourceCharacterIndex) { end = i.Start; break; }

				return new WpfText.TextCharacters(_Text, textSourceCharacterIndex, i.Start + i.Length - textSourceCharacterIndex, _GetProperties(i));
			}
			return new WpfText.TextCharacters(_Text, textSourceCharacterIndex, end - textSourceCharacterIndex, _GetProperties(new _TextRun(0, 0, _Format.Color)));
		}


		/// <inheritdoc/>
		public override WpfText.TextSpan<WpfText.CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
		{
			return new WpfText.TextSpan<WpfText.CultureSpecificCharacterBufferRange>(textSourceCharacterIndexLimit,
						new WpfText.CultureSpecificCharacterBufferRange(CultureInfo.CurrentUICulture, new WpfText.CharacterBufferRange(_Text, 0, textSourceCharacterIndexLimit)));
		}


		/// <inheritdoc/>
		public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
		{
			return textSourceCharacterIndex;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _RunProperties                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class describes the font and the color of a part of a line.</summary>
	private sealed class _RunProperties: WpfText.TextRunProperties
	{
		/// <summary>Typeface.</summary>
		private readonly WpfMedia.Typeface _Typeface;

		/// <summary>Font size.</summary>
		private readonly double _Size;

		/// <summary>Brush.</summary>
		private readonly WpfMedia.Brush _Brush;

		/// <summary>Decorations.</summary>
		private readonly Wpf.TextDecorationCollection? _Decorations;


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="font">Font.</param>
		/// <param name="run">Format.</param>
		/// <param name="pixelsPerDip">Pixels per device-independent pixel.</param>
		internal _RunProperties(Font font, _TextRun run, double pixelsPerDip)
		{
			FontHandler handler = (FontHandler) font.Handler;
			WpfMedia.SolidColorBrush brush = new(run.Color.ToWpf());

			brush.Freeze();
			_Typeface = handler.WpfTypeface;
			_Size = handler.WpfSize;
			_Brush = brush;
			if(run.Underline || run.Strikethrough)
			{
				_Decorations = new Wpf.TextDecorationCollection();
				if(run.Underline) { _Decorations.Add(Wpf.TextDecorations.Underline); }
				if(run.Strikethrough) { _Decorations.Add(Wpf.TextDecorations.Strikethrough); }
			}
			PixelsPerDip = pixelsPerDip;
		}


		/// <inheritdoc/>
		public override WpfMedia.Brush? BackgroundBrush
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public override CultureInfo CultureInfo
		{
			get { return CultureInfo.CurrentUICulture; }
		}


		/// <inheritdoc/>
		public override double FontHintingEmSize
		{
			get { return _Size; }
		}


		/// <inheritdoc/>
		public override double FontRenderingEmSize
		{
			get { return _Size; }
		}


		/// <inheritdoc/>
		public override WpfMedia.Brush ForegroundBrush
		{
			get { return _Brush; }
		}


		/// <inheritdoc/>
		public override Wpf.TextDecorationCollection? TextDecorations
		{
			get { return _Decorations; }
		}


		/// <inheritdoc/>
		public override WpfMedia.TextEffectCollection? TextEffects
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public override WpfMedia.Typeface Typeface
		{
			get { return _Typeface; }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _ParagraphProperties                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class describes the wrapping and the tabs of a line.</summary>
	private sealed class _ParagraphProperties: WpfText.TextParagraphProperties
	{
		/// <summary>Default properties.</summary>
		private readonly WpfText.TextRunProperties _Default;

		/// <summary>Format.</summary>
		private readonly _LineFormat _Format;


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="properties">Default properties.</param>
		/// <param name="format">Format.</param>
		internal _ParagraphProperties(WpfText.TextRunProperties properties, _LineFormat format)
		{
			_Default = properties;
			_Format = format;
		}


		/// <inheritdoc/>
		public override double DefaultIncrementalTab
		{
			get { return _Format.TabWidth; }
		}


		/// <inheritdoc/>
		public override WpfText.TextRunProperties DefaultTextRunProperties
		{
			get { return _Default; }
		}


		/// <inheritdoc/>
		public override bool FirstLineInParagraph
		{
			get { return false; }
		}


		/// <inheritdoc/>
		public override Wpf.FlowDirection FlowDirection
		{
			get { return Wpf.FlowDirection.LeftToRight; }
		}


		/// <inheritdoc/>
		public override double Indent
		{
			get { return 0.0; }
		}


		/// <inheritdoc/>
		public override double LineHeight
		{
			get { return 0.0; }
		}


		/// <inheritdoc/>
		public override Wpf.TextAlignment TextAlignment
		{
			get { return Wpf.TextAlignment.Left; }
		}


		/// <inheritdoc/>
		public override WpfText.TextMarkerProperties? TextMarkerProperties
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public override Wpf.TextWrapping TextWrapping
		{
			get { return ((_Format.WrapWidth is null) ? Wpf.TextWrapping.NoWrap : Wpf.TextWrapping.Wrap); }
		}
	}
}
