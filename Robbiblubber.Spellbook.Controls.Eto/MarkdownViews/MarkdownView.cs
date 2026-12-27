namespace Robbiblubber.Spellbook.Controls;

using System.Text;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.MarkdownViewColors._Slot;



/// <summary>This class implements a self-drawn, read-only view for Markdown.</summary>
/// <remarks><para>The view shows headings, lists, task lists, quotes, alerts, tables, code blocks and links. It draws the whole document
///          itself, so a selection can start and end anywhere, for example in a table cell and in a code block. It is copied as text
///          or, with Shift, as Markdown.</para>
///          <para>The document consists of one or more sections (<see cref="Sections"/>), for example the messages of a conversation.
///          Text can be appended while it is received (<see cref="Append(string)"/>).</para>
///          <para>Code blocks are colored by the tokenizer registered for their language (<see cref="Tokenizers"/>). HTML is shown as
///          source text.</para>
///          <para>Images are read from the <see cref="BaseDirectory"/> or are part of the text (<c>data:</c>). The view never loads images
///          from the network itself; an application that wants to show them sets an <see cref="ImageLoader"/>. If an image is not
///          available, its alternative text is shown.</para></remarks>
/// <example><code>
/// MarkdownView view = new();
/// view.Tokenizers["sql"] = new SqlTokenizer();
/// view.AddSection("How do I count rows?", "You", true);
/// view.AddSection("Use `COUNT(*)`:", "Joey");
/// view.Append("\n\n```sql\nSELECT COUNT(*) FROM orders;\n```");
/// </code></example>
public class MarkdownView: Drawable, IThemedControl, IEditable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Width of the scroll bar.</summary>
	private const float _SCROLLBAR_WIDTH = 12f;

	/// <summary>Minimum length of the scroll bar thumb.</summary>
	private const float _MINIMUM_THUMB = 20f;

	/// <summary>Number of lines scrolled by a mouse wheel step.</summary>
	private const float _WHEEL_LINES = 3f;

	/// <summary>Space around the document in units of the font size.</summary>
	private const float _PADDING = 0.9f;

	/// <summary>Space inside of code blocks and highlighted sections in units of the font size.</summary>
	private const float _INNER_PADDING = 0.6f;

	/// <summary>Size of code in relation to the text.</summary>
	private const float _CODE_SIZE = 0.93f;

	/// <summary>Size of section titles in relation to the text.</summary>
	private const float _TITLE_SIZE = 0.9f;

	/// <summary>Width of the bar of a quote.</summary>
	private const float _BAR_WIDTH = 3f;

	/// <summary>Size of the copy button of code blocks.</summary>
	private const float _BUTTON_SIZE = 24f;

	/// <summary>Interval in seconds at which the view scrolls while the mouse selects outside of it.</summary>
	private const double _SCROLL_INTERVAL = 0.05;

	/// <summary>Time in seconds for which the copy button shows that the code has been copied.</summary>
	private const double _COPIED_TIME = 1.5;

	/// <summary>Distance the mouse can move between pressing and releasing the button on a link.</summary>
	private const float _CLICK_DISTANCE = 4f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sizes of the headings in relation to the text.</summary>
	private static readonly float[] _HeadingSizes = new float[] { 1.8f, 1.5f, 1.25f, 1.1f, 1f, 0.9f };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sections.</summary>
	private readonly List<MarkdownSection> _Sections = new();

	/// <summary>Blocks of all sections.</summary>
	private readonly List<_MarkdownBlock> _Blocks = new();

	/// <summary>Pieces of all sections.</summary>
	private readonly List<_MarkdownPiece> _Pieces = new();

	/// <summary>Fonts with their heights and baselines.</summary>
	private readonly Dictionary<(bool Code, FontStyle Style, float Size), (Font Font, float Height, float Baseline)> _Fonts = new();

	/// <summary>Images.</summary>
	private readonly _MarkdownImages _Images = new();

	/// <summary>Font, NULL for the default font.</summary>
	private Font? _Font = null;

	/// <summary>Font of code, NULL for the default font.</summary>
	private Font? _CodeFont = null;

	/// <summary>Default font of code.</summary>
	private Font? _DefaultCodeFont = null;

	/// <summary>Zoom factor.</summary>
	private float _Zoom = 1f;

	/// <summary>Determines if the user can change the zoom factor.</summary>
	private bool _AllowZoom = true;

	/// <summary>Zoom steps of the mouse wheel.</summary>
	private readonly _ZoomSteps _Steps = new();

	/// <summary>Determines if the border is shown.</summary>
	private bool _ShowBorder = true;

	/// <summary>Determines if the positions of the blocks are valid.</summary>
	private bool _LayoutValid = false;

	/// <summary>Height of the document.</summary>
	private float _ContentHeight = 0f;

	/// <summary>Scroll position.</summary>
	private float _ScrollY = 0f;

	/// <summary>Determines if the view scrolls to the end when it is laid out.</summary>
	private bool _FollowEnd = false;

	/// <summary>Position where the selection starts.</summary>
	private int _Anchor = 0;

	/// <summary>Position where the selection ends.</summary>
	private int _Caret = 0;

	/// <summary>Position of the mouse on the thumb while it is dragged, NULL if it is not dragged.</summary>
	private float? _Grip = null;

	/// <summary>Number of clicks at the same position, 0 if the mouse is not selecting.</summary>
	private int _Selecting = 0;

	/// <summary>Word or paragraph the selection has been started with.</summary>
	private (int Start, int End) _SelectionOrigin = (0, 0);

	/// <summary>Last position of the mouse.</summary>
	private PointF _Mouse = PointF.Empty;

	/// <summary>Position where the mouse button has been pressed.</summary>
	private PointF _Press = PointF.Empty;

	/// <summary>Link on which the mouse button has been pressed, NULL if there is none.</summary>
	private string? _PressedLink = null;

	/// <summary>Counter of double and triple clicks.</summary>
	private readonly _ClickCounter _Clicks = new();

	/// <summary>Timer that scrolls while the mouse selects outside of the view.</summary>
	private readonly UITimer _ScrollTimer;

	/// <summary>Code block under the mouse, NULL if there is none.</summary>
	private _MarkdownBlock? _HotCode = null;

	/// <summary>Determines if the mouse is on the copy button.</summary>
	private bool _HotButton = false;

	/// <summary>Code block that has been copied with its button, NULL if there is none.</summary>
	private _MarkdownBlock? _CopiedCode = null;

	/// <summary>Timer that resets the copy button.</summary>
	private readonly UITimer _CopiedTimer;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MarkdownView(): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		Colors = new MarkdownViewColors();
		Colors.Changed += _Colors_Changed;
		CodeColors = new CodeEditorColors();
		CodeColors.Changed += _Colors_Changed;

		_Images._Loaded += _Images_Loaded;

		_ScrollTimer = new UITimer() { Interval = _SCROLL_INTERVAL };
		_ScrollTimer.Elapsed += _ScrollTimer_Elapsed;
		_CopiedTimer = new UITimer() { Interval = _COPIED_TIME };
		_CopiedTimer.Elapsed += _CopiedTimer_Elapsed;

		CanFocus = true;
		ContextMenu = _CreateContextMenu();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the width of the border.</summary>
	private float _BorderWidth
	{
		get { return (_ShowBorder ? 1f : 0f); }
	}


	/// <summary>Gets the size of the text in pixels, which is the unit of all distances.</summary>
	private float _Em
	{
		get { return _GetFont(false, FontStyle.None, 1f).Height * 0.8f; }
	}


	/// <summary>Gets the largest scroll position.</summary>
	private float _MaximumScroll
	{
		get { return Math.Max(0f, _ContentHeight - _GetView().Height); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the context menu.</summary>
	/// <returns>Returns the menu.</returns>
	private ContextMenu _CreateContextMenu()
	{
		ButtonMenuItem copy = new((m, n) => Copy()) { Text = MarkdownViewTexts.Copy };
		ButtonMenuItem markdown = new((m, n) => CopyMarkdown()) { Text = MarkdownViewTexts.CopyMarkdown };
		ButtonMenuItem all = new((m, n) => SelectAll()) { Text = MarkdownViewTexts.SelectAll };
		ContextMenu rval = new(copy, markdown, new SeparatorMenuItem(), all);

		rval.Opening += (m, n) => { copy.Enabled = markdown.Enabled = (SelectionLength > 0); };
		return rval;
	}


	/// <summary>Gets a font and its size.</summary>
	/// <param name="code">Determines if the font for code is returned.</param>
	/// <param name="style">Style.</param>
	/// <param name="size">Size in relation to the text.</param>
	/// <returns>Returns the font, its height and the distance of the baseline from its top.</returns>
	private (Font Font, float Height, float Baseline) _GetFont(bool code, FontStyle style, float size)
	{
		if(!_Fonts.TryGetValue((code, style, size), out (Font Font, float Height, float Baseline) rval))
		{
			Font source = (code ? CodeFont : Font);
			Font font = new(source.Family, source.Size * size * _Zoom, source.FontStyle | style);
			float height = _TextMetrics._Measure(font, "Xg").Height;

			rval = (font, height, ((font.LineHeight > 0f) ? (font.Baseline * height / font.LineHeight) : height));
			_Fonts.Add((code, style, size), rval);
		}
		return rval;
	}


	/// <summary>Discards all layouts and fonts.</summary>
	private void _ClearLayouts()
	{
		foreach(_MarkdownBlock i in _Blocks) { i._ClearLayout(); }
		foreach((Font Font, float Height, float Baseline) i in _Fonts.Values) { i.Font.Dispose(); }
		_Fonts.Clear();
		_LayoutValid = false;
		Invalidate();
	}


	/// <summary>Gets the bounds of the view without border and scroll bar.</summary>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetView()
	{
		float border = _BorderWidth;
		return new RectangleF(border, border, Math.Max(0f, Width - (2f * border) - _SCROLLBAR_WIDTH), Math.Max(0f, Height - (2f * border)));
	}


	/// <summary>Gets the size of a block in relation to the text.</summary>
	/// <param name="block">Block.</param>
	/// <returns>Returns the size.</returns>
	private static float _GetSize(_MarkdownBlock block)
	{
		return block._Kind switch
		{
			_MarkdownBlockKind.TITLE => _TITLE_SIZE,
			_MarkdownBlockKind.TEXT => ((block._Level > 0) ? _HeadingSizes[Math.Min(block._Level, _HeadingSizes.Length) - 1] : 1f),
			_ => 1f
		};
	}


	/// <summary>Gets the space above a block in units of the font size.</summary>
	/// <param name="block">Block.</param>
	/// <param name="previous">Previous block, NULL if the block is the first one.</param>
	/// <returns>Returns the space.</returns>
	private static float _GetSpace(_MarkdownBlock block, _MarkdownBlock? previous)
	{
		if(previous is null) { return (block._Section!.Highlighted ? _INNER_PADDING : 0f); }
		if(block._Section != previous._Section) { return 1.4f + (block._Section!.Highlighted ? _INNER_PADDING : 0f) + (previous._Section!.Highlighted ? _INNER_PADDING : 0f); }

		if((previous._Kind == _MarkdownBlockKind.TITLE) || (previous._Kind == _MarkdownBlockKind.ALERT)) { return 0.3f; }
		if(block._Level > 0) { return ((previous._Level > 0) ? 0.8f : 1.3f); }
		if(previous._Level > 0) { return 0.6f; }

		return (block._IsTight ? 0.25f : 0.8f);
	}


	/// <summary>Creates the layout of a piece.</summary>
	/// <param name="piece">Piece.</param>
	/// <param name="width">Width at which the text is wrapped, NULL if it is not wrapped.</param>
	/// <param name="tokens">Tokens of a line of code, NULL for other pieces.</param>
	private void _LayoutPiece(_MarkdownPiece piece, float? width, List<CodeToken>? tokens)
	{
		if((piece._Image is not null) && (_Images._Get(piece._Image) is Image image))
		{
			SizeF natural = new(Math.Max(1f, image.Width * _Zoom), Math.Max(1f, image.Height * _Zoom));
			float scale = Math.Min(1f, Math.Max(1f, (width ?? natural.Width)) / natural.Width);

			piece._Layout?.Dispose();
			piece._Layout = new _ImageLayout(image, piece._Text.Length, natural * scale);
			piece._RowHeight = (float) Math.Ceiling(natural.Height * scale);
			return;
		}

		_MarkdownBlock block = piece._Block;
		float size = _GetSize(block);
		bool code = (block._Kind == _MarkdownBlockKind.CODE);
		bool bold = ((block._Level > 0) || (block._Kind == _MarkdownBlockKind.TITLE) || ((block._Kind == _MarkdownBlockKind.TABLE) && (piece._Row == 0)));
		(Font font, float height, float baseline) = _GetFont(code, bold ? FontStyle.Bold : FontStyle.None, (code ? (size * _CODE_SIZE) : size));
		float descent = height - baseline;
		Color fore = Colors._Get((block._Level > 0) ? Slot.HEADING_COLOR : ((block._Kind == _MarkdownBlockKind.TITLE) ? Slot.MARKER_COLOR : Slot.FORE_COLOR));
		List<_TextRun> runs = new();

		if(block._Kind == _MarkdownBlockKind.ALERT) { fore = Colors._GetAlert(block._Quotes[^1]._Alert); }

		if(code)
		{
			fore = CodeColors._Get(CodeTokenKind.TEXT);
			foreach(CodeToken i in (tokens ?? Enumerable.Empty<CodeToken>()))
			{
				if((i.Kind != CodeTokenKind.TEXT) && (i.Length > 0)) { runs.Add(new _TextRun(i.Start, i.Length, CodeColors._Get(i.Kind))); }
			}
		}
		else
		{
			foreach(_MarkdownSpan i in piece._Spans)
			{
				bool mono = i.Style.HasFlag(_MarkdownStyle.CODE);
				FontStyle style = (((bold || i.Style.HasFlag(_MarkdownStyle.BOLD)) ? FontStyle.Bold : FontStyle.None) | (i.Style.HasFlag(_MarkdownStyle.ITALIC) ? FontStyle.Italic : FontStyle.None));
				(Font Font, float Height, float Baseline) part = _GetFont(mono, style, (mono ? (size * _CODE_SIZE) : size));

				runs.Add(new _TextRun(i.Start, i.Length, ((i.Link is null) ? fore : Colors._Get(Slot.LINK_COLOR)), (i.Link is not null), ((part.Font == font) ? null : part.Font), i.Style.HasFlag(_MarkdownStyle.STRIKETHROUGH)));
				baseline = Math.Max(baseline, part.Baseline);
				descent = Math.Max(descent, part.Height - part.Baseline);
			}
		}

		float leading = (float) Math.Round((baseline + descent) * (code ? 0.05f : 0.12f));
		piece._RowHeight = (float) Math.Ceiling(baseline + descent) + leading;
		piece._Layout?.Dispose();
		piece._Layout = _PlatformServices._Current._CreateLineLayout(this, piece._Text, new _LineFormat(font, fore, _TextMetrics._Measure(font, "0000").Width, ((width is null) ? null : Math.Max(1f, width.Value)),
																	 (float) Math.Round(baseline + (leading / 2f))), runs);
	}


	/// <summary>Lays out a block.</summary>
	/// <param name="block">Block.</param>
	/// <param name="left">Left side of the document.</param>
	/// <param name="right">Right side of the document.</param>
	private void _LayoutBlock(_MarkdownBlock block, float left, float right)
	{
		float em = _Em;
		float y = 0f;

		left = (float) Math.Round(left + (block._Indent * em));
		switch(block._Kind)
		{
			case _MarkdownBlockKind.RULE:
				block._Height = 1f;
				return;
			case _MarkdownBlockKind.TABLE:
				_LayoutTable(block, left, right);
				return;
			case _MarkdownBlockKind.CODE:
				float padding = (float) Math.Round(_INNER_PADDING * em);
				ICodeTokenizer? tokenizer = null;
				int state = 0;

				if(block._Language is not null) { Tokenizers.TryGetValue(block._Language.Split(' ', '{', ',')[0], out tokenizer); }
				y = padding;
				foreach(_MarkdownPiece i in block._Pieces)
				{
					List<CodeToken> tokens = new();
					if(tokenizer is not null) { state = tokenizer.Tokenize(i._Text, state, tokens); }

					_LayoutPiece(i, right - left - (2f * padding), tokens);
					_Place(i, left + padding, y, right - left - (2f * padding));
					y += i._Height;
				}
				block._Height = y + padding;
				return;
		}

		float x = left;
		float bottom = 0f;
		foreach(_MarkdownPiece i in block._Pieces)
		{
			_LayoutPiece(i, right - left, null);

			// Images that follow each other are placed side by side as long as they fit.
			float width = ((i._Image is null) ? (right - left) : i._Layout!._Width);
			if((x > left) && ((i._Image is null) || ((x + width) > right)))
			{
				x = left;
				y = bottom;
			}

			_Place(i, x, y, width);
			bottom = Math.Max(bottom, y + i._Height);
			if(i._Image is null) { y = bottom; } else { x += (float) Math.Ceiling(width + (0.4f * em)); }
		}
		block._Height = bottom + (((block._Level == 1) || (block._Level == 2)) ? (float) Math.Round(0.3f * em) : 0f);
	}


	/// <summary>Sets the position of a piece.</summary>
	/// <param name="piece">Piece.</param>
	/// <param name="x">Left side.</param>
	/// <param name="y">Top relative to the block.</param>
	/// <param name="width">Available width.</param>
	private static void _Place(_MarkdownPiece piece, float x, float y, float width)
	{
		piece._X = x;
		piece._Y = y;
		piece._Width = width;
	}


	/// <summary>Lays out a table.</summary>
	/// <param name="block">Block.</param>
	/// <param name="left">Left side of the table.</param>
	/// <param name="right">Right side of the document.</param>
	private void _LayoutTable(_MarkdownBlock block, float left, float right)
	{
		float padding = (float) Math.Round(0.5f * _Em);
		int columns = block._Alignments.Length;
		int rows = block._Pieces.Max(m => m._Row) + 1;
		float[] widths = new float[columns];
		float y = 1f;

		foreach(_MarkdownPiece i in block._Pieces)
		{
			_LayoutPiece(i, null, null);
			widths[i._Column] = Math.Max(widths[i._Column], (float) Math.Ceiling(i._Layout!._Width) + 1f);
		}

		float[] natural = (float[]) widths.Clone();
		_ShrinkColumns(widths, right - left - 1f - (columns * ((2f * padding) + 1f)));

		block._Columns = new float[columns + 1];
		block._Columns[0] = left;
		for(int i = 0; i < columns; i++) { block._Columns[i + 1] = block._Columns[i] + widths[i] + (2f * padding) + 1f; }

		block._Rows = new float[rows + 1];
		for(int i = 0; i < rows; i++)
		{
			float bottom = y;

			for(int j = 0; j < columns; j++)
			{
				float top = y + (padding / 2f);
				foreach(_MarkdownPiece k in block._Pieces.Where(m => (m._Row == i) && (m._Column == j)))
				{
					if(widths[j] < natural[j]) { _LayoutPiece(k, widths[j], null); }
					_Place(k, block._Columns[j] + 1f + padding, (float) Math.Round(top), widths[j]);
					top += k._Height;
				}
				bottom = Math.Max(bottom, top + (padding / 2f));
			}
			block._Rows[i] = y;
			y = (float) Math.Round(bottom) + 1f;
		}
		block._Rows[rows] = y;
		block._Height = y;
	}


	/// <summary>Reduces the widths of the widest columns until a table fits.</summary>
	/// <param name="widths">Column widths.</param>
	/// <param name="available">Available width.</param>
	private static void _ShrinkColumns(float[] widths, float available)
	{
		float rest = Math.Max(widths.Length * 20f, available);
		int count = widths.Length;

		if(widths.Sum() <= rest) { return; }

		foreach(int i in Enumerable.Range(0, widths.Length).OrderBy(m => widths[m]).ToArray())
		{
			widths[i] = Math.Min(widths[i], (float) Math.Floor(rest / count));
			rest -= widths[i];
			count--;
		}
	}


	/// <summary>Lays out the document. Blocks that are already laid out for the width are only moved.</summary>
	private void _EnsureLayout()
	{
		if(_LayoutValid) { return; }

		float em = _Em;
		float padding = (float) Math.Round(_PADDING * em);
		RectangleF view = _GetView();
		float width = Math.Max(em * 5f, view.Width);
		float y = padding;
		_MarkdownBlock? previous = null;

		foreach(_MarkdownBlock i in _Blocks)
		{
			if(i._LayoutWidth != width)
			{
				float inner = (i._Section!.Highlighted ? (_INNER_PADDING * em) : 0f);

				_LayoutBlock(i, view.X + padding + inner, view.X + width - padding - inner);
				i._LayoutWidth = width;
			}
			i._Space = (float) Math.Round(_GetSpace(i, previous) * em);
			i._Y = y + i._Space;
			y = i._Y + i._Height;

			float outer = (i._Section!.Highlighted ? (float) Math.Round(_INNER_PADDING * em) : 0f);
			if(i._Section != previous?._Section) { i._Section._Top = i._Y - outer; }
			i._Section._Bottom = y + outer;
			previous = i;
		}

		_ContentHeight = y + padding + ((previous?._Section!.Highlighted == true) ? (float) Math.Round(_INNER_PADDING * em) : 0f);
		_LayoutValid = true;

		if(_FollowEnd) { _ScrollY = _MaximumScroll; }
		_FollowEnd = false;
		_ScrollY = Math.Clamp(_ScrollY, 0f, _MaximumScroll);
	}


	/// <summary>Discards the images and loads them again when they are shown.</summary>
	private void _ReloadImages()
	{
		foreach(_MarkdownBlock i in _Blocks)
		{
			if(i._Pieces.Any(m => (m._Image is not null))) { i._ClearLayout(); }
		}
		_Images._Clear();
		_InvalidateLayout();
	}


	/// <summary>Discards the positions of the blocks, but not their layouts.</summary>
	private void _InvalidateLayout()
	{
		_LayoutValid = false;
		Invalidate();
	}


	/// <summary>Gets the top of a block.</summary>
	/// <param name="block">Block.</param>
	/// <returns>Returns the position in the document.</returns>
	private float _GetTop(_MarkdownBlock block)
	{
		_EnsureLayout();
		return block._Y;
	}


	/// <summary>Gets the left side of a row.</summary>
	/// <param name="piece">Piece.</param>
	/// <param name="row">Row index.</param>
	/// <returns>Returns the position, which depends on the alignment in tables.</returns>
	private static float _GetRowX(_MarkdownPiece piece, int row)
	{
		int align = ((piece._Block._Kind == _MarkdownBlockKind.TABLE) ? piece._Block._Alignments[piece._Column] : -1);

		if(align < 0) { return piece._X; }
		return (float) Math.Round(piece._X + ((piece._Width - piece._Layout!._GetX(row, _GetRowEnd(piece, row))) * ((align == 0) ? 0.5f : 1f)));
	}


	/// <summary>Gets the end of a row.</summary>
	/// <param name="piece">Piece.</param>
	/// <param name="row">Row index.</param>
	/// <returns>Returns the position in the piece after the last character of the row.</returns>
	private static int _GetRowEnd(_MarkdownPiece piece, int row)
	{
		return ((row < (piece._Layout!._RowCount - 1)) ? piece._Layout._GetRowStart(row + 1) : piece._Text.Length);
	}


	/// <summary>Gets the index of the first block that ends below a position.</summary>
	/// <param name="y">Vertical position in the document.</param>
	/// <returns>Returns the index, the number of blocks if there is none.</returns>
	private int _FindBlock(float y)
	{
		int low = 0;
		int high = _Blocks.Count;

		while(low < high)
		{
			int middle = (low + high) / 2;
			if((_Blocks[middle]._Y + _Blocks[middle]._Height) > y) { high = middle; } else { low = middle + 1; }
		}
		return low;
	}


	/// <summary>Gets the piece next to a point.</summary>
	/// <param name="location">Location in the control.</param>
	/// <param name="y">Returns the vertical position relative to the piece.</param>
	/// <returns>Returns the piece, NULL if there are none.</returns>
	private _MarkdownPiece? _GetPieceAt(PointF location, out float y)
	{
		_EnsureLayout();

		float top = location.Y - _BorderWidth + _ScrollY;
		int index = Math.Min(_FindBlock(top), _Blocks.Count - 1);

		y = 0f;
		if(_Pieces.Count == 0) { return null; }

		// Between two blocks, the nearer one counts.
		if((index > 0) && (top < (_Blocks[index]._Y - (_Blocks[index]._Space / 2f)))) { index--; }
		if(_Blocks[index]._Pieces.Count == 0)
		{
			int next = _Blocks.FindIndex(index, m => (m._Pieces.Count > 0));
			index = ((next >= 0) ? next : _Blocks.FindLastIndex(m => (m._Pieces.Count > 0)));
		}

		_MarkdownBlock block = _Blocks[index];
		IEnumerable<_MarkdownPiece> pieces = block._Pieces;

		y = top - block._Y;
		if(block._Kind == _MarkdownBlockKind.TABLE)
		{
			int row = 0;
			int column = 0;

			while((row < (block._Rows.Length - 2)) && (y >= block._Rows[row + 1])) { row++; }
			while((column < (block._Columns.Length - 2)) && (location.X >= block._Columns[column + 1])) { column++; }
			pieces = pieces.Where(m => (m._Row == row) && (m._Column == column));
		}

		_MarkdownPiece rval = pieces.First();
		foreach(_MarkdownPiece i in pieces)
		{
			if((y >= i._Y) && ((i._Y > rval._Y) || (location.X >= i._X))) { rval = i; }
		}
		y -= rval._Y;

		return rval;
	}


	/// <summary>Gets the text position next to a point.</summary>
	/// <param name="location">Location in the control.</param>
	/// <returns>Returns the position.</returns>
	private int _GetPositionAt(PointF location)
	{
		_MarkdownPiece? piece = _GetPieceAt(location, out float y);

		if(piece is null) { return 0; }

		int row = Math.Clamp((int) Math.Floor(y / piece._RowHeight), 0, piece._Layout!._RowCount - 1);
		return piece._Start + Math.Min(piece._Text.Length, piece._Layout._GetIndex(row, location.X - _GetRowX(piece, row)));
	}


	/// <summary>Gets the link at a point.</summary>
	/// <param name="location">Location in the control.</param>
	/// <returns>Returns the link target, NULL if there is no link.</returns>
	private string? _GetLinkAt(PointF location)
	{
		if(!_GetView().Contains(location)) { return null; }

		_MarkdownPiece? piece = _GetPieceAt(location, out float y);
		if((piece is null) || (y < 0f) || (y >= piece._Height)) { return null; }

		int row = (int) Math.Floor(y / piece._RowHeight);
		float x = location.X - _GetRowX(piece, row);

		foreach(_MarkdownSpan i in piece._Spans)
		{
			if(i.Link is null) { continue; }

			int start = Math.Max(i.Start, piece._Layout!._GetRowStart(row));
			int end = Math.Min(i.Start + i.Length, _GetRowEnd(piece, row));
			if((end > start) && piece._Layout._GetAreas(row, start, end).Any(m => (x >= m.X) && (x < (m.X + m.Width)))) { return i.Link; }
		}
		return null;
	}


	/// <summary>Gets the index of the piece that contains a text position.</summary>
	/// <param name="position">Position.</param>
	/// <returns>Returns the index; a position in a separator belongs to the piece before it.</returns>
	private int _FindPiece(int position)
	{
		int low = 0;
		int high = _Pieces.Count - 1;

		while(low < high)
		{
			int middle = (low + high + 1) / 2;
			if(_Pieces[middle]._Start <= position) { low = middle; } else { high = middle - 1; }
		}
		return low;
	}


	/// <summary>Gets the separator before a piece.</summary>
	/// <param name="index">Index of the piece.</param>
	/// <returns>Returns the text that separates it from the previous piece.</returns>
	private string _GetSeparator(int index)
	{
		if(index == 0) { return string.Empty; }

		_MarkdownPiece piece = _Pieces[index];
		_MarkdownPiece previous = _Pieces[index - 1];

		if(piece._Block == previous._Block)
		{
			return (((piece._Block._Kind == _MarkdownBlockKind.TABLE) && (piece._Row == previous._Row) && (piece._Column != previous._Column)) ? "\t" : "\n");
		}
		return ((piece._Block._IsTight || (previous._Block._Kind == _MarkdownBlockKind.TITLE) || (previous._Block._Kind == _MarkdownBlockKind.ALERT)) ? "\n" : "\n\n");
	}


	/// <summary>Gets a part of the document as text.</summary>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <param name="markers">Determines if list markers are included.</param>
	/// <returns>Returns the text.</returns>
	private string _GetText(int start, int end, bool markers)
	{
		StringBuilder rval = new();

		if((_Pieces.Count == 0) || (end <= start)) { return string.Empty; }

		int first = _FindPiece(start);
		for(int i = first; (i < _Pieces.Count) && (_Pieces[i]._Start <= end); i++)
		{
			_MarkdownPiece piece = _Pieces[i];
			_MarkdownBlock block = piece._Block;
			int from = Math.Clamp(start - piece._Start, 0, piece._Text.Length);
			int to = Math.Clamp(end - piece._Start, 0, piece._Text.Length);

			if(i > first) { rval.Append(_GetSeparator(i)); }
			if(markers && (block._ListDepth > 0) && (from == 0) && ((i > first) || (end > piece._End)))
			{
				rval.Append(' ', 2 * (block._ListDepth - 1));
				if((block._Marker is not null) && (block._Pieces[0] == piece)) { rval.Append(block._Marker).Append(' '); }
				else { rval.Append(' ', 2); }
			}
			rval.Append(piece._Text, from, to - from);
		}
		return rval.ToString();
	}


	/// <summary>Gets a part of the document as Markdown.</summary>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <returns>Returns the Markdown text. Formatted parts, tables and code blocks that are selected in part are returned as a whole, except
	///          if the selection does not leave a code block or a table cell.</returns>
	private string _GetMarkdown(int start, int end)
	{
		List<string> rval = new();

		if((_Pieces.Count == 0) || (end <= start)) { return string.Empty; }

		int first = _FindPiece(start);
		int last = _FindPiece(end);
		if((first < last) && (start >= _Pieces[first]._End) && (_Pieces[first]._Text.Length > 0)) { first++; }

		while(first <= last)
		{
			MarkdownSection section = _Pieces[first]._Block._Section!;
			string title = string.Empty;
			int stop = first;

			while((stop < last) && (_Pieces[stop + 1]._Block._Section == section)) { stop++; }
			if((_Pieces[first]._Block._Kind == _MarkdownBlockKind.TITLE) && ((stop > first) || (last > stop)))
			{
				title = "**" + _Pieces[first]._Text + ":**\n\n";
				first++;
			}
			rval.Add(title + ((first <= stop) ? _GetMarkdown(section, first, stop, start, end) : string.Empty));
			first = stop + 1;
		}
		return string.Join("\n\n---\n\n", rval);
	}


	/// <summary>Gets a part of a section as Markdown.</summary>
	/// <param name="section">Section.</param>
	/// <param name="first">Index of the first piece.</param>
	/// <param name="last">Index of the last piece.</param>
	/// <param name="start">Start position.</param>
	/// <param name="end">End position.</param>
	/// <returns>Returns the Markdown text.</returns>
	private string _GetMarkdown(MarkdownSection section, int first, int last, int start, int end)
	{
		_MarkdownPiece head = _Pieces[first];
		_MarkdownPiece tail = _Pieces[last];
		int from = Math.Clamp(start - head._Start, 0, head._Text.Length);
		int to = Math.Clamp(end - tail._Start, 0, tail._Text.Length);
		bool whole = ((from == 0) && ((first < last) || (to == tail._Text.Length)));
		int sourceStart;
		int sourceEnd;

		if((head._Block == tail._Block) && (head._Block._Kind == _MarkdownBlockKind.CODE)) { return _GetText(start, end, false); }
		if(head._Block._Kind is _MarkdownBlockKind.TITLE or _MarkdownBlockKind.ALERT)
		{
			if(first == last) { return _GetText(start, end, false); }
			whole = true;
		}

		if(_IsAtomic(head) && (first != last)) { sourceStart = head._Block._SourceStart; }
		else if(whole && (head._Block._Pieces[0] == head) && !_IsAtomic(head)) { sourceStart = head._Block._SourceStart; }
		else
		{
			_MarkdownSpan? span = head._GetSpan(from);
			if(span is null) { sourceStart = ((head._Spans.Count > 0) ? head._Spans[^1].SourceEnd : head._Block._SourceStart); }
			else { sourceStart = span.SourceStart + (span.IsExact ? (from - span.Start) : 0); }
		}

		if(_IsAtomic(tail) && (first != last)) { sourceEnd = tail._Block._SourceEnd; }
		else if((to == tail._Text.Length) && (tail._Block._Pieces[^1] == tail) && !_IsAtomic(tail)) { sourceEnd = tail._Block._SourceEnd; }
		else
		{
			_MarkdownSpan? span = ((to > 0) ? tail._GetSpan(to - 1) : null);
			if(span is null) { sourceEnd = ((tail._Spans.Count > 0) ? tail._Spans[0].SourceStart : tail._Block._SourceEnd); }
			else { sourceEnd = (span.IsExact ? (span.SourceStart + (to - span.Start)) : span.SourceEnd); }
		}

		sourceStart = Math.Clamp(sourceStart, 0, section.Markdown.Length);
		return section.Markdown.Substring(sourceStart, Math.Clamp(sourceEnd, sourceStart, section.Markdown.Length) - sourceStart).TrimEnd('\n');
	}


	/// <summary>Determines if a piece is part of a block that is copied as a whole.</summary>
	/// <param name="piece">Piece.</param>
	/// <returns>Returns <c>true</c> for tables and code blocks, otherwise returns <c>false</c>.</returns>
	private static bool _IsAtomic(_MarkdownPiece piece)
	{
		return (piece._Block._Kind is _MarkdownBlockKind.TABLE or _MarkdownBlockKind.CODE);
	}


	/// <summary>Copies a text to the clipboard.</summary>
	/// <param name="text">Text.</param>
	private static void _CopyText(string text)
	{
		if(text.Length > 0) { _Clipboard._TrySetText(text.Replace("\n", Environment.NewLine)); }
	}


	/// <summary>Sets the selection.</summary>
	/// <param name="anchor">Position where the selection starts.</param>
	/// <param name="caret">Position where the selection ends.</param>
	private void _SetSelection(int anchor, int caret)
	{
		if((anchor == _Anchor) && (caret == _Caret)) { return; }

		_Anchor = anchor;
		_Caret = caret;
		Invalidate();
		_OnSelectionChanged(EventArgs.Empty);
	}


	/// <summary>Sets the scroll position.</summary>
	/// <param name="y">Scroll position.</param>
	private void _SetScroll(float y)
	{
		_EnsureLayout();
		_ScrollY = (float) Math.Round(Math.Clamp(y, 0f, _MaximumScroll));
		Invalidate();
	}


	/// <summary>Sets the zoom factor.</summary>
	/// <param name="zoom">Zoom factor.</param>
	/// <param name="y">Vertical position in the control whose text stays in place.</param>
	private void _SetZoom(float zoom, float y)
	{
		zoom = _ZoomSteps._Limit(zoom);
		if(zoom == _Zoom) { return; }

		_EnsureLayout();
		float top = y - _BorderWidth;
		int index = Math.Min(_FindBlock(top + _ScrollY), _Blocks.Count - 1);
		float share = ((index >= 0) ? ((top + _ScrollY - _Blocks[index]._Y) / Math.Max(1f, _Blocks[index]._Height)) : 0f);

		_Zoom = zoom;
		_ClearLayouts();
		_EnsureLayout();
		if((index >= 0) && (_ScrollY > 0f)) { _SetScroll(_Blocks[index]._Y + (share * _Blocks[index]._Height) - top); }

		ZoomChanged?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Gets the word or paragraph at a position.</summary>
	/// <param name="position">Position.</param>
	/// <param name="clicks">Number of clicks, 2 for words and 3 for paragraphs.</param>
	/// <returns>Returns the start and the end.</returns>
	private (int Start, int End) _GetUnit(int position, int clicks)
	{
		if(_Pieces.Count == 0) { return (0, 0); }

		_MarkdownPiece piece = _Pieces[_FindPiece(position)];
		if(clicks == 3) { return (piece._Start, piece._End); }

		(int start, int end) = _TextNavigation._GetWord(piece._Text, Math.Min(position - piece._Start, piece._Text.Length));
		return (piece._Start + start, piece._Start + end);
	}


	/// <summary>Starts selecting with the mouse.</summary>
	/// <param name="e">Event arguments.</param>
	/// <param name="clicks">Number of clicks.</param>
	private void _BeginSelecting(MouseEventArgs e, int clicks)
	{
		int position = _GetPositionAt(e.Location);

		_Selecting = clicks;
		_Mouse = e.Location;
		if(clicks == 1) { _SetSelection(e.Modifiers.HasFlag(Keys.Shift) ? _Anchor : position, position); }
		else
		{
			_SelectionOrigin = _GetUnit(position, clicks);
			_SetSelection(_SelectionOrigin.Start, _SelectionOrigin.End);
		}
		CaptureMouse();
	}


	/// <summary>Extends the selection to the mouse.</summary>
	private void _ExtendSelection()
	{
		int position = _GetPositionAt(_Mouse);

		if(_Selecting == 1)
		{
			_SetSelection(_Anchor, position);
			return;
		}

		(int start, int end) = _GetUnit(position, _Selecting);
		if(start < _SelectionOrigin.Start) { _SetSelection(_SelectionOrigin.End, start); }
		else { _SetSelection(_SelectionOrigin.Start, Math.Max(end, _SelectionOrigin.End)); }
	}


	/// <summary>Ends selecting or scrolling with the mouse.</summary>
	/// <returns>Returns <c>true</c> if the mouse has been selecting or scrolling, otherwise returns <c>false</c>.</returns>
	private bool _EndMouse()
	{
		if((_Selecting == 0) && (_Grip is null)) { return false; }

		_Selecting = 0;
		_Grip = null;
		_ScrollTimer.Stop();
		ReleaseMouseCapture();
		Invalidate();

		return true;
	}


	/// <summary>Opens a link.</summary>
	/// <param name="url">Link target.</param>
	private void _OpenLink(string url)
	{
		MarkdownLinkEventArgs args = new(url);

		LinkClick?.Invoke(this, args);
		if(args.Handled) { return; }

		if(url.StartsWith('#')) { ScrollToHeading(url.Substring(1)); }
		else if(Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && ((uri.Scheme == Uri.UriSchemeHttp) || (uri.Scheme == Uri.UriSchemeHttps) || (uri.Scheme == Uri.UriSchemeMailto)))
		{
			Application.Instance.Open(uri.AbsoluteUri);
		}
	}


	/// <summary>Gets the bounds of the copy button of a code block.</summary>
	/// <param name="block">Block.</param>
	/// <returns>Returns the bounds in the control.</returns>
	private RectangleF _GetButton(_MarkdownBlock block)
	{
		_MarkdownPiece piece = block._Pieces[0];
		float padding = (float) Math.Round(_INNER_PADDING * _Em);

		return new RectangleF(piece._X + piece._Width + padding - _BUTTON_SIZE - 3f, block._Y - _ScrollY + _BorderWidth + 3f, _BUTTON_SIZE, _BUTTON_SIZE);
	}


	/// <summary>Updates the cursor, the tool tip and the copy button for the position of the mouse.</summary>
	/// <param name="location">Location of the mouse, NULL if it has left the control.</param>
	private void _UpdateHot(PointF? location)
	{
		_MarkdownBlock? code = null;
		bool button = false;
		string? link = null;
		bool text = false;

		if((location is PointF point) && _GetView().Contains(point))
		{
			_EnsureLayout();
			float y = point.Y - _BorderWidth + _ScrollY;
			int index = _FindBlock(y);

			text = true;
			if((index < _Blocks.Count) && (_Blocks[index]._Kind == _MarkdownBlockKind.CODE) && (y >= _Blocks[index]._Y))
			{
				code = _Blocks[index];
				button = _GetButton(code).Contains(point);
			}
			if(!button) { link = _GetLinkAt(point); }
		}

		Cursor cursor = ((button || (link is not null)) ? Cursors.Pointer : (text ? Cursors.IBeam : Cursors.Default));
		string? toolTip = (button ? MarkdownViewTexts.CopyCode : link);
		if(Cursor != cursor) { Cursor = cursor; }
		if((ToolTip ?? string.Empty) != (toolTip ?? string.Empty)) { ToolTip = toolTip; }

		if((code == _HotCode) && (button == _HotButton)) { return; }

		_HotCode = code;
		_HotButton = button;
		Invalidate();
	}


	/// <summary>Copies the code of a block and shows it on the button.</summary>
	/// <param name="block">Block.</param>
	private void _CopyCode(_MarkdownBlock block)
	{
		_CopyText(string.Join('\n', block._Pieces.Select(m => m._Text)));

		_CopiedCode = block;
		_CopiedTimer.Stop();
		_CopiedTimer.Start();
		Invalidate();
	}


	/// <summary>Gets the bounds of the scroll bar thumb.</summary>
	/// <param name="view">Bounds of the visible area.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetThumb(RectangleF view)
	{
		float height = Math.Min(view.Height, Math.Max(_MINIMUM_THUMB, view.Height * view.Height / Math.Max(1f, _ContentHeight)));
		return new RectangleF(view.Right, view.Y + ((view.Height - height) * ((_MaximumScroll > 0f) ? (_ScrollY / _MaximumScroll) : 0f)), _SCROLLBAR_WIDTH, height);
	}


	/// <summary>Handles a click on the scroll bar.</summary>
	/// <param name="location">Location of the click.</param>
	/// <returns>Returns <c>true</c> if the location is on the scroll bar, otherwise returns <c>false</c>.</returns>
	private bool _HandleScrollBar(PointF location)
	{
		RectangleF view = _GetView();
		RectangleF thumb = _GetThumb(view);

		if(location.X < view.Right) { return false; }

		if((location.Y >= thumb.Y) && (location.Y < thumb.Bottom))
		{
			_Grip = location.Y - thumb.Y;
			CaptureMouse();
			Invalidate();
		}
		else { _SetScroll(_ScrollY + ((location.Y < thumb.Y) ? -view.Height : view.Height)); }

		return true;
	}


	/// <summary>Handles a key.</summary>
	/// <param name="e">Event arguments.</param>
	/// <returns>Returns <c>true</c> if the key has been handled, otherwise returns <c>false</c>.</returns>
	private bool _HandleKey(KeyEventArgs e)
	{
		Keys common = (Application.Instance?.CommonModifier ?? Keys.Control);
		float line = _GetFont(false, FontStyle.None, 1f).Height;
		float page = _GetView().Height - (2f * line);

		if(_AllowZoom && (_ZoomSteps._FromKey(e, _Zoom) is float zoom)) { Zoom = zoom; }
		else if((e.KeyData == (common | Keys.C)) || (e.KeyData == (Keys.Control | Keys.Insert))) { Copy(); }
		else if(e.KeyData == (common | Keys.Shift | Keys.C)) { CopyMarkdown(); }
		else if(e.KeyData == (common | Keys.A)) { SelectAll(); }
		else if(e.KeyData == Keys.Up) { _SetScroll(_ScrollY - (2f * line)); }
		else if(e.KeyData == Keys.Down) { _SetScroll(_ScrollY + (2f * line)); }
		else if((e.KeyData == Keys.PageUp) || (e.KeyData == (Keys.Shift | Keys.Space))) { _SetScroll(_ScrollY - page); }
		else if((e.KeyData == Keys.PageDown) || (e.KeyData == Keys.Space)) { _SetScroll(_ScrollY + page); }
		else if((e.Key == Keys.Home) && !e.Shift) { _SetScroll(0f); }
		else if((e.Key == Keys.End) && !e.Shift) { _SetScroll(float.MaxValue); }
		else { return false; }

		return true;
	}


	/// <summary>Gets the back color for the current state.</summary>
	/// <returns>Returns the color.</returns>
	private Color _GetBackColor()
	{
		return Colors._Get(Enabled ? Slot.BACK_COLOR : Slot.DISABLED_BACK_COLOR);
	}


	/// <summary>Draws a block.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="view">Bounds of the visible area.</param>
	/// <param name="index">Block index.</param>
	private void _DrawBlock(Graphics g, RectangleF view, int index)
	{
		_MarkdownBlock block = _Blocks[index];
		_MarkdownBlock? previous = ((index > 0) ? _Blocks[index - 1] : null);
		float em = _Em;
		float top = view.Y + block._Y - _ScrollY;
		float left = view.X + (float) Math.Round(_PADDING * em) + (block._Section!.Highlighted ? (_INNER_PADDING * em) : 0f);
		float right = view.Right - (left - view.X);

		foreach(_MarkdownQuote i in block._Quotes)
		{
			float bar = (((previous is not null) && previous._Quotes.Contains(i)) ? block._Space : 0f);
			g.FillRectangle(Colors._GetAlert(i._Alert), (float) Math.Round(left + (i._Indent * em)), top - bar, _BAR_WIDTH, block._Height + bar);
		}

		float x = (float) Math.Round(left + (block._Indent * em));
		switch(block._Kind)
		{
			case _MarkdownBlockKind.RULE:
				g.FillRectangle(Colors._Get(Slot.LINE_COLOR), x, top, right - x, 1f);
				return;
			case _MarkdownBlockKind.CODE:
				g.FillRectangle(Colors._Get(Slot.CODE_BACK_COLOR), x, top, right - x, block._Height);
				break;
			case _MarkdownBlockKind.TABLE:
				_DrawTable(g, block, top);
				break;
			case _MarkdownBlockKind.TEXT:
				if((block._Level == 1) || (block._Level == 2)) { g.FillRectangle(Colors._Get(Slot.LINE_COLOR), x, top + block._Height - 1f, right - x, 1f); }
				break;
		}

		if(block._Marker is not null) { _DrawMarker(g, block, x, top); }
		foreach(_MarkdownPiece i in block._Pieces)
		{
			if(((top + i._Y) < view.Bottom) && ((top + i._Y + i._Height) > view.Y)) { _DrawPiece(g, i, top + i._Y); }
		}
		if((block == _HotCode) || (block == _CopiedCode)) { _DrawButton(g, block); }
	}


	/// <summary>Draws the background and the lines of a table.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="block">Block.</param>
	/// <param name="top">Top of the block.</param>
	private void _DrawTable(Graphics g, _MarkdownBlock block, float top)
	{
		Color color = Colors._Get(Slot.LINE_COLOR);
		float left = block._Columns[0];
		float width = block._Columns[^1] - left;

		g.FillRectangle(Colors._Get(Slot.HEADER_BACK_COLOR), left, top, width, block._Rows[1]);
		foreach(float i in block._Rows) { g.FillRectangle(color, left, top + i - 1f, width + 1f, 1f); }
		foreach(float i in block._Columns) { g.FillRectangle(color, i, top, 1f, block._Height); }
	}


	/// <summary>Draws a list marker.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="block">Block.</param>
	/// <param name="x">Left side of the block.</param>
	/// <param name="top">Top of the block.</param>
	private void _DrawMarker(Graphics g, _MarkdownBlock block, float x, float top)
	{
		(Font font, float height, float baseline) = _GetFont(false, FontStyle.None, 1f);
		float offset = ((block._Pieces.Count > 0) ? (block._Pieces[0]._Y + ((block._Pieces[0]._RowHeight - height) / 2f)) : 0f);

		using _LineLayout layout = _PlatformServices._Current._CreateLineLayout(this, block._Marker!, new _LineFormat(font, Colors._Get(Slot.MARKER_COLOR), height, null, (float) Math.Round(baseline)), Array.Empty<_TextRun>());
		layout._Draw(g, 0, (float) Math.Round(x - layout._Width - (0.5f * _Em)), (float) Math.Round(top + offset));
	}


	/// <summary>Draws a piece.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="piece">Piece.</param>
	/// <param name="top">Top of the piece.</param>
	private void _DrawPiece(Graphics g, _MarkdownPiece piece, float top)
	{
		_LineLayout layout = piece._Layout!;
		int selectionStart = SelectionStart - piece._Start;
		int selectionEnd = selectionStart + SelectionLength;

		for(int i = 0; i < layout._RowCount; i++)
		{
			float x = _GetRowX(piece, i);
			float y = top + (i * piece._RowHeight);
			int start = layout._GetRowStart(i);
			int end = _GetRowEnd(piece, i);

			if(piece._Block._Kind != _MarkdownBlockKind.CODE)
			{
				foreach(_MarkdownSpan j in piece._Spans)
				{
					if(!j.Style.HasFlag(_MarkdownStyle.CODE)) { continue; }
					foreach((float X, float Width) k in layout._GetAreas(i, Math.Max(start, j.Start), Math.Min(end, j.Start + j.Length)))
					{
						g.FillRectangle(Colors._Get(Slot.CODE_BACK_COLOR), x + k.X - 2f, y + 1f, k.Width + 4f, piece._RowHeight - 2f);
					}
				}
			}

			if((selectionEnd > selectionStart) && (selectionEnd >= start) && (selectionStart <= end))
			{
				Color color = Colors._Get(HasFocus ? Slot.SELECTION_BACK_COLOR : Slot.INACTIVE_SELECTION_BACK_COLOR);

				foreach((float X, float Width) j in layout._GetAreas(i, Math.Max(start, selectionStart), Math.Min(end, selectionEnd))) { g.FillRectangle(color, x + j.X, y, j.Width, piece._RowHeight); }

				// Shows that the line break is selected, too.
				if((end == piece._Text.Length) && (selectionEnd > end) && (piece != _Pieces[^1])) { g.FillRectangle(color, x + layout._GetX(i, end), y, 5f, piece._RowHeight); }
			}
			layout._Draw(g, i, x, y);

			// The selection would be hidden behind the image.
			if((layout is _ImageLayout) && (selectionStart < end) && (selectionEnd > start))
			{
				g.FillRectangle(new Color(Colors._Get(HasFocus ? Slot.SELECTION_BACK_COLOR : Slot.INACTIVE_SELECTION_BACK_COLOR), 0.5f), x, y, layout._Width, piece._RowHeight);
			}
		}
	}


	/// <summary>Draws the copy button of a code block.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="block">Block.</param>
	private void _DrawButton(Graphics g, _MarkdownBlock block)
	{
		RectangleF bounds = _GetButton(block);
		Color fore = Colors._Get(Slot.MARKER_COLOR);
		Color back = Colors._Get(_HotButton ? Slot.LINE_COLOR : Slot.CODE_BACK_COLOR);
		float x = (float) Math.Round(bounds.X) + 6f;
		float y = (float) Math.Round(bounds.Y) + 6f;

		g.FillRectangle(back, bounds);
		if(block == _CopiedCode)
		{
			for(int i = 0; i < 4; i++) { g.FillRectangle(Colors._Get(Slot.TIP_COLOR), x + i, y + 5f + i, 2f, 2f); }
			for(int i = 0; i < 8; i++) { g.FillRectangle(Colors._Get(Slot.TIP_COLOR), x + 3f + i, y + 8f - i, 2f, 2f); }
			return;
		}

		// Two overlapping sheets.
		g.FillRectangle(fore, x + 4f, y, 8f, 9f);
		g.FillRectangle(back, x + 5f, y + 1f, 6f, 7f);
		g.FillRectangle(back, x - 1f, y + 2f, 10f, 11f);
		g.FillRectangle(fore, x, y + 3f, 8f, 9f);
		g.FillRectangle(back, x + 1f, y + 4f, 6f, 7f);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Collects the blocks of all sections after a section has been changed.</summary>
	internal void _UpdateBlocks()
	{
		int position = 0;

		if(_LayoutValid && FollowEnd && (_Selecting == 0) && (_ScrollY >= (_MaximumScroll - 2f))) { _FollowEnd = true; }

		_Blocks.Clear();
		_Pieces.Clear();
		foreach(MarkdownSection i in _Sections)
		{
			if((i.Title is not null) && (i._TitleBlock is null))
			{
				i._TitleBlock = new _MarkdownBlock(_MarkdownBlockKind.TITLE);
				i._TitleBlock._Pieces.Add(new _MarkdownPiece(i._TitleBlock) { _Text = i.Title });
			}

			if(i._TitleBlock is not null) { _Blocks.Add(i._TitleBlock); }
			_Blocks.AddRange(i._Blocks);
			foreach(_MarkdownBlock j in i._Blocks) { j._Section = i; }
			if(i._TitleBlock is not null) { i._TitleBlock._Section = i; }
		}
		foreach(_MarkdownBlock i in _Blocks) { _Pieces.AddRange(i._Pieces); }

		for(int i = 0; i < _Pieces.Count; i++)
		{
			position += _GetSeparator(i).Length;
			_Pieces[i]._Start = position;
			position += _Pieces[i]._Text.Length;
		}

		_HotCode = null;
		if((_CopiedCode is not null) && !_Blocks.Contains(_CopiedCode)) { _CopiedCode = null; }
		_InvalidateLayout();
		_SetSelection(Math.Min(_Anchor, position), Math.Min(_Caret, position));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="SelectionChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectionChanged(EventArgs e)
	{
		SelectionChanged?.Invoke(this, e);
		EditStateChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selection has changed.</summary>
	public event EventHandler? SelectionChanged;


	/// <summary>Occurs when the zoom factor has changed.</summary>
	public event EventHandler? ZoomChanged;


	/// <summary>Occurs when a link has been clicked.</summary>
	/// <remarks>If the event is not handled, the view scrolls to headings (<c>#heading</c>) and opens web and mail addresses. Other links are
	///          ignored.</remarks>
	public event EventHandler<MarkdownLinkEventArgs>? LinkClick;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the colors.</summary>
	public MarkdownViewColors Colors
	{
		get;
	}


	/// <summary>Gets the syntax colors of code blocks.</summary>
	public CodeEditorColors CodeColors
	{
		get;
	}


	/// <summary>Gets the tokenizers of code blocks by language, for example <c>sql</c>.</summary>
	/// <remarks>Register the tokenizers before the text is set. Upper and lower case are the same.</remarks>
	public IDictionary<string, ICodeTokenizer> Tokenizers
	{
		get;
	} = new Dictionary<string, ICodeTokenizer>(StringComparer.OrdinalIgnoreCase);


	/// <summary>Gets or sets the directory that relative image paths refer to, NULL if no files are read.</summary>
	/// <remarks>Absolute paths and network paths are never read.</remarks>
	public string? BaseDirectory
	{
		get { return _Images._BaseDirectory; }
		set
		{
			if(_Images._BaseDirectory == value) { return; }

			_Images._BaseDirectory = value;
			_ReloadImages();
		}
	}


	/// <summary>Gets or sets a function that loads images, NULL for none.</summary>
	/// <remarks><para>The function gets the address as it is written in the Markdown text. If it returns NULL, the view tries to load the image
	///          itself. The function is called in the thread of the user interface; the view does not dispose its images.</para>
	///          <para>Be careful with images from the network if the text comes from an unknown source or an AI model: the address alone can
	///          send data to a server.</para></remarks>
	public Func<string, Task<Image?>>? ImageLoader
	{
		get { return _Images._Loader; }
		set
		{
			_Images._Loader = value;
			_ReloadImages();
		}
	}


	/// <summary>Gets the sections.</summary>
	public IReadOnlyList<MarkdownSection> Sections
	{
		get { return _Sections; }
	}


	/// <summary>Gets or sets the Markdown text.</summary>
	/// <remarks>Setting the text replaces all sections by a single one without title and scrolls to the start.</remarks>
	public string Markdown
	{
		get { return string.Join("\n\n", _Sections.Select(m => m.Markdown)); }
		set
		{
			Clear();
			AddSection(value ?? string.Empty);
			_FollowEnd = false;
			_ScrollY = 0f;
		}
	}


	/// <summary>Gets the shown text without formatting.</summary>
	/// <remarks>Selection positions refer to this text. Table cells are separated by tabs; list markers are not part of the text.</remarks>
	public string Text
	{
		get { return ((_Pieces.Count == 0) ? string.Empty : _GetText(0, _Pieces[^1]._End, false)); }
	}


	/// <summary>Gets or sets the font of the text.</summary>
	/// <remarks>The default is the font of the operating system.</remarks>
	public Font Font
	{
		get { return (_Font ?? SystemFonts.Default()); }
		set
		{
			_Font = value;
			_ClearLayouts();
		}
	}


	/// <summary>Gets or sets the font of code.</summary>
	/// <remarks>The default is a fixed-width font of the operating system.</remarks>
	public Font CodeFont
	{
		get { return (_CodeFont ?? (_DefaultCodeFont ??= CodeEditor._CreateDefaultFont())); }
		set
		{
			_CodeFont = value;
			_ClearLayouts();
		}
	}


	/// <summary>Gets or sets the zoom factor.</summary>
	/// <remarks>The factor is limited to values from 0.5 to 4; 1 shows the text in the size of the <see cref="Font"/>.</remarks>
	public float Zoom
	{
		get { return _Zoom; }
		set { _SetZoom(value, 0f); }
	}


	/// <summary>Gets or sets if the user can change the zoom factor.</summary>
	/// <remarks>The user zooms with Ctrl and the mouse wheel or the plus and minus keys. Ctrl+0 resets the zoom factor.</remarks>
	public bool AllowZoom
	{
		get { return _AllowZoom; }
		set { _AllowZoom = value; }
	}


	/// <summary>Gets or sets if the border is shown.</summary>
	public bool ShowBorder
	{
		get { return _ShowBorder; }
		set
		{
			_ShowBorder = value;
			_ClearLayouts();
		}
	}


	/// <summary>Gets or sets if the view stays at its end when text is appended.</summary>
	/// <remarks>The view only follows if it has been scrolled to the end, so that the user can read earlier text undisturbed.</remarks>
	public bool FollowEnd
	{
		get; set;
	} = true;


	/// <summary>Gets the start of the selection in the <see cref="Text"/>.</summary>
	public int SelectionStart
	{
		get { return Math.Min(_Anchor, _Caret); }
	}


	/// <summary>Gets the number of selected characters.</summary>
	public int SelectionLength
	{
		get { return Math.Abs(_Caret - _Anchor); }
	}


	/// <summary>Gets the selected text with list markers.</summary>
	public string SelectedText
	{
		get { return _GetText(SelectionStart, SelectionStart + SelectionLength, true); }
	}


	/// <summary>Gets the selection as Markdown.</summary>
	/// <remarks>Formatted parts, tables and code blocks that are selected in part are returned as a whole, except if the selection does not
	///          leave a code block or a table cell.</remarks>
	public string SelectedMarkdown
	{
		get { return _GetMarkdown(SelectionStart, SelectionStart + SelectionLength); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds a section.</summary>
	/// <param name="markdown">Markdown text.</param>
	/// <param name="title">Title that is shown above the text, NULL for none.</param>
	/// <param name="highlighted">Determines if the section has a background of its own.</param>
	/// <returns>Returns the section.</returns>
	public MarkdownSection AddSection(string markdown, string? title = null, bool highlighted = false)
	{
		MarkdownSection rval = new(this, markdown, title, highlighted);

		_Sections.Add(rval);
		_UpdateBlocks();
		return rval;
	}


	/// <summary>Removes a section.</summary>
	/// <param name="section">Section.</param>
	/// <returns>Returns <c>true</c> if the section has been removed, <c>false</c> if it is not part of the view.</returns>
	public bool RemoveSection(MarkdownSection section)
	{
		if(!_Sections.Remove(section)) { return false; }

		section._TitleBlock?._ClearLayout();
		foreach(_MarkdownBlock i in section._Blocks) { i._ClearLayout(); }
		_UpdateBlocks();
		return true;
	}


	/// <summary>Removes all sections.</summary>
	public void Clear()
	{
		foreach(_MarkdownBlock i in _Blocks) { i._ClearLayout(); }
		_Sections.Clear();
		_Images._Clear();
		_Anchor = _Caret = 0;
		_ScrollY = 0f;
		_UpdateBlocks();
	}


	/// <summary>Appends Markdown text to the last section.</summary>
	/// <param name="markdown">Markdown text.</param>
	/// <remarks>If there is no section, the method adds one.</remarks>
	public void Append(string markdown)
	{
		if(_Sections.Count == 0) { AddSection(markdown); } else { _Sections[^1].Append(markdown); }
	}


	/// <summary>Selects a part of the text.</summary>
	/// <param name="start">Position in the <see cref="Text"/>.</param>
	/// <param name="length">Number of characters.</param>
	public void Select(int start, int length)
	{
		int end = ((_Pieces.Count == 0) ? 0 : _Pieces[^1]._End);

		start = Math.Clamp(start, 0, end);
		_SetSelection(start, Math.Clamp(start + length, 0, end));
	}


	/// <summary>Selects the whole text.</summary>
	public void SelectAll()
	{
		Select(0, int.MaxValue / 2);
	}


	/// <summary>Copies the selection as text.</summary>
	public void Copy()
	{
		_CopyText(SelectedText);
	}


	/// <summary>Copies the selection as Markdown.</summary>
	public void CopyMarkdown()
	{
		_CopyText(SelectedMarkdown);
	}


	/// <summary>Scrolls to the end.</summary>
	public void ScrollToEnd()
	{
		_FollowEnd = true;
		_InvalidateLayout();
	}


	/// <summary>Scrolls to a heading.</summary>
	/// <param name="anchor">Text of the heading in lower case with hyphens instead of spaces, like in links to headings.</param>
	/// <returns>Returns <c>true</c> if the heading has been found, otherwise returns <c>false</c>.</returns>
	public bool ScrollToHeading(string anchor)
	{
		foreach(_MarkdownBlock i in _Blocks)
		{
			if(i._Level == 0) { continue; }

			string text = string.Concat(string.Join(' ', i._Pieces.Select(m => m._Text)).ToLowerInvariant().Where(m => (char.IsLetterOrDigit(m) || (m is ' ' or '-' or '_')))).Replace(' ', '-');
			if(!text.Equals(Uri.UnescapeDataString(anchor), StringComparison.OrdinalIgnoreCase)) { continue; }

			_EnsureLayout();
			_SetScroll(i._Y - (0.5f * _Em));
			return true;
		}
		return false;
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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Called when the colors have changed.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Colors_Changed(object? sender, EventArgs e)
	{
		if(sender == Colors)
		{
			CodeColors._AmbientTheme = Colors.EffectiveTheme;
		}
		_ClearLayouts();
	}


	/// <summary>Called when an image has been loaded.</summary>
	/// <param name="url">Address.</param>
	/// <remarks>The first visible block stays in place, also if the image is above it.</remarks>
	private void _Images_Loaded(string url)
	{
		bool end = (_LayoutValid && FollowEnd && (_ScrollY > 0f) && (_ScrollY >= (_MaximumScroll - 2f)));
		int index = (_LayoutValid ? _FindBlock(_ScrollY) : _Blocks.Count);
		float offset = ((index < _Blocks.Count) ? (_ScrollY - _Blocks[index]._Y) : 0f);
		bool changed = false;

		foreach(_MarkdownBlock i in _Blocks)
		{
			if(!i._Pieces.Any(m => (m._Image == url))) { continue; }

			i._ClearLayout();
			changed = true;
		}
		if(!changed) { return; }

		_FollowEnd |= end;
		_InvalidateLayout();
		if(!_FollowEnd && (index < _Blocks.Count) && (_ScrollY > 0f)) { _SetScroll(_GetTop(_Blocks[index]) + offset); }
	}


	/// <summary>Called when the view scrolls while the mouse selects outside of it.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ScrollTimer_Elapsed(object? sender, EventArgs e)
	{
		RectangleF view = _GetView();

		if(_Selecting == 0)
		{
			_ScrollTimer.Stop();
			return;
		}

		if(_Mouse.Y < view.Y) { _SetScroll(_ScrollY + Math.Max(-60f, (_Mouse.Y - view.Y) / 2f - 4f)); }
		else if(_Mouse.Y > view.Bottom) { _SetScroll(_ScrollY + Math.Min(60f, (_Mouse.Y - view.Bottom) / 2f + 4f)); }
		_ExtendSelection();
	}


	/// <summary>Called when the copy button is reset.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CopiedTimer_Elapsed(object? sender, EventArgs e)
	{
		_CopiedTimer.Stop();
		_CopiedCode = null;
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Drawable                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);

		Graphics g = e.Graphics;

		_EnsureLayout();
		RectangleF view = _GetView();

		g.FillRectangle(_GetBackColor(), 0f, 0f, Width, Height);
		g.SetClip(view);

		foreach(MarkdownSection i in _Sections)
		{
			float top = view.Y + i._Top - _ScrollY;
			float inset = (float) Math.Round(_PADDING * _Em);

			if(i.Highlighted && (top < view.Bottom) && ((view.Y + i._Bottom - _ScrollY) > view.Y)) { g.FillRectangle(Colors._Get(Slot.SECTION_BACK_COLOR), view.X + inset, top, view.Width - (2f * inset), i._Bottom - i._Top); }
		}

		for(int i = _FindBlock(_ScrollY); (i < _Blocks.Count) && ((_Blocks[i]._Y - _Blocks[i]._Space) < (_ScrollY + view.Height)); i++) { _DrawBlock(g, view, i); }
		g.ResetClip();

		if(_MaximumScroll > 0f)
		{
			RectangleF thumb = _GetThumb(view);
			Color fore = Colors._Get(Slot.FORE_COLOR);

			g.FillRectangle(new Color(fore, 0.06f), view.Right, view.Y, _SCROLLBAR_WIDTH, view.Height);
			g.FillRectangle(new Color(fore, (_Grip is not null) ? 0.55f : 0.3f), thumb.X + 2f, thumb.Y + 2f, Math.Max(0f, thumb.Width - 4f), Math.Max(0f, thumb.Height - 4f));
		}

		if(_ShowBorder)
		{
			Color color = Colors._Get(!Enabled ? Slot.DISABLED_BORDER_COLOR : (HasFocus ? Slot.FOCUS_COLOR : Slot.BORDER_COLOR));
			g.DrawRectangle(color, 0f, 0f, Width - 1f, Height - 1f);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(!e.Handled && Enabled) { e.Handled = _HandleKey(e); }
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(e.Handled || !Enabled) { return; }

		Focus();
		if(e.Buttons != MouseButtons.Primary) { return; }

		e.Handled = true;
		_EnsureLayout();
		if(_HandleScrollBar(e.Location)) { return; }

		_UpdateHot(e.Location);
		if(_HotButton)
		{
			_CopyCode(_HotCode!);
			return;
		}

		_Press = e.Location;
		_PressedLink = _GetLinkAt(e.Location);
		_BeginSelecting(e, _Clicks._Count(e.Location, false));
	}


	/// <inheritdoc/>
	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);
		if(e.Handled || !Enabled || (e.Buttons != MouseButtons.Primary)) { return; }

		e.Handled = true;
		_EnsureLayout();
		if(_HandleScrollBar(e.Location) || _HotButton) { return; }
		if(_Clicks._Count(e.Location, true) == 2) { _BeginSelecting(e, 2); }
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		RectangleF view = _GetView();

		if(_Grip is float grip)
		{
			float track = view.Height - _GetThumb(view).Height;
			if(track > 0f) { _SetScroll((e.Location.Y - grip - view.Y) / track * _MaximumScroll); }
			return;
		}

		if(_Selecting == 0)
		{
			_UpdateHot(e.Location);
			return;
		}

		_Mouse = e.Location;
		if((_Mouse.Y >= view.Y) && (_Mouse.Y <= view.Bottom)) { _ScrollTimer.Stop(); }
		else if(!_ScrollTimer.Started) { _ScrollTimer.Start(); }
		_ExtendSelection();
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);

		string? link = _PressedLink;
		bool click = ((_Selecting == 1) && (e.Location.Distance(_Press) <= _CLICK_DISTANCE));

		_PressedLink = null;
		if(!_EndMouse()) { return; }

		e.Handled = true;
		if(click && (link is not null)) { _OpenLink(link); }
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		if(_Selecting == 0) { _UpdateHot(null); }
	}


	/// <inheritdoc/>
	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if(e.Handled) { return; }

		if(_AllowZoom && (e.Modifiers == (Application.Instance?.CommonModifier ?? Keys.Control))) { _SetZoom(_Steps._FromWheel(e.Delta.Height, _Zoom), e.Location.Y); }
		else
		{
			_SetScroll(_ScrollY - (e.Delta.Height * _WHEEL_LINES * _GetFont(false, FontStyle.None, 1f).Height));
			_UpdateHot(e.Location);
		}
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		_EndMouse();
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
		if(_LayoutValid && FollowEnd && (_ScrollY > 0f) && (_ScrollY >= (_MaximumScroll - 2f))) { _FollowEnd = true; }

		base.OnSizeChanged(e);
		_InvalidateLayout();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			Colors.Changed -= _Colors_Changed;
			CodeColors.Changed -= _Colors_Changed;
			_ScrollTimer.Dispose();
			_CopiedTimer.Dispose();
			_ClearLayouts();
			_Images.Dispose();
			_DefaultCodeFont?.Dispose();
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
			EditCommand.CLEAR_SELECTION => (SelectionLength > 0),
			EditCommand.SELECT_ALL => (_Pieces.Count > 0),
			_ => false
		};
	}


	/// <inheritdoc/>
	public void Execute(EditCommand command)
	{
		switch(command)
		{
			case EditCommand.COPY:
				Copy();
				break;
			case EditCommand.CLEAR_SELECTION:
				_SetSelection(_Caret, _Caret);
				break;
			case EditCommand.SELECT_ALL:
				SelectAll();
				break;
		}
	}
}
