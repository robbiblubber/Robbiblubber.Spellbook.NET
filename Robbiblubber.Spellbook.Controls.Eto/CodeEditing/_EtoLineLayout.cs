namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class lays out lines with the drawing functions of Eto.Forms, for platforms without an own implementation.</summary>
/// <remarks>The text is measured in pieces of the same format, from left to right. This is slower than the text engines of the
///          platforms and does not support right-to-left text.</remarks>
internal sealed class _EtoLineLayout: _LineLayout
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text.</summary>
	private readonly string _Text;

	/// <summary>Format.</summary>
	private readonly _LineFormat _Format;

	/// <summary>Row starts.</summary>
	private readonly List<int> _Rows = new() { 0 };

	/// <summary>Pieces of the line.</summary>
	private readonly List<_Piece> _Pieces = new();

	/// <summary>Width of the widest row.</summary>
	private float _MaxWidth = 0f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	/// <param name="format">Format.</param>
	/// <param name="runs">Colored parts in ascending order.</param>
	internal _EtoLineLayout(string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		int position = 0;

		_Text = text;
		_Format = format;

		foreach(_TextRun i in runs)
		{
			_Add(position, i.Start, new _TextRun(0, 0, format.Color));
			_Add(i.Start, i.Start + i.Length, i);
			position = i.Start + i.Length;
		}
		_Add(position, text.Length, new _TextRun(0, 0, format.Color));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Measures a part of the text without tabs.</summary>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="run">Format of the text.</param>
	/// <returns>Returns the width.</returns>
	private float _Measure(int start, int end, _TextRun run)
	{
		return ((end > start) ? _TextMetrics._Measure((run.Font ?? _Format.Font), _Text.Substring(start, end - start)).Width : 0f);
	}


	/// <summary>Gets the right side of the last piece in the current row.</summary>
	/// <returns>Returns the distance from the left side of the row.</returns>
	private float _GetEnd()
	{
		return (((_Pieces.Count > 0) && (_Pieces[^1].Row == (_Rows.Count - 1))) ? (_Pieces[^1].X + _Pieces[^1].Width) : 0f);
	}


	/// <summary>Adds a part of the text.</summary>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="run">Format of the text.</param>
	private void _Add(int start, int end, _TextRun run)
	{
		while(start < end)
		{
			float x = _GetEnd();
			bool tab = (_Text[start] == '\t');
			int stop = start + 1;
			float width;

			if(!tab)
			{
				while((stop < end) && (_Text[stop] != '\t')) { stop++; }
			}
			width = (tab ? ((((float) Math.Floor((x + 0.5f) / _Format.TabWidth) + 1f) * _Format.TabWidth) - x) : _Measure(start, stop, run));

			if((_Format.WrapWidth is float wrap) && ((x + width) > wrap) && ((x > 0f) || (stop > (start + 1))))
			{
				int fit = (tab ? start : _Fit(start, stop, wrap - x, run));
				int space = ((fit > start) ? _Text.LastIndexOf(' ', fit - 1, fit - start) : -1);

				if(space >= start) { fit = space + 1; }
				else if(x > 0f) { fit = start; }
				else if(fit == start) { fit = start + (char.IsHighSurrogate(_Text[start]) && (stop > (start + 1)) ? 2 : 1); }

				if(fit > start) { _Pieces.Add(new _Piece(_Rows.Count - 1, start, fit, x, _Measure(start, fit, run), run)); }
				_MaxWidth = Math.Max(_MaxWidth, _GetEnd());
				if(fit < _Text.Length) { _Rows.Add(fit); }
				start = fit;
				continue;
			}

			_Pieces.Add(new _Piece(_Rows.Count - 1, start, stop, x, width, run));
			_MaxWidth = Math.Max(_MaxWidth, x + width);
			start = stop;
		}
	}


	/// <summary>Gets the end of the text that fits into a width.</summary>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="width">Width.</param>
	/// <param name="run">Format of the text.</param>
	/// <returns>Returns the end position.</returns>
	private int _Fit(int start, int end, float width, _TextRun run)
	{
		int low = start;
		int high = end;

		while(low < high)
		{
			int middle = (low + high + 1) / 2;
			if(_Measure(start, middle, run) <= width) { low = middle; } else { high = middle - 1; }
		}
		if((low > start) && (low < _Text.Length) && char.IsLowSurrogate(_Text[low])) { low--; }

		return low;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _LineLayout                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override int _RowCount
	{
		get { return _Rows.Count; }
	}


	/// <inheritdoc/>
	internal override float _Width
	{
		get { return _MaxWidth; }
	}


	/// <inheritdoc/>
	internal override int _GetRowStart(int row)
	{
		return _Rows[row];
	}


	/// <inheritdoc/>
	internal override float _GetX(int row, int index)
	{
		float rval = 0f;

		foreach(_Piece i in _Pieces)
		{
			if(i.Row != row) { continue; }
			if(index >= i.End) { rval = i.X + i.Width; continue; }
			if(index > i.Start) { return i.X + _Measure(i.Start, index, i.Run); }
			return i.X;
		}
		return rval;
	}


	/// <inheritdoc/>
	internal override int _GetIndex(int row, float x)
	{
		int rval = _Rows[row];

		foreach(_Piece i in _Pieces)
		{
			if(i.Row != row) { continue; }
			if(x >= (i.X + i.Width)) { rval = i.End; continue; }

			int index = ((_Text[i.Start] == '\t') ? i.Start : _Fit(i.Start, i.End, x - i.X, i.Run));
			int next = Math.Min(i.End, index + (((index < _Text.Length) && char.IsHighSurrogate(_Text[index])) ? 2 : 1));
			float left = _GetX(row, index);
			float right = _GetX(row, next);

			return ((x > ((left + right) / 2f)) ? next : index);
		}
		return rval;
	}


	/// <inheritdoc/>
	internal override IEnumerable<(float X, float Width)> _GetAreas(int row, int start, int end)
	{
		float left = _GetX(row, start);
		float right = _GetX(row, end);

		return ((right > left) ? new (float, float)[] { (left, right - left) } : Array.Empty<(float, float)>());
	}


	/// <inheritdoc/>
	internal override void _Draw(Graphics g, int row, float x, float y)
	{
		foreach(_Piece i in _Pieces)
		{
			if(i.Row != row) { continue; }

			Font font = (i.Run.Font ?? _Format.Font);
			if(_Text[i.Start] != '\t') { g.DrawText(font, i.Run.Color, x + i.X, y + _Format.Baseline - font.Baseline, _Text.Substring(i.Start, i.End - i.Start)); }
			if(i.Run.Underline) { g.FillRectangle(i.Run.Color, x + i.X, y + _Format.Baseline + 1f, i.Width, 1f); }
			if(i.Run.Strikethrough) { g.FillRectangle(i.Run.Color, x + i.X, y + _Format.Baseline - (font.XHeight / 2f), i.Width, 1f); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [struct] _Piece                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This structure describes a piece of a row.</summary>
	/// <param name="Row">Row index.</param>
	/// <param name="Start">Start position.</param>
	/// <param name="End">End position.</param>
	/// <param name="X">Distance from the left side of the row.</param>
	/// <param name="Width">Width.</param>
	/// <param name="Run">Format of the text.</param>
	private readonly record struct _Piece(int Row, int Start, int End, float X, float Width, _TextRun Run);
}
