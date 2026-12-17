namespace Robbiblubber.Spellbook.Controls;

using System.Collections.ObjectModel;
using System.Collections.Specialized;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements a self-drawn combo box with images, detail texts and customizable colors.</summary>
/// <remarks><para>The control shows the selected item and opens a list of all <see cref="Items"/> with a click, F4 or Alt+Down.
///          Items that implement <see cref="IListItem"/> (for example <see cref="ThemedListItem"/>) are displayed with image, detail
///          text, font style and color; other objects are displayed with their text.</para>
///          <para>All colors are defined by the color table <see cref="ThemedControlBase{T}.Colors"/>, which takes its colors from the
///          theme of the window or its own theme, so the control looks the same on all platforms. The control can be read-only: it
///          keeps the focus and its text can be copied, but the selection cannot be changed. Typing selects the next item that starts
///          with the typed text.</para>
///          <code>ThemedComboBox combo = new();
///combo.Items.Add(new ThemedListItem("Customers", tableImage) { Detail = "dbo" });
///combo.Items.Add(new ThemedListItem("Orders", tableImage) { Detail = "sales" });
///combo.SelectedIndex = 0;</code></remarks>
public partial class ThemedComboBox: ThemedControlBase<ThemedComboBoxColors>, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal text padding.</summary>
	private const float _TEXT_PADDING = 4f;

	/// <summary>Image padding; it matches the list, so the text of the control is aligned with the text of the list.</summary>
	private const float _IMAGE_PADDING = 2f;

	/// <summary>Image size.</summary>
	private const float _IMAGE_SIZE = 16f;

	/// <summary>Vertical padding.</summary>
	private const float _VERTICAL_PADDING = 6f;

	/// <summary>Width of the drop-down button.</summary>
	private const float _BUTTON_WIDTH = 20f;

	/// <summary>Half width of the drop-down arrow.</summary>
	private const float _ARROW_SIZE = 4f;

	/// <summary>Height of the focus line.</summary>
	private const float _FOCUS_LINE = 2f;

	/// <summary>Spacing between text and detail text.</summary>
	private const float _DETAIL_SPACING = 12f;

	/// <summary>Distance between the dotted focus rectangle and the border.</summary>
	private const float _FOCUS_INSET = 2f;

	/// <summary>Time after which typed characters start a new search.</summary>
	private static readonly TimeSpan _SEARCH_TIMEOUT = TimeSpan.FromSeconds(1);

	/// <summary>Default focus style.</summary>
	private const ThemedComboBoxFocusStyle _DEFAULT_FOCUS_STYLE = ThemedComboBoxFocusStyle.BORDER;

	/// <summary>Default maximum number of items displayed in the drop-down list.</summary>
	private const int _DEFAULT_MAX_DROPDOWN_ITEMS = 12;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the <see cref="DropDown"/> event has been raised for the drop-down list that is opening.</summary>
	private bool _DropDownRaised = false;

	/// <summary>Items.</summary>
	private readonly ObservableCollection<object> _Items = new();

	/// <summary>Images by key.</summary>
	private readonly Dictionary<string, Image> _Images = new();

	/// <summary>Displayed list items, NULL if they have to be rebuilt.</summary>
	private List<IListItem>? _Views = null;

	/// <summary>Selected index.</summary>
	private int _SelectedIndex = -1;

	/// <summary>Selected item.</summary>
	private object? _SelectedItem = null;

	/// <summary>Selection version, incremented by every selection change.</summary>
	/// <remarks>Used to stop raising the events of a selection change when an event handler has changed the selection again.</remarks>
	private int _SelectionVersion = 0;

	/// <summary>Determines if the control is read-only.</summary>
	private bool _ReadOnly = false;

	/// <summary>Determines if the detail text of the selected item is displayed in the control.</summary>
	private bool _ShowDetailInDisplay = false;

	/// <summary>Focus style.</summary>
	private ThemedComboBoxFocusStyle _FocusStyle = _DEFAULT_FOCUS_STYLE;

	/// <summary>Minimum width of the drop-down list.</summary>
	private int _DropDownWidth = 0;

	/// <summary>Maximum number of items displayed in the drop-down list.</summary>
	private int _MaxDropDownItems = _DEFAULT_MAX_DROPDOWN_ITEMS;

	/// <summary>Drop-down list, NULL if it has not been created yet.</summary>
	private _ListPopup? _Popup = null;

	/// <summary>Timer that watches the mouse and the position of the control while the list is open.</summary>
	private UITimer? _WatchTimer = null;

	/// <summary>Screen position of the control when the list has been opened.</summary>
	private PointF _OpenedAt = PointF.Empty;

	/// <summary>Determines if a mouse button was pressed when the list was opened.</summary>
	private bool _OpenedWithButton = false;

	/// <summary>Determines if the mouse is over the drop-down button.</summary>
	private bool _ButtonHot = false;

	/// <summary>Typed search text.</summary>
	private string _SearchText = string.Empty;

	/// <summary>Time of the last typed character.</summary>
	private DateTime _SearchTime = DateTime.MinValue;

	/// <summary>Fonts by style.</summary>
	private readonly Dictionary<FontStyle, Font> _Fonts = new();

	/// <summary>Font the fonts by style have been created for.</summary>
	private Font? _FontsBase = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedComboBox(): base(new ThemedComboBoxColors())
	{
		_Items.CollectionChanged += _Items_CollectionChanged;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the bounds of the drop-down button.</summary>
	private RectangleF _ButtonBounds
	{
		get { return new RectangleF(Width - 1f - _BUTTON_WIDTH, 1f, _BUTTON_WIDTH, Math.Max(0f, Height - 2f)); }
	}


	/// <summary>Gets if the list shows an image column.</summary>
	/// <remarks>The column is shown if any item has an image, or if items without image get one from <see cref="ResolveImage"/> or
	///          <see cref="DefaultImage"/>.</remarks>
	private bool _HasImages
	{
		get { return (_HasFallbackImages || _GetViews().Any(m => _GetOwnImage(m) is not null)); }
	}


	/// <summary>Gets if the selection can be changed by the user.</summary>
	private bool _Editable
	{
		get { return (Enabled && !_ReadOnly); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the displayed list items.</summary>
	/// <returns>Returns a list item for every item.</returns>
	private List<IListItem> _GetViews()
	{
		_Views ??= _Items.Select(_CreateView).ToList();
		return _Views;
	}


	/// <summary>Returns the own image of a list item.</summary>
	/// <param name="item">List item.</param>
	/// <returns>Returns the image of the item or the image with its key, NULL if the item has none.</returns>
	private Image? _GetOwnImage(IListItem item)
	{
		if(item.Image is not null) { return item.Image; }
		if(!string.IsNullOrEmpty(item.ImageKey) && _Images.TryGetValue(item.ImageKey, out Image? rval)) { return rval; }

		return null;
	}


	/// <summary>Returns the displayed image of a list item.</summary>
	/// <param name="item">List item.</param>
	/// <returns>Returns the own image of the item, otherwise the image provided by <see cref="ResolveImage"/>, otherwise
	///          <see cref="DefaultImage"/>; NULL if there is none.</returns>
	private Image? _GetImage(IListItem item)
	{
		return (_GetOwnImage(item) ?? _ResolveItemImage(item, true));
	}


	/// <summary>Returns the item displayed in the control.</summary>
	/// <returns>Returns the selected item in list mode, the item whose text equals the text of the text box in combo mode; NULL if
	///          there is none.</returns>
	private IListItem? _GetDisplayItem()
	{
		if(_Editor is not null) { return _GetTextItem(); }

		List<IListItem> views = _GetViews();
		if((_SelectedIndex >= 0) && (_SelectedIndex < views.Count)) { return views[_SelectedIndex]; }

		return ((_SelectedItem is null) ? null : _CreateView(_SelectedItem));
	}


	/// <summary>Returns the list item of an item.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the item if it implements <see cref="IListItem"/>, otherwise a list item that wraps it.</returns>
	private IListItem _CreateView(object item)
	{
		return ((item as IListItem) ?? new _ObjectListItem(item, GetItemText(item)));
	}


	/// <summary>Returns the bounds of the text area.</summary>
	/// <param name="item">Displayed item.</param>
	/// <param name="images">Determines if the image column is displayed.</param>
	/// <param name="detail">Returns the bounds of the detail text, empty if no detail text is displayed.</param>
	/// <returns>Returns the bounds of the text.</returns>
	private RectangleF _GetTextBounds(IListItem? item, bool images, out RectangleF detail)
	{
		float x = (images ? (1f + _IMAGE_PADDING + _IMAGE_SIZE + _IMAGE_PADDING + _TEXT_PADDING) : (1f + _TEXT_PADDING));
		float right = _ButtonBounds.Left - _TEXT_PADDING;

		detail = RectangleF.Empty;
		if((item is not null) && _ShowDetailInDisplay && !string.IsNullOrEmpty(item.Detail) && (right > x))
		{
			float width = _TextMetrics._Measure(Font, item.Detail).Width;
			float dx = Math.Max(x + ((right - x) / 2f), right - width);

			detail = new RectangleF(dx, 0f, right - dx, Height);
			right = dx - _DETAIL_SPACING;
		}

		return new RectangleF(x, 0f, Math.Max(0f, right - x), Height);
	}


	/// <summary>Returns the font for a font style.</summary>
	/// <param name="style">Font style.</param>
	/// <returns>Returns the font.</returns>
	private Font _GetFont(FontStyle style)
	{
		if(style == FontStyle.None) { return Font; }
		if(_FontsBase != Font)
		{
			_ClearFonts();
			_FontsBase = Font;
		}

		if(!_Fonts.TryGetValue(style, out Font? rval))
		{
			rval = new Font(Font.Family, Font.Size, style);
			_Fonts.Add(style, rval);
		}
		return rval;
	}


	/// <summary>Returns a color of the color table.</summary>
	/// <param name="slot">Color slot.</param>
	/// <returns>Returns the color.</returns>
	private Color _Color(ThemedComboBoxColors._Slot slot)
	{
		return Colors._Get(slot);
	}


	/// <summary>Changes the selection.</summary>
	/// <param name="index">Index, -1 for no selection.</param>
	/// <param name="user">Determines if the user has changed the selection.</param>
	private void _SetSelection(int index, bool user)
	{
		index = Math.Clamp(index, -1, _Items.Count - 1);
		_SetSelection(index, ((index < 0) ? null : _Items[index]), user, true);
	}


	/// <summary>Changes the selection.</summary>
	/// <param name="index">Index, -1 if the item is not in <see cref="Items"/>.</param>
	/// <param name="item">Item, NULL for no selection.</param>
	/// <param name="user">Determines if the user has changed the selection.</param>
	/// <param name="updateText">Determines if the text of the text box is set to the text of the item in combo mode.</param>
	private void _SetSelection(int index, object? item, bool user, bool updateText = true)
	{
		bool indexChanged = (index != _SelectedIndex);
		bool itemChanged = !Equals(item, _SelectedItem);

		if(!indexChanged && !itemChanged)
		{
			if(updateText) { _UpdateText(); }
			return;
		}

		_SelectedIndex = index;
		_SelectedItem = item;
		int version = ++_SelectionVersion;
		if(updateText) { _UpdateText(); }
		_InvalidateTextItem();
		_UpdateSize();

		if(itemChanged && (_Editor is null)) { _OnTextChanged(EventArgs.Empty); }
		if(indexChanged && (version == _SelectionVersion)) { _OnSelectedIndexChanged(EventArgs.Empty); }
		if(itemChanged && (version == _SelectionVersion)) { _OnSelectedItemChanged(EventArgs.Empty); }
		if(user && (version == _SelectionVersion)) { _OnSelectionChangeCommitted(EventArgs.Empty); }
	}


	/// <summary>Moves the selection.</summary>
	/// <param name="target">Target index; it is limited to the items.</param>
	private void _MoveSelection(int target)
	{
		if(_Items.Count == 0) { return; }

		target = Math.Clamp(target, 0, _Items.Count - 1);
		if(_Popup?.Visible == true)
		{
			_Popup._Selected = target;
		}
		else { _SetSelection(target, true); }
	}


	/// <summary>Selects the next item that starts with the typed text.</summary>
	/// <param name="c">Typed character.</param>
	private void _Search(char c)
	{
		DateTime now = DateTime.Now;
		if((now - _SearchTime) > _SEARCH_TIMEOUT) { _SearchText = string.Empty; }
		_SearchTime = now;

		int current = ((_Popup?.Visible == true) ? _Popup._Selected : _SelectedIndex);
		bool repeat = ((_SearchText.Length == 1) && (_SearchText[0] == c));
		_SearchText = (repeat ? _SearchText : (_SearchText + c));

		int start = ((repeat || (_SearchText.Length == 1)) ? (current + 1) : Math.Max(0, current));
		int index = _FindPrefix(_SearchText, start);
		if(index >= 0) { _MoveSelection(index); }
	}


	/// <summary>Finds the next item that starts with a text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="start">Index the search starts at; it continues at the first item.</param>
	/// <returns>Returns the index of the item, -1 if no item starts with the text.</returns>
	private int _FindPrefix(string text, int start)
	{
		List<IListItem> views = _GetViews();

		for(int i = 0; i < views.Count; i++)
		{
			int k = (start + i) % views.Count;
			if(views[k].Text.StartsWith(text, StringComparison.CurrentCultureIgnoreCase)) { return k; }
		}
		return -1;
	}


	/// <summary>Opens the drop-down list with all items.</summary>
	/// <remarks>The <see cref="DropDown"/> event is raised also for an empty list, so the application can fill it; the list opens if
	///          it has items then.</remarks>
	private void _OpenDropDown()
	{
		if(!_Editable || (_Popup?.Visible == true)) { return; }
		if(_Items.Count == 0)
		{
			_OnDropDown(EventArgs.Empty);
			if((_Items.Count == 0) || !_Editable) { return; }
			_DropDownRaised = true;
		}

		_CancelSearch();
		_SearchResults = null;
		_SearchIndices = null;
		_ShowPopup(_GetViews(), ((_Editor is null) ? _SelectedIndex : _GetComboListIndex()), string.Empty, ListMatchMode.PREFIX, false, null);
	}


	/// <summary>Shows items in the drop-down list and opens it if it is closed.</summary>
	/// <param name="items">Items.</param>
	/// <param name="selected">Index of the selected item.</param>
	/// <param name="pattern">Search pattern whose matches are highlighted, empty for no highlighting.</param>
	/// <param name="mode">Match mode of the pattern.</param>
	/// <param name="caseSensitive">Determines if the pattern is case-sensitive.</param>
	/// <param name="loadingText">Text displayed instead of the items while a search source is loading, NULL if the list is not
	///                           loading.</param>
	private void _ShowPopup(IReadOnlyList<IListItem> items, int selected, string pattern, ListMatchMode mode, bool caseSensitive, string? loadingText)
	{
		bool opening = (_Popup?.Visible != true);
		if(opening && !_DropDownRaised) { _OnDropDown(EventArgs.Empty); }
		_DropDownRaised = false;

		if(_Popup is null)
		{
			_Popup = new _ListPopup();
			_Popup._ItemClicked += _Popup_ItemClicked;
			_Popup._KeyPressed += _Popup_KeyPressed;
			_Popup._SelectionChanged += _Popup_SelectionChanged;
		}

		bool images = (_HasImages || items.Any(m => _GetOwnImage(m) is not null));
		_Popup._ApplyStyle(Font, Colors, _GetImage, _HighlightStyle);
		_Popup._SetItems(items, images, selected, pattern, mode, caseSensitive);
		if(loadingText is not null) { _Popup._SetLoading(loadingText); }

		PointF location = PointToScreen(PointF.Empty);
		float width = Math.Max(Width, _DropDownWidth);
		width = Math.Max(width, Math.Min(_ListPopup._MeasureWidth(items, images, Font), Math.Max(width, 2 * Width)));

		_Popup._RightToLeft = TextDirection.IsRightToLeft(this);
		_Popup._ShowAt(new RectangleF(location, Size), width, _MaxDropDownItems, ParentWindow);
		_UpdateDescription();

		if(opening)
		{
			_OpenedAt = location;
			_OpenedWithButton = (Mouse.Buttons != MouseButtons.None);

			if(_WatchTimer is null)
			{
				_WatchTimer = new UITimer() { Interval = 0.05 };
				_WatchTimer.Elapsed += _WatchTimer_Elapsed;
			}
			_WatchTimer.Start();
		}
		Invalidate();
	}


	/// <summary>Closes the drop-down list.</summary>
	/// <param name="commit">Determines if the item selected in the list is selected.</param>
	private void _CloseDropDown(bool commit)
	{
		if(_Popup?.Visible != true) { return; }

		int selected = _Popup._Selected;
		List<IListItem>? results = _SearchResults;
		List<int>? indices = _SearchIndices;

		_CancelSearch();
		_SearchResults = null;
		_SearchIndices = null;
		_WatchTimer?.Stop();
		_Description?._Hide();
		_Popup._Hide();
		Invalidate();

		if(commit && (selected >= 0))
		{
			if(results is not null)
			{
				_ChooseSearchResult(results, indices, selected);
			}
			else { _SetSelection(selected, true); }

			if(_Editor is not null) { _Editor.CaretIndex = _Editor.Text.Length; }
		}
		_OnDropDownClosed(EventArgs.Empty);
	}


	/// <summary>Gives the focus to the control, in combo mode to its text box.</summary>
	private void _TakeFocus()
	{
		if(_Editor is not null)
		{
			_Editor.Focus();
		}
		else { Focus(); }
	}


	/// <summary>Draws the drop-down arrow.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Bounds of the button.</param>
	/// <param name="color">Color.</param>
	private static void _DrawArrow(Graphics g, RectangleF bounds, Color color)
	{
		float cx = bounds.X + (bounds.Width / 2f), cy = bounds.Y + (bounds.Height / 2f);

		g.AntiAlias = true;
		g.DrawLines(new Pen(color, 1.4f), new PointF(cx - _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)), new PointF(cx, cy + (_ARROW_SIZE / 2f)), new PointF(cx + _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)));
		g.AntiAlias = false;
	}


	/// <summary>Returns the back color of the control.</summary>
	/// <returns>Returns the back color for the current state.</returns>
	private Color _GetBackColor()
	{
		if(!Enabled) { return _Color(ThemedComboBoxColors._Slot.DISABLED_BACK_COLOR); }
		if(_ReadOnly) { return _Color(ThemedComboBoxColors._Slot.READ_ONLY_BACK_COLOR); }
		if(_Popup?.Visible == true) { return _Color(ThemedComboBoxColors._Slot.PRESSED_BACK_COLOR); }
		if(_States.HasFlag(_PaintStates.HOT)) { return _Color(ThemedComboBoxColors._Slot.HOT_BACK_COLOR); }

		return _Color(ThemedComboBoxColors._Slot.BACK_COLOR);
	}


	/// <summary>Handles a key.</summary>
	/// <param name="e">Event arguments; <see cref="KeyEventArgs.Handled"/> is set if the key has been handled.</param>
	private void _HandleKey(KeyEventArgs e)
	{
		if(_Editor is not null)
		{
			_HandleComboKey(e);
			return;
		}

		bool dropped = (_Popup?.Visible == true);
		int current = (dropped ? _Popup!._Selected : _SelectedIndex);
		int page = (dropped ? Math.Max(1, _Popup!._VisibleRows - 1) : 10);

		if((e.KeyData == (Keys.Control | Keys.C)) || (e.KeyData == (Keys.Control | Keys.Insert)))
		{
			if(Text.Length > 0) { new Clipboard().Text = Text; }
			e.Handled = true;
			return;
		}

		if(!_Editable) { return; }

		switch(e.KeyData)
		{
			case Keys.F4:
			case Keys.Alt | Keys.Down:
			case Keys.Alt | Keys.Up:
				if(dropped)
				{
					_CloseDropDown(true);
					_TakeFocus();
				}
				else { _OpenDropDown(); }
				break;
			case Keys.Enter:
				if(!dropped) { return; }
				_CloseDropDown(true);
				_TakeFocus();
				break;
			case Keys.Escape:
				if(!dropped) { return; }
				_CloseDropDown(false);
				_TakeFocus();
				break;
			case Keys.Down:
				_MoveSelection(current + 1);
				break;
			case Keys.Up:
				_MoveSelection((current < 0) ? 0 : (current - 1));
				break;
			case Keys.PageDown:
				_MoveSelection(current + page);
				break;
			case Keys.PageUp:
				_MoveSelection(current - page);
				break;
			case Keys.Home:
				_MoveSelection(0);
				break;
			case Keys.End:
				_MoveSelection(_Items.Count - 1);
				break;
			default:
				if(e.IsChar && !char.IsControl(e.KeyChar) && ((e.Modifiers & (Keys.Control | Keys.Alt)) == Keys.None))
				{
					_Search(e.KeyChar);
					break;
				}
				return;
		}
		e.Handled = true;
	}


	/// <summary>Clears the font cache.</summary>
	private void _ClearFonts()
	{
		foreach(Font i in _Fonts.Values) { i.Dispose(); }
		_Fonts.Clear();
	}


	/// <summary>Draws the control in left-to-right layout; the graphics are mirrored for right to left.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="editable">Determines if the control can be edited.</param>
	/// <param name="dropped">Determines if the drop-down is open.</param>
	/// <param name="focused">Determines if the control is focused.</param>
	/// <param name="back">Background color.</param>
	/// <param name="fore">Text color.</param>
	/// <param name="border">Border color.</param>
	/// <param name="button">Bounds of the drop-down button.</param>
	/// <param name="item">Displayed item, NULL if none.</param>
	/// <param name="images">Determines if the image column is displayed.</param>
	/// <param name="height">Height of the control.</param>
	/// <param name="rightToLeft">Determines if the graphics are mirrored.</param>
	private void _Paint(Graphics g, bool enabled, bool editable, bool dropped, bool focused, Color back, Color fore, Color border, RectangleF button, IListItem? item, bool images, float height, bool rightToLeft)
	{
		g.FillRectangle(back, 0f, 0f, Width, height);

		if(editable && (_ButtonHot || dropped)) { g.FillRectangle(_Color(ThemedComboBoxColors._Slot.BUTTON_HOT_BACK_COLOR), RectangleF.Inflate(button, -2f, -2f)); }
		_DrawArrow(g, button, (editable ? _Color(ThemedComboBoxColors._Slot.BUTTON_FORE_COLOR) : _Color(ThemedComboBoxColors._Slot.DISABLED_FORE_COLOR)));

		RectangleF text = _GetTextBounds(item, images, out RectangleF detail);

		if(images)
		{
			Image? image = ((_Editor is null) ? ((item is null) ? null : _GetImage(item)) : _GetComboImage());
			RectangleF bounds = new(1f + _IMAGE_PADDING, (height - _IMAGE_SIZE) / 2f, _IMAGE_SIZE, _IMAGE_SIZE);
			if(image is not null)
			{
				_Mirroring._DrawImage(g, rightToLeft, ThemeImages.Resolve(image, Colors.EffectiveTheme, item), bounds);
				if(!enabled) { g.FillRectangle(new Color(back, 0.55f), bounds); }
			}
		}

		if((item is not null) && (detail.Width > 0f))
		{
			_Mirroring._DrawText(g, rightToLeft, Font, (enabled ? _Color(ThemedComboBoxColors._Slot.DETAIL_FORE_COLOR) : fore), detail.X, (height - Font.LineHeight) / 2f, _ListPopup._Fit(item.Detail!, Font, detail.Width));
		}

		float x = text.X, right = text.Right;
		if((item is not null) && (_Editor is null) && (right > x))
		{
			Font font = _GetFont(item.FontStyle);
			Color color = ((editable && (item.ForeColor is Color custom)) ? custom : fore);
			_Mirroring._DrawText(g, rightToLeft, font, color, x, (height - font.LineHeight) / 2f, _ListPopup._Fit(item.Text, font, right - x));
		}

		if(!enabled)
		{
			border = _Color(ThemedComboBoxColors._Slot.DISABLED_BORDER_COLOR);
		}
		else if(focused && _FocusStyle.HasFlag(ThemedComboBoxFocusStyle.BORDER))
		{
			border = _Color(ThemedComboBoxColors._Slot.FOCUS_COLOR);
		}
		else if(_States.HasFlag(_PaintStates.HOT) || dropped) { border = _Color(ThemedComboBoxColors._Slot.HOT_BORDER_COLOR); }

		g.DrawRectangle(border, 0f, 0f, Width - 1f, height - 1f);
		if(!focused) { return; }

		float line = (_FocusStyle.HasFlag(ThemedComboBoxFocusStyle.LINE) ? _FOCUS_LINE : 0f);
		if(line > 0f) { g.FillRectangle(_Color(ThemedComboBoxColors._Slot.FOCUS_COLOR), 1f, height - 1f - line, Width - 2f, line); }

		if(_FocusStyle.HasFlag(ThemedComboBoxFocusStyle.DOTTED) && (_Editor is null))
		{
			RectangleF rect = RectangleF.FromSides(1f + _FOCUS_INSET, 1f + _FOCUS_INSET, button.Left - _FOCUS_INSET, height - 1f - _FOCUS_INSET - line);
			if((rect.Width > 0f) && (rect.Height > 0f)) { g.DrawRectangle(new Pen(fore, 1f) { DashStyle = DashStyles.Dot }, rect.X, rect.Y, rect.Width - 1f, rect.Height - 1f); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="SelectedIndexChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectedIndexChanged(EventArgs e)
	{
		SelectedIndexChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="SelectedItemChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectedItemChanged(EventArgs e)
	{
		SelectedItemChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="SelectionChangeCommitted"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectionChangeCommitted(EventArgs e)
	{
		SelectionChangeCommitted?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="DropDown"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnDropDown(EventArgs e)
	{
		DropDown?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="DropDownClosed"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnDropDownClosed(EventArgs e)
	{
		DropDownClosed?.Invoke(this, e);
	}


	/// <summary>Returns the text of an item.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the text of a list item, otherwise the string representation of the item.</returns>
	protected virtual string _GetItemText(object item)
	{
		return ((item is IListItem listItem) ? listItem.Text : (item.ToString() ?? string.Empty));
	}


	/// <inheritdoc/>
	protected override Size _Measure()
	{
		List<IListItem> views = _GetViews();
		bool images = _HasImages;
		float line = Math.Max(Font.LineHeight, images ? _IMAGE_SIZE : 0f);
		float width = Math.Min(300f, Math.Max(100f, _ListPopup._MeasureWidth(views, images, Font) + _BUTTON_WIDTH));

		return new Size((int) Math.Ceiling(width), (int) Math.Ceiling(line + (2f * _VERTICAL_PADDING) + 2f));
	}


	/// <inheritdoc/>
	protected override void _OnTextDirectionChanged()
	{
		base._OnTextDirectionChanged();
		_LayoutEditor();
	}


	/// <inheritdoc/>
	/// <remarks>The combo box has no name of its own; it is named with <see cref="Accessibility.SetName(Control, string?)"/> or by its
	///          label. Its value is its text.</remarks>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = _AccessibleRole.COMBO_BOX;
		rval._Name = null;
		rval._Value = Text;
		rval._Expanded = DroppedDown;
		rval._Expand = (m => DroppedDown = m);
		rval._Invoke = null;

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selected index has changed.</summary>
	public event EventHandler? SelectedIndexChanged;

	/// <summary>Occurs when the selected item has changed.</summary>
	public event EventHandler? SelectedItemChanged;

	/// <summary>Occurs when the user has changed the selection.</summary>
	public event EventHandler? SelectionChangeCommitted;

	/// <summary>Occurs when the drop-down list opens.</summary>
	public event EventHandler? DropDown;

	/// <summary>Occurs when the drop-down list has been closed.</summary>
	public event EventHandler? DropDownClosed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the items.</summary>
	/// <remarks>Items that implement <see cref="IListItem"/> are displayed with image, detail text, font style and color; other objects
	///          are displayed with their text.</remarks>
	public ObservableCollection<object> Items
	{
		get { return _Items; }
	}


	/// <summary>Gets the images by key.</summary>
	/// <remarks>Items with an <see cref="IListItem.ImageKey"/> show the image with this key.</remarks>
	public IDictionary<string, Image> Images
	{
		get { return _Images; }
	}


	/// <summary>Gets or sets the selected index.</summary>
	/// <remarks>-1 selects no item.</remarks>
	public int SelectedIndex
	{
		get { return _SelectedIndex; }
		set
		{
			if((value < -1) || (value >= _Items.Count)) { throw new ArgumentOutOfRangeException(nameof(value)); }
			_SetSelection(value, false);
		}
	}


	/// <summary>Gets or sets the selected item.</summary>
	/// <remarks>Setting an item that is not in the list selects no item.</remarks>
	public object? SelectedItem
	{
		get { return _SelectedItem; }
		set { _SetSelection(((value is null) ? -1 : _Items.IndexOf(value)), false); }
	}


	/// <summary>Gets or sets the text of the control.</summary>
	/// <remarks>In list mode, the text is the text of the selected item; setting a text selects the item with this text, or no item if
	///          there is none. In combo mode, the text is the text of the text box; setting a text selects the item with this text, or
	///          keeps the text as free text.</remarks>
	public override string Text
	{
		get
		{
			if(_Editor is not null) { return _Editor.Text; }
			return ((_SelectedItem is null) ? string.Empty : GetItemText(_SelectedItem));
		}
		set
		{
			if(_Editor is null)
			{
				_SetSelection(FindStringExact(value), false);
				return;
			}

			_SetEditorText(value ?? string.Empty);
			_CommitText(false);
		}
	}


	/// <summary>Gets or sets if the control is read-only.</summary>
	/// <remarks>A read-only control keeps the focus and its text can be copied, but the selection cannot be changed.</remarks>
	public bool ReadOnly
	{
		get { return _ReadOnly; }
		set
		{
			if(value == _ReadOnly) { return; }

			_ReadOnly = value;
			if(value) { _CloseDropDown(false); }
			Invalidate();
		}
	}


	/// <summary>Gets or sets if the detail text of the selected item is displayed in the control.</summary>
	public bool ShowDetailInDisplay
	{
		get { return _ShowDetailInDisplay; }
		set
		{
			if(value == _ShowDetailInDisplay) { return; }

			_ShowDetailInDisplay = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets how the control shows that it has the focus.</summary>
	public ThemedComboBoxFocusStyle FocusStyle
	{
		get { return _FocusStyle; }
		set
		{
			if(value == _FocusStyle) { return; }

			_FocusStyle = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the minimum width of the drop-down list.</summary>
	/// <remarks>The list is at least as wide as the control. The default is 0.</remarks>
	public int DropDownWidth
	{
		get { return _DropDownWidth; }
		set { _DropDownWidth = Math.Max(0, value); }
	}


	/// <summary>Gets or sets the maximum number of items displayed in the drop-down list.</summary>
	/// <remarks>The default is 12.</remarks>
	public int MaxDropDownItems
	{
		get { return _MaxDropDownItems; }
		set { _MaxDropDownItems = Math.Max(1, value); }
	}


	/// <summary>Gets or sets if the drop-down list is open.</summary>
	public bool DroppedDown
	{
		get { return (_Popup?.Visible == true); }
		set
		{
			if(value)
			{
				_OpenDropDown();
			}
			else { _CloseDropDown(false); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the text of an item.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the displayed text of the item, an empty string for NULL.</returns>
	public string GetItemText(object? item)
	{
		return ((item is null) ? string.Empty : _GetItemText(item));
	}


	/// <summary>Finds the first item that starts with a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the index of the item, -1 if no item starts with the text.</returns>
	public int FindString(string? text)
	{
		if(string.IsNullOrEmpty(text)) { return -1; }
		return _GetViews().FindIndex(m => m.Text.StartsWith(text, StringComparison.CurrentCultureIgnoreCase));
	}


	/// <summary>Finds the first item with a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the index of the item, -1 if no item has the text.</returns>
	public int FindStringExact(string? text)
	{
		if(text is null) { return -1; }
		return _GetViews().FindIndex(m => string.Equals(m.Text, text, StringComparison.CurrentCultureIgnoreCase));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the CollectionChanged event of the items.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Items_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		_Views = null;
		_ItemImages.Clear();

		int index = ((_SelectedItem is null) ? -1 : _Items.IndexOf(_SelectedItem));
		if((index < 0) && (_SelectedIndex < 0) && (_SelectedItem is not null))
		{
			_InvalidateTextItem();
			_UpdateSize();
		}
		else if(index != _SelectedIndex)
		{
			_SetSelection(index, ((index < 0) ? null : _Items[index]), false, (_SelectedItem is not null));
		}
		else
		{
			_InvalidateTextItem();
			_UpdateSize();
		}

		if((_Popup?.Visible == true) && (_SearchResults is null))
		{
			if(_Items.Count == 0)
			{
				_CloseDropDown(false);
			}
			else { _Popup._SetItems(_GetViews(), _HasImages, Math.Min(_Popup._Selected, _Items.Count - 1)); }
		}
	}


	/// <summary>Handles the ItemClicked event of the drop-down list.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_ItemClicked(object? sender, EventArgs e)
	{
		_CloseDropDown(true);
		_TakeFocus();
	}


	/// <summary>Handles the KeyPressed event of the drop-down list.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>In combo mode, typed characters and editing keys are passed on to the text box.</remarks>
	private void _Popup_KeyPressed(object? sender, KeyEventArgs e)
	{
		_HandleKey(e);
		if(!e.Handled && (_Editor is not null)) { _ForwardToEditor(e); }
	}


	/// <summary>Handles the Elapsed event of the timer that watches the mouse while the list is open.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The list is closed when the user clicks outside of the list and the control, or when the control moves.</remarks>
	private void _WatchTimer_Elapsed(object? sender, EventArgs e)
	{
		if((_Popup?.Visible != true) || !Visible || IsDisposed)
		{
			_CloseDropDown(false);
			return;
		}

		PointF location = PointToScreen(PointF.Empty);
		if((Math.Abs(location.X - _OpenedAt.X) > 1f) || (Math.Abs(location.Y - _OpenedAt.Y) > 1f))
		{
			_CloseDropDown(false);
			return;
		}

		if(Mouse.Buttons == MouseButtons.None)
		{
			_OpenedWithButton = false;
			return;
		}
		if(_OpenedWithButton) { return; }

		PointF mouse = Mouse.Position;
		if(!_Popup.Bounds.Contains(Point.Round(mouse)) && !new RectangleF(location, Size).Contains(mouse))
		{
			_CloseDropDown(false);
			if((_Editor is not null) && !_Editor.HasFocus) { _CommitText(true); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		bool enabled = Enabled;
		bool editable = _Editable;

		_UpdateEditorColors();
		bool dropped = (_Popup?.Visible == true);
		bool focused = (enabled && (_HasAnyFocus || dropped));
		Color back = _GetBackColor();
		Color fore = (enabled ? (_ReadOnly ? _Color(ThemedComboBoxColors._Slot.READ_ONLY_FORE_COLOR) : _Color(ThemedComboBoxColors._Slot.FORE_COLOR)) : _Color(ThemedComboBoxColors._Slot.DISABLED_FORE_COLOR));
		Color border = _Color(ThemedComboBoxColors._Slot.BORDER_COLOR);
		RectangleF button = _ButtonBounds;
		IListItem? item = _GetDisplayItem();
		bool images = ((_Editor is null) ? _HasImages : _ComboShowsImages());
		float height = Height;
		bool rightToLeft = TextDirection.IsRightToLeft(this);

		g.Clear(_GetParentBack());
		_Mirroring._Begin(g, Width, rightToLeft);
		try
		{
			_Paint(g, enabled, editable, dropped, focused, back, fore, border, button, item, images, height, rightToLeft);
		}
		finally { _Mirroring._End(g, rightToLeft); }

		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		if(!Enabled || (e.Buttons != MouseButtons.Primary))
		{
			base.OnMouseDown(e);
			return;
		}

		_TakeFocus();
		if((_Editor is not null) && !_ButtonBounds.Contains(_Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this))))
		{
			e.Handled = true;
			return;
		}

		if(_Popup?.Visible == true)
		{
			_CloseDropDown(false);
		}
		else { _OpenDropDown(); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		_LayoutEditor();
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);

		bool hot = _ButtonBounds.Contains(_Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this)));
		if(hot == _ButtonHot) { return; }

		_ButtonHot = hot;
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_ButtonHot = false;
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if(e.Handled) { return; }

		int delta = ((e.Delta.Height > 0f) ? -1 : 1);
		if(_Popup?.Visible == true)
		{
			_Popup._Scroll(delta * 3);
		}
		else if(_Editable && HasFocus) { _MoveSelection(((_SelectedIndex < 0) ? 0 : _SelectedIndex) + delta); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		_HandleKey(e);
		if(!e.Handled) { base.OnKeyDown(e); }
	}


	/// <inheritdoc/>
	protected override void OnKeyUp(KeyEventArgs e)
	{
		if(e.KeyData == Keys.Space)
		{
			e.Handled = true;
			return;
		}
		base.OnKeyUp(e);
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		if((_Editor is null) && (_Popup?.Visible == true) && !_Popup.Bounds.Contains(Point.Round(Mouse.Position))) { _CloseDropDown(false); }
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		if(!Enabled) { _CloseDropDown(false); }
		base.OnEnabledChanged(e);
		_UpdateEditorColors();
	}


	/// <inheritdoc/>
	protected override void OnUnLoad(EventArgs e)
	{
		_CloseDropDown(false);
		base.OnUnLoad(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_WatchTimer?.Stop();
			_WatchTimer?.Dispose();
			_CancelSearch();
			_SearchTimer?.Dispose();
			_Popup?.Close();
			_Popup?.Dispose();
			_Description?.Close();
			_Description?.Dispose();
			_ClearFonts();
		}
		base.Dispose(disposing);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] object                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns a string representation of this instance.</summary>
	/// <returns>Returns the type name and the text of the selected item.</returns>
	public override string ToString()
	{
		return GetType().Name + ": " + Text;
	}
}
