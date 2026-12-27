namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the drop-down list of list controls.</summary>
/// <remarks><para>The list is a borderless window that does not take the focus, so the control that opens it keeps the focus and
///          handles the keyboard. The list draws its items with image, text, detail text, font style and color, and a slim scroll
///          bar if not all items fit.</para></remarks>
internal sealed class _ListPopup: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal text padding.</summary>
	private const float _TEXT_PADDING = 4f;

	/// <summary>Image padding.</summary>
	private const float _IMAGE_PADDING = 2f;

	/// <summary>Image size.</summary>
	private const float _IMAGE_SIZE = 16f;

	/// <summary>Vertical padding of a row.</summary>
	private const float _ROW_PADDING = 3f;

	/// <summary>Spacing between text and detail text.</summary>
	private const float _DETAIL_SPACING = 12f;

	/// <summary>Width of the scroll bar.</summary>
	private const float _SCROLLBAR_WIDTH = 10f;

	/// <summary>Minimum height of the scroll bar thumb.</summary>
	private const float _MINIMUM_THUMB = 16f;

	/// <summary>Width of the edges at which a resizable list is resized.</summary>
	private const float _SIZING_EDGE = 4f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Drawing surface.</summary>
	private readonly Drawable _Canvas;

	/// <summary>Items.</summary>
	private IReadOnlyList<IListItem> _Items = Array.Empty<IListItem>();

	/// <summary>Determines if the items have images.</summary>
	private bool _HasImages = false;

	/// <summary>Selected index.</summary>
	private int _SelectedIndex = -1;

	/// <summary>Index of the first visible row.</summary>
	private int _TopIndex = 0;

	/// <summary>Number of visible rows.</summary>
	private int _Rows = 1;

	/// <summary>Position of the mouse on the thumb while the thumb is dragged, NULL if it is not dragged.</summary>
	private float? _ThumbGrip = null;

	/// <summary>Font.</summary>
	private Font _Font = SystemFonts.Default();

	/// <summary>Determines if <see cref="_Font"/> is an own copy that is disposed with the window.</summary>
	/// <remarks>The initial font is the cached system font, which must not be disposed.</remarks>
	private bool _FontOwned = false;

	/// <summary>Fonts by style.</summary>
	private readonly Dictionary<FontStyle, Font> _Fonts = new();

	/// <summary>Colors: background, text, selection background, selection text, detail text, border.</summary>
	private Color _Back, _Fore, _SelectionBack, _SelectionFore, _Detail, _Border;

	/// <summary>Theme the images are resolved for.</summary>
	private Theme _Theme = Theme.LIGHT;

	/// <summary>Function that returns the image of an item, NULL if there is no function.</summary>
	private Func<IListItem, Image?>? _ImageResolver = null;

	/// <summary>Highlight style of matched characters.</summary>
	private ListHighlightStyle _HighlightStyle = ListHighlightStyle.BOLD;

	/// <summary>Highlight color.</summary>
	private Color _Highlight;

	/// <summary>Search pattern whose matches are highlighted, empty for no highlighting.</summary>
	private string _Pattern = string.Empty;

	/// <summary>Match mode of the pattern.</summary>
	private ListMatchMode _MatchMode = ListMatchMode.PREFIX;

	/// <summary>Determines if the pattern is case-sensitive.</summary>
	private bool _CaseSensitive = false;

	/// <summary>Text displayed while the list is loading, NULL if the list is not loading.</summary>
	private string? _LoadingText = null;

	/// <summary>Determines if the list is drawn from right to left.</summary>
	private bool _ListRightToLeft = false;

	/// <summary>Determines if the selection follows the mouse.</summary>
	private bool _HoverSelection = true;

	/// <summary>Determines if the user can resize the list.</summary>
	private bool _UserResizable = false;

	/// <summary>Minimum size of a resizable list.</summary>
	private SizeF _MinimumListSize = SizeF.Empty;

	/// <summary>Maximum size of a resizable list.</summary>
	private SizeF _MaximumListSize = new(10000f, 10000f);

	/// <summary>State of a resize operation: mouse position and size at the start, resized dimensions; NULL if the list is not
	///          being resized.</summary>
	private (PointF Mouse, SizeF Size, bool Width, bool Height)? _Sizing = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	internal _ListPopup()
	{
		WindowStyle = WindowStyle.None;
		Resizable = _PlatformServices._Current._ResizablePopups;
		Minimizable = false;
		Maximizable = false;
		ShowInTaskbar = false;
		Topmost = true;
		CanFocus = false;
		ShowActivated = false;
		Padding = new Padding(0);

		_Canvas = new Drawable() { CanFocus = false };
		_Canvas.Paint += _Canvas_Paint;
		_Canvas.MouseMove += _Canvas_MouseMove;
		_Canvas.MouseDown += _Canvas_MouseDown;
		_Canvas.MouseUp += _Canvas_MouseUp;
		_Canvas.MouseWheel += _Canvas_MouseWheel;
		_Canvas.MouseDoubleClick += _Canvas_MouseDoubleClick;
		Content = _Canvas;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the height of a row.</summary>
	private float _RowHeight
	{
		get { return (float) Math.Ceiling(Math.Max(_Font.LineHeight, _HasImages ? _IMAGE_SIZE : 0f) + (2f * _ROW_PADDING)); }
	}


	/// <summary>Gets the height of the footer, 0 if the list has none.</summary>
	/// <remarks>Resizable lists show a footer with the item count and a size grip.</remarks>
	private float _FooterHeight
	{
		get { return (_UserResizable ? (float) Math.Ceiling(Math.Max(_Font.LineHeight + 4f, 14f)) : 0f); }
	}


	/// <summary>Gets the height of the area of the rows, without footer.</summary>
	private float _RowAreaHeight
	{
		get { return Math.Max(0f, _Canvas.Height - _FooterHeight); }
	}


	/// <summary>Gets if the scroll bar is shown.</summary>
	private bool _HasScrollBar
	{
		get { return (_Items.Count > _Rows); }
	}


	/// <summary>Gets the bounds of the scroll bar thumb.</summary>
	private RectangleF _ThumbBounds
	{
		get
		{
			float track = _RowAreaHeight - 2f;
			float height = Math.Max(_MINIMUM_THUMB, track * _Rows / Math.Max(1, _Items.Count));
			float top = 1f + ((_Items.Count <= _Rows) ? 0f : ((track - height) * _TopIndex / (_Items.Count - _Rows)));

			return new RectangleF(_Canvas.Width - 1f - _SCROLLBAR_WIDTH, top, _SCROLLBAR_WIDTH, height);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the font of the list.</summary>
	/// <param name="font">Font.</param>
	/// <remarks>The list keeps its own copy of the font. On GTK, the font of a control may wrap a font description owned by the
	///          style context of the widget, which is freed when the style of the widget changes; drawing with such a font later
	///          crashes the application.</remarks>
	private void _SetFont(Font font)
	{
		if((font.FamilyName == _Font.FamilyName) && (font.Size == _Font.Size) && (font.FontStyle == _Font.FontStyle) && (font.FontDecoration == _Font.FontDecoration)) { return; }

		Font previous = _Font;
		bool owned = _FontOwned;

		_Font = new Font(font.Family, font.Size, font.FontStyle, font.FontDecoration);
		_FontOwned = true;

		if(owned) { previous.Dispose(); }
		foreach(Font i in _Fonts.Values) { i.Dispose(); }
		_Fonts.Clear();
	}


	/// <summary>Returns the font for a font style.</summary>
	/// <param name="style">Font style.</param>
	/// <returns>Returns the font.</returns>
	private Font _GetFont(FontStyle style)
	{
		if(style == FontStyle.None) { return _Font; }

		if(!_Fonts.TryGetValue(style, out Font? rval))
		{
			rval = new Font(_Font.Family, _Font.Size, style);
			_Fonts.Add(style, rval);
		}
		return rval;
	}


	/// <summary>Returns the font for highlighted characters.</summary>
	/// <param name="style">Font style of the item.</param>
	/// <returns>Returns the bold font for <see cref="ListHighlightStyle.BOLD"/>, otherwise the font of the item; bold items are
	///          underlined instead.</returns>
	private Font _GetHighlightFont(FontStyle style)
	{
		return _HighlightStyle switch
		{
			ListHighlightStyle.BOLD => _GetFont(style | FontStyle.Bold),
			_ => _GetFont(style)
		};
	}


	/// <summary>Draws the text of an item with highlighted matches.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="item">Item.</param>
	/// <param name="x">Left position.</param>
	/// <param name="bounds">Row bounds.</param>
	/// <param name="width">Available width.</param>
	/// <param name="color">Text color.</param>
	/// <param name="selected">Determines if the item is selected.</param>
	/// <remarks>The text is drawn in segments, because the highlighted characters use another font or color. A text that does not fit
	///          is shortened with an ellipsis; highlights behind the ellipsis are dropped. In mirrored graphics, the segments are flipped
	///          back as one block, so the text stays readable and keeps its order.</remarks>
	private void _DrawItemText(Graphics g, IListItem item, float x, RectangleF bounds, float width, Color color, bool selected)
	{
		Font font = _GetFont(item.FontStyle);
		List<(int Start, int Length)> highlights = (((_HighlightStyle == ListHighlightStyle.NONE) || (_Pattern.Length == 0)) ? new() : _ListMatcher._GetHighlights(item.Text, _Pattern, _MatchMode, _CaseSensitive));

		if(highlights.Count == 0)
		{
			_Mirroring._DrawText(g, _RightToLeft, font, color, x, bounds.Y + ((bounds.Height - font.LineHeight) / 2f), _Fit(item.Text, font, width));
			return;
		}

		Font highlighted = _GetHighlightFont(item.FontStyle);
		Color highlightColor = (((_HighlightStyle == ListHighlightStyle.COLOR) && !selected) ? _Highlight : color);
		string text = _Fit(item.Text, highlighted, width);
		bool ellipsis = (text != item.Text);
		bool underline = ((_HighlightStyle == ListHighlightStyle.UNDERLINE) || ((_HighlightStyle == ListHighlightStyle.BOLD) && item.FontStyle.HasFlag(FontStyle.Bold)));
		int visible = (ellipsis ? Math.Max(0, text.Length - 1) : text.Length);
		int position = 0;
		List<(string Text, Font Font, Color Color, bool Underline)> segments = new();

		foreach((int start, int length) in highlights.Append((visible, 0)))
		{
			int from = Math.Min(start, visible);
			int to = Math.Min(start + length, visible);

			if(from > position) { segments.Add((item.Text[position..from], font, color, false)); }
			if(to > from) { segments.Add((item.Text[from..to], highlighted, highlightColor, underline)); }
			position = Math.Max(position, to);
		}
		if(ellipsis) { segments.Add(("…", font, color, false)); }

		if(_RightToLeft)
		{
			float total = 0f;
			foreach((string segment, Font segmentFont, Color _, bool _) in segments) { total += _TextMetrics._Measure(segmentFont, segment).Width; }

			g.SaveTransform();
			g.TranslateTransform(x + total, 0f);
			g.ScaleTransform(-1f, 1f);
			x = 0f;
		}

		foreach((string segment, Font segmentFont, Color segmentColor, bool segmentUnderline) in segments)
		{
			x = _DrawSegment(g, segmentFont, segmentColor, x, bounds, segment, segmentUnderline);
		}

		if(_RightToLeft) { g.RestoreTransform(); }
	}


	/// <summary>Draws a text segment.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="font">Font.</param>
	/// <param name="color">Color.</param>
	/// <param name="x">Left position.</param>
	/// <param name="bounds">Row bounds.</param>
	/// <param name="text">Text.</param>
	/// <param name="underline">Determines if the segment is underlined.</param>
	/// <returns>Returns the left position of the next segment.</returns>
	private static float _DrawSegment(Graphics g, Font font, Color color, float x, RectangleF bounds, string text, bool underline)
	{
		SizeF size = _TextMetrics._Measure(font, text);
		float y = bounds.Y + ((bounds.Height - font.LineHeight) / 2f);

		g.DrawText(font, color, x, y, text);
		if(underline) { g.FillRectangle(color, x, (float) Math.Floor(y + font.Baseline + 1f), size.Width, 1f); }

		return (x + size.Width);
	}


	/// <summary>Returns the row at a position.</summary>
	/// <param name="location">Position in the list.</param>
	/// <returns>Returns the index of the item, -1 if there is no item at the position.</returns>
	private int _HitTest(PointF location)
	{
		if((location.X < 0f) || (location.Y < 1f) || (location.X > (_Canvas.Width - (_HasScrollBar ? _SCROLLBAR_WIDTH + 1f : 0f)))) { return -1; }

		if(location.Y >= (_RowAreaHeight - 1f)) { return -1; }

		int rval = _TopIndex + (int) Math.Floor((location.Y - 1f) / _RowHeight);
		return (((rval >= 0) && (rval < _Items.Count) && (rval < (_TopIndex + _Rows))) ? rval : -1);
	}


	/// <summary>Sets the first visible row.</summary>
	/// <param name="index">Index.</param>
	private void _SetTopIndex(int index)
	{
		index = Math.Clamp(index, 0, Math.Max(0, _Items.Count - _Rows));
		if(index == _TopIndex) { return; }

		_TopIndex = index;
		_Canvas.Invalidate();
	}


	/// <summary>Scrolls the list so that an item is visible.</summary>
	/// <param name="index">Index.</param>
	private void _EnsureVisible(int index)
	{
		if(index < 0) { return; }

		if(index < _TopIndex)
		{
			_SetTopIndex(index);
		}
		else if(index >= (_TopIndex + _Rows)) { _SetTopIndex(index - _Rows + 1); }
	}


	/// <summary>Draws a row.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="index">Item index.</param>
	/// <param name="bounds">Row bounds.</param>
	private void _DrawRow(Graphics g, int index, RectangleF bounds)
	{
		IListItem item = _Items[index];
		bool selected = (index == _SelectedIndex);
		Color fore = (selected ? _SelectionFore : (item.ForeColor ?? _Fore));
		float x = bounds.X + _TEXT_PADDING;
		float right = bounds.Right - _TEXT_PADDING;

		if(selected) { g.FillRectangle(_SelectionBack, bounds); }

		if(_HasImages)
		{
			Image? image = _ImageResolver?.Invoke(item);
			if(image is not null) { _Mirroring._DrawImage(g, _RightToLeft, ThemeImages.Resolve(image, _Theme, item), new RectangleF(bounds.X + _IMAGE_PADDING + 1f, bounds.Y + ((bounds.Height - _IMAGE_SIZE) / 2f), _IMAGE_SIZE, _IMAGE_SIZE)); }
			x = bounds.X + _IMAGE_PADDING + _IMAGE_SIZE + _IMAGE_PADDING + _TEXT_PADDING;
		}

		if(!string.IsNullOrEmpty(item.Detail))
		{
			float width = _TextMetrics._Measure(_Font, item.Detail).Width;
			float dx = Math.Max(x + ((right - x) / 2f), right - width);
			string detail = _Fit(item.Detail, _Font, right - dx);

			_Mirroring._DrawText(g, _RightToLeft, _Font, (selected ? _SelectionFore : _Detail), dx, bounds.Y + ((bounds.Height - _Font.LineHeight) / 2f), detail);
			right = dx - _DETAIL_SPACING;
		}

		if(right > x) { _DrawItemText(g, item, x, bounds, right - x, fore, selected); }
	}


	/// <summary>Draws the footer with the item count and the size grip.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="width">Width of the list.</param>
	/// <param name="height">Height of the list.</param>
	private void _DrawFooter(Graphics g, float width, float height)
	{
		float footer = _FooterHeight;
		float top = height - 1f - footer;
		Color line = new(_Fore, 0.2f);
		Color dots = new(_Fore, 0.45f);

		g.FillRectangle(_Back, 1f, top, width - 2f, footer);
		g.FillRectangle(line, 1f, top, width - 2f, 1f);

		if(_LoadingText is null)
		{
			string text = ((_Items.Count == 1) ? "1 item" : $"{_Items.Count:N0} items");
			_Mirroring._DrawText(g, _RightToLeft, _Font, _Detail, 1f + _TEXT_PADDING, top + 1f + ((footer - 1f - _Font.LineHeight) / 2f), _Fit(text, _Font, width - footer - (2f * _TEXT_PADDING)));
		}

		for(int i = 0; i < 3; i++)
		{
			for(int j = 0; j <= i; j++)
			{
				g.FillRectangle(dots, width - 4f - (3f * (i - j + 1)), height - 4f - (3f * (j + 1)) + 1f, 2f, 2f);
			}
		}
	}


	/// <summary>Returns which dimensions a mouse position resizes.</summary>
	/// <param name="location">Position in the list, not mirrored.</param>
	/// <returns>Returns the dimensions; both are <c>false</c> if the position is not at an edge or the grip.</returns>
	private (bool Width, bool Height) _GetSizingZone(PointF location)
	{
		float width = _Canvas.Width, height = _Canvas.Height;
		bool grip = (location.X >= (width - _FooterHeight)) && (location.Y >= (height - _FooterHeight));

		if(!_UserResizable) { return (false, false); }

		return ((grip || (location.X >= (width - _SIZING_EDGE))), (grip || (location.Y >= (height - _SIZING_EDGE))));
	}


	/// <summary>Updates the number of visible rows after the height of the list has changed.</summary>
	private void _UpdateRows()
	{
		_Rows = Math.Max(1, (int) ((_RowAreaHeight - 2f) / _RowHeight));
		_SetTopIndex(_TopIndex);
		_EnsureVisible(_SelectedIndex);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shortens a text so that it fits into a width.</summary>
	/// <param name="text">Text.</param>
	/// <param name="font">Font.</param>
	/// <param name="width">Width.</param>
	/// <returns>Returns the text, shortened with an ellipsis if it is too wide.</returns>
	internal static string _Fit(string text, Font font, float width)
	{
		if((width <= 0f) || (text.Length == 0)) { return string.Empty; }
		if(_TextMetrics._Measure(font, text).Width <= width) { return text; }

		int low = 0, high = text.Length;
		while(low < high)
		{
			int mid = (low + high + 1) / 2;
			if(_TextMetrics._Measure(font, text[..mid] + "…").Width <= width)
			{
				low = mid;
			}
			else { high = mid - 1; }
		}
		return ((low == 0) ? string.Empty : (text[..low] + "…"));
	}


	/// <summary>Returns the preferred width of the list.</summary>
	/// <param name="items">Items.</param>
	/// <param name="hasImages">Determines if the items have images.</param>
	/// <param name="font">Font.</param>
	/// <returns>Returns the width that shows the widest of the first items completely.</returns>
	internal static float _MeasureWidth(IReadOnlyList<IListItem> items, bool hasImages, Font font)
	{
		using Font bold = new(font.Family, font.Size, FontStyle.Bold);
		float rval = 0f;
		int count = Math.Min(items.Count, 200);

		for(int i = 0; i < count; i++)
		{
			float width = _TextMetrics._Measure(bold, items[i].Text).Width;
			if(!string.IsNullOrEmpty(items[i].Detail))
			{
				float detail = _TextMetrics._Measure(font, items[i].Detail).Width;
				width = Math.Max(width + _DETAIL_SPACING + detail, 2f * detail);			// the detail takes at most half of the row
			}
			rval = Math.Max(rval, width);
		}

		rval += (2f * _TEXT_PADDING) + 2f + _SCROLLBAR_WIDTH;
		if(hasImages) { rval += _IMAGE_SIZE + (2f * _IMAGE_PADDING); }

		return (float) Math.Ceiling(rval);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the selected index.</summary>
	internal int _Selected
	{
		get { return _SelectedIndex; }
		set
		{
			value = Math.Clamp(value, -1, _Items.Count - 1);
			if(value == _SelectedIndex) { return; }

			_SelectedIndex = value;
			_EnsureVisible(value);
			_Canvas.Invalidate();
			_SelectionChanged?.Invoke(this, EventArgs.Empty);
		}
	}


	/// <summary>Gets the selected item.</summary>
	/// <remarks>Returns NULL if no item is selected.</remarks>
	internal IListItem? _SelectedItem
	{
		get { return (((_SelectedIndex >= 0) && (_SelectedIndex < _Items.Count)) ? _Items[_SelectedIndex] : null); }
	}


	/// <summary>Gets the number of visible rows.</summary>
	internal int _VisibleRows
	{
		get { return _Rows; }
	}


	/// <summary>Gets or sets if the list is drawn from right to left.</summary>
	/// <remarks>The control that opens the list sets this property before it shows the list.</remarks>
	internal bool _RightToLeft
	{
		get { return _ListRightToLeft; }
		set
		{
			if(value == _ListRightToLeft) { return; }

			_ListRightToLeft = value;
			_Canvas.Invalidate();
		}
	}


	/// <summary>Gets or sets if the selection follows the mouse.</summary>
	/// <remarks>Drop-down lists select the item under the mouse; auto completion lists only select clicked items.</remarks>
	internal bool _HoverSelect
	{
		get { return _HoverSelection; }
		set { _HoverSelection = value; }
	}


	/// <summary>Gets the number of items.</summary>
	internal int _ItemCount
	{
		get { return _Items.Count; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the appearance of the list.</summary>
	/// <param name="font">Font.</param>
	/// <param name="colors">Color table of the control that shows the list.</param>
	/// <param name="imageResolver">Function that returns the image of an item.</param>
	/// <param name="highlightStyle">Highlight style of matched characters.</param>
	internal void _ApplyStyle(Font font, ThemedComboBoxColors colors, Func<IListItem, Image?> imageResolver, ListHighlightStyle highlightStyle)
	{
		_SetFont(font);

		_Back = colors._Get(ThemedComboBoxColors._Slot.DROP_DOWN_BACK_COLOR);
		_Fore = colors._Get(ThemedComboBoxColors._Slot.DROP_DOWN_FORE_COLOR);
		_SelectionBack = colors._Get(ThemedComboBoxColors._Slot.SELECTION_BACK_COLOR);
		_SelectionFore = colors._Get(ThemedComboBoxColors._Slot.SELECTION_FORE_COLOR);
		_Detail = colors._Get(ThemedComboBoxColors._Slot.DETAIL_FORE_COLOR);
		_Border = colors._Get(ThemedComboBoxColors._Slot.DROP_DOWN_BORDER_COLOR);
		_Highlight = colors._Get(ThemedComboBoxColors._Slot.HIGHLIGHT_COLOR);
		_HighlightStyle = highlightStyle;
		_Theme = colors.EffectiveTheme;
		_ImageResolver = imageResolver;

		BackgroundColor = _Back;
		_Canvas.Invalidate();
	}


	/// <summary>Sets the appearance of the list with explicit colors.</summary>
	/// <param name="font">Font.</param>
	/// <param name="colors">Colors: background, text, selection background, selection text, detail text, border and highlight.</param>
	/// <param name="theme">Theme the images are resolved for.</param>
	/// <param name="imageResolver">Function that returns the image of an item.</param>
	/// <param name="highlightStyle">Highlight style of matched characters.</param>
	internal void _ApplyStyle(Font font, (Color Back, Color Fore, Color SelectionBack, Color SelectionFore, Color Detail, Color Border, Color Highlight) colors, Theme theme, Func<IListItem, Image?> imageResolver, ListHighlightStyle highlightStyle)
	{
		_SetFont(font);

		(_Back, _Fore, _SelectionBack, _SelectionFore, _Detail, _Border, _Highlight) = colors;
		_HighlightStyle = highlightStyle;
		_Theme = theme;
		_ImageResolver = imageResolver;

		BackgroundColor = _Back;
		_Canvas.Invalidate();
	}


	/// <summary>Sets the items.</summary>
	/// <param name="items">Items.</param>
	/// <param name="hasImages">Determines if the items have images.</param>
	/// <param name="selectedIndex">Selected index.</param>
	/// <param name="pattern">Search pattern whose matches are highlighted, empty for no highlighting.</param>
	/// <param name="mode">Match mode of the pattern.</param>
	/// <param name="caseSensitive">Determines if the pattern is case-sensitive.</param>
	internal void _SetItems(IReadOnlyList<IListItem> items, bool hasImages, int selectedIndex, string pattern = "", ListMatchMode mode = ListMatchMode.PREFIX, bool caseSensitive = false)
	{
		_Items = items;
		_Pattern = pattern;
		_MatchMode = mode;
		_CaseSensitive = caseSensitive;
		_LoadingText = null;
		_HasImages = hasImages;
		_SelectedIndex = Math.Clamp(selectedIndex, -1, items.Count - 1);
		_TopIndex = 0;
		_Canvas.Invalidate();
		_SelectionChanged?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Shows a loading indicator instead of the items.</summary>
	/// <param name="text">Text displayed while the list is loading.</param>
	internal void _SetLoading(string text)
	{
		_SetItems(Array.Empty<IListItem>(), _HasImages, -1);
		_LoadingText = text;
	}


	/// <summary>Moves the selection.</summary>
	/// <param name="delta">Number of rows; the selection stops at the first and the last item.</param>
	internal void _MoveSelection(int delta)
	{
		if(_Items.Count == 0) { return; }
		_Selected = ((_SelectedIndex < 0) ? ((delta > 0) ? 0 : (_Items.Count - 1)) : Math.Clamp(_SelectedIndex + delta, 0, _Items.Count - 1));
	}


	/// <summary>Scrolls the list.</summary>
	/// <param name="rows">Number of rows, positive to scroll down.</param>
	internal void _Scroll(int rows)
	{
		_SetTopIndex(_TopIndex + rows);
	}


	/// <summary>Shows the list below or above a control.</summary>
	/// <param name="anchor">Bounds of the control in screen coordinates.</param>
	/// <param name="width">Minimum width of the list.</param>
	/// <param name="maxRows">Maximum number of visible rows.</param>
	/// <param name="owner">Window of the control.</param>
	internal void _ShowAt(RectangleF anchor, float width, int maxRows, Window? owner)
	{
		RectangleF screen = Screen.FromPoint(anchor.Location).WorkingArea;
		float row = _RowHeight;
		float below = screen.Bottom - anchor.Bottom;
		float above = anchor.Top - screen.Top;
		int fitBelow = Math.Max(1, (int) ((below - 2f) / row));
		int fitAbove = Math.Max(1, (int) ((above - 2f) / row));
		int wanted = Math.Max(1, Math.Min(_Items.Count, maxRows));

		bool up = ((wanted > fitBelow) && (fitAbove > fitBelow));
		_Rows = Math.Min(wanted, (up ? fitAbove : fitBelow));

		float height = (_Rows * row) + 2f;
		float x = Math.Clamp((_RightToLeft ? (anchor.Right - width) : anchor.Left), screen.Left, Math.Max(screen.Left, screen.Right - width));
		float y = (up ? (anchor.Top - height) : anchor.Bottom);

		_TopIndex = 0;
		_EnsureVisible(_SelectedIndex);
		_ThumbGrip = null;

		Rectangle bounds = Rectangle.Round(new RectangleF(x, y, width, height));
		bool visible = Visible;
		if(Bounds != bounds) { Bounds = bounds; }

		// GTK handles pending keys while the size changes; one of them may have closed the window
		if(visible && !Visible) { return; }

		if(!Visible)
		{
			Owner = owner;
			Show();
		}
		_Canvas.Invalidate();
	}


	/// <summary>Hides the list.</summary>
	internal void _Hide()
	{
		_ThumbGrip = null;
		_Sizing = null;
		if(Visible) { Visible = false; }
	}


	/// <summary>Sets if the user can resize the list.</summary>
	/// <param name="resizable">Determines if the list is resizable; resizable lists show a footer with the item count and a size
	///                         grip and can be resized at the grip and at their right and bottom edges.</param>
	/// <param name="minimum">Minimum size.</param>
	/// <param name="maximum">Maximum size.</param>
	internal void _SetResizable(bool resizable, SizeF minimum, SizeF maximum)
	{
		_UserResizable = resizable;
		_MinimumListSize = minimum;
		_MaximumListSize = new SizeF(Math.Max(minimum.Width, maximum.Width), Math.Max(minimum.Height, maximum.Height));
		_Canvas.Invalidate();
	}


	/// <summary>Returns the horizontal offset of the item texts.</summary>
	/// <param name="hasImages">Determines if the items have images.</param>
	/// <returns>Returns the distance from the left edge of the list to the item texts.</returns>
	internal float _GetTextOffset(bool hasImages)
	{
		return (1f + _TEXT_PADDING + (hasImages ? (_IMAGE_SIZE + (2f * _IMAGE_PADDING)) : 0f));
	}


	/// <summary>Shows the list below or above a line of text.</summary>
	/// <param name="line">Bounds of the anchor character in screen coordinates; the height is the line height.</param>
	/// <param name="size">Size of the list; the height is reduced to the number of items, but not below the minimum size.</param>
	/// <param name="owner">Window of the control.</param>
	/// <remarks>The text of the items is aligned with the anchor character. The list opens above the line if it does not fit below
	///          and there is more room above.</remarks>
	internal void _ShowAtLine(RectangleF line, SizeF size, Window? owner)
	{
		RectangleF screen = Screen.FromPoint(line.Location).WorkingArea;
		float row = _RowHeight;
		float footer = _FooterHeight;
		float width = Math.Clamp(size.Width, _MinimumListSize.Width, _MaximumListSize.Width);
		int rows = Math.Max(1, (int) ((Math.Min(size.Height, _MaximumListSize.Height) - 2f - footer) / row));
		float height, below = screen.Bottom - line.Bottom, above = line.Top - screen.Top;
		bool up;

		rows = Math.Max(1, Math.Min(rows, Math.Max(1, _Items.Count)));
		height = Math.Max((rows * row) + 2f + footer, Math.Min(_MinimumListSize.Height, (Math.Max(1, (int) ((Math.Min(size.Height, _MaximumListSize.Height) - 2f - footer) / row)) * row) + 2f + footer));
		up = ((height > below) && (above > below));
		if(height > (up ? above : below)) { height = Math.Max(row + 2f + footer, (float) Math.Floor(((up ? above : below) - 2f - footer) / row) * row + 2f + footer); }

		float offset = _GetTextOffset(_HasImages);
		float x = (_RightToLeft ? (line.Right + offset - width) : (line.Left - offset));
		x = Math.Clamp(x, screen.Left, Math.Max(screen.Left, screen.Right - width));
		float y = (up ? (line.Top - height) : line.Bottom);

		_Sizing = null;
		_ThumbGrip = null;

		Rectangle bounds = Rectangle.Round(new RectangleF(x, y, width, height));
		bool visible = Visible;
		if(Bounds != bounds) { Bounds = bounds; }

		// GTK handles pending keys while the size changes; one of them may have closed the window
		if(visible && !Visible) { return; }

		_Rows = Math.Max(1, (int) ((height - 2f - footer) / row));
		_TopIndex = Math.Clamp(_TopIndex, 0, Math.Max(0, _Items.Count - _Rows));
		_EnsureVisible(_SelectedIndex);

		if(!Visible)
		{
			Owner = owner;
			Show();
		}
		_Canvas.Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an item has been clicked.</summary>
	internal event EventHandler? _ItemClicked;

	/// <summary>Occurs when the selected item has changed.</summary>
	internal event EventHandler? _SelectionChanged;

	/// <summary>Occurs when an item has been double-clicked.</summary>
	internal event EventHandler? _ItemActivated;

	/// <summary>Occurs when the user has resized the list.</summary>
	internal event EventHandler? _UserResized;

	/// <summary>Occurs when a key is pressed while the list has the keyboard focus.</summary>
	/// <remarks>Some platforms give the keyboard focus to the list although it is not activated; the keys are passed on to the control
	///          that has opened the list.</remarks>
	internal event EventHandler<KeyEventArgs>? _KeyPressed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Paint event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_Paint(object? sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		float width = _Canvas.Width, height = _Canvas.Height;
		float row = _RowHeight;
		bool scroll = _HasScrollBar;
		float rowWidth = width - 2f - (scroll ? _SCROLLBAR_WIDTH : 0f);

		g.Clear(_Back);
		_Mirroring._Begin(g, width, _RightToLeft);

		if((_LoadingText is not null) && (_Items.Count == 0))
		{
			Font italic = _GetFont(FontStyle.Italic);
			float x = 1f + _TEXT_PADDING + (_HasImages ? (_IMAGE_SIZE + (2f * _IMAGE_PADDING)) : 0f);
			_Mirroring._DrawText(g, _RightToLeft, italic, _Detail, x, 1f + ((row - italic.LineHeight) / 2f), _Fit(_LoadingText, italic, width - x - _TEXT_PADDING));
		}

		for(int i = 0; (i < _Rows) && ((_TopIndex + i) < _Items.Count); i++)
		{
			_DrawRow(g, _TopIndex + i, new RectangleF(1f, 1f + (i * row), rowWidth, row));
		}

		if(scroll)
		{
			RectangleF thumb = _ThumbBounds;
			Color track = new(_Fore, 0.06f);
			Color bar = new(_Fore, (_ThumbGrip is null) ? 0.3f : 0.55f);

			g.FillRectangle(track, width - 1f - _SCROLLBAR_WIDTH, 1f, _SCROLLBAR_WIDTH, _RowAreaHeight - 2f);
			g.FillRectangle(bar, thumb.X + 2f, thumb.Y + 2f, thumb.Width - 4f, thumb.Height - 4f);
		}

		_Mirroring._End(g, _RightToLeft);
		if(_UserResizable) { _DrawFooter(g, width, height); }
		g.DrawRectangle(_Border, 0f, 0f, width - 1f, height - 1f);
	}


	/// <summary>Handles the MouseMove event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseMove(object? sender, MouseEventArgs e)
	{
		PointF location = _Mirroring._Point(e.Location, _Canvas.Width, _RightToLeft);

		if(_Sizing is { } sizing)
		{
			PointF mouse = Mouse.Position;
			float minimumHeight = Math.Max(_MinimumListSize.Height, _RowHeight + 2f + _FooterHeight);
			float w = (sizing.Width ? Math.Clamp(sizing.Size.Width + (mouse.X - sizing.Mouse.X), _MinimumListSize.Width, _MaximumListSize.Width) : sizing.Size.Width);
			float h = (sizing.Height ? Math.Clamp(sizing.Size.Height + (mouse.Y - sizing.Mouse.Y), minimumHeight, Math.Max(minimumHeight, _MaximumListSize.Height)) : sizing.Size.Height);
			Size size = Size.Round(new SizeF(w, h));

			if(Size != size)
			{
				Size = size;
				_UpdateRows();
				_Canvas.Invalidate();
			}
			return;
		}

		if(_UserResizable)
		{
			(bool width, bool height) = _GetSizingZone(e.Location);
			_Canvas.Cursor = ((width && height) ? Cursors.SizeBottomRight : (width ? Cursors.SizeRight : (height ? Cursors.SizeBottom : Cursors.Default)));
		}

		if(_ThumbGrip is float grip)
		{
			RectangleF thumb = _ThumbBounds;
			float track = _RowAreaHeight - 2f - thumb.Height;
			if(track > 0f) { _SetTopIndex((int) Math.Round((location.Y - grip - 1f) / track * (_Items.Count - _Rows))); }
			return;
		}

		if(!_HoverSelection) { return; }

		int index = _HitTest(location);
		if(index >= 0) { _Selected = index; }
	}


	/// <summary>Handles the MouseDown event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseDown(object? sender, MouseEventArgs e)
	{
		PointF location = _Mirroring._Point(e.Location, _Canvas.Width, _RightToLeft);

		e.Handled = true;

		(bool width, bool height) = _GetSizingZone(e.Location);
		if(width || height)
		{
			_Sizing = (Mouse.Position, Size, width, height);
			_Canvas.CaptureMouse();
			return;
		}

		if(!_HasScrollBar || (location.X < (_Canvas.Width - 1f - _SCROLLBAR_WIDTH)) || (location.Y >= (_RowAreaHeight - 1f))) { return; }

		RectangleF thumb = _ThumbBounds;
		if(thumb.Contains(location))
		{
			_ThumbGrip = location.Y - thumb.Y;
			_Canvas.CaptureMouse();
		}
		else { _Scroll((location.Y < thumb.Y) ? -_Rows : _Rows); }
		_Canvas.Invalidate();
	}


	/// <summary>Handles the MouseUp event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseUp(object? sender, MouseEventArgs e)
	{
		e.Handled = true;
		if(_Sizing is not null)
		{
			_Sizing = null;
			_Canvas.ReleaseMouseCapture();
			_UserResized?.Invoke(this, EventArgs.Empty);
			return;
		}
		if(_ThumbGrip is not null)
		{
			_ThumbGrip = null;
			_Canvas.ReleaseMouseCapture();
			_Canvas.Invalidate();
			return;
		}

		if(e.Buttons != MouseButtons.Primary) { return; }

		int index = _HitTest(_Mirroring._Point(e.Location, _Canvas.Width, _RightToLeft));
		if(index < 0) { return; }

		_Selected = index;
		_ItemClicked?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Handles the MouseDoubleClick event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseDoubleClick(object? sender, MouseEventArgs e)
	{
		e.Handled = true;
		if((e.Buttons != MouseButtons.Primary) || (_Sizing is not null)) { return; }

		int index = _HitTest(_Mirroring._Point(e.Location, _Canvas.Width, _RightToLeft));
		if(index < 0) { return; }

		_Selected = index;
		_ItemActivated?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Handles the MouseWheel event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseWheel(object? sender, MouseEventArgs e)
	{
		_Scroll((e.Delta.Height > 0f) ? -3 : 3);
		e.Handled = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Window                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		_KeyPressed?.Invoke(this, e);
		if(!e.Handled) { base.OnKeyDown(e); }
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			foreach(Font i in _Fonts.Values) { i.Dispose(); }
			_Fonts.Clear();
			if(_FontOwned) { _Font.Dispose(); }
		}
		base.Dispose(disposing);
	}
}
