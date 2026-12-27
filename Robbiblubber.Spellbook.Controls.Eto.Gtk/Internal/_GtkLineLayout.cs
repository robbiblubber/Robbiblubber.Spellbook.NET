namespace Robbiblubber.Spellbook.Controls;

using System.Text;

using Eto.Drawing;
using Eto.GtkSharp;

using GtkWidget = Gtk.Widget;



/// <summary>This class lays out lines of an editor with Pango.</summary>
/// <remarks>Pango counts in bytes of the UTF-8 text; the class converts them to character positions.</remarks>
internal sealed class _GtkLineLayout: _LineLayout
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Layout.</summary>
	private readonly Pango.Layout _Layout;

	/// <summary>Rows.</summary>
	private readonly Pango.LayoutLine[] _Lines;

	/// <summary>Format.</summary>
	private readonly _LineFormat _Format;

	/// <summary>Length of the text.</summary>
	private readonly int _Length;

	/// <summary>Byte positions of the characters and of the end, NULL if every character has one byte.</summary>
	private readonly int[]? _Bytes = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="widget">Widget that shows the line.</param>
	/// <param name="text">Text.</param>
	/// <param name="format">Format.</param>
	/// <param name="runs">Colored parts in ascending order.</param>
	internal _GtkLineLayout(GtkWidget widget, string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		using Pango.AttrList attributes = new();
		using Pango.TabArray tabs = new(1, false);

		text = _Clean(text);
		_Format = format;
		_Length = text.Length;
		if(Encoding.UTF8.GetByteCount(text) != text.Length) { _Bytes = _GetBytes(text); }

		_Layout = widget.CreatePangoLayout(string.Empty);
		_Layout.FontDescription = format.Font.ToPango();
		_Layout.AutoDir = false;
		_Layout.SetText(text);

		_Insert(attributes, 0, text.Length, new _TextRun(0, 0, format.Color));
		foreach(_TextRun i in runs) { _Insert(attributes, i.Start, i.Start + i.Length, i); }
		_Layout.Attributes = attributes;

		tabs.SetTab(0, Pango.TabAlign.Left, _ToPango(format.TabWidth));
		_Layout.Tabs = tabs;

		if(format.WrapWidth is float width)
		{
			_Layout.Wrap = Pango.WrapMode.WordChar;
			_Layout.Width = _ToPango(Math.Max(1f, width));
		}
		_Lines = _Layout.LinesReadOnly;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces characters that Pango would not accept or treat as line breaks.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns a text of the same length.</returns>
	private static string _Clean(string text)
	{
		StringBuilder? rval = null;

		for(int i = 0; i < text.Length; i++)
		{
			bool pair = (char.IsHighSurrogate(text[i]) && (i < (text.Length - 1)) && char.IsLowSurrogate(text[i + 1]));

			if(pair) { i++; continue; }
			if(((text[i] < ' ') && (text[i] != '\t')) || (text[i] == '\u2028') || (text[i] == '\u2029') || char.IsSurrogate(text[i]))
			{
				rval ??= new StringBuilder(text);
				rval[i] = '\uFFFD';
			}
		}
		return (rval?.ToString() ?? text);
	}


	/// <summary>Gets the byte positions of the characters of a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the positions, with the end of the text as last element.</returns>
	private static int[] _GetBytes(string text)
	{
		int[] rval = new int[text.Length + 1];
		int position = 0;

		for(int i = 0; i < text.Length; i++)
		{
			rval[i] = position;
			if(char.IsHighSurrogate(text[i]))
			{
				rval[++i] = position;
				position += 4;
			}
			else { position += ((text[i] < 0x80) ? 1 : ((text[i] < 0x800) ? 2 : 3)); }
		}
		rval[text.Length] = position;

		return rval;
	}


	/// <summary>Converts a length to Pango units.</summary>
	/// <param name="value">Length.</param>
	/// <returns>Returns the length in Pango units.</returns>
	private static int _ToPango(float value)
	{
		return (int) Math.Round(value * Pango.Scale.PangoScale);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the byte position of a character.</summary>
	/// <param name="index">Character position.</param>
	/// <returns>Returns the byte position.</returns>
	private int _ToByte(int index)
	{
		return ((_Bytes is null) ? index : _Bytes[index]);
	}


	/// <summary>Gets the character at a byte position.</summary>
	/// <param name="position">Byte position.</param>
	/// <returns>Returns the character position.</returns>
	private int _ToIndex(int position)
	{
		int rval;

		if(_Bytes is null) { return position; }

		rval = Array.BinarySearch(_Bytes, position);
		if(rval < 0) { return ~rval; }

		while((rval > 0) && (_Bytes[rval - 1] == position)) { rval--; }
		return rval;
	}


	/// <summary>Adds the attributes of a part of the text.</summary>
	/// <param name="attributes">Attributes.</param>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="run">Format of the text.</param>
	private void _Insert(Pango.AttrList attributes, int start, int end, _TextRun run)
	{
		if(end <= start) { return; }

		_Insert(attributes, start, end, new Pango.AttrForeground((ushort) (run.Color.R * ushort.MaxValue), (ushort) (run.Color.G * ushort.MaxValue), (ushort) (run.Color.B * ushort.MaxValue)));
		if(run.Font is not null) { _Insert(attributes, start, end, new Pango.AttrFontDesc(run.Font.ToPango())); }
		if(run.Underline) { _Insert(attributes, start, end, new Pango.AttrUnderline(Pango.Underline.Single)); }
		if(run.Strikethrough) { _Insert(attributes, start, end, new Pango.AttrStrikethrough(true)); }
	}


	/// <summary>Adds an attribute for a part of the text and releases it.</summary>
	/// <param name="attributes">Attributes.</param>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="attribute">Attribute.</param>
	private void _Insert(Pango.AttrList attributes, int start, int end, Pango.Attribute attribute)
	{
		attribute.StartIndex = (uint) _ToByte(start);
		attribute.EndIndex = (uint) _ToByte(end);
		attributes.Change(attribute);
		attribute.Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _LineLayout                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override int _RowCount
	{
		get { return Math.Max(1, _Lines.Length); }
	}


	/// <inheritdoc/>
	internal override float _Width
	{
		get
		{
			_Layout.GetSize(out int width, out _);
			return ((float) width / (float) Pango.Scale.PangoScale);
		}
	}


	/// <inheritdoc/>
	internal override int _GetRowStart(int row)
	{
		return ((_Lines.Length == 0) ? 0 : _ToIndex(_Lines[row].StartIndex));
	}


	/// <inheritdoc/>
	internal override float _GetX(int row, int index)
	{
		if(_Lines.Length == 0) { return 0f; }
		return ((float) _Lines[row].IndexToX(_ToByte(index), false) / (float) Pango.Scale.PangoScale);
	}


	/// <inheritdoc/>
	internal override int _GetIndex(int row, float x)
	{
		int rval;

		if((_Lines.Length == 0) || (_Length == 0)) { return 0; }
		if(x < 0f) { return _GetRowStart(row); }

		_Lines[row].XToIndex(_ToPango(x), out int position, out int trailing);
		rval = _ToIndex(position);

		for(int i = 0; (i < trailing) && (rval < _Length); i++)
		{
			rval++;
			if((_Bytes is not null) && (rval < _Length) && (_Bytes[rval] == _Bytes[rval - 1])) { rval++; }
		}
		return rval;
	}


	/// <inheritdoc/>
	internal override IEnumerable<(float X, float Width)> _GetAreas(int row, int start, int end)
	{
		if((_Lines.Length == 0) || (end <= start)) { yield break; }

		int[] ranges = _Lines[row].GetXRanges(_ToByte(start), _ToByte(end));
		for(int i = 0; i < (ranges.Length - 1); i += 2)
		{
			yield return ((float) ranges[i] / (float) Pango.Scale.PangoScale, (float) (ranges[i + 1] - ranges[i]) / (float) Pango.Scale.PangoScale);
		}
	}


	/// <inheritdoc/>
	internal override void _Draw(Graphics g, int row, float x, float y)
	{
		if((_Lines.Length == 0) || (g.ControlObject is not Cairo.Context context)) { return; }

		context.MoveTo(x, y + _Format.Baseline);
		Pango.CairoHelper.ShowLayoutLine(context, _Lines[row]);
		context.NewPath();
	}


	/// <inheritdoc/>
	public override void Dispose()
	{
		_Layout.Dispose();
	}
}
