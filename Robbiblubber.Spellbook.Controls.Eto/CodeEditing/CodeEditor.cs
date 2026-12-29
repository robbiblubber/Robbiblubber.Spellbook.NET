namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.CodeEditorColors._Slot;



/// <summary>This class implements a self-drawn text editor with syntax colors, line numbers and customizable colors.</summary>
/// <remarks><para>The editor draws its text with the text engine of the platform, but only the visible lines, so that large texts stay
///          fast. It follows the theme of the window or its own theme (<see cref="Colors"/>).</para>
///          <para>Set a <see cref="Tokenizer"/> to color the text. Only the lines down to the last visible one are tokenized.</para>
///          <para>Positions are character offsets in the <see cref="Text"/>. Line breaks are always <c>\n</c>, so a line break counts
///          as one character; text copied to the clipboard has the line breaks of the operating system.</para>
///          <para>The editor implements <see cref="IEditable"/> and therefore works with an <see cref="EditCommandProvider"/>.</para>
///          </remarks>
/// <example><code>
/// CodeEditor editor = new() { Tokenizer = new SqlTokenizer(), ShowLineNumbers = true };
/// editor.Text = File.ReadAllText(path);
/// </code></example>
public class CodeEditor: Drawable, IThemedControl, IEditable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Width of the scroll bars.</summary>
	private const float _SCROLLBAR_WIDTH = 12f;

	/// <summary>Minimum length of a scroll bar thumb.</summary>
	private const float _MINIMUM_THUMB = 20f;

	/// <summary>Space between the left side or the line numbers and the text.</summary>
	private const float _TEXT_PADDING = 6f;

	/// <summary>Space on the left and right side of the line numbers.</summary>
	private const float _NUMBER_PADDING = 8f;

	/// <summary>Minimum number of digits the line numbers have space for.</summary>
	private const int _MINIMUM_DIGITS = 3;

	/// <summary>Number of rows scrolled by a mouse wheel step.</summary>
	private const int _WHEEL_ROWS = 3;

	/// <summary>Distance scrolled horizontally by a mouse wheel step.</summary>
	private const float _WHEEL_WIDTH = 48f;

	/// <summary>Number of laid out lines that are kept.</summary>
	private const int _MAX_LAYOUTS = 400;

	/// <summary>Blink interval of the cursor in seconds.</summary>
	private const double _BLINK_INTERVAL = 0.53;

	/// <summary>Interval in seconds at which the editor scrolls while the mouse selects outside of the text.</summary>
	private const double _SCROLL_INTERVAL = 0.05;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text.</summary>
	private readonly _TextBuffer _Buffer = new();

	/// <summary>Information about the lines.</summary>
	private readonly List<_EditorLine> _Lines = new() { new _EditorLine() };

	/// <summary>Lines that have a layout, in the order they have been laid out.</summary>
	private readonly Queue<_EditorLine> _LaidOut = new();

	/// <summary>Number of lines whose tokenizer states are valid.</summary>
	private int _ValidStates = 0;

	/// <summary>Format of the lines, NULL if it has to be created.</summary>
	private _LineFormat? _Format = null;

	/// <summary>Font, NULL for the default font.</summary>
	private Font? _Font = null;

	/// <summary>Default font.</summary>
	private Font? _DefaultFont = null;

	/// <summary>Font in the size of the zoom factor, NULL if it has to be created.</summary>
	private Font? _ZoomedFont = null;

	/// <summary>Zoom factor.</summary>
	private float _Zoom = 1f;

	/// <summary>Zoom steps of the mouse wheel.</summary>
	private readonly _ZoomSteps _Steps = new();

	/// <summary>Width of a digit.</summary>
	private float _CharWidth = 8f;

	/// <summary>Height of a row.</summary>
	private float _RowHeight = 16f;

	/// <summary>Width of the widest line that has been laid out.</summary>
	private float _MeasuredWidth = 0f;

	/// <summary>Largest number of columns, NULL if it has to be calculated.</summary>
	private int? _MaxColumns = null;

	/// <summary>Position where the selection starts.</summary>
	private int _Anchor = 0;

	/// <summary>Position of the cursor, where the selection ends.</summary>
	private int _Caret = 0;

	/// <summary>Determines if the cursor is shown at the end of a row and not at the start of the next one.</summary>
	private bool _CaretAtRowEnd = false;

	/// <summary>Horizontal position the cursor keeps when it moves up and down, NULL if it is not moving.</summary>
	private float? _GoalX = null;

	/// <summary>First visible row.</summary>
	private (int Line, int Row) _Top = (0, 0);

	/// <summary>Horizontal scroll position.</summary>
	private float _ScrollX = 0f;

	/// <summary>Determines if the text is scrolled to the cursor as soon as the editor has its size.</summary>
	private bool _ScrollPending = false;

	/// <summary>Visible part of the text at the last painting.</summary>
	private ((int Line, int Row) Top, float ScrollX, float Zoom, bool WordWrap, float GutterWidth, Size Size) _PaintedView = default;

	/// <summary>Text that is being composed with an input method.</summary>
	private string _Composition = string.Empty;

	/// <summary>Determines if the text cannot be changed by the user.</summary>
	private bool _ReadOnly = false;

	/// <summary>Determines if lines are wrapped.</summary>
	private bool _WordWrap = false;

	/// <summary>Determines if line numbers are shown.</summary>
	private bool _ShowLineNumbers = true;

	/// <summary>Determines if the line with the cursor is highlighted.</summary>
	private bool _HighlightCurrentLine = true;

	/// <summary>Determines if the user can change the zoom factor.</summary>
	private bool _AllowZoom = true;

	/// <summary>Determines if the border is shown.</summary>
	private bool _ShowBorder = true;

	/// <summary>Number of columns of a tab.</summary>
	private int _TabSize = 4;

	/// <summary>Tokenizer.</summary>
	private ICodeTokenizer? _Tokenizer = null;

	/// <summary>Position of the mouse on the vertical thumb while it is dragged, NULL if it is not dragged.</summary>
	private float? _VerticalGrip = null;

	/// <summary>Position of the mouse on the horizontal thumb while it is dragged, NULL if it is not dragged.</summary>
	private float? _HorizontalGrip = null;

	/// <summary>Number of clicks at the same position, 0 if the mouse is not selecting.</summary>
	private int _Selecting = 0;

	/// <summary>Word or line the selection has been started with.</summary>
	private (int Start, int End) _SelectionOrigin = (0, 0);

	/// <summary>Last position of the mouse.</summary>
	private PointF _Mouse = PointF.Empty;

	/// <summary>Counter of double and triple clicks.</summary>
	private readonly _ClickCounter _Clicks = new();

	/// <summary>Timer that lets the cursor blink.</summary>
	private readonly UITimer _BlinkTimer;

	/// <summary>Timer that scrolls while the mouse selects outside of the text.</summary>
	private readonly UITimer _ScrollTimer;

	/// <summary>Determines if the blinking cursor is visible.</summary>
	private bool _CaretVisible = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public CodeEditor(): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		Colors = new CodeEditorColors();
		Colors.Changed += _Colors_Changed;
		_Buffer._Changed += _Buffer_Changed;

		_BlinkTimer = new UITimer() { Interval = _BLINK_INTERVAL };
		_BlinkTimer.Elapsed += _BlinkTimer_Elapsed;
		_ScrollTimer = new UITimer() { Interval = _SCROLL_INTERVAL };
		_ScrollTimer.Elapsed += _ScrollTimer_Elapsed;

		CanFocus = true;
		Cursor = Cursors.IBeam;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the width of the border.</summary>
	private float _BorderWidth
	{
		get { return (_ShowBorder ? 1f : 0f); }
	}


	/// <summary>Gets the width of the line numbers.</summary>
	private float _GutterWidth
	{
		get
		{
			_GetFormat();
			return (_ShowLineNumbers ? (float) Math.Ceiling((Math.Max(_MINIMUM_DIGITS, _Buffer._LineCount.ToString().Length) * _CharWidth) + (2f * _NUMBER_PADDING)) : 0f);
		}
	}


	/// <summary>Gets if the text can be changed by the user.</summary>
	private bool _CanEdit
	{
		get { return (Enabled && !_ReadOnly); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the format of the lines.</summary>
	/// <returns>Returns the format.</returns>
	private _LineFormat _GetFormat()
	{
		if(_Format is null)
		{
			Font font = _GetZoomedFont();
			SizeF size = _TextMetrics._Measure(font, "0000000000");
			float scale = ((font.LineHeight > 0f) ? (size.Height / font.LineHeight) : 1f);

			_CharWidth = Math.Max(1f, size.Width / 10f);
			_RowHeight = Math.Max(1f, (float) Math.Ceiling(size.Height));
			_Format = new _LineFormat(font, Colors._Get(Slot.FORE_COLOR), _CharWidth * _TabSize, null, (float) Math.Round(font.Baseline * scale));
			if(_WordWrap) { _Format = _Format with { WrapWidth = Math.Max(_CharWidth, _GetTextWidth()) }; }
		}
		return _Format;
	}


	/// <summary>Gets the font in the size of the zoom factor.</summary>
	/// <returns>Returns the font.</returns>
	private Font _GetZoomedFont()
	{
		if(_Zoom == 1f) { return Font; }
		return (_ZoomedFont ??= new Font(Font.Typeface, Font.Size * _Zoom, Font.FontDecoration));
	}


	/// <summary>Discards the font in the size of the zoom factor.</summary>
	private void _ClearZoomedFont()
	{
		_ZoomedFont?.Dispose();
		_ZoomedFont = null;
	}


	/// <summary>Sets the zoom factor.</summary>
	/// <param name="zoom">Zoom factor.</param>
	/// <param name="y">Vertical position in the control whose line stays in place.</param>
	private void _SetZoom(float zoom, float y)
	{
		zoom = _ZoomSteps._Limit(zoom);
		if(zoom == _Zoom) { return; }

		_GetFormat();
		int line = _MoveRows(_Top, Math.Max(0, (int) Math.Floor((y - _BorderWidth) / _RowHeight))).Line;

		_ScrollX *= zoom / _Zoom;
		_Zoom = zoom;
		_GoalX = null;
		_ClearZoomedFont();
		_ClearLayouts(true);

		_GetFormat();
		_Top = _MoveRows((line, 0), -Math.Max(0, (int) Math.Floor((y - _BorderWidth) / _RowHeight)));
		_ClampScroll();
		_OnZoomChanged(EventArgs.Empty);
	}


	/// <summary>Gets the vertical position that stays in place when the zoom factor is changed without the mouse.</summary>
	/// <returns>Returns the position of the cursor, or the top if the cursor is not visible.</returns>
	private float _GetZoomY()
	{
		return ((((Width > 0) && (Height > 0)) ? _GetCaretBounds()?.Y : null) ?? 0f);
	}


	/// <summary>Handles a key that changes the zoom factor.</summary>
	/// <param name="e">Event arguments.</param>
	/// <returns>Returns <c>true</c> if the key has been handled, otherwise returns <c>false</c>.</returns>
	private bool _HandleZoom(KeyEventArgs e)
	{
		if(!_AllowZoom || (_ZoomSteps._FromKey(e, _Zoom) is not float zoom)) { return false; }

		Zoom = zoom;
		return true;
	}


	/// <summary>Gets the bounds of the editor without border and scroll bars.</summary>
	/// <param name="vertical">Returns if the vertical scroll bar is shown.</param>
	/// <param name="horizontal">Returns if the horizontal scroll bar is shown.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetView(out bool vertical, out bool horizontal)
	{
		_GetFormat();

		float border = _BorderWidth;
		float width = Math.Max(0f, Width - (2f * border));
		float height = Math.Max(0f, Height - (2f * border));

		if(_WordWrap)
		{
			vertical = true;
			horizontal = false;
		}
		else
		{
			float rows = _Buffer._LineCount * _RowHeight;
			float content = _GetContentWidth() + _GutterWidth + (2f * _TEXT_PADDING);

			vertical = (rows > height);
			horizontal = (content > (width - (vertical ? _SCROLLBAR_WIDTH : 0f)));
			if(horizontal && !vertical) { vertical = (rows > (height - _SCROLLBAR_WIDTH)); }
		}
		return new RectangleF(border, border, Math.Max(0f, width - (vertical ? _SCROLLBAR_WIDTH : 0f)), Math.Max(0f, height - (horizontal ? _SCROLLBAR_WIDTH : 0f)));
	}


	/// <summary>Gets the width that is available for the text when lines are wrapped.</summary>
	/// <returns>Returns the width.</returns>
	private float _GetTextWidth()
	{
		return Width - (2f * _BorderWidth) - _SCROLLBAR_WIDTH - _GutterWidth - (2f * _TEXT_PADDING);
	}


	/// <summary>Gets the left side of the text.</summary>
	/// <returns>Returns the position including the scroll position.</returns>
	private float _GetTextX()
	{
		return (float) Math.Round(_BorderWidth + _GutterWidth + _TEXT_PADDING - _ScrollX);
	}


	/// <summary>Gets the number of columns of a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the number of columns with expanded tabs.</returns>
	private int _GetColumns(int line)
	{
		_EditorLine info = _Lines[line];

		if(info._Columns is null)
		{
			string text = _Buffer._GetLine(line);
			int columns = text.Length;

			if(text.Contains('\t'))
			{
				columns = 0;
				foreach(char i in text) { columns += ((i == '\t') ? (_TabSize - (columns % _TabSize)) : 1); }
			}
			info._Columns = columns;
		}
		return info._Columns.Value;
	}


	/// <summary>Gets the width of the text.</summary>
	/// <returns>Returns the width; it is estimated for lines that have not been shown yet.</returns>
	private float _GetContentWidth()
	{
		if(_MaxColumns is null)
		{
			int columns = 0;
			for(int i = 0; i < _Lines.Count; i++) { columns = Math.Max(columns, _GetColumns(i)); }
			_MaxColumns = columns;
		}
		return Math.Max(_MeasuredWidth, _MaxColumns.Value * _CharWidth) + _CharWidth;
	}


	/// <summary>Tokenizes the text down to a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the tokens of the line.</returns>
	private List<CodeToken>? _GetTokens(int line)
	{
		if(_Tokenizer is null) { return null; }

		for(int i = Math.Min(_ValidStates, line); i <= line; i++)
		{
			_EditorLine info = _Lines[i];
			int state = ((i == 0) ? 0 : _Lines[i - 1]._EndState);

			if((info._StartState == state) && ((i < line) || (info._Tokens is not null))) { continue; }

			List<CodeToken> tokens = new();
			info._EndState = _Tokenizer.Tokenize(_Buffer._GetLine(i), state, tokens);
			if(info._StartState != state) { info._ClearLayout(); }
			info._StartState = state;
			info._Tokens = ((i == line) ? tokens : null);
		}
		_ValidStates = Math.Max(_ValidStates, line + 1);

		return _Lines[line]._Tokens;
	}


	/// <summary>Gets the layout of a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the layout.</returns>
	private _LineLayout _GetLayout(int line)
	{
		_EditorLine info = _Lines[line];
		_LineFormat format = _GetFormat();
		List<CodeToken>? tokens = _GetTokens(line);

		if(info._Layout is _LineLayout rval) { return rval; }

		string text = _Buffer._GetLine(line);
		List<_TextRun> runs = new();
		int position = 0;

		foreach(CodeToken i in (tokens ?? Enumerable.Empty<CodeToken>()))
		{
			int start = Math.Max(position, i.Start);
			int end = Math.Min(text.Length, i.Start + i.Length);

			if(end <= start) { continue; }
			if(i.Kind != CodeTokenKind.TEXT) { runs.Add(new _TextRun(start, end - start, Colors._Get(i.Kind))); }
			position = end;
		}

		if((_Composition.Length > 0) && (_Buffer._GetLineAt(_Caret) == line))
		{
			int column = _Caret - _Buffer._GetLineStart(line);
			text = text.Insert(column, _Composition);
			runs = _InsertComposition(runs, column);
		}

		rval = _PlatformServices._Current._CreateLineLayout(this, text, format, runs);
		info._Layout = rval;
		info._Rows = rval._RowCount;
		_MeasuredWidth = Math.Max(_MeasuredWidth, rval._Width);

		_LaidOut.Enqueue(info);
		if(_LaidOut.Count > _MAX_LAYOUTS)
		{
			_EditorLine old = _LaidOut.Dequeue();
			if(old != info) { old._ClearLayout(); }
		}
		return rval;
	}


	/// <summary>Inserts the composed text into the colored parts of a line.</summary>
	/// <param name="runs">Colored parts.</param>
	/// <param name="column">Position of the composed text.</param>
	/// <returns>Returns the new parts.</returns>
	private List<_TextRun> _InsertComposition(List<_TextRun> runs, int column)
	{
		List<_TextRun> rval = new();
		_TextRun composition = new(column, _Composition.Length, Colors._Get(Slot.FORE_COLOR), true);
		bool added = false;

		foreach(_TextRun i in runs)
		{
			int end = i.Start + i.Length;

			if(end <= column) { rval.Add(i); continue; }
			if(i.Start < column) { rval.Add(i with { Length = column - i.Start }); }
			if(!added) { rval.Add(composition); added = true; }

			int start = Math.Max(i.Start, column);
			rval.Add(i with { Start = start + _Composition.Length, Length = end - start });
		}
		if(!added) { rval.Add(composition); }

		return rval;
	}


	/// <summary>Discards the layouts of all lines.</summary>
	/// <param name="measures">Determines if the sizes of the lines are discarded, too.</param>
	private void _ClearLayouts(bool measures)
	{
		_LaidOut.Clear();
		_Format = null;

		foreach(_EditorLine i in _Lines)
		{
			i._ClearLayout();
			if(measures) { i._Rows = i._Columns = null; }
		}

		if(measures)
		{
			_MeasuredWidth = 0f;
			_MaxColumns = null;
		}
		Invalidate();
	}


	/// <summary>Gets the number of rows of a line.</summary>
	/// <param name="line">Line index.</param>
	/// <param name="exact">Determines if the line is laid out to get the exact number.</param>
	/// <returns>Returns the number of rows.</returns>
	private int _GetRowCount(int line, bool exact)
	{
		_EditorLine info = _Lines[line];

		if(!_WordWrap) { return 1; }
		if(exact) { return _GetLayout(line)._RowCount; }

		info._Rows ??= Math.Max(1, (int) Math.Ceiling(_GetColumns(line) * _CharWidth / (_GetFormat().WrapWidth ?? 1f)));
		return info._Rows.Value;
	}


	/// <summary>Gets the number of rows of the text.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the number of rows before the line; it is estimated for lines that have not been shown yet.</returns>
	private int _GetRowsBefore(int line)
	{
		int rval = 0;

		if(!_WordWrap) { return line; }

		for(int i = 0; i < line; i++) { rval += _GetRowCount(i, false); }
		return rval;
	}


	/// <summary>Moves a row position.</summary>
	/// <param name="position">Row position.</param>
	/// <param name="rows">Number of rows, negative to move up.</param>
	/// <returns>Returns the position, limited to the text.</returns>
	private (int Line, int Row) _MoveRows((int Line, int Row) position, int rows)
	{
		int line = position.Line;
		int row = position.Row + rows;

		if(!_WordWrap) { return (Math.Clamp(line + row, 0, _Buffer._LineCount - 1), 0); }

		while((row < 0) && (line > 0))
		{
			line--;
			row += _GetRowCount(line, true);
		}
		while((row >= _GetRowCount(line, true)) && (line < (_Buffer._LineCount - 1)))
		{
			row -= _GetRowCount(line, true);
			line++;
		}
		return (line, Math.Clamp(row, 0, _GetRowCount(line, true) - 1));
	}


	/// <summary>Gets the number of rows that are completely visible.</summary>
	/// <returns>Returns the number of rows, at least 1.</returns>
	private int _GetFullRows()
	{
		return Math.Max(1, (int) Math.Floor(_GetView(out _, out _).Height / _RowHeight));
	}


	/// <summary>Limits the scroll positions to the text.</summary>
	private void _ClampScroll()
	{
		int lines = _Buffer._LineCount;
		int full = _GetFullRows();

		_Top = _MoveRows((Math.Min(_Top.Line, lines - 1), _Top.Row), 0);
		if(_Top.Line >= (lines - full))
		{
			(int Line, int Row) last = _MoveRows((lines - 1, _GetRowCount(lines - 1, true) - 1), 1 - full);
			if(_Top.CompareTo(last) > 0) { _Top = last; }
		}

		_ScrollX = (_WordWrap ? 0f : Math.Clamp(_ScrollX, 0f, Math.Max(0f, _GetContentWidth() + _GutterWidth + (2f * _TEXT_PADDING) - _GetView(out _, out _).Width)));
	}


	/// <summary>Scrolls by a number of rows.</summary>
	/// <param name="rows">Number of rows, negative to scroll up.</param>
	private void _ScrollRows(int rows)
	{
		_Top = _MoveRows(_Top, rows);
		_ClampScroll();
		Invalidate();
	}


	/// <summary>Sets the horizontal scroll position.</summary>
	/// <param name="x">Scroll position.</param>
	private void _SetScrollX(float x)
	{
		_ScrollX = x;
		_ClampScroll();
		Invalidate();
	}


	/// <summary>Gets the row and the horizontal position of the cursor.</summary>
	/// <returns>Returns the line, the row in the line and the distance from the left side of the text.</returns>
	private (int Line, int Row, float X) _GetCaret()
	{
		int line = _Buffer._GetLineAt(_Caret);
		int column = _Caret - _Buffer._GetLineStart(line) + _Composition.Length;
		_LineLayout layout = _GetLayout(line);
		int row = layout._GetRowAt(column);

		if(_CaretAtRowEnd && (row > 0) && (layout._GetRowStart(row) == column)) { row--; }
		return (line, row, layout._GetX(row, column));
	}


	/// <summary>Gets the bounds of the cursor.</summary>
	/// <returns>Returns the bounds, NULL if the cursor is not in the visible rows.</returns>
	private RectangleF? _GetCaretBounds()
	{
		(int line, int row, float x) = _GetCaret();
		return ((_GetRowTop(line, row) is float y) ? new RectangleF((float) Math.Round(_GetTextX() + x), y, 1f, _RowHeight) : null);
	}


	/// <summary>Gets the vertical position of a row.</summary>
	/// <param name="line">Line.</param>
	/// <param name="row">Row in the line.</param>
	/// <returns>Returns the position, NULL if the row is not visible.</returns>
	private float? _GetRowTop(int line, int row)
	{
		RectangleF view = _GetView(out _, out _);
		(int Line, int Row) position = _Top;
		float rval = view.Y;

		if((line, row).CompareTo(_Top) < 0) { return null; }
		if((line - _Top.Line) > (view.Height / _RowHeight)) { return null; }

		while(position != (line, row))
		{
			(int Line, int Row) next = _MoveRows(position, 1);

			rval += _RowHeight;
			if((rval >= view.Bottom) || (next == position)) { return null; }
			position = next;
		}
		return rval;
	}


	/// <summary>Redraws the cursor.</summary>
	private void _InvalidateCaret()
	{
		if(_GetCaretBounds() is RectangleF bounds) { Invalidate(new Rectangle((int) bounds.X - 1, (int) bounds.Y, 4, (int) bounds.Height)); }
	}


	/// <summary>Shows the cursor and lets it blink again from the start.</summary>
	private void _RestartBlinking()
	{
		_CaretVisible = true;
		if(!HasFocus) { return; }

		_BlinkTimer.Stop();
		_BlinkTimer.Start();
	}


	/// <summary>Scrolls the text so that the cursor is visible.</summary>
	/// <remarks>An editor that has not been laid out yet has no size or a size of one pixel; it scrolls when it gets its size.</remarks>
	private void _ScrollToCaret()
	{
		_ScrollPending = ((Width <= 1) || (Height <= 1));
		if(_ScrollPending) { return; }

		(int line, int row, float x) = _GetCaret();
		(int Line, int Row) first = _MoveRows((line, row), 1 - _GetFullRows());
		RectangleF view = _GetView(out _, out _);
		float width = view.Width - _GutterWidth - (2f * _TEXT_PADDING);

		if((line, row).CompareTo(_Top) < 0) { _Top = (line, row); }
		else if(first.CompareTo(_Top) > 0) { _Top = first; }

		if(!_WordWrap)
		{
			if(x < _ScrollX) { _ScrollX = Math.Max(0f, x - (4f * _CharWidth)); }
			else if(x > (_ScrollX + width - 1f)) { _ScrollX = x - width + (4f * _CharWidth); }
		}
		_ClampScroll();
	}


	/// <summary>Sets the selection.</summary>
	/// <param name="anchor">Position where the selection starts.</param>
	/// <param name="caret">Position of the cursor, where the selection ends.</param>
	/// <param name="scroll">Determines if the text is scrolled to the cursor.</param>
	/// <param name="atRowEnd">Determines if the cursor is shown at the end of the row and not at the start of the next one.</param>
	private void _SetSelection(int anchor, int caret, bool scroll, bool atRowEnd = false)
	{
		bool changed = ((anchor != _Anchor) || (caret != _Caret));

		if(changed && (_Composition.Length > 0)) { _EndComposition(); }

		_Anchor = anchor;
		_Caret = caret;
		_CaretAtRowEnd = atRowEnd;
		if(changed) { _Buffer._EndStep(); }

		_RestartBlinking();
		if(scroll) { _ScrollToCaret(); }
		Invalidate();

		if(changed) { _OnSelectionChanged(EventArgs.Empty); }
	}


	/// <summary>Moves the cursor.</summary>
	/// <param name="position">New position.</param>
	/// <param name="extend">Determines if the selection is extended.</param>
	/// <param name="atRowEnd">Determines if the cursor is shown at the end of the row and not at the start of the next one.</param>
	private void _MoveCaret(int position, bool extend, bool atRowEnd = false)
	{
		_GoalX = null;
		_SetSelection(extend ? _Anchor : position, position, true, atRowEnd);
	}


	/// <summary>Moves the cursor up or down.</summary>
	/// <param name="rows">Number of rows, negative to move up.</param>
	/// <param name="extend">Determines if the selection is extended.</param>
	private void _MoveCaretRows(int rows, bool extend)
	{
		(int line, int row, float x) = _GetCaret();
		(int Line, int Row) target = _MoveRows((line, row), rows);
		float goal = (_GoalX ?? x);

		if(target == (line, row))
		{
			_MoveCaret(((rows < 0) ? 0 : _Buffer._Length), extend);
			return;
		}

		int position = _GetPosition(target, goal, out bool atRowEnd);
		_SetSelection(extend ? _Anchor : position, position, true, atRowEnd);
		_GoalX = goal;
	}


	/// <summary>Gets the text position at a horizontal position of a row.</summary>
	/// <param name="target">Line and row.</param>
	/// <param name="x">Distance from the left side of the text.</param>
	/// <param name="atRowEnd">Returns if the position is the end of the row and not the start of the next one.</param>
	/// <returns>Returns the position.</returns>
	private int _GetPosition((int Line, int Row) target, float x, out bool atRowEnd)
	{
		_LineLayout layout = _GetLayout(target.Line);
		int column = Math.Min(layout._GetIndex(target.Row, x), _Buffer._GetLine(target.Line).Length);

		atRowEnd = ((target.Row < (layout._RowCount - 1)) && (column >= layout._GetRowStart(target.Row + 1)));
		return _Buffer._GetLineStart(target.Line) + column;
	}


	/// <summary>Gets the text position at a point.</summary>
	/// <param name="location">Location in the control.</param>
	/// <param name="atRowEnd">Returns if the position is the end of a row and not the start of the next one.</param>
	/// <returns>Returns the position next to the point.</returns>
	private int _GetPositionAt(PointF location, out bool atRowEnd)
	{
		int rows = (int) Math.Floor((location.Y - _BorderWidth) / _RowHeight);
		(int Line, int Row) target = _MoveRows(_Top, rows);

		return _GetPosition(target, location.X - _GetTextX(), out atRowEnd);
	}


	/// <summary>Moves the cursor to the start or to the end of its row.</summary>
	/// <param name="end">Determines if the cursor moves to the end.</param>
	/// <param name="extend">Determines if the selection is extended.</param>
	private void _MoveCaretInRow(bool end, bool extend)
	{
		(int line, int row, _) = _GetCaret();
		_LineLayout layout = _GetLayout(line);
		string text = _Buffer._GetLine(line);
		int start = _Buffer._GetLineStart(line);
		int column = _Caret - start;

		if(end)
		{
			bool wrapped = (row < (layout._RowCount - 1));
			_MoveCaret(start + (wrapped ? layout._GetRowStart(row + 1) : text.Length), extend, wrapped);
			return;
		}

		int first = layout._GetRowStart(row);
		if(row == 0)
		{
			int indent = text.Length - text.TrimStart().Length;
			if((indent < text.Length) && (column != indent)) { first = indent; }
		}
		_MoveCaret(start + first, extend);
	}


	/// <summary>Gets the position before or after the cursor.</summary>
	/// <param name="forward">Determines if the position after the cursor is returned.</param>
	/// <param name="word">Determines if the cursor moves by words.</param>
	/// <returns>Returns the position.</returns>
	private int _GetNeighbor(bool forward, bool word)
	{
		int line = _Buffer._GetLineAt(_Caret);
		int start = _Buffer._GetLineStart(line);
		string text = _Buffer._GetLine(line);
		int column = _Caret - start;

		if(forward)
		{
			if(column >= text.Length) { return Math.Min(_Buffer._Length, _Caret + 1); }
			return start + (word ? _TextNavigation._NextWord(text, column) : _TextNavigation._Next(text, column));
		}

		if(column == 0) { return Math.Max(0, _Caret - 1); }
		return start + (word ? _TextNavigation._PreviousWord(text, column) : _TextNavigation._Previous(text, column));
	}


	/// <summary>Replaces the selection.</summary>
	/// <param name="text">Text.</param>
	/// <param name="kind">Kind of the edit.</param>
	private void _ReplaceSelection(string text, _EditKind kind)
	{
		_Replace(SelectionStart, SelectionLength, text, kind);
	}


	/// <summary>Replaces a part of the text and sets the cursor after it.</summary>
	/// <param name="position">Position.</param>
	/// <param name="length">Number of characters to remove.</param>
	/// <param name="text">Text to insert.</param>
	/// <param name="kind">Kind of the edit.</param>
	private void _Replace(int position, int length, string text, _EditKind kind)
	{
		if((length == 0) && (text.Length == 0)) { return; }

		_GoalX = null;
		_CaretAtRowEnd = false;
		_Anchor = _Caret = _Buffer._Replace(position, length, text, kind, (_Anchor, _Caret));
		_AfterEdit();
	}


	/// <summary>Raises the <see cref="_ViewChanged"/> event after the current event if another part of the text is painted than last time.</summary>
	private void _CheckView()
	{
		((int Line, int Row) Top, float ScrollX, float Zoom, bool WordWrap, float GutterWidth, Size Size) view = (_Top, _ScrollX, _Zoom, _WordWrap, _GutterWidth, Size);

		if(view == _PaintedView) { return; }

		_PaintedView = view;
		if(_ViewChanged is not null) { Application.Instance.AsyncInvoke(() => _ViewChanged?.Invoke()); }
	}


	/// <summary>Updates the control after the text has been changed by the user.</summary>
	private void _AfterEdit()
	{
		_RestartBlinking();
		_ScrollToCaret();
		Invalidate();
		_OnTextChanged(EventArgs.Empty);
		_OnSelectionChanged(EventArgs.Empty);
	}


	/// <summary>Deletes the selection or a character or word next to the cursor.</summary>
	/// <param name="forward">Determines if the text after the cursor is deleted.</param>
	/// <param name="word">Determines if a word is deleted.</param>
	private void _Delete(bool forward, bool word)
	{
		if(SelectionLength > 0)
		{
			_ReplaceSelection(string.Empty, _EditKind.SINGLE);
			return;
		}

		int target = _GetNeighbor(forward, word);
		_Replace(Math.Min(target, _Caret), Math.Abs(target - _Caret), string.Empty, word ? _EditKind.SINGLE : _EditKind.DELETE);
	}


	/// <summary>Inserts a line break and the indentation of the current line.</summary>
	private void _InsertLineBreak()
	{
		int line = _Buffer._GetLineAt(SelectionStart);
		string text = _Buffer._GetLine(line);
		int indent = Math.Min(text.Length - text.TrimStart().Length, SelectionStart - _Buffer._GetLineStart(line));

		_ReplaceSelection('\n' + text.Substring(0, indent), _EditKind.SINGLE);
	}


	/// <summary>Inserts a tab or indents the selected lines.</summary>
	private void _InsertTab()
	{
		int line = _Buffer._GetLineAt(SelectionStart);

		if(_Buffer._GetLineAt(SelectionStart + SelectionLength) > line)
		{
			_Indent(true);
			return;
		}

		string text = "\t";
		if(InsertSpaces)
		{
			int columns = 0;
			foreach(char i in _Buffer._GetLine(line).Substring(0, SelectionStart - _Buffer._GetLineStart(line))) { columns += ((i == '\t') ? (_TabSize - (columns % _TabSize)) : 1); }
			text = new string(' ', _TabSize - (columns % _TabSize));
		}
		_ReplaceSelection(text, _EditKind.SPACE);
	}


	/// <summary>Changes the indentation of the selected lines.</summary>
	/// <param name="more">Determines if the lines are indented, otherwise the indentation is reduced.</param>
	private void _Indent(bool more)
	{
		int first = _Buffer._GetLineAt(SelectionStart);
		int last = _Buffer._GetLineAt(SelectionStart + SelectionLength);
		string indent = (InsertSpaces ? new string(' ', _TabSize) : "\t");
		(int Anchor, int Caret) before = (_Anchor, _Caret);
		bool changed = false;

		if((last > first) && (_Buffer._GetLineStart(last) == (SelectionStart + SelectionLength))) { last--; }

		_Buffer._BeginGroup();
		for(int i = first; i <= last; i++)
		{
			string text = _Buffer._GetLine(i);
			int start = _Buffer._GetLineStart(i);
			int removed = 0;

			if(more)
			{
				if(text.Length == 0) { continue; }
			}
			else
			{
				if(text.StartsWith('\t')) { removed = 1; }
				else
				{
					while((removed < Math.Min(_TabSize, text.Length)) && (text[removed] == ' ')) { removed++; }
				}
				if(removed == 0) { continue; }
			}

			string inserted = (more ? indent : string.Empty);
			_Buffer._Replace(start, removed, inserted, _EditKind.SINGLE, before);
			_Anchor = _ShiftPosition(_Anchor, start, removed, inserted.Length);
			_Caret = _ShiftPosition(_Caret, start, removed, inserted.Length);
			changed = true;
		}
		_Buffer._EndGroup();
		if(!changed) { return; }

		_Buffer._SetAfter((_Anchor, _Caret));
		_GoalX = null;
		_AfterEdit();
	}


	/// <summary>Gets a position after the indentation of a line has been changed.</summary>
	/// <param name="position">Position.</param>
	/// <param name="start">Start of the line.</param>
	/// <param name="removed">Number of removed characters.</param>
	/// <param name="inserted">Number of inserted characters.</param>
	/// <returns>Returns the new position.</returns>
	private int _ShiftPosition(int position, int start, int removed, int inserted)
	{
		if((position < start) || ((position == start) && (SelectionLength > 0))) { return position; }
		return Math.Max(start, position - removed) + inserted;
	}


	/// <summary>Undoes or redoes a step.</summary>
	/// <param name="undo">Determines if a step is undone.</param>
	private void _MoveHistory(bool undo)
	{
		if((undo ? _Buffer._Undo() : _Buffer._Redo()) is (int anchor, int caret))
		{
			_Anchor = anchor;
			_Caret = caret;
			_GoalX = null;
			_CaretAtRowEnd = false;
			_AfterEdit();
		}
	}


	/// <summary>Sets the composed text.</summary>
	/// <param name="text">Text.</param>
	private void _SetComposition(string text)
	{
		if(text == _Composition) { return; }

		_Composition = text;
		_Lines[_Buffer._GetLineAt(_Caret)]._ClearLayout();
		_CaretVisible = true;
		_ScrollToCaret();
		Invalidate();
	}


	/// <summary>Ends the composition; the input method commits its text.</summary>
	private void _EndComposition()
	{
		if(_Composition.Length == 0) { return; }

		CommitTextComposition();
		_SetComposition(string.Empty);
	}


	/// <summary>Copies the selection to the clipboard.</summary>
	/// <returns>Returns <c>true</c> if text has been copied, otherwise returns <c>false</c>.</returns>
	private bool _CopySelection()
	{
		return ((SelectionLength > 0) && _Clipboard._TrySetText(SelectedText.Replace("\n", Environment.NewLine)));
	}


	/// <summary>Handles a key that moves the cursor.</summary>
	/// <param name="e">Event arguments.</param>
	/// <returns>Returns <c>true</c> if the key has been handled, otherwise returns <c>false</c>.</returns>
	private bool _HandleNavigation(KeyEventArgs e)
	{
		bool mac = OperatingSystem.IsMacOS();
		bool extend = e.Modifiers.HasFlag(Keys.Shift);
		Keys modifiers = (e.Modifiers & ~Keys.Shift);
		bool word = (modifiers == (mac ? Keys.Alt : Keys.Control));
		bool command = (mac && (modifiers == Keys.Application));

		if((modifiers != Keys.None) && !word && !command) { return false; }

		switch(e.Key)
		{
			case Keys.Left:
			case Keys.Right:
				bool forward = (e.Key == Keys.Right);
				if(command) { _MoveCaretInRow(forward, extend); }
				else if(!extend && !word && (SelectionLength > 0)) { _MoveCaret(forward ? (SelectionStart + SelectionLength) : SelectionStart, false); }
				else { _MoveCaret(_GetNeighbor(forward, word), extend); }
				return true;
			case Keys.Up:
			case Keys.Down:
				int direction = ((e.Key == Keys.Up) ? -1 : 1);
				if(command) { _MoveCaret((direction < 0) ? 0 : _Buffer._Length, extend); }
				else if(word && !mac && !extend) { _ScrollRows(direction); }
				else { _MoveCaretRows(direction, extend); }
				return true;
			case Keys.PageUp:
			case Keys.PageDown:
				int rows = Math.Max(1, _GetFullRows() - 1) * ((e.Key == Keys.PageUp) ? -1 : 1);
				_Top = _MoveRows(_Top, rows);
				_ClampScroll();
				_MoveCaretRows(rows, extend);
				return true;
			case Keys.Home:
			case Keys.End:
				if(word || command) { _MoveCaret((e.Key == Keys.Home) ? 0 : _Buffer._Length, extend); }
				else { _MoveCaretInRow(e.Key == Keys.End, extend); }
				return true;
		}
		return false;
	}


	/// <summary>Handles a key that edits the text or executes an edit command.</summary>
	/// <param name="e">Event arguments.</param>
	/// <returns>Returns <c>true</c> if the key has been handled, otherwise returns <c>false</c>.</returns>
	private bool _HandleEditing(KeyEventArgs e)
	{
		Keys common = (Application.Instance?.CommonModifier ?? Keys.Control);
		Keys word = (OperatingSystem.IsMacOS() ? Keys.Alt : Keys.Control);
		Keys key = e.KeyData;
		EditCommand? command = null;

		if((key == (common | Keys.C)) || (key == (Keys.Control | Keys.Insert))) { command = EditCommand.COPY; }
		else if((key == (common | Keys.X)) || (key == (Keys.Shift | Keys.Delete))) { command = EditCommand.CUT; }
		else if((key == (common | Keys.V)) || (key == (Keys.Shift | Keys.Insert))) { command = EditCommand.PASTE; }
		else if(key == (common | Keys.A)) { command = EditCommand.SELECT_ALL; }
		else if(key == (common | Keys.Z)) { command = EditCommand.UNDO; }
		else if((key == (common | Keys.Y)) || (key == (common | Keys.Shift | Keys.Z))) { command = EditCommand.REDO; }

		if(command is not null)
		{
			Execute(command.Value);
			return true;
		}
		if(!_CanEdit) { return false; }

		if((key == Keys.Backspace) || (key == (Keys.Shift | Keys.Backspace))) { _Delete(false, false); }
		else if(key == (word | Keys.Backspace)) { _Delete(false, true); }
		else if(key == Keys.Delete) { _Delete(true, false); }
		else if(key == (word | Keys.Delete)) { _Delete(true, true); }
		else if((key == Keys.Enter) || (key == (Keys.Shift | Keys.Enter))) { _InsertLineBreak(); }
		else if(key == Keys.Tab) { _InsertTab(); }
		else if(key == (Keys.Shift | Keys.Tab)) { _Indent(false); }
		else { return false; }

		return true;
	}


	/// <summary>Gets the word or line at a position.</summary>
	/// <param name="position">Position.</param>
	/// <param name="clicks">Number of clicks, 2 for words and 3 for lines.</param>
	/// <returns>Returns the start and the end.</returns>
	private (int Start, int End) _GetUnit(int position, int clicks)
	{
		int line = _Buffer._GetLineAt(position);
		int start = _Buffer._GetLineStart(line);

		if(clicks == 3) { return (start, Math.Min(_Buffer._Length, start + _Buffer._GetLine(line).Length + 1)); }

		(int first, int last) = _TextNavigation._GetWord(_Buffer._GetLine(line), position - start);
		return (start + first, start + last);
	}


	/// <summary>Starts selecting with the mouse.</summary>
	/// <param name="e">Event arguments.</param>
	/// <param name="clicks">Number of clicks.</param>
	private void _BeginSelecting(MouseEventArgs e, int clicks)
	{
		int position = _GetPositionAt(e.Location, out bool atRowEnd);

		if(_ShowLineNumbers && (e.Location.X < (_BorderWidth + _GutterWidth))) { clicks = 3; }

		_GoalX = null;
		_Selecting = clicks;
		_Mouse = e.Location;

		if(clicks == 1)
		{
			_SetSelection(e.Modifiers.HasFlag(Keys.Shift) ? _Anchor : position, position, true, atRowEnd);
			_SelectionOrigin = (_Anchor, _Anchor);
		}
		else
		{
			_SelectionOrigin = _GetUnit(position, clicks);
			_SetSelection(_SelectionOrigin.Start, _SelectionOrigin.End, false);
		}
		CaptureMouse();
	}


	/// <summary>Extends the selection to the mouse.</summary>
	private void _ExtendSelection()
	{
		int position = _GetPositionAt(_Mouse, out bool atRowEnd);

		if(_Selecting == 1)
		{
			if((position != _Caret) || (atRowEnd != _CaretAtRowEnd)) { _SetSelection(_Anchor, position, true, atRowEnd); }
			return;
		}

		(int start, int end) = _GetUnit(position, _Selecting);
		if(start < _SelectionOrigin.Start) { _SetSelection(_SelectionOrigin.End, start, true); }
		else { _SetSelection(_SelectionOrigin.Start, Math.Max(end, _SelectionOrigin.End), (_Selecting == 2)); }
	}


	/// <summary>Ends selecting or scrolling with the mouse.</summary>
	/// <returns>Returns <c>true</c> if the mouse has been selecting or scrolling, otherwise returns <c>false</c>.</returns>
	private bool _EndMouse()
	{
		if((_Selecting == 0) && (_VerticalGrip is null) && (_HorizontalGrip is null)) { return false; }

		_Selecting = 0;
		_VerticalGrip = _HorizontalGrip = null;
		_ScrollTimer.Stop();
		ReleaseMouseCapture();
		Invalidate();

		return true;
	}


	/// <summary>Gets the bounds of the vertical scroll bar thumb.</summary>
	/// <param name="view">Bounds of the visible area.</param>
	/// <param name="range">Returns the number of rows that can be scrolled.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetVerticalThumb(RectangleF view, out int range)
	{
		int full = _GetFullRows();
		int rows = _GetRowsBefore(_Buffer._LineCount);
		float height = Math.Min(view.Height, Math.Max(_MINIMUM_THUMB, view.Height * full / Math.Max(1, rows)));

		range = Math.Max(0, rows - full);
		return new RectangleF(view.Right, view.Y + ((range == 0) ? 0f : ((view.Height - height) * Math.Min(range, _GetRowsBefore(_Top.Line) + _Top.Row) / range)), _SCROLLBAR_WIDTH, height);
	}


	/// <summary>Gets the bounds of the horizontal scroll bar thumb.</summary>
	/// <param name="view">Bounds of the visible area.</param>
	/// <param name="range">Returns the distance that can be scrolled.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetHorizontalThumb(RectangleF view, out float range)
	{
		float content = _GetContentWidth() + _GutterWidth + (2f * _TEXT_PADDING);
		float width = Math.Min(view.Width, Math.Max(_MINIMUM_THUMB, view.Width * view.Width / Math.Max(1f, content)));

		range = Math.Max(0f, content - view.Width);
		return new RectangleF(view.X + ((range == 0f) ? 0f : ((view.Width - width) * Math.Clamp(_ScrollX / range, 0f, 1f))), view.Bottom, width, _SCROLLBAR_WIDTH);
	}


	/// <summary>Scrolls to a row of the whole text.</summary>
	/// <param name="row">Row index.</param>
	private void _ScrollToRow(int row)
	{
		int line = 0;

		if(_WordWrap)
		{
			while((line < (_Buffer._LineCount - 1)) && (row >= _GetRowCount(line, false)))
			{
				row -= _GetRowCount(line, false);
				line++;
			}
			_Top = (line, Math.Clamp(row, 0, _GetRowCount(line, true) - 1));
		}
		else { _Top = (Math.Clamp(row, 0, _Buffer._LineCount - 1), 0); }

		_ClampScroll();
		Invalidate();
	}


	/// <summary>Handles a click on the scroll bars.</summary>
	/// <param name="location">Location of the click.</param>
	/// <returns>Returns <c>true</c> if the location is on a scroll bar, otherwise returns <c>false</c>.</returns>
	private bool _HandleScrollBars(PointF location)
	{
		RectangleF view = _GetView(out bool vertical, out bool horizontal);

		if(vertical && (location.X >= view.Right))
		{
			RectangleF thumb = _GetVerticalThumb(view, out _);
			if((location.Y >= thumb.Y) && (location.Y < thumb.Bottom))
			{
				_VerticalGrip = location.Y - thumb.Y;
				CaptureMouse();
				Invalidate();
			}
			else if(location.Y < view.Bottom) { _ScrollRows((location.Y < thumb.Y) ? -_GetFullRows() : _GetFullRows()); }
			return true;
		}

		if(horizontal && (location.Y >= view.Bottom))
		{
			RectangleF thumb = _GetHorizontalThumb(view, out _);
			if((location.X >= thumb.X) && (location.X < thumb.Right))
			{
				_HorizontalGrip = location.X - thumb.X;
				CaptureMouse();
				Invalidate();
			}
			else { _SetScrollX(_ScrollX + ((location.X < thumb.X) ? -view.Width : view.Width)); }
			return true;
		}
		return false;
	}


	/// <summary>Draws a scroll bar.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="track">Bounds of the track.</param>
	/// <param name="thumb">Bounds of the thumb.</param>
	/// <param name="active">Determines if the text can be scrolled.</param>
	/// <param name="dragged">Determines if the thumb is dragged.</param>
	private void _DrawScrollBar(Graphics g, RectangleF track, RectangleF thumb, bool active, bool dragged)
	{
		Color fore = Colors._Get(Slot.FORE_COLOR);

		g.FillRectangle(new Color(fore, 0.06f), track);
		if(active) { g.FillRectangle(new Color(fore, dragged ? 0.55f : 0.3f), thumb.X + 2f, thumb.Y + 2f, Math.Max(0f, thumb.Width - 4f), Math.Max(0f, thumb.Height - 4f)); }
	}


	/// <summary>Draws a row.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="view">Bounds of the visible area.</param>
	/// <param name="line">Line index.</param>
	/// <param name="row">Row index.</param>
	/// <param name="y">Top of the row.</param>
	private void _DrawRow(Graphics g, RectangleF view, int line, int row, float y)
	{
		_LineLayout layout = _GetLayout(line);
		int start = _Buffer._GetLineStart(line);
		int length = _Buffer._GetLine(line).Length;
		int first = start + layout._GetRowStart(row);
		int last = start + ((row < (layout._RowCount - 1)) ? layout._GetRowStart(row + 1) : length);
		int selectionStart = SelectionStart;
		int selectionEnd = selectionStart + SelectionLength;
		float x = _GetTextX();

		if(_HighlightCurrentLine && (selectionStart == selectionEnd) && (_Buffer._GetLineAt(_Caret) == line))
		{
			g.FillRectangle(Colors._Get(Slot.CURRENT_LINE_COLOR), view.X, y, view.Width, _RowHeight);
		}

		if((selectionEnd > first) && (selectionStart <= last) && (selectionEnd > selectionStart))
		{
			Color color = Colors._Get(HasFocus ? Slot.SELECTION_BACK_COLOR : Slot.INACTIVE_SELECTION_BACK_COLOR);

			foreach((float X, float Width) i in layout._GetAreas(row, Math.Max(first, selectionStart) - start, Math.Min(last, selectionEnd) - start))
			{
				g.FillRectangle(color, x + i.X, y, i.Width, _RowHeight);
			}
			if((last == (start + length)) && (selectionEnd > last)) { g.FillRectangle(color, x + layout._GetX(row, length), y, _CharWidth, _RowHeight); }
		}
		layout._Draw(g, row, x, y);
	}


	/// <summary>Draws the line numbers of the visible lines.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="view">Bounds of the visible area.</param>
	/// <param name="numbers">Lines and the tops of their first rows.</param>
	/// <remarks>The numbers are drawn after the text, so that they cover text that is scrolled to the left.</remarks>
	private void _DrawLineNumbers(Graphics g, RectangleF view, List<(int Line, float Y)> numbers)
	{
		float width = _GutterWidth;
		int current = _Buffer._GetLineAt(_Caret);
		_LineFormat format = _GetFormat() with { WrapWidth = null };

		g.FillRectangle(_GetBackColor(), view.X, view.Y, width, view.Height);
		foreach((int Line, float Y) i in numbers)
		{
			string text = (i.Line + 1).ToString();
			_LineFormat colors = format with { Color = Colors._Get((i.Line == current) ? Slot.FORE_COLOR : Slot.LINE_NUMBER_COLOR) };

			using _LineLayout layout = _PlatformServices._Current._CreateLineLayout(this, text, colors, Array.Empty<_TextRun>());
			layout._Draw(g, 0, (float) Math.Round(view.X + width - _NUMBER_PADDING - layout._Width), i.Y);
		}
	}


	/// <summary>Gets the back color for the current state.</summary>
	/// <returns>Returns the color.</returns>
	private Color _GetBackColor()
	{
		return Colors._Get(Enabled ? Slot.BACK_COLOR : Slot.DISABLED_BACK_COLOR);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the default font.</summary>
	/// <returns>Returns a fixed-width font.</returns>
	internal static Font _CreateDefaultFont()
	{
		string? family = (OperatingSystem.IsWindows() ? "Consolas" : (OperatingSystem.IsMacOS() ? "Menlo" : null));

		if((family is not null) && Fonts.AvailableFontFamilies.Any(m => m.Name == family)) { return new Font(family, SystemFonts.Default().Size + 1f); }
		return new Font(FontFamilies.Monospace, SystemFonts.Default().Size);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="TextChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnTextChanged(EventArgs e)
	{
		TextChanged?.Invoke(this, e);
		EditStateChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="SelectionChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectionChanged(EventArgs e)
	{
		SelectionChanged?.Invoke(this, e);
		EditStateChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="ZoomChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnZoomChanged(EventArgs e)
	{
		ZoomChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs after the text has been scrolled or zoomed or the editor has been resized.</summary>
	internal event Action? _ViewChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if an input method is composing text.</summary>
	internal bool _IsComposing
	{
		get { return (_Composition.Length > 0); }
	}


	/// <summary>Gets the font of the text with the zoom factor.</summary>
	internal Font _DisplayFont
	{
		get { return _GetZoomedFont(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the bounds of a character.</summary>
	/// <param name="position">Position.</param>
	/// <returns>Returns the bounds in screen coordinates, NULL if the character is not in the visible rows. If the text is scrolled
	///          horizontally, the bounds are moved into the visible part.</returns>
	internal RectangleF? _GetScreenBounds(int position)
	{
		position = Math.Clamp(position, 0, _Buffer._Length);

		RectangleF view = _GetView(out _, out _);
		int line = _Buffer._GetLineAt(position);
		int column = position - _Buffer._GetLineStart(line);
		_LineLayout layout = _GetLayout(line);
		int row = layout._GetRowAt(column);

		if(_GetRowTop(line, row) is not float y) { return null; }

		float x = Math.Clamp(_GetTextX() + layout._GetX(row, column), Math.Min(view.X + _GutterWidth, view.Right), view.Right);
		return new RectangleF(PointToScreen(new PointF(x, y)), new SizeF(1f, _RowHeight));
	}


	/// <summary>Replaces a part of the text in one undo step and sets the cursor.</summary>
	/// <param name="position">Position.</param>
	/// <param name="length">Number of characters to remove.</param>
	/// <param name="text">Text to insert.</param>
	/// <param name="caret">Position of the cursor in the inserted text.</param>
	internal void _ReplaceText(int position, int length, string text, int caret)
	{
		// the editor keeps every line break as one character
		int offset = text[..caret].Replace("\r\n", "\n").Length;

		_Replace(position, length, text, _EditKind.SINGLE);
		Select(position + offset, 0);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the text has changed.</summary>
	public event EventHandler? TextChanged;


	/// <summary>Occurs when the selection or the position of the cursor has changed.</summary>
	public event EventHandler? SelectionChanged;


	/// <summary>Occurs when the zoom factor has changed.</summary>
	public event EventHandler? ZoomChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the colors.</summary>
	public CodeEditorColors Colors
	{
		get;
	}


	/// <summary>Gets or sets the font.</summary>
	/// <remarks>The default is a fixed-width font of the operating system.</remarks>
	public Font Font
	{
		get { return (_Font ?? (_DefaultFont ??= _CreateDefaultFont())); }
		set
		{
			_Font = value;
			_ClearZoomedFont();
			_ClearLayouts(true);
		}
	}


	/// <summary>Gets or sets the zoom factor.</summary>
	/// <remarks>The factor is limited to values from 0.5 to 4; 1 shows the text in the size of the <see cref="Font"/>.</remarks>
	public float Zoom
	{
		get { return _Zoom; }
		set { _SetZoom(value, _GetZoomY()); }
	}


	/// <summary>Gets or sets if the user can change the zoom factor.</summary>
	/// <remarks>The user zooms with Ctrl and the mouse wheel or the plus and minus keys. Ctrl+0 resets the zoom factor.</remarks>
	public bool AllowZoom
	{
		get { return _AllowZoom; }
		set { _AllowZoom = value; }
	}


	/// <summary>Gets or sets the text.</summary>
	/// <remarks>Setting the text clears the undo history and moves the cursor to the start. Line breaks are returned as <c>\n</c>.</remarks>
	public string Text
	{
		get { return _Buffer._Text; }
		set
		{
			_Composition = string.Empty;
			_Anchor = _Caret = 0;
			_CaretAtRowEnd = false;
			_GoalX = null;
			_Buffer._SetText(value ?? string.Empty);
			_MeasuredWidth = 0f;
			_Top = (0, 0);
			_ScrollX = 0f;
			_RestartBlinking();
			Invalidate();
			_OnTextChanged(EventArgs.Empty);
			_OnSelectionChanged(EventArgs.Empty);
		}
	}


	/// <summary>Gets the length of the text.</summary>
	public int TextLength
	{
		get { return _Buffer._Length; }
	}


	/// <summary>Gets the number of lines, at least 1.</summary>
	public int LineCount
	{
		get { return _Buffer._LineCount; }
	}


	/// <summary>Gets the start of the selection.</summary>
	public int SelectionStart
	{
		get { return Math.Min(_Anchor, _Caret); }
	}


	/// <summary>Gets the number of selected characters.</summary>
	public int SelectionLength
	{
		get { return Math.Abs(_Caret - _Anchor); }
	}


	/// <summary>Gets or sets the selected text.</summary>
	/// <remarks>Setting the property replaces the selection, also if the editor is read-only. It can be undone.</remarks>
	public string SelectedText
	{
		get { return _Buffer._GetText(SelectionStart, SelectionLength); }
		set { _ReplaceSelection(value ?? string.Empty, _EditKind.SINGLE); }
	}


	/// <summary>Gets or sets the position of the cursor.</summary>
	/// <remarks>Setting the property clears the selection.</remarks>
	public int CaretPosition
	{
		get { return _Caret; }
		set { _MoveCaret(Math.Clamp(value, 0, _Buffer._Length), false); }
	}


	/// <summary>Gets the index of the line with the cursor.</summary>
	public int CaretLine
	{
		get { return _Buffer._GetLineAt(_Caret); }
	}


	/// <summary>Gets the position of the cursor in its line.</summary>
	public int CaretColumn
	{
		get { return _Caret - _Buffer._GetLineStart(_Buffer._GetLineAt(_Caret)); }
	}


	/// <summary>Gets or sets if the user cannot change the text.</summary>
	/// <remarks>Text in a read-only editor can still be selected and copied.</remarks>
	public bool ReadOnly
	{
		get { return _ReadOnly; }
		set
		{
			_ReadOnly = value;
			Invalidate();
			EditStateChanged?.Invoke(this, EventArgs.Empty);
		}
	}


	/// <summary>Gets or sets if long lines are wrapped.</summary>
	public bool WordWrap
	{
		get { return _WordWrap; }
		set
		{
			if(_WordWrap == value) { return; }

			_WordWrap = value;
			_Top = (_Top.Line, 0);
			_CaretAtRowEnd = false;
			_ClearLayouts(true);
		}
	}


	/// <summary>Gets or sets if line numbers are shown.</summary>
	public bool ShowLineNumbers
	{
		get { return _ShowLineNumbers; }
		set
		{
			_ShowLineNumbers = value;
			_ClearLayouts(_WordWrap);
		}
	}


	/// <summary>Gets or sets if the line with the cursor is highlighted.</summary>
	public bool HighlightCurrentLine
	{
		get { return _HighlightCurrentLine; }
		set
		{
			_HighlightCurrentLine = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets if the border is shown.</summary>
	public bool ShowBorder
	{
		get { return _ShowBorder; }
		set
		{
			_ShowBorder = value;
			_ClearLayouts(_WordWrap);
		}
	}


	/// <summary>Gets or sets the number of columns of a tab.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than 1.</exception>
	public int TabSize
	{
		get { return _TabSize; }
		set
		{
			ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
			_TabSize = value;
			_ClearLayouts(true);
		}
	}


	/// <summary>Gets or sets if the tab key inserts spaces.</summary>
	public bool InsertSpaces
	{
		get; set;
	} = false;


	/// <summary>Gets or sets the tokenizer that colors the text, NULL for plain text.</summary>
	public ICodeTokenizer? Tokenizer
	{
		get { return _Tokenizer; }
		set
		{
			_Tokenizer = value;
			_ValidStates = 0;
			foreach(_EditorLine i in _Lines)
			{
				i._Tokens = null;
				i._StartState = null;
			}
			_ClearLayouts(false);
		}
	}


	/// <summary>Gets if a step can be undone.</summary>
	public bool CanUndo
	{
		get { return _Buffer._CanUndo; }
	}


	/// <summary>Gets if a step can be redone.</summary>
	public bool CanRedo
	{
		get { return _Buffer._CanRedo; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Selects a part of the text.</summary>
	/// <param name="start">Position of the first character.</param>
	/// <param name="length">Number of characters.</param>
	/// <remarks>The part is limited to the text. The cursor is set to its end and scrolled into view.</remarks>
	public void Select(int start, int length)
	{
		start = Math.Clamp(start, 0, _Buffer._Length);
		_GoalX = null;
		_SetSelection(start, Math.Clamp(start + length, 0, _Buffer._Length), true);
	}


	/// <summary>Finds a text from the selection on, selects it and scrolls it into view. At the end, the search continues at the start of the text.</summary>
	/// <param name="search">Search.</param>
	/// <param name="backwards">Determines if the text before the selection is searched first.</param>
	/// <returns>Returns if the text has been found.</returns>
	/// <exception cref="System.Text.RegularExpressions.RegexMatchTimeoutException">Thrown when the regular expression takes too long.</exception>
	public CodeSearchResult Find(CodeSearch search, bool backwards = false)
	{
		string text = Text;
		CodeSearchResult rval = CodeSearchResult.FOUND;
		(int Position, int Length)? match = search._Find(text, (backwards ? SelectionStart : (SelectionStart + SelectionLength)), backwards);

		if(match is null)
		{
			rval = CodeSearchResult.WRAPPED;
			match = search._Find(text, (backwards ? int.MaxValue : 0), backwards);
		}
		if(match is not (int Position, int Length) found) { return CodeSearchResult.NOT_FOUND; }

		_EndComposition();
		Select(found.Position, found.Length);
		return rval;
	}


	/// <summary>Replaces the selection if it is a match of a search.</summary>
	/// <param name="search">Search.</param>
	/// <param name="replacement">Replacement. For a regular expression it can contain groups, e.g. <c>$1</c>.</param>
	/// <returns>Returns TRUE if the selection has been replaced, FALSE if it is not a match or the text cannot be edited.</returns>
	/// <exception cref="System.Text.RegularExpressions.RegexMatchTimeoutException">Thrown when the regular expression takes too long.</exception>
	public bool ReplaceSelection(CodeSearch search, string replacement)
	{
		if(!_CanEdit || (search._GetReplacement(Text, SelectionStart, SelectionLength, replacement) is not string text)) { return false; }

		_EndComposition();
		_ReplaceSelection(text, _EditKind.SINGLE);
		return true;
	}


	/// <summary>Replaces all matches of a search. This is one step for undo.</summary>
	/// <param name="search">Search.</param>
	/// <param name="replacement">Replacement. For a regular expression it can contain groups, e.g. <c>$1</c>.</param>
	/// <param name="selectionOnly">Determines if only matches in the selection are replaced.</param>
	/// <returns>Returns the number of matches that have been replaced.</returns>
	/// <exception cref="System.Text.RegularExpressions.RegexMatchTimeoutException">Thrown when the regular expression takes too long.</exception>
	public int ReplaceAll(CodeSearch search, string replacement, bool selectionOnly = false)
	{
		string text = Text;
		(int Position, int Length, string Text, int Count) result;

		if(!_CanEdit) { return 0; }

		result = search._ReplaceAll(text, (selectionOnly ? SelectionStart : 0), (selectionOnly ? (SelectionStart + SelectionLength) : text.Length), replacement);
		if(result.Count == 0) { return 0; }

		_EndComposition();
		_Replace(result.Position, result.Length, result.Text, _EditKind.SINGLE);
		return result.Count;
	}


	/// <summary>Scrolls the text so that the cursor is visible.</summary>
	public void ScrollToCaret()
	{
		_ScrollToCaret();
		Invalidate();
	}


	/// <summary>Shows the text one step larger.</summary>
	public void ZoomIn()
	{
		Zoom = _ZoomSteps._Step(_Zoom, true);
	}


	/// <summary>Shows the text one step smaller.</summary>
	public void ZoomOut()
	{
		Zoom = _ZoomSteps._Step(_Zoom, false);
	}


	/// <summary>Gets a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the text of the line without line break.</returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the line does not exist.</exception>
	public string GetLine(int line)
	{
		return _Buffer._GetLine(line);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Called when the colors have changed.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Colors_Changed(object? sender, EventArgs e)
	{
		_ClearLayouts(false);
	}


	/// <summary>Called when the text has changed.</summary>
	/// <param name="change">Change.</param>
	private void _Buffer_Changed(_TextChange change)
	{
		int digits = _Lines.Count.ToString().Length;

		for(int i = change.Line; i < (change.Line + change.RemovedLines); i++) { _Lines[i]._ClearLayout(); }

		if((change.RemovedLines == 1) && (change.InsertedLines == 1)) { _Lines[change.Line] = new _EditorLine(); }
		else
		{
			_Lines.RemoveRange(change.Line, change.RemovedLines);
			_Lines.InsertRange(change.Line, Enumerable.Range(0, change.InsertedLines).Select(m => new _EditorLine()));
		}
		_ValidStates = Math.Min(_ValidStates, change.Line);
		_MaxColumns = null;

		if(_WordWrap && _ShowLineNumbers && (_Lines.Count.ToString().Length != digits)) { _ClearLayouts(true); }
	}


	/// <summary>Called when the cursor blinks.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _BlinkTimer_Elapsed(object? sender, EventArgs e)
	{
		_CaretVisible = !_CaretVisible;
		_InvalidateCaret();
	}


	/// <summary>Called when the editor scrolls while the mouse selects outside of the text.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ScrollTimer_Elapsed(object? sender, EventArgs e)
	{
		if(_Selecting == 0)
		{
			_ScrollTimer.Stop();
			return;
		}
		_ExtendSelection();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Drawable                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);

		Graphics g = e.Graphics;

		_ClampScroll();
		RectangleF view = _GetView(out bool vertical, out bool horizontal);
		List<(int Line, float Y)> numbers = new();
		int line = _Top.Line;
		int row = _Top.Row;

		g.FillRectangle(_GetBackColor(), 0f, 0f, Width, Height);
		g.SetClip(view);

		for(float y = view.Y; (y < view.Bottom) && (line < _Buffer._LineCount); y += _RowHeight)
		{
			if((y < e.ClipRectangle.Bottom) && ((y + _RowHeight) > e.ClipRectangle.Top))
			{
				_DrawRow(g, view, line, row, y);
				if((row == 0) && _ShowLineNumbers) { numbers.Add((line, y)); }
			}

			row++;
			if(row >= _GetRowCount(line, true))
			{
				row = 0;
				line++;
			}
		}

		if(HasFocus && Enabled && _CaretVisible && (_GetCaretBounds() is RectangleF caret)) { g.FillRectangle(Colors._Get(Slot.FORE_COLOR), caret); }
		if(_ShowLineNumbers) { _DrawLineNumbers(g, view, numbers); }
		g.ResetClip();

		if(vertical)
		{
			RectangleF thumb = _GetVerticalThumb(view, out int range);
			_DrawScrollBar(g, new RectangleF(view.Right, view.Y, _SCROLLBAR_WIDTH, view.Height), thumb, (range > 0), (_VerticalGrip is not null));
		}
		if(horizontal) { _DrawScrollBar(g, new RectangleF(view.X, view.Bottom, view.Width, _SCROLLBAR_WIDTH), _GetHorizontalThumb(view, out _), true, (_HorizontalGrip is not null)); }

		if(_ShowBorder)
		{
			Color color = Colors._Get(!Enabled ? Slot.DISABLED_BORDER_COLOR : (HasFocus ? Slot.FOCUS_COLOR : Slot.BORDER_COLOR));
			g.DrawRectangle(color, 0f, 0f, Width - 1f, Height - 1f);
		}
		_CheckView();
	}


	/// <inheritdoc/>
	protected override void OnTextComposition(TextCompositionEventArgs e)
	{
		base.OnTextComposition(e);
		if(e.Handled || !_CanEdit) { return; }

		if(e.IsActive && (e.Text.Length > 0) && (SelectionLength > 0)) { _ReplaceSelection(string.Empty, _EditKind.SINGLE); }
		_SetComposition(e.IsActive ? e.Text : string.Empty);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnTextInsertionBoundsRequested(TextInsertionBoundsEventArgs e)
	{
		base.OnTextInsertionBoundsRequested(e);
		e.Bounds ??= _GetCaretBounds();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnTextInput(TextInputEventArgs e)
	{
		base.OnTextInput(e);
		if(e.Cancel || !_CanEdit) { return; }

		string text = new(e.Text.Where(m => !char.IsControl(m)).ToArray());
		_SetComposition(string.Empty);
		if(text.Length > 0) { _ReplaceSelection(text, (text == " ") ? _EditKind.SPACE : _EditKind.WORD); }
		e.Cancel = true;
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || !Enabled || (_Composition.Length > 0)) { return; }

		e.Handled = (_HandleZoom(e) || _HandleNavigation(e) || _HandleEditing(e));
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(e.Handled || !Enabled) { return; }

		Focus();
		if(e.Buttons == MouseButtons.Alternate)
		{
			int position = _GetPositionAt(e.Location, out bool atRowEnd);
			if((position < SelectionStart) || (position > (SelectionStart + SelectionLength)) || (SelectionLength == 0)) { _SetSelection(position, position, false, atRowEnd); }
			return;
		}
		if(e.Buttons != MouseButtons.Primary) { return; }

		e.Handled = true;
		if(_HandleScrollBars(e.Location)) { return; }

		_EndComposition();
		_BeginSelecting(e, _Clicks._Count(e.Location, false));
	}


	/// <inheritdoc/>
	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);
		if(e.Handled || !Enabled || (e.Buttons != MouseButtons.Primary)) { return; }

		e.Handled = true;
		if(_HandleScrollBars(e.Location)) { return; }
		if(_Clicks._Count(e.Location, true) == 2) { _BeginSelecting(e, 2); }
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		RectangleF view = _GetView(out _, out _);

		if(_VerticalGrip is float vertical)
		{
			RectangleF thumb = _GetVerticalThumb(view, out int rows);
			float track = view.Height - thumb.Height;
			if(track > 0f) { _ScrollToRow((int) Math.Round(Math.Clamp((e.Location.Y - vertical - view.Y) / track, 0f, 1f) * rows)); }
			return;
		}

		if(_HorizontalGrip is float horizontal)
		{
			RectangleF thumb = _GetHorizontalThumb(view, out float range);
			float track = view.Width - thumb.Width;
			if(track > 0f) { _SetScrollX((e.Location.X - horizontal - view.X) / track * range); }
			return;
		}

		if(_Selecting == 0)
		{
			bool text = (view.Contains(e.Location) && (e.Location.X >= (view.X + _GutterWidth)));
			Cursor cursor = (text ? Cursors.IBeam : Cursors.Default);
			if(Cursor != cursor) { Cursor = cursor; }
			return;
		}

		_Mouse = e.Location;
		if(view.Contains(_Mouse)) { _ScrollTimer.Stop(); }
		else if(!_ScrollTimer.Started) { _ScrollTimer.Start(); }
		_ExtendSelection();
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if(_EndMouse()) { e.Handled = true; }
	}


	/// <inheritdoc/>
	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if(e.Handled) { return; }

		if(_AllowZoom && (e.Modifiers == (Application.Instance?.CommonModifier ?? Keys.Control)))
		{
			_SetZoom(_Steps._FromWheel(e.Delta.Height, _Zoom), e.Location.Y);
		}
		else if(e.Modifiers.HasFlag(Keys.Shift) || (e.Delta.Height == 0f))
		{
			_SetScrollX(_ScrollX - (((e.Delta.Height != 0f) ? e.Delta.Height : e.Delta.Width) * _WHEEL_WIDTH));
		}
		else
		{
			int rows = (int) Math.Round(-e.Delta.Height * _WHEEL_ROWS);
			_ScrollRows((rows != 0) ? rows : -Math.Sign(e.Delta.Height));
		}
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		_CaretVisible = true;
		_BlinkTimer.Start();
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		_BlinkTimer.Stop();
		_EndMouse();
		_SetComposition(string.Empty);
		_Buffer._EndStep();
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		_EndMouse();
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		if(_WordWrap && (_Format is not null) && (_Format.WrapWidth != Math.Max(_CharWidth, _GetTextWidth())))
		{
			_ClearLayouts(true);
		}
		if(_ScrollPending) { _ScrollToCaret(); }
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			Colors.Changed -= _Colors_Changed;
			_BlinkTimer.Dispose();
			_ScrollTimer.Dispose();
			foreach(_EditorLine i in _Lines) { i._ClearLayout(); }
			_ClearZoomedFont();
			_DefaultFont?.Dispose();
		}
		base.Dispose(disposing);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemedControl                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	ControlColorTable IThemedControl.ThemeColors
	{
		get { return Colors; }
	}


	/// <inheritdoc/>
	bool IThemedControl.ThemesChildren
	{
		get { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IEditable                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public event EventHandler? EditStateChanged;


	/// <inheritdoc/>
	public bool CanExecute(EditCommand command)
	{
		return command switch
		{
			EditCommand.COPY => (SelectionLength > 0),
			EditCommand.CUT => (_CanEdit && (SelectionLength > 0)),
			EditCommand.DELETE => (_CanEdit && (SelectionLength > 0)),
			EditCommand.PASTE => (_CanEdit && _Clipboard._ContainsText()),
			EditCommand.UNDO => (_CanEdit && _Buffer._CanUndo),
			EditCommand.REDO => (_CanEdit && _Buffer._CanRedo),
			EditCommand.SELECT_ALL => (_Buffer._Length > 0),
			EditCommand.CLEAR_SELECTION => (SelectionLength > 0),
			_ => false
		};
	}


	/// <inheritdoc/>
	public void Execute(EditCommand command)
	{
		if(!CanExecute(command)) { return; }

		_EndComposition();
		switch(command)
		{
			case EditCommand.COPY:
				_CopySelection();
				break;
			case EditCommand.CUT:
				if(_CopySelection()) { _ReplaceSelection(string.Empty, _EditKind.SINGLE); }
				break;
			case EditCommand.DELETE:
				_ReplaceSelection(string.Empty, _EditKind.SINGLE);
				break;
			case EditCommand.PASTE:
				if(_Clipboard._TryGetText(out string text)) { _ReplaceSelection(text, _EditKind.SINGLE); }
				break;
			case EditCommand.UNDO:
				_MoveHistory(true);
				break;
			case EditCommand.REDO:
				_MoveHistory(false);
				break;
			case EditCommand.SELECT_ALL:
				_SetSelection(0, _Buffer._Length, false);
				break;
			case EditCommand.CLEAR_SELECTION:
				_SetSelection(_Caret, _Caret, true);
				break;
		}
	}
}
