namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class provides auto completion for text controls (<see cref="TextBox"/>, <see cref="TextArea"/> and
///          <see cref="RichTextArea"/>).</summary>
/// <remarks><para>Items are provided by an <see cref="IAutoCompletionSource"/> (per control or for all controls) and can be modified or
///          provided in the <see cref="Populating"/> event. The source is called asynchronously, the event is raised on the UI thread
///          after the source has returned. Settings resolve in the order result, control, provider.</para>
///          <para>Unlike the Windows Forms component, the provider is a plain object: controls are configured with the methods of the
///          provider, for example <c>provider.SetAutoCompletionEnabled(textArea, true)</c>. The list is placed below the completed
///          word on platforms that report character positions (GTK, WPF), otherwise below the control.</para></remarks>
public partial class AutoCompletionProvider: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Control bindings.</summary>
	private readonly Dictionary<Control, _Binding> _Bindings = new();

	/// <summary>Popup window.</summary>
	private _ListPopup? _Popup = null;

	/// <summary>Binding with an active auto completion session.</summary>
	private _Binding? _ActiveBinding = null;

	/// <summary>Typing delay.</summary>
	private int _Delay = 50;

	/// <summary>Minimum word length.</summary>
	private int _MinimumWordLength = 1;

	/// <summary>Description window.</summary>
	private _ListDescriptionWindow? _Description = null;

	/// <summary>Usage history.</summary>
	private AutoCompletionUsageHistory _UsageHistory = new();

	/// <summary>Images by key.</summary>
	private readonly Dictionary<string, Image> _Images = new();

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public AutoCompletionProvider()
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the binding for a control, creating it if necessary.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the binding.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	/// <exception cref="ObjectDisposedException">Thrown when the provider has been disposed.</exception>
	private _Binding _Bind(Control control)
	{
		Control t = _TextTarget._Validate(control);

		ObjectDisposedException.ThrowIf(_Disposed, this);
		if(!_Bindings.TryGetValue(t, out _Binding? rval))
		{
			rval = new _Binding(this, t);
			_Bindings.Add(t, rval);
		}

		return rval;
	}


	/// <summary>Gets the binding for a control if it exists.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the binding, or NULL if the control is not bound.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	private _Binding? _TryGetBinding(Control control)
	{
		return (_Bindings.TryGetValue(_TextTarget._Validate(control), out _Binding? rval) ? rval : null);
	}


	/// <summary>Removes the binding of a control.</summary>
	/// <param name="control">Control.</param>
	private void _Unbind(Control control)
	{
		if(_Bindings.Remove(control, out _Binding? binding)) { binding.Dispose(); }
	}


	/// <summary>Gets the popup window, creating it if necessary.</summary>
	/// <returns>Returns the popup window.</returns>
	private _ListPopup _GetPopup()
	{
		if((_Popup is null) || _Popup.IsDisposed)
		{
			_Popup = new _ListPopup() { _HoverSelect = false };
			_Popup._ItemClicked += _Popup_ItemClicked;
			_Popup._ItemActivated += _Popup_ItemActivated;
			_Popup._SelectionChanged += _Popup_SelectionChanged;
			_Popup._UserResized += _Popup_UserResized;
			_Popup._KeyPressed += _Popup_KeyPressed;
		}

		return _Popup;
	}


	/// <summary>Gets the colors of the popup window.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the colors and the theme; colors that are not set fall back to the colors of the theme of the control.</returns>
	private ((Color Back, Color Fore, Color SelectionBack, Color SelectionFore, Color Detail, Color Border, Color Highlight) Colors, Theme Theme) _GetPopupColors(Control control)
	{
		Theme theme = ThemeManager.GetTheme(control);

		return ((ListBackColor ?? theme[ThemeColor.FIELD_BACK],
				 ListForeColor ?? theme[ThemeColor.FIELD_TEXT],
				 SelectionBackColor ?? theme[ThemeColor.SELECTION_BACK],
				 SelectionForeColor ?? theme[ThemeColor.SELECTION_TEXT],
				 DetailForeColor ?? theme[ThemeColor.GRAY_TEXT],
				 BorderColor ?? theme[ThemeColor.POPUP_BORDER],
				 HighlightColor ?? theme[ThemeColor.LINK]), theme);
	}


	/// <summary>Gets the image of an item.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the image of the item, the image with its image key, or NULL.</returns>
	private Image? _GetImage(IListItem item)
	{
		if(item.Image is not null) { return item.Image; }
		return ((!string.IsNullOrEmpty(item.ImageKey) && _Images.TryGetValue(item.ImageKey, out Image? rval)) ? rval : null);
	}


	/// <summary>Gets the description window, creating it if necessary.</summary>
	/// <returns>Returns the description window.</returns>
	private _ListDescriptionWindow _GetDescriptionWindow()
	{
		if((_Description is null) || _Description.IsDisposed)
		{
			_Description = new _ListDescriptionWindow();
			_Description._KeyPressed += _Popup_KeyPressed;
		}
		return _Description;
	}


	/// <summary>Makes a binding the active binding, closing the session of the previously active binding.</summary>
	/// <param name="binding">Binding.</param>
	private void _Activate(_Binding binding)
	{
		if((_ActiveBinding is not null) && (_ActiveBinding != binding)) { _ActiveBinding.Close(AutoCompletionCloseReason.FOCUS_LOST); }
		_ActiveBinding = binding;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if the auto completion list is visible for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the list is visible for the control, otherwise returns <c>false</c>.</returns>
	/// <remarks>Used by <see cref="SignatureHelpProvider"/> to leave navigation keys to an open auto completion list.</remarks>
	internal bool _IsListVisible(Control control)
	{
		return ((_ActiveBinding is not null) && (_ActiveBinding.Control == control) && (_Popup is not null) && (!_Popup.IsDisposed) && _Popup.Visible);
	}


	/// <summary>Returns if a screen position is in one of the auto completion windows.</summary>
	/// <param name="location">Position in screen coordinates.</param>
	/// <returns>Returns <c>true</c> if the position is in the visible auto completion list or its description, otherwise returns
	///          <c>false</c>.</returns>
	/// <remarks>Used by <see cref="SignatureHelpProvider"/>, so clicks into the auto completion list do not close the signature help.</remarks>
	internal bool _ContainsPoint(PointF location)
	{
		if((_Popup is not null) && (!_Popup.IsDisposed) && _Popup.Visible && ((RectangleF) _Popup.Bounds).Contains(location)) { return true; }
		return ((_Description is not null) && (!_Description.IsDisposed) && _Description.Visible && ((RectangleF) _Description.Bounds).Contains(location));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="Starting"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnStarting(AutoCompletionStartingEventArgs e)
	{
		Starting?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Populating"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnPopulating(AutoCompletionPopulatingEventArgs e)
	{
		Populating?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Accepting"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAccepting(AutoCompletionAcceptingEventArgs e)
	{
		Accepting?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Accepted"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAccepted(AutoCompletionAcceptedEventArgs e)
	{
		Accepted?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="SelectionChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectionChanged(AutoCompletionSelectionChangedEventArgs e)
	{
		SelectionChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Closed"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnClosed(AutoCompletionClosedEventArgs e)
	{
		Closed?.Invoke(this, e);
	}


	/// <summary>Releases the resources of the provider.</summary>
	/// <param name="disposing">Determines if the method is called from <see cref="Dispose()"/>.</param>
	protected virtual void Dispose(bool disposing)
	{
		if((!disposing) || _Disposed) { return; }

		_Disposed = true;
		foreach(_Binding i in _Bindings.Values.ToArray()) { i.Dispose(); }
		_Bindings.Clear();
		_ActiveBinding = null;

		if(_Popup is not null)
		{
			_Popup._ItemClicked -= _Popup_ItemClicked;
			_Popup._ItemActivated -= _Popup_ItemActivated;
			_Popup._SelectionChanged -= _Popup_SelectionChanged;
			_Popup._UserResized -= _Popup_UserResized;
			_Popup._KeyPressed -= _Popup_KeyPressed;
			_Popup.Close();
			_Popup.Dispose();
			_Popup = null;
		}

		if(_Description is not null)
		{
			_Description._KeyPressed -= _Popup_KeyPressed;
			_Description.Close();
			_Description.Dispose();
			_Description = null;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an auto completion session is about to start.</summary>
	/// <remarks>The session can be cancelled.</remarks>
	public event EventHandler<AutoCompletionStartingEventArgs>? Starting;


	/// <summary>Occurs when the auto completion items have been retrieved from the source and before they are displayed.</summary>
	/// <remarks>Items can be added, removed or replaced.</remarks>
	public event EventHandler<AutoCompletionPopulatingEventArgs>? Populating;


	/// <summary>Occurs when an item is about to be accepted.</summary>
	/// <remarks>The inserted text can be modified and the insertion can be cancelled.</remarks>
	public event EventHandler<AutoCompletionAcceptingEventArgs>? Accepting;


	/// <summary>Occurs when an item has been accepted.</summary>
	public event EventHandler<AutoCompletionAcceptedEventArgs>? Accepted;


	/// <summary>Occurs when an auto completion session has ended.</summary>
	public event EventHandler<AutoCompletionClosedEventArgs>? Closed;


	/// <summary>Occurs when the selected item of the auto completion list has changed.</summary>
	public event EventHandler<AutoCompletionSelectionChangedEventArgs>? SelectionChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the images by key.</summary>
	/// <remarks>Items with an <see cref="IListItem.ImageKey"/> and no <see cref="IListItem.Image"/> show the image with this key. Images
	///          are resolved for the theme of the control (see <see cref="ThemeImages"/>).</remarks>
	public IDictionary<string, Image> Images
	{
		get { return _Images; }
	}


	/// <summary>Gets or sets the default auto completion source for all controls.</summary>
	/// <remarks>A source set for a control takes precedence over this source.</remarks>
	public IAutoCompletionSource? Source
	{
		get; set;
	}


	/// <summary>Gets or sets the default match mode.</summary>
	public ListMatchMode MatchMode
	{
		get; set;
	} = ListMatchMode.PREFIX;


	/// <summary>Gets or sets the default filter mode.</summary>
	public ListFilterMode FilterMode
	{
		get; set;
	} = ListFilterMode.FILTER;


	/// <summary>Gets or sets if matching is case-sensitive by default.</summary>
	public bool CaseSensitive
	{
		get; set;
	}


	/// <summary>Gets or sets the characters that are part of a word in addition to letters and digits.</summary>
	public string WordCharacters
	{
		get; set;
	} = "_";


	/// <summary>Gets or sets the characters that start auto completion when typed.</summary>
	public string TriggerCharacters
	{
		get; set;
	} = ".";


	/// <summary>Gets or sets the characters that accept the selected item when typed.</summary>
	/// <remarks>Commit characters only accept an item if the selection is unambiguous: the user has selected the item explicitly,
	///          the item matches the typed text exactly, or it is the only item that starts with the typed text.</remarks>
	public string CommitCharacters
	{
		get; set;
	} = string.Empty;


	/// <summary>Gets or sets if Space accepts the selected item.</summary>
	/// <remarks>Space follows the same rules as <see cref="CommitCharacters"/>.</remarks>
	public bool AcceptOnSpace
	{
		get; set;
	}


	/// <summary>Gets or sets if Tab accepts the selected item.</summary>
	public bool AcceptOnTab
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if Enter accepts the selected item.</summary>
	public bool AcceptOnEnter
	{
		get; set;
	} = true;


	/// <summary>Gets or sets the delay in milliseconds before items are requested when typing.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is negative.</exception>
	public int Delay
	{
		get { return _Delay; }
		set
		{
			if(value < 0) { throw new ArgumentOutOfRangeException(nameof(value), "Value cannot be negative."); }
			_Delay = value;
		}
	}


	/// <summary>Gets or sets the minimum number of word characters that have to be typed before auto completion starts automatically.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than 1.</exception>
	public int MinimumWordLength
	{
		get { return _MinimumWordLength; }
		set
		{
			if(value < 1) { throw new ArgumentOutOfRangeException(nameof(value), "Value must be at least 1."); }
			_MinimumWordLength = value;
		}
	}


	/// <summary>Gets or sets the default size of the auto completion window.</summary>
	/// <remarks>The size is used if <see cref="BoxAutoSize"/> is false. The height is the maximum height; the window shrinks to the
	///          number of items.</remarks>
	public Size BoxSize
	{
		get; set;
	} = new Size(300, 200);


	/// <summary>Gets or sets if the auto completion window adjusts its width to the items by default.</summary>
	/// <remarks>The width is limited by <see cref="MinimumBoxSize"/> and <see cref="MaximumBoxSize"/>. Within a session, the window only
	///          grows, so it does not jump while typing. If this property is false, <see cref="BoxSize"/> is used.</remarks>
	public bool BoxAutoSize
	{
		get; set;
	} = true;


	/// <summary>Gets or sets the minimum size of the auto completion window.</summary>
	/// <remarks>A height of 0 lets the window shrink to the number of items.</remarks>
	public Size MinimumBoxSize
	{
		get; set;
	} = new Size(160, 0);


	/// <summary>Gets or sets the maximum size of the auto completion window.</summary>
	public Size MaximumBoxSize
	{
		get; set;
	} = new Size(600, 320);


	/// <summary>Gets or sets if the auto completion window can be resized by the user by default.</summary>
	/// <remarks>A resizable window shows a footer with the item count and a size grip; it can also be resized at its right and bottom
	///          edges. The size chosen by the user is kept for the control until the application ends.</remarks>
	public bool BoxResizable
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the description of the selected item is shown next to the auto completion list.</summary>
	public bool ShowDescriptions
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if a single matching item is inserted directly when auto completion is started explicitly.</summary>
	/// <remarks>This only applies to the shortcut keys and <see cref="ShowCompletion"/>, never to typing.</remarks>
	public bool AcceptSingleMatch
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if frequently accepted items are ranked higher by default.</summary>
	/// <remarks>Usage only ranks items within the same match class: a frequently used fuzzy match never precedes a prefix match.</remarks>
	public bool UsageRanking
	{
		get; set;
	} = true;


	/// <summary>Gets or sets the usage history.</summary>
	/// <remarks>The history can be shared between providers and persisted with <see cref="AutoCompletionUsageHistory.Export"/> and
	///          <see cref="AutoCompletionUsageHistory.Import"/>. Usage is recorded per control ID: controls without an ID share one
	///          history.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the value is NULL.</exception>
	public AutoCompletionUsageHistory UsageHistory
	{
		get { return _UsageHistory; }
		set { _UsageHistory = (value ?? throw new ArgumentNullException(nameof(value))); }
	}


	/// <summary>Gets or sets the back color of the auto completion list.</summary>
	/// <remarks>If the color is NULL, the field background color of the theme of the control (<see cref="ThemeColor.FIELD_BACK"/>) is
	///          used.</remarks>
	public Color? ListBackColor
	{
		get; set;
	}


	/// <summary>Gets or sets the fore color of the auto completion list.</summary>
	/// <remarks>If the color is NULL, the field text color of the theme (<see cref="ThemeColor.FIELD_TEXT"/>) is used.</remarks>
	public Color? ListForeColor
	{
		get; set;
	}


	/// <summary>Gets or sets the back color of the selected item.</summary>
	/// <remarks>If the color is NULL, the selection color of the theme (<see cref="ThemeColor.SELECTION_BACK"/>) is used.</remarks>
	public Color? SelectionBackColor
	{
		get; set;
	}


	/// <summary>Gets or sets the fore color of the selected item.</summary>
	/// <remarks>If the color is NULL, the selection text color of the theme (<see cref="ThemeColor.SELECTION_TEXT"/>) is used.</remarks>
	public Color? SelectionForeColor
	{
		get; set;
	}


	/// <summary>Gets or sets the color of detail texts, the footer and the loading indicator.</summary>
	/// <remarks>If the color is NULL, the gray text color of the theme (<see cref="ThemeColor.GRAY_TEXT"/>) is used.</remarks>
	public Color? DetailForeColor
	{
		get; set;
	}


	/// <summary>Gets or sets how matched characters are highlighted.</summary>
	public ListHighlightStyle HighlightStyle
	{
		get; set;
	} = ListHighlightStyle.BOLD;


	/// <summary>Gets or sets the color of matched characters if <see cref="HighlightStyle"/> is <see cref="ListHighlightStyle.COLOR"/>.</summary>
	/// <remarks>If the color is NULL, the link color of the theme (<see cref="ThemeColor.LINK"/>) is used.</remarks>
	public Color? HighlightColor
	{
		get; set;
	}


	/// <summary>Gets or sets the border color of the auto completion windows.</summary>
	/// <remarks>If the color is NULL, the popup border color of the theme (<see cref="ThemeColor.POPUP_BORDER"/>) is used.</remarks>
	public Color? BorderColor
	{
		get; set;
	}


	/// <summary>Gets or sets the text displayed while items are loading.</summary>
	public string LoadingText
	{
		get; set;
	} = "Loading...";


	/// <summary>Gets the control with an active auto completion session.</summary>
	public Control? ActiveControl
	{
		get { return _ActiveBinding?.Control; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if auto completion is enabled for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if auto completion is enabled, otherwise returns <c>false</c>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool GetAutoCompletionEnabled(Control control)
	{
		return _TryGetBinding(control)?.Enabled ?? false;
	}


	/// <summary>Sets if auto completion is enabled for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetAutoCompletionEnabled(Control control, bool value)
	{
		_Bind(control).Enabled = value;
	}


	/// <summary>Gets if auto completion starts automatically when typing in a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if auto completion starts automatically, otherwise returns <c>false</c>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool GetAutoStart(Control control)
	{
		return _TryGetBinding(control)?.AutoStart ?? true;
	}


	/// <summary>Sets if auto completion starts automatically when typing in a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetAutoStart(Control control, bool value)
	{
		_Bind(control).AutoStart = value;
	}


	/// <summary>Gets the shortcut keys that start auto completion for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the shortcut keys.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual Keys GetShortcutKeys(Control control)
	{
		return _TryGetBinding(control)?.ShortcutKeys ?? (Keys.Control | Keys.Space);
	}


	/// <summary>Sets the shortcut keys that start auto completion for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. <see cref="Keys.None"/> disables the shortcut.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetShortcutKeys(Control control, Keys value)
	{
		_Bind(control).ShortcutKeys = value;
	}


	/// <summary>Gets the match mode for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the match mode, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual ListMatchMode? GetMatchMode(Control control)
	{
		return _TryGetBinding(control)?.MatchMode;
	}


	/// <summary>Sets the match mode for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetMatchMode(Control control, ListMatchMode? value)
	{
		_Bind(control).MatchMode = value;
	}


	/// <summary>Gets the filter mode for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the filter mode, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual ListFilterMode? GetFilterMode(Control control)
	{
		return _TryGetBinding(control)?.FilterMode;
	}


	/// <summary>Sets the filter mode for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetFilterMode(Control control, ListFilterMode? value)
	{
		_Bind(control).FilterMode = value;
	}


	/// <summary>Gets if matching is case-sensitive for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the case sensitivity, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool? GetCaseSensitive(Control control)
	{
		return _TryGetBinding(control)?.CaseSensitive;
	}


	/// <summary>Sets if matching is case-sensitive for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetCaseSensitive(Control control, bool? value)
	{
		_Bind(control).CaseSensitive = value;
	}


	/// <summary>Gets the word characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the word characters, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual string? GetWordCharacters(Control control)
	{
		return _TryGetBinding(control)?.WordCharacters;
	}


	/// <summary>Sets the word characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetWordCharacters(Control control, string? value)
	{
		_Bind(control).WordCharacters = value;
	}


	/// <summary>Gets the trigger characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the trigger characters, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual string? GetTriggerCharacters(Control control)
	{
		return _TryGetBinding(control)?.TriggerCharacters;
	}


	/// <summary>Sets the trigger characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetTriggerCharacters(Control control, string? value)
	{
		_Bind(control).TriggerCharacters = value;
	}


	/// <summary>Gets the commit characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the commit characters, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual string? GetCommitCharacters(Control control)
	{
		return _TryGetBinding(control)?.CommitCharacters;
	}


	/// <summary>Sets the commit characters for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetCommitCharacters(Control control, string? value)
	{
		_Bind(control).CommitCharacters = value;
	}


	/// <summary>Gets the auto completion window size for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the window size, or <see cref="Size.Empty"/> if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual Size GetBoxSize(Control control)
	{
		return _TryGetBinding(control)?.BoxSize ?? Size.Empty;
	}


	/// <summary>Sets the auto completion window size for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. <see cref="Size.Empty"/> uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetBoxSize(Control control, Size value)
	{
		_Bind(control).BoxSize = value;
	}


	/// <summary>Gets if the auto completion window adjusts its width to the items for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the setting, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool? GetBoxAutoSize(Control control)
	{
		return _TryGetBinding(control)?.BoxAutoSize;
	}


	/// <summary>Sets if the auto completion window adjusts its width to the items for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetBoxAutoSize(Control control, bool? value)
	{
		_Bind(control).BoxAutoSize = value;
	}


	/// <summary>Gets if the auto completion window can be resized by the user for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the setting, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool? GetBoxResizable(Control control)
	{
		return _TryGetBinding(control)?.BoxResizable;
	}


	/// <summary>Sets if the auto completion window can be resized by the user for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetBoxResizable(Control control, bool? value)
	{
		_Bind(control).BoxResizable = value;
	}


	/// <summary>Gets if frequently accepted items are ranked higher for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the setting, or NULL if the provider setting is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual bool? GetUsageRanking(Control control)
	{
		return _TryGetBinding(control)?.UsageRanking;
	}


	/// <summary>Sets if frequently accepted items are ranked higher for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider setting.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetUsageRanking(Control control, bool? value)
	{
		_Bind(control).UsageRanking = value;
	}


	/// <summary>Suspends the tracking of text and selection changes of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns an object that resumes tracking when it is disposed.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	/// <remarks>Use this method for programmatic changes that should not end an auto completion session, for example syntax
	///          highlighting or automatic formatting: <c>using(provider.SuspendTracking(textArea)) { ... }</c>. Calls can be nested.
	///          When tracking is resumed, the session continues if the caret is still in the completed word, otherwise it ends.
	///          Changes that only affect formatting (the text stays the same) are ignored automatically, even without suspending.</remarks>
	public virtual IDisposable SuspendTracking(Control control)
	{
		_Binding binding = _Bind(control);

		binding.SuspendTracking();
		return new _TrackingSuspension(binding);
	}


	/// <summary>Gets the auto completion source for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the source, or NULL if the provider source is used.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual IAutoCompletionSource? GetSource(Control control)
	{
		return _TryGetBinding(control)?.Source;
	}


	/// <summary>Sets the auto completion source for a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value. NULL uses the provider source.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	public virtual void SetSource(Control control, IAutoCompletionSource? value)
	{
		_Bind(control).Source = value;
	}


	/// <summary>Starts auto completion for a control.</summary>
	/// <param name="control">Control.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	/// <exception cref="InvalidOperationException">Thrown when auto completion is not enabled for the control.</exception>
	public virtual void ShowCompletion(Control control)
	{
		_Binding binding = _Bind(control);

		if(!binding.Enabled) { throw new InvalidOperationException("Auto completion is not enabled for this control."); }
		binding.Start(AutoCompletionTrigger.MANUAL);
	}


	/// <summary>Closes the active auto completion session.</summary>
	public virtual void CloseCompletion()
	{
		_ActiveBinding?.Close(AutoCompletionCloseReason.MANUAL);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ItemClicked event of the popup window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_ItemClicked(object? sender, EventArgs e)
	{
		_ActiveBinding?.MarkNavigated();
		_ActiveBinding?.Focus();
	}


	/// <summary>Handles the SelectionChanged event of the popup window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_SelectionChanged(object? sender, EventArgs e)
	{
		_ActiveBinding?.UpdateSelection();
	}


	/// <summary>Handles the UserResized event of the popup window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_UserResized(object? sender, EventArgs e)
	{
		_ActiveBinding?.StoreUserSize();
		_ActiveBinding?.Focus();
	}


	/// <summary>Handles the ItemActivated event of the popup window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Popup_ItemActivated(object? sender, EventArgs e)
	{
		_ActiveBinding?.AcceptSelected();
	}


	/// <summary>Handles the KeyPressed event of the popup and the description window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Some platforms give the keyboard focus to a popup window after a click; the keys are passed on to the control.</remarks>
	private void _Popup_KeyPressed(object? sender, KeyEventArgs e)
	{
		_ActiveBinding?.HandleForeignKey(e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}
}
