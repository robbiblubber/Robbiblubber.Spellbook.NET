namespace Robbiblubber.Spellbook.Controls;

using Eto;
using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedComboBoxColors._Slot;



public partial class ThemedComboBox
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Distance between the text box and the top and bottom border.</summary>
	private const int _EDITOR_VERTICAL_PADDING = 3;

	/// <summary>Maximum width of the description window.</summary>
	private const float _DESCRIPTION_WIDTH = 320f;

	/// <summary>Default text displayed while the search source is loading.</summary>
	private const string _DEFAULT_LOADING_TEXT = "Loading...";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Drop-down style.</summary>
	private ThemedComboBoxStyle _DropDownStyle = ThemedComboBoxStyle.LIST;

	/// <summary>Text box of the combo mode, NULL in list mode.</summary>
	private TextBox? _Editor = null;

	/// <summary>Determines if the text of the text box is being set by the control.</summary>
	private bool _SettingEditorText = false;

	/// <summary>Search source, NULL to search the items.</summary>
	private IAutoCompletionSource? _SearchSource = null;

	/// <summary>Match mode of the search.</summary>
	private ListMatchMode _MatchMode = ListMatchMode.FUZZY;

	/// <summary>Filter mode of the search.</summary>
	private ListFilterMode _FilterMode = ListFilterMode.FILTER;

	/// <summary>Determines if the search is case-sensitive.</summary>
	private bool _CaseSensitive = false;

	/// <summary>Highlight style of matched characters.</summary>
	private ListHighlightStyle _HighlightStyle = ListHighlightStyle.BOLD;

	/// <summary>Minimum text length that starts a search while typing.</summary>
	private int _MinimumSearchLength = 1;

	/// <summary>Determines if text that matches no item is allowed.</summary>
	private bool _AllowFreeText = true;

	/// <summary>Default image for items and texts without image.</summary>
	private Image? _DefaultImage = null;

	/// <summary>Items displayed in the search list, NULL if the list shows <see cref="Items"/>.</summary>
	private List<IListItem>? _SearchResults = null;

	/// <summary>Indices of the search results in <see cref="Items"/>, NULL if the results come from the search source.</summary>
	private List<int>? _SearchIndices = null;

	/// <summary>Items of the last result of the search source.</summary>
	private List<IListItem>? _SourceItems = null;

	/// <summary>Version of the search, incremented for each search, so obsolete asynchronous results are discarded.</summary>
	private int _SearchVersion = 0;

	/// <summary>Cancellation of the running search.</summary>
	private CancellationTokenSource? _SearchCancellation = null;

	/// <summary>Item whose text equals the text of the text box, NULL if there is none.</summary>
	private IListItem? _TextItem = null;

	/// <summary>Determines if <see cref="_TextItem"/> and <see cref="_ResolvedImage"/> are valid.</summary>
	private bool _TextItemValid = false;

	/// <summary>Image provided by the <see cref="ResolveImage"/> event for the text.</summary>
	private Image? _ResolvedImage = null;

	/// <summary>Determines if the description of the item selected in the list is shown.</summary>
	private bool _ShowDescriptions = false;

	/// <summary>Description window, NULL if it has not been created yet.</summary>
	private _ListDescriptionWindow? _Description = null;

	/// <summary>Delay in milliseconds between typing and searching.</summary>
	private int _SearchDelay = 0;

	/// <summary>Timer that delays the search while typing, NULL if it has not been created yet.</summary>
	private UITimer? _SearchTimer = null;

	/// <summary>Text displayed while the search source is loading.</summary>
	private string _LoadingText = _DEFAULT_LOADING_TEXT;

	/// <summary>Handlers of the <see cref="ResolveImage"/> event.</summary>
	private EventHandler<ThemedComboBoxImageEventArgs>? _ResolveImage = null;

	/// <summary>Images resolved for items without image, by item (the wrapped object for objects that do not implement
	///          <see cref="IListItem"/>).</summary>
	private readonly Dictionary<object, Image?> _ItemImages = new(ReferenceEqualityComparer.Instance);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Ranks items by how well they match a pattern.</summary>
	/// <param name="items">Items.</param>
	/// <param name="pattern">Pattern.</param>
	/// <param name="mode">Match mode.</param>
	/// <param name="caseSensitive">Determines if the comparison is case-sensitive.</param>
	/// <returns>Returns the indices of the matching items, best matches first. Matches of the same quality keep their order.</returns>
	internal static List<int> _Rank(IReadOnlyList<IListItem> items, string pattern, ListMatchMode mode, bool caseSensitive)
	{
		List<(int Score, int Index)> matches = new();

		for(int i = 0; i < items.Count; i++)
		{
			int score = _ListMatcher._Match(items[i].FilterText ?? items[i].Text, pattern, mode, caseSensitive);
			if(score >= 0) { matches.Add((score, i)); }
		}

		if(pattern.Length > 0)
		{
			matches.Sort((m, n) =>
			{
				int rval = _ListMatcher._GetClass(n.Score).CompareTo(_ListMatcher._GetClass(m.Score));

				if(rval == 0) { rval = n.Score.CompareTo(m.Score); }
				if(rval == 0) { rval = m.Index.CompareTo(n.Index); }

				return rval;
			});
		}

		return matches.Select(m => m.Index).ToList();
	}


	/// <summary>Finds the item that matches a pattern best.</summary>
	/// <param name="items">Items.</param>
	/// <param name="pattern">Pattern.</param>
	/// <param name="mode">Match mode.</param>
	/// <param name="caseSensitive">Determines if the comparison is case-sensitive.</param>
	/// <returns>Returns the index of the best match, or -1 if no item matches or the pattern is empty.</returns>
	internal static int _FindBest(IReadOnlyList<IListItem> items, string pattern, ListMatchMode mode, bool caseSensitive)
	{
		if(pattern.Length == 0) { return -1; }

		List<int> ranked = _Rank(items, pattern, mode, caseSensitive);
		return ((ranked.Count == 0) ? -1 : ranked[0]);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if items and texts without image get an image from <see cref="ResolveImage"/> or <see cref="DefaultImage"/>.</summary>
	/// <remarks>If so, the image column is always displayed, so texts are aligned whether they have an image or not.</remarks>
	private bool _HasFallbackImages
	{
		get { return ((_DefaultImage is not null) || (_ResolveImage is not null)); }
	}


	/// <summary>Gets if the control or its text box has the focus.</summary>
	private bool _HasAnyFocus
	{
		get { return (HasFocus || (_Editor?.HasFocus ?? false)); }
	}


	/// <summary>Gets if the drop-down list is open.</summary>
	private bool _Dropped
	{
		get { return (_Popup?.Visible == true); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the text box of the combo mode.</summary>
	private void _CreateEditor()
	{
		if(_Editor is not null) { return; }

		_Editor = new TextBox() { ShowBorder = false, ReadOnly = _ReadOnly, Font = Font };
		_Editor.TextChanged += _Editor_TextChanged;
		_Editor.GotFocus += _Editor_FocusChanged;
		_Editor.LostFocus += _Editor_LostFocus;
		_Editor.KeyDown += _Editor_KeyDown;
		_Editor.MouseEnter += _Editor_MouseEnter;
		_Editor.MouseLeave += _Editor_MouseLeave;

		bool focused = HasFocus;
		CanFocus = false;
		Content = _Editor;
		_UpdateText();
		_LayoutEditor();

		if(focused) { _Editor.Focus(); }
	}


	/// <summary>Removes the text box of the combo mode.</summary>
	private void _RemoveEditor()
	{
		if(_Editor is null) { return; }

		TextBox editor = _Editor;
		bool focused = editor.HasFocus;

		_Editor = null;
		editor.TextChanged -= _Editor_TextChanged;
		editor.GotFocus -= _Editor_FocusChanged;
		editor.LostFocus -= _Editor_LostFocus;
		editor.KeyDown -= _Editor_KeyDown;
		editor.MouseEnter -= _Editor_MouseEnter;
		editor.MouseLeave -= _Editor_MouseLeave;

		Content = null;
		Padding = new Padding(0);
		editor.Dispose();

		CanFocus = true;
		if(focused) { Focus(); }
	}


	/// <summary>Sets the text of the text box without starting a search.</summary>
	/// <param name="text">Text.</param>
	private void _SetEditorText(string text)
	{
		if(_Editor is null) { return; }

		_SettingEditorText = true;
		try
		{
			if(_Editor.Text != text) { _Editor.Text = text; }
		}
		finally { _SettingEditorText = false; }

		_InvalidateTextItem();
	}


	/// <summary>Sets the text of the text box to the text of the selected item.</summary>
	private void _UpdateText()
	{
		if(_Editor is null) { return; }
		_SetEditorText((_SelectedItem is null) ? string.Empty : GetItemText(_SelectedItem));
	}


	/// <summary>Marks the item that matches the text as outdated.</summary>
	private void _InvalidateTextItem()
	{
		if(_Editor is null) { return; }

		_TextItemValid = false;
		_LayoutEditor();
		Invalidate();
	}


	/// <summary>Determines the item whose text equals the text of the text box and the image for the text.</summary>
	private void _UpdateTextItem()
	{
		if(_TextItemValid || (_Editor is null)) { return; }

		string text = _Editor.Text;
		_TextItem = null;
		_ResolvedImage = null;
		_TextItemValid = true;

		if((_SelectedItem is not null) && string.Equals(GetItemText(_SelectedItem), text, StringComparison.CurrentCultureIgnoreCase))
		{
			List<IListItem> views = _GetViews();
			_TextItem = (((_SelectedIndex >= 0) && (_SelectedIndex < views.Count)) ? views[_SelectedIndex] : _CreateView(_SelectedItem));
		}
		else
		{
			int index = FindStringExact(text);
			if(index >= 0) { _TextItem = _GetViews()[index]; }
		}

		if(_TextItem is not null)
		{
			if(_GetOwnImage(_TextItem) is null) { _ResolvedImage = _ResolveItemImage(_TextItem, false); }
		}
		else if(_ResolveImage is not null)
		{
			ThemedComboBoxImageEventArgs e = new(text, null);

			_OnResolveImage(e);
			_ResolvedImage = e.Image;
		}
	}


	/// <summary>Returns the image for an item without image.</summary>
	/// <param name="item">Item.</param>
	/// <param name="useDefault">Determines if <see cref="DefaultImage"/> is returned when <see cref="ResolveImage"/> provides no image.</param>
	/// <returns>Returns the image, NULL if there is none.</returns>
	/// <remarks>The results of <see cref="ResolveImage"/> are cached until the items, the default image or the event handlers change.</remarks>
	private Image? _ResolveItemImage(IListItem item, bool useDefault)
	{
		Image? rval = null;
		object key = (((item is _ObjectListItem wrapper) && (wrapper.Tag is not null)) ? wrapper.Tag : item);

		if((_ResolveImage is not null) && !_ItemImages.TryGetValue(key, out rval))
		{
			ThemedComboBoxImageEventArgs e = new(item.Text, item);

			_OnResolveImage(e);
			rval = e.Image;
			_ItemImages[key] = rval;
		}

		return (rval ?? (useDefault ? _DefaultImage : null));
	}


	/// <summary>Discards the cached images of items.</summary>
	private void _ClearImageCache()
	{
		_ItemImages.Clear();
		_InvalidateTextItem();
		_UpdateSize();
	}


	/// <summary>Returns the item whose text equals the text of the text box.</summary>
	/// <returns>Returns the item, NULL if the text matches no item.</returns>
	private IListItem? _GetTextItem()
	{
		_UpdateTextItem();
		return _TextItem;
	}


	/// <summary>Returns the image displayed in combo mode.</summary>
	/// <returns>Returns the image of the item that matches the text, otherwise the image provided by <see cref="ResolveImage"/>,
	///          otherwise <see cref="DefaultImage"/>; NULL if there is none.</returns>
	private Image? _GetComboImage()
	{
		IListItem? item = _GetTextItem();
		Image? rval = ((item is null) ? null : _GetOwnImage(item));

		return (rval ?? _ResolvedImage ?? _DefaultImage);
	}


	/// <summary>Returns if the image column is displayed in combo mode.</summary>
	/// <returns>Returns TRUE if the image column is displayed, otherwise returns FALSE.</returns>
	private bool _ComboShowsImages()
	{
		IListItem? item = _GetTextItem();
		return (_HasImages || ((item is not null) && (_GetOwnImage(item) is not null)));
	}


	/// <summary>Positions the text box and updates its font and colors.</summary>
	/// <remarks>The text box is the content of the control; its position is defined by the padding of the control.</remarks>
	private void _LayoutEditor()
	{
		if((_Editor is null) || IsDisposed) { return; }

		bool rightToLeft = TextDirection.IsRightToLeft(this);
		RectangleF bounds = _GetTextBounds(_GetTextItem(), _ComboShowsImages(), out _);
		Padding padding;

		if(Width <= 0)
		{
			int start = Math.Max(0, (int) Math.Floor(bounds.X));
			padding = (rightToLeft ? new Padding((int) _BUTTON_WIDTH, _EDITOR_VERTICAL_PADDING, start, _EDITOR_VERTICAL_PADDING) : new Padding(start, _EDITOR_VERTICAL_PADDING, (int) _BUTTON_WIDTH, _EDITOR_VERTICAL_PADDING));
		}
		else
		{
			RectangleF text = _Mirroring._Rectangle(bounds, Width, rightToLeft);
			padding = new Padding(Math.Max(0, (int) Math.Floor(text.X)), _EDITOR_VERTICAL_PADDING, Math.Max(0, Width - (int) Math.Ceiling(text.Right)), _EDITOR_VERTICAL_PADDING);
		}

		if(Padding != padding)
		{
			Padding = padding;
			_PlatformServices._Current._ApplyPadding(this);
		}
		if(_Editor.Font != Font) { _Editor.Font = Font; }
		if(_Editor.ReadOnly != _ReadOnly) { _Editor.ReadOnly = _ReadOnly; }
		_UpdateEditorColors();
	}


	/// <summary>Updates the colors of the text box.</summary>
	private void _UpdateEditorColors()
	{
		if(_Editor is null) { return; }

		Color back = (Platform.Instance.IsWpf ? new Color(0f, 0f, 0f, 0f) : _GetBackColor());
		Color fore = (!Enabled ? _Color(Slot.DISABLED_FORE_COLOR) : (_ReadOnly ? _Color(Slot.READ_ONLY_FORE_COLOR) : _Color(Slot.FORE_COLOR)));

		if(_Editor.BackgroundColor != back) { _Editor.BackgroundColor = back; }
		if(_Editor.TextColor != fore) { _Editor.TextColor = fore; }
	}


	/// <summary>Returns the index that the item list selects when it opens in combo mode.</summary>
	/// <returns>Returns the selected index, otherwise the index of the item whose text equals the text, otherwise -1.</returns>
	private int _GetComboListIndex()
	{
		if(_SelectedIndex >= 0) { return _SelectedIndex; }
		return ((_Editor is null) ? -1 : FindStringExact(_Editor.Text));
	}


	/// <summary>Cancels a running or pending search.</summary>
	private void _CancelSearch()
	{
		_SearchVersion++;
		_SearchTimer?.Stop();

		if(_SearchCancellation is not null)
		{
			_SearchCancellation.Cancel();
			_SearchCancellation.Dispose();
			_SearchCancellation = null;
		}
	}


	/// <summary>Starts a search for the typed text, after <see cref="SearchDelay"/> if a delay is set.</summary>
	private void _ScheduleSearch()
	{
		if(_SearchDelay <= 0)
		{
			_StartSearch(false);
			return;
		}

		_CancelSearch();

		if(_SearchTimer is null)
		{
			_SearchTimer = new UITimer();
			_SearchTimer.Elapsed += _SearchTimer_Elapsed;
		}

		_SearchTimer.Interval = (_SearchDelay / 1000d);
		_SearchTimer.Start();
	}


	/// <summary>Starts a search for the text of the text box.</summary>
	/// <param name="explicitStart">Determines if the user has requested the search (Ctrl+Space); then the search starts regardless of
	///                             the minimum length.</param>
	private void _StartSearch(bool explicitStart)
	{
		if((_Editor is null) || !_Editable) { return; }

		string text = _Editor.Text;

		_CancelSearch();
		_SourceItems = null;

		if(!explicitStart && (text.Length < _MinimumSearchLength))
		{
			_CloseDropDown(false);
			return;
		}

		if(_SearchSource is null)
		{
			_ShowSearchResults(_GetViews(), true, text, _MatchMode, _FilterMode, _CaseSensitive);
			return;
		}

		int version = _SearchVersion;
		AutoCompletionContext context = new(_Editor, text, text.Length, 0, string.Empty, (explicitStart ? AutoCompletionTrigger.SHORTCUT : AutoCompletionTrigger.TYPING), '\0');

		_SearchCancellation = new CancellationTokenSource();
		ValueTask<AutoCompletionResult?> task = _SearchSource.GetItemsAsync(context, _SearchCancellation.Token);

		if(task.IsCompletedSuccessfully)
		{
			_ApplySourceResult(task.Result, text);
			return;
		}

		if(!_Dropped)
		{
			_SearchResults = new List<IListItem>();
			_SearchIndices = null;
			_ShowPopup(_SearchResults, -1, string.Empty, ListMatchMode.PREFIX, false, _LoadingText);
		}
		_AwaitSourceResult(task, text, version);
	}


	/// <summary>Waits for an asynchronous result of the search source.</summary>
	/// <param name="task">Pending result.</param>
	/// <param name="text">Searched text.</param>
	/// <param name="version">Search version.</param>
	private async void _AwaitSourceResult(ValueTask<AutoCompletionResult?> task, string text, int version)
	{
		AutoCompletionResult? result;

		try
		{
			result = await task;
		}
		catch(OperationCanceledException) { return; }

		Application.Instance.AsyncInvoke(() =>
		{
			if((version != _SearchVersion) || IsDisposed || (_Editor is null)) { return; }
			_ApplySourceResult(result, text);
		});
	}


	/// <summary>Shows the result of the search source.</summary>
	/// <param name="result">Result.</param>
	/// <param name="text">Searched text.</param>
	private void _ApplySourceResult(AutoCompletionResult? result, string text)
	{
		List<IListItem> items = ((result is null) ? new List<IListItem>() : result.Items.Cast<IListItem>().ToList());

		_SourceItems = items;
		_ShowSearchResults(items, false, text, (result?.MatchMode ?? _MatchMode), ListFilterMode.FILTER, (result?.CaseSensitive ?? _CaseSensitive));
	}


	/// <summary>Shows search results.</summary>
	/// <param name="candidates">Candidate items.</param>
	/// <param name="fromItems">Determines if the candidates are the items of the control.</param>
	/// <param name="pattern">Search pattern.</param>
	/// <param name="mode">Match mode.</param>
	/// <param name="filterMode">Filter mode.</param>
	/// <param name="caseSensitive">Determines if the search is case-sensitive.</param>
	private void _ShowSearchResults(IReadOnlyList<IListItem> candidates, bool fromItems, string pattern, ListMatchMode mode, ListFilterMode filterMode, bool caseSensitive)
	{
		if(fromItems && (filterMode == ListFilterMode.SELECT))
		{
			if(_Items.Count == 0) { return; }

			int best = _FindBest(candidates, pattern, mode, caseSensitive);

			_SearchResults = null;
			_SearchIndices = null;
			_ShowPopup(_GetViews(), ((best >= 0) ? best : _GetComboListIndex()), pattern, mode, caseSensitive, null);
			return;
		}

		List<int> ranked = _Rank(candidates, pattern, mode, caseSensitive);

		if(ranked.Count == 0)
		{
			_CloseDropDown(false);
			return;
		}

		_SearchResults = ranked.Select(m => candidates[m]).ToList();
		_SearchIndices = (fromItems ? ranked : null);
		_ShowPopup(_SearchResults, 0, pattern, mode, caseSensitive, null);
	}


	/// <summary>Selects a search result.</summary>
	/// <param name="results">Search results.</param>
	/// <param name="indices">Indices of the results in <see cref="Items"/>, NULL if they come from the search source.</param>
	/// <param name="index">Index in the search results.</param>
	private void _ChooseSearchResult(List<IListItem> results, List<int>? indices, int index)
	{
		if((index < 0) || (index >= results.Count)) { return; }

		if(indices is not null)
		{
			int i = indices[index];
			if(i < _Items.Count) { _SetSelection(i, _Items[i], true); }
		}
		else { _SetSelection(-1, results[index], true); }
	}


	/// <summary>Applies the text of the text box: selects the item with this text or accepts it as free text.</summary>
	/// <param name="user">Determines if the user has entered the text.</param>
	private void _CommitText(bool user)
	{
		if(_Editor is null) { return; }

		string text = _Editor.Text;

		if((_SelectedItem is not null) && (GetItemText(_SelectedItem) == text)) { return; }

		int index = FindStringExact(text);
		if(index >= 0)
		{
			_SetSelection(index, _Items[index], user);
			return;
		}

		IListItem? sourceItem = ((text.Length == 0) ? null : _SourceItems?.FirstOrDefault(m => string.Equals(m.Text, text, StringComparison.CurrentCultureIgnoreCase)));
		if(sourceItem is not null)
		{
			_SetSelection(-1, sourceItem, user);
			return;
		}

		if(_AllowFreeText || (text.Length == 0))
		{
			_SetSelection(-1, null, user, false);
		}
		else { _UpdateText(); }
	}


	/// <summary>Handles a key of the combo mode.</summary>
	/// <param name="e">Event arguments; <see cref="KeyEventArgs.Handled"/> is set if the key has been handled.</param>
	private void _HandleComboKey(KeyEventArgs e)
	{
		if((_Editor is null) || !_Editable) { return; }

		if((e.KeyData == Keys.F4) || (e.KeyData == (Keys.Alt | Keys.Down)) || (e.KeyData == (Keys.Alt | Keys.Up)))
		{
			if(_Dropped)
			{
				_CloseDropDown(true);
			}
			else { _OpenDropDown(); }
			_Editor.Focus();
			e.Handled = true;
			return;
		}

		if(e.KeyData == (Keys.Control | Keys.Space))
		{
			_StartSearch(true);
			e.Handled = true;
			return;
		}

		if(_Dropped)
		{
			int page = Math.Max(1, _Popup!._VisibleRows - 1);

			switch(e.KeyData)
			{
				case Keys.Up:
					_Popup._MoveSelection(-1);
					break;
				case Keys.Down:
					_Popup._MoveSelection(1);
					break;
				case Keys.PageUp:
					_Popup._MoveSelection(-page);
					break;
				case Keys.PageDown:
					_Popup._MoveSelection(page);
					break;
				case Keys.Enter:
					_CloseDropDown(true);
					_Editor.Focus();
					break;
				case Keys.Escape:
					_CloseDropDown(false);
					_Editor.Focus();
					break;
				case Keys.Tab:
					_CloseDropDown(true);
					return;
				default:
					return;
			}
			e.Handled = true;
			return;
		}

		if(e.KeyData == Keys.Enter)
		{
			_CommitText(true);
			return;
		}

		if(_Items.Count == 0) { return; }

		int index = _GetComboListIndex();
		int pageSize = Math.Max(1, _MaxDropDownItems - 1);
		int target;

		switch(e.KeyData)
		{
			case Keys.Up:
				target = (index - 1);
				break;
			case Keys.Down:
				target = (index + 1);
				break;
			case Keys.PageUp:
				target = (index - pageSize);
				break;
			case Keys.PageDown:
				target = (Math.Max(0, index) + pageSize);
				break;
			default:
				return;
		}

		target = Math.Clamp(target, 0, _Items.Count - 1);
		_SetSelection(target, _Items[target], true);
		_Editor.SelectAll();
		e.Handled = true;
	}


	/// <summary>Shows or hides the description of the item selected in the list.</summary>
	private void _UpdateDescription()
	{
		IListItem? item = (_Dropped ? _Popup!._SelectedItem : null);

		if((item is null) || !_ShowDescriptions || string.IsNullOrEmpty(item.Description))
		{
			_Description?._Hide();
			return;
		}

		if(_Description is null)
		{
			_Description = new _ListDescriptionWindow();
			_Description._KeyPressed += _Popup_KeyPressed;
		}
		_Description._ShowFor(_Popup!.Bounds, item.Description, Font, _Color(Slot.DROP_DOWN_BACK_COLOR), _Color(Slot.DROP_DOWN_FORE_COLOR), _Color(Slot.DROP_DOWN_BORDER_COLOR), _DESCRIPTION_WIDTH, ParentWindow, TextDirection.IsRightToLeft(this));
	}


	/// <summary>Passes a key that the drop-down list has received on to the text box.</summary>
	/// <param name="e">Event arguments; <see cref="KeyEventArgs.Handled"/> is set if the key has been passed on.</param>
	/// <remarks>Some platforms give the keyboard focus to the drop-down list; typed characters and editing keys are applied to the text
	///          box, so typing continues while the list is open.</remarks>
	private void _ForwardToEditor(KeyEventArgs e)
	{
		if((_Editor is null) || _ReadOnly) { return; }

		string text = _Editor.Text;
		Range<int> selection = _Editor.Selection;
		int start = Math.Clamp(selection.Start, 0, text.Length);
		int length = Math.Clamp(selection.End - selection.Start + 1, 0, text.Length - start);
		int caret = Math.Clamp(_Editor.CaretIndex, 0, text.Length);

		if(e.IsChar && !char.IsControl(e.KeyChar) && ((e.Modifiers & (Keys.Control | Keys.Alt)) == Keys.None))
		{
			if(length == 0) { start = caret; }
			_Editor.Text = text.Remove(start, length).Insert(start, e.KeyChar.ToString());
			_Editor.CaretIndex = start + 1;
		}
		else if(e.KeyData == Keys.Backspace)
		{
			if(length > 0)
			{
				_Editor.Text = text.Remove(start, length);
				_Editor.CaretIndex = start;
			}
			else if(caret > 0)
			{
				_Editor.Text = text.Remove(caret - 1, 1);
				_Editor.CaretIndex = caret - 1;
			}
		}
		else if(e.KeyData == Keys.Delete)
		{
			if(length > 0)
			{
				_Editor.Text = text.Remove(start, length);
				_Editor.CaretIndex = start;
			}
			else if(caret < text.Length) { _Editor.Text = text.Remove(caret, 1); }
		}
		else if((e.KeyData == Keys.Left) || (e.KeyData == Keys.Right) || (e.KeyData == Keys.Home) || (e.KeyData == Keys.End))
		{
			_Editor.CaretIndex = e.KeyData switch
			{
				Keys.Left => Math.Max(0, caret - 1),
				Keys.Right => Math.Min(text.Length, caret + 1),
				Keys.Home => 0,
				_ => text.Length
			};
		}
		else { return; }

		e.Handled = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="ResolveImage"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnResolveImage(ThemedComboBoxImageEventArgs e)
	{
		_ResolveImage?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="TextChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnTextChanged(EventArgs e)
	{
		TextChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the text of the control has changed.</summary>
	/// <remarks>In list mode, the text changes with the selected item; in combo mode, it changes with the text of the text box.</remarks>
	public event EventHandler? TextChanged;


	/// <summary>Occurs when an item without image is displayed, or in combo mode when the text matches no item with an image; the event
	///          handler can provide an image.</summary>
	/// <remarks>If no image is provided, <see cref="DefaultImage"/> is displayed. The images of items are requested when the items are
	///          drawn and cached until the items change. If the event is handled, the image column is always displayed.</remarks>
	public event EventHandler<ThemedComboBoxImageEventArgs>? ResolveImage
	{
		add
		{
			_ResolveImage += value;
			_ClearImageCache();
		}
		remove
		{
			_ResolveImage -= value;
			_ClearImageCache();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the drop-down style.</summary>
	/// <remarks>In list mode, the user selects items from the list. In combo mode, the user can type text; typing searches the items or
	///          the <see cref="SearchSource"/>.</remarks>
	public ThemedComboBoxStyle DropDownStyle
	{
		get { return _DropDownStyle; }
		set
		{
			if(value == _DropDownStyle) { return; }

			_CloseDropDown(false);
			_DropDownStyle = value;

			if(value == ThemedComboBoxStyle.COMBO)
			{
				_CreateEditor();
			}
			else { _RemoveEditor(); }

			Invalidate();
		}
	}


	/// <summary>Gets the text box of the combo mode, NULL in list mode.</summary>
	public TextBox? TextBox
	{
		get { return _Editor; }
	}


	/// <summary>Gets or sets the source that is searched while typing in combo mode.</summary>
	/// <remarks>If the source is NULL, typing searches <see cref="Items"/>. The drop-down button always shows <see cref="Items"/>.
	///          Choosing a result of the source makes it the <see cref="SelectedItem"/>; <see cref="SelectedIndex"/> is -1 then.</remarks>
	public IAutoCompletionSource? SearchSource
	{
		get { return _SearchSource; }
		set
		{
			_CancelSearch();
			_SearchSource = value;
			_SourceItems = null;
		}
	}


	/// <summary>Gets or sets how items are matched against the typed text in combo mode.</summary>
	/// <remarks>The default is <see cref="ListMatchMode.FUZZY"/>.</remarks>
	public ListMatchMode MatchMode
	{
		get { return _MatchMode; }
		set { _MatchMode = value; }
	}


	/// <summary>Gets or sets how the list reacts to the typed text in combo mode.</summary>
	/// <remarks><see cref="ListFilterMode.FILTER"/> shows the matching items only, best matches first. <see cref="ListFilterMode.SELECT"/>
	///          shows all items and selects the best match; it applies when <see cref="Items"/> are searched, results of the
	///          <see cref="SearchSource"/> are always filtered.</remarks>
	public ListFilterMode FilterMode
	{
		get { return _FilterMode; }
		set { _FilterMode = value; }
	}


	/// <summary>Gets or sets if the search is case-sensitive.</summary>
	public bool CaseSensitive
	{
		get { return _CaseSensitive; }
		set { _CaseSensitive = value; }
	}


	/// <summary>Gets or sets how matched characters are highlighted in the list.</summary>
	/// <remarks>The default is <see cref="ListHighlightStyle.BOLD"/>.</remarks>
	public ListHighlightStyle HighlightStyle
	{
		get { return _HighlightStyle; }
		set { _HighlightStyle = value; }
	}


	/// <summary>Gets or sets the number of characters that have to be typed before the search list opens.</summary>
	/// <remarks>Ctrl+Space opens the search list regardless of the length. The default is 1.</remarks>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is negative.</exception>
	public int MinimumSearchLength
	{
		get { return _MinimumSearchLength; }
		set
		{
			if(value < 0) { throw new ArgumentOutOfRangeException(nameof(value)); }
			_MinimumSearchLength = value;
		}
	}


	/// <summary>Gets or sets the delay in milliseconds between typing and searching in combo mode.</summary>
	/// <remarks>A delay avoids requests to a slow <see cref="SearchSource"/> for every typed character. 0 searches immediately.
	///          Ctrl+Space searches immediately regardless of the delay.</remarks>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is negative.</exception>
	public int SearchDelay
	{
		get { return _SearchDelay; }
		set
		{
			if(value < 0) { throw new ArgumentOutOfRangeException(nameof(value)); }
			_SearchDelay = value;
		}
	}


	/// <summary>Gets or sets the text displayed while an asynchronous search source is loading.</summary>
	public string LoadingText
	{
		get { return _LoadingText; }
		set { _LoadingText = (value ?? string.Empty); }
	}


	/// <summary>Gets or sets if the user can enter text that matches no item in combo mode.</summary>
	/// <remarks>If free text is not allowed, the text returns to the text of the selected item when the user leaves the control.</remarks>
	public bool AllowFreeText
	{
		get { return _AllowFreeText; }
		set { _AllowFreeText = value; }
	}


	/// <summary>Gets or sets if the description of the item selected in the list is shown next to the list.</summary>
	/// <remarks>The description is the <see cref="IListItem.Description"/> of the item; items without description show no window.</remarks>
	public bool ShowDescriptions
	{
		get { return _ShowDescriptions; }
		set
		{
			_ShowDescriptions = value;
			_UpdateDescription();
		}
	}


	/// <summary>Gets or sets the image displayed for items without image and in combo mode for text that matches no item with an
	///          image.</summary>
	/// <remarks>An image provided by <see cref="ResolveImage"/> takes precedence. If a default image is set, the image column is always
	///          displayed, so texts are aligned whether they have an image or not.</remarks>
	public Image? DefaultImage
	{
		get { return _DefaultImage; }
		set
		{
			if(value == _DefaultImage) { return; }

			_DefaultImage = value;
			_ClearImageCache();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the TextChanged event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_TextChanged(object? sender, EventArgs e)
	{
		if(_Editor is null) { return; }

		_InvalidateTextItem();
		_OnTextChanged(EventArgs.Empty);

		if(!_SettingEditorText) { _ScheduleSearch(); }
	}


	/// <summary>Handles the Elapsed event of the search timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _SearchTimer_Elapsed(object? sender, EventArgs e)
	{
		_SearchTimer?.Stop();
		_StartSearch(false);
	}


	/// <summary>Handles the GotFocus event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_FocusChanged(object? sender, EventArgs e)
	{
		Invalidate();
	}


	/// <summary>Handles the LostFocus event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The check is deferred, because some platforms move the focus to the drop-down list for a moment when it opens. If the
	///          focus has left the control, the list is closed and the text is applied.</remarks>
	private void _Editor_LostFocus(object? sender, EventArgs e)
	{
		Invalidate();
		Application.Instance.AsyncInvoke(() =>
		{
			if(IsDisposed || (_Editor is null) || _Editor.HasFocus) { return; }
			if(_Dropped && (_Popup!.HasFocus || (_Description?.HasFocus ?? false) || _Popup.Bounds.Contains(Point.Round(Mouse.Position)))) { return; }

			_CloseDropDown(false);
			_CommitText(true);
			Invalidate();
		});
	}


	/// <summary>Handles the SelectionChanged event of the drop-down list.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_SelectionChanged(object? sender, EventArgs e)
	{
		if(_Dropped) { _UpdateDescription(); }
	}


	/// <summary>Handles the KeyDown event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_KeyDown(object? sender, KeyEventArgs e)
	{
		_HandleComboKey(e);
	}


	/// <summary>Handles the MouseEnter event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_MouseEnter(object? sender, MouseEventArgs e)
	{
		_SetState(_PaintStates.HOT, true);
		if(_ButtonHot)
		{
			_ButtonHot = false;
			Invalidate();
		}
	}


	/// <summary>Handles the MouseLeave event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_MouseLeave(object? sender, MouseEventArgs e)
	{
		if(new RectangleF(PointToScreen(PointF.Empty), Size).Contains(Mouse.Position)) { return; }
		_SetState(_PaintStates.HOT, false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemedControl                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The text box of the combo mode takes its colors from the color table of the control, so it is not themed itself.</remarks>
	bool IThemedControl.ThemesChildren
	{
		get { return false; }
	}
}
