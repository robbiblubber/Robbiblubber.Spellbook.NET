namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTabControlColors._Slot;



/// <summary>This class implements a tab control that draws its tabs with the colors of a theme.</summary>
/// <remarks><para>The tab control shows its <see cref="Pages"/> like a <see cref="TabControl"/> and draws its tabs flat in the colors
///          of its color table (<see cref="Colors"/>), which takes its colors from the theme of the application, the theme applied to
///          its window or its own theme: the selected tab is joined to the page area and has a line in the accent color, the tab under
///          the mouse is highlighted. With <see cref="ThemedTabAppearance.BUTTONS"/> the tabs are drawn like buttons, the selected one
///          in the accent color. Because the control draws itself, it looks the same on all platforms.</para>
///          <para>When the tabs do not fit, the control shows as many tabs as fit, always including the selected one, and a button
///          that lists all tabs. The tabs are selected with the mouse, with the arrow keys, Home and End when the tabs have the focus,
///          and with Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+Page Down and Ctrl+Page Up anywhere in the control.</para>
///          <para>When the <see cref="TextDirection"/> of the control is right to left, the tabs are laid out from the right.</para></remarks>
public class ThemedTabControl: Panel, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tab strip.</summary>
	private readonly _ThemedTabStrip _Strip;

	/// <summary>Page area.</summary>
	private readonly Drawable _Host;

	/// <summary>Font, NULL for the default font.</summary>
	private Font? _Font = null;

	/// <summary>Index of the selected page, -1 for none.</summary>
	private int _SelectedIndex = -1;

	/// <summary>Alignment of the tabs.</summary>
	private ThemedTabAlignment _Alignment = ThemedTabAlignment.TOP;

	/// <summary>Appearance of the tabs.</summary>
	private ThemedTabAppearance _Appearance = ThemedTabAppearance.TABS;

	/// <summary>Action that removes the key hook, NULL if there is none.</summary>
	private Action? _UnhookKeys = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTabControl()
	{
		Colors = new ThemedTabControlColors();
		Colors.Changed += Colors_Changed;
		Pages = new ThemedTabPageCollection(this);

		_Strip = new _ThemedTabStrip(this);
		_Host = new Drawable() { Padding = new Padding(1) };
		_Host.Paint += _Host_Paint;

		_UpdateLayout();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Builds the layout of the strip and the page area.</summary>
	private void _UpdateLayout()
	{
		TableLayout layout = new();

		if(_Alignment == ThemedTabAlignment.BOTTOM)
		{
			layout.Rows.Add(new TableRow(_Host) { ScaleHeight = true });
			layout.Rows.Add(new TableRow(_Strip));
		}
		else
		{
			layout.Rows.Add(new TableRow(_Strip));
			layout.Rows.Add(new TableRow(_Host) { ScaleHeight = true });
		}

		if(Content is TableLayout old) { old.Rows.Clear(); }
		Content = layout;

		_UpdateHost();
	}


	/// <summary>Updates the padding of the page area.</summary>
	private void _UpdateHost()
	{
		_Host.Padding = ((_Appearance == ThemedTabAppearance.TABS) ? new Padding(1, ((_Alignment == ThemedTabAlignment.TOP) ? 0 : 1), 1, ((_Alignment == ThemedTabAlignment.BOTTOM) ? 0 : 1)) : new Padding(0));
		_Host.Invalidate();
	}


	/// <summary>Handles the keys that switch pages.</summary>
	/// <param name="keys">Keys.</param>
	/// <returns>Returns <c>true</c> if the keys have been handled, otherwise returns <c>false</c>.</returns>
	/// <remarks>The keys are left to a tab control inside the selected page if it has the focus.</remarks>
	private bool _HandleKeys(Keys keys)
	{
		if(!Enabled || (Pages.Count == 0)) { return false; }

		int offset = keys switch
		{
			(Keys.Control | Keys.Tab) or (Keys.Control | Keys.PageDown) => 1,
			(Keys.Control | Keys.Shift | Keys.Tab) or (Keys.Control | Keys.PageUp) => -1,
			_ => 0
		};
		if(offset == 0) { return false; }

		if((SelectedPage is ThemedTabPage page) && page.Children.OfType<ThemedTabControl>().Any(m => _PlatformServices._Current._IsFocusWithin(m))) { return false; }

		_Strip._SelectNext(offset, true);
		return true;
	}


	/// <summary>Removes the key hook.</summary>
	private void _Unhook()
	{
		_UnhookKeys?.Invoke();
		_UnhookKeys = null;
	}


	/// <summary>Shows the selected page in the page area.</summary>
	private void _ShowSelected()
	{
		ThemedTabPage? page = SelectedPage;
		if(ReferenceEquals(_Host.Content, page)) { return; }

		_Host.Content = page;
		if(page is not null) { ThemeManager._Adopt(page); }
	}


	/// <summary>Sets the selected index and raises <see cref="SelectedIndexChanged"/> if the selected page has changed.</summary>
	/// <param name="index">Index, -1 for none.</param>
	/// <param name="force">Determines if the event is raised even if the index has not changed.</param>
	private void _Select(int index, bool force)
	{
		if((index == _SelectedIndex) && !force)
		{
			_ShowSelected();
			return;
		}

		bool focused = ((_Host.Content is ThemedTabPage old) && _PlatformServices._Current._IsFocusWithin(old));

		_SelectedIndex = index;
		_ShowSelected();
		if(focused) { _Strip.Focus(); }
		_Strip.Invalidate();

		_OnSelectedIndexChanged(EventArgs.Empty);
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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the back color behind the tabs.</summary>
	/// <returns>Returns the background color of the nearest parent that has a visible background color, otherwise the back color of
	///          the effective theme.</returns>
	/// <remarks>A control can be drawn once more after its form has been disposed, so disposed parents are left out.</remarks>
	internal Color _GetParentBack()
	{
		for(Control? i = Parent; i is not null; i = i.Parent)
		{
			if(!i.IsDisposed && (i.BackgroundColor.A > 0f)) { return i.BackgroundColor; }
		}
		return Colors.EffectiveTheme[ThemeColor.BACK];
	}


	/// <summary>Called when the text or the image of a page has changed.</summary>
	internal void _OnPageChanged()
	{
		_Strip._UpdateSize();
	}


	/// <summary>Called when a page has been inserted.</summary>
	/// <param name="index">Index.</param>
	internal void _OnPageInserted(int index)
	{
		_Strip._UpdateSize();

		if(_SelectedIndex < 0)
		{
			_Select(0, true);
		}
		else if(index <= _SelectedIndex) { _SelectedIndex++; }
	}


	/// <summary>Called when a page has been replaced.</summary>
	/// <param name="index">Index.</param>
	/// <param name="old">Replaced page.</param>
	internal void _OnPageReplaced(int index, ThemedTabPage old)
	{
		_Strip._UpdateSize();
		if(index == _SelectedIndex) { _Select(index, true); }
	}


	/// <summary>Called when a page has been removed.</summary>
	/// <param name="index">Index.</param>
	/// <param name="old">Removed page.</param>
	internal void _OnPageRemoved(int index, ThemedTabPage old)
	{
		_Strip._UpdateSize();

		if(index < _SelectedIndex)
		{
			_SelectedIndex--;
		}
		else if(index == _SelectedIndex) { _Select(Math.Min(index, Pages.Count - 1), true); }
	}


	/// <summary>Called when all pages have been removed.</summary>
	internal void _OnPagesCleared()
	{
		_Strip._UpdateSize();
		_Select(-1, (_SelectedIndex >= 0));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selected page has changed.</summary>
	public event EventHandler<EventArgs>? SelectedIndexChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color table.</summary>
	/// <remarks>The table consists of a theme and optional overrides of single colors; without a theme of its own, the colors are
	///          taken from the theme applied to the parent window or from the theme of the application.</remarks>
	public ThemedTabControlColors Colors
	{
		get;
	}


	/// <summary>Gets the pages.</summary>
	public ThemedTabPageCollection Pages
	{
		get;
	}


	/// <summary>Gets or sets the index of the selected page.</summary>
	/// <remarks>The index is -1 if the control has no pages.</remarks>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the index is not the index of a page.</exception>
	public int SelectedIndex
	{
		get { return _SelectedIndex; }
		set
		{
			if((value < 0) || (value >= Pages.Count))
			{
				if((value == -1) && (Pages.Count == 0)) { return; }
				throw new ArgumentOutOfRangeException(nameof(value));
			}

			_Select(value, false);
		}
	}


	/// <summary>Gets or sets the selected page.</summary>
	/// <exception cref="ArgumentException">Thrown when the page is not a page of this control.</exception>
	public ThemedTabPage? SelectedPage
	{
		get { return (((_SelectedIndex >= 0) && (_SelectedIndex < Pages.Count)) ? Pages[_SelectedIndex] : null); }
		set
		{
			if(value is null) { return; }

			int index = Pages.IndexOf(value);
			if(index < 0) { throw new ArgumentException("The page is not a page of this tab control.", nameof(value)); }

			SelectedIndex = index;
		}
	}


	/// <summary>Gets or sets where the tabs are shown.</summary>
	public ThemedTabAlignment Alignment
	{
		get { return _Alignment; }
		set
		{
			if(value == _Alignment) { return; }

			_Alignment = value;
			_UpdateLayout();
		}
	}


	/// <summary>Gets or sets how the tabs are drawn.</summary>
	public ThemedTabAppearance Appearance
	{
		get { return _Appearance; }
		set
		{
			if(value == _Appearance) { return; }

			_Appearance = value;
			_UpdateHost();
			_Strip._UpdateSize();
		}
	}


	/// <summary>Gets or sets the font of the tabs.</summary>
	/// <remarks>The default is the default font of the platform. The font does not apply to the pages.</remarks>
	public Font Font
	{
		get { return (_Font ?? SystemFonts.Default()); }
		set
		{
			if(value == _Font) { return; }

			_Font = value;
			_Strip._UpdateSize();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Moves the focus to the tabs.</summary>
	public new void Focus()
	{
		_Strip.Focus();
	}


	/// <summary>Resets the color table.</summary>
	public void ResetColors()
	{
		Colors.Reset();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the color table.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void Colors_Changed(object? sender, EventArgs e)
	{
		_Strip.Invalidate();
		_Host.Invalidate();
	}


	/// <summary>Handles the Paint event of the page area.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The page area is filled with the page color and framed, unless the tabs are drawn as buttons.</remarks>
	private void _Host_Paint(object? sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		float w = _Host.Width, h = _Host.Height;

		g.Clear(Colors._Get(Slot.PAGE_BACK_COLOR));
		if(_Appearance != ThemedTabAppearance.TABS) { return; }

		Color border = Colors._Get(Enabled ? Slot.BORDER_COLOR : Slot.DISABLED_BORDER_COLOR);
		g.FillRectangle(border, 0f, 0f, 1f, h);
		g.FillRectangle(border, w - 1f, 0f, 1f, h);
		if(_Alignment == ThemedTabAlignment.TOP)
		{
			g.FillRectangle(border, 0f, h - 1f, w, 1f);
		}
		else { g.FillRectangle(border, 0f, 0f, w, 1f); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>Ctrl+Tab and Ctrl+Page Down select the next page, Ctrl+Shift+Tab and Ctrl+Page Up the previous one, wherever the focus
	///          is in the control. The keys of an inner tab control are handled by the inner control.</remarks>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(!e.Handled && _HandleKeys(e.KeyData)) { e.Handled = true; }
	}


	/// <inheritdoc/>
	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);

		_Unhook();
		_UnhookKeys = _PlatformServices._Current._HookPreviewKeys(this, _HandleKeys);
	}


	/// <inheritdoc/>
	protected override void OnUnLoad(EventArgs e)
	{
		_Unhook();
		base.OnUnLoad(e);
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		_Strip.Invalidate();
		_Host.Invalidate();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			Colors.Changed -= Colors_Changed;
			_Unhook();

			foreach(ThemedTabPage i in Pages)
			{
				if(!ReferenceEquals(_Host.Content, i)) { i.Dispose(); }
			}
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
		get { return true; }
	}
}
