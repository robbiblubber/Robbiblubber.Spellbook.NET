namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class provides a base for self-drawn controls that take their colors from a color table.</summary>
/// <typeparam name="T">Type of the color table.</typeparam>
/// <remarks><para>The control is a <see cref="Drawable"/> that draws itself completely, so it looks the same on all Eto platforms. It
///          tracks the mouse, the focus and the space key and repaints itself when its colors, its theme or its state change.</para>
///          <para>Derived classes draw the control in <see cref="Drawable.OnPaint(PaintEventArgs)"/> and return their size in
///          <see cref="_Measure"/>, which the control uses as its minimum size.</para></remarks>
public abstract class ThemedControlBase<T>: Drawable, IThemedControl, _IDirectionAware, _IAccessibleControl where T: ControlColorTable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Font, NULL for the default font.</summary>
	private Font? _Font = null;

	/// <summary>Text.</summary>
	private string _Text = string.Empty;

	/// <summary>Interaction states.</summary>
	internal _PaintStates _States = _PaintStates.NONE;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="colors">Color table.</param>
	protected ThemedControlBase(T colors): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		Colors = colors;
		Colors.Changed += Colors_Changed;
		CanFocus = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets or clears an interaction state and repaints the control if it has changed.</summary>
	/// <param name="state">State.</param>
	/// <param name="value">Determines if the state is set.</param>
	internal void _SetState(_PaintStates state, bool value)
	{
		_PaintStates states = (value ? (_States | state) : (_States & ~state));
		if(states == _States) { return; }

		_States = states;
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Measures the content of the control.</summary>
	/// <returns>Returns the size that the control needs to show its content.</returns>
	protected abstract Size _Measure();


	/// <summary>Updates the minimum size after the content has changed.</summary>
	protected void _UpdateSize()
	{
		MinimumSize = _Measure();
		Invalidate();
	}


	/// <summary>Gets the back color behind the control.</summary>
	/// <returns>Returns the background color of the nearest parent that has a visible background color, otherwise the back color of
	///          the effective theme.</returns>
	/// <remarks>A control can be drawn once more after its form has been disposed, so disposed parents are left out.</remarks>
	protected Color _GetParentBack()
	{
		for(Control? i = Parent; i is not null; i = i.Parent)
		{
			if(!i.IsDisposed && (i.BackgroundColor.A > 0f)) { return i.BackgroundColor; }
		}
		return Colors.EffectiveTheme[ThemeColor.BACK];
	}


	/// <summary>Performs the action of the control, for example a click.</summary>
	/// <remarks>The method is called when the control is clicked with the primary mouse button or the space key is released.</remarks>
	protected virtual void _OnActivate()
	{}


	/// <summary>Called when the text direction of the control has changed (see <see cref="TextDirection"/>).</summary>
	/// <remarks>The default implementation updates the size of the control.</remarks>
	protected virtual void _OnTextDirectionChanged()
	{
		_UpdateSize();
	}


	/// <summary>Creates the element that describes the control to screen readers.</summary>
	/// <returns>Returns the element.</returns>
	/// <remarks>The default implementation describes a control without a specific role, named by its text, whose default action is
	///          <see cref="_OnActivate"/>.</remarks>
	private protected virtual _AccessibleElement _CreateAccessibleElement()
	{
		return new _AccessibleElement(this, _AccessibleRole.NONE, _ControlRenderer._StripMnemonic(Text)) { _Focused = HasFocus, _Enabled = Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height), _Invoke = _OnActivate };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color table.</summary>
	/// <remarks>The table consists of a theme and optional overrides of single colors; without a theme of its own, the colors are
	///          taken from the theme applied to the parent window or from the theme of the application.</remarks>
	public T Colors
	{
		get;
	}


	/// <summary>Gets or sets the font.</summary>
	/// <remarks>The default is the default font of the platform.</remarks>
	public Font Font
	{
		get { return (_Font ?? SystemFonts.Default()); }
		set
		{
			if(value == _Font) { return; }

			_Font = value;
			_UpdateSize();
		}
	}


	/// <summary>Gets or sets the text.</summary>
	/// <remarks>An ampersand marks a mnemonic character and is not shown; two ampersands show one.</remarks>
	public virtual string Text
	{
		get { return _Text; }
		set
		{
			value ??= string.Empty;
			if(value == _Text) { return; }

			_Text = value;
			_UpdateSize();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the color table.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void Colors_Changed(object? sender, EventArgs e)
	{
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		_UpdateSize();
	}


	/// <inheritdoc/>
	/// <remarks>Derived classes call the base implementation after painting; it reports changes of the accessible state.</remarks>
	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseEnter(MouseEventArgs e)
	{
		base.OnMouseEnter(e);
		_SetState(_PaintStates.HOT, true);
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_SetState(_PaintStates.HOT, false);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(!Enabled || (e.Buttons != MouseButtons.Primary)) { return; }

		Focus();
		_SetState(_PaintStates.PRESSED, true);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if(!_States.HasFlag(_PaintStates.PRESSED)) { return; }

		_SetState(_PaintStates.PRESSED, false);
		if(Enabled && new RectangleF(Size).Contains(e.Location)) { _OnActivate(); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(!Enabled || e.Handled || (e.KeyData != Keys.Space)) { return; }

		_SetState(_PaintStates.PRESSED, true);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnKeyUp(KeyEventArgs e)
	{
		base.OnKeyUp(e);
		if((e.KeyData != Keys.Space) || !_States.HasFlag(_PaintStates.PRESSED)) { return; }

		_SetState(_PaintStates.PRESSED, false);
		if(Enabled) { _OnActivate(); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		_SetState(_PaintStates.FOCUSED, true);
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		_SetState(_PaintStates.FOCUSED | _PaintStates.PRESSED, false);
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		if(!Enabled) { _States &= ~(_PaintStates.HOT | _PaintStates.PRESSED); }
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing) { Colors.Changed -= Colors_Changed; }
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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IDirectionAware                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	void _IDirectionAware._OnDirectionChanged(bool rightToLeft)
	{
		_OnTextDirectionChanged();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		return _CreateAccessibleElement();
	}
}
