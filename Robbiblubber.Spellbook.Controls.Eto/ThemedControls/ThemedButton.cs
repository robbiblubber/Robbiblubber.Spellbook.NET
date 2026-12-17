namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements a button that draws itself with the colors of a theme.</summary>
/// <remarks><para>The button is drawn flat with rounded corners in the colors of its color table (<see cref="ThemedControlBase{T}.Colors"/>),
///          which takes its colors from the theme of the application, the theme applied to its window or its own theme. The default
///          button of a window has a border in the accent color.</para>
///          <para>Eto only accepts its own <see cref="Button"/> as <see cref="Dialog.DefaultButton"/> and
///          <see cref="Dialog.AbortButton"/>. Set <see cref="IsDefault"/> or <see cref="IsCancel"/> instead: the button then handles
///          the enter or escape key of its window.</para></remarks>
public class ThemedButton: ThemedControlBase<ThemedButtonColors>, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Image, NULL for none.</summary>
	private Image? _Image = null;

	/// <summary>Determines if the button is the default button of its window.</summary>
	private bool _IsDefault = false;

	/// <summary>Determines if the button is the cancel button of its window.</summary>
	private bool _IsCancel = false;

	/// <summary>Window whose keys the button handles, NULL if no handler is installed.</summary>
	private Window? _KeyWindow = null;

	/// <summary>Action that removes the hook for the enter key of text fields, NULL if none is installed.</summary>
	private Action? _UnhookDefaultKey = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedButton(): base(new ThemedButtonColors())
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	/// <param name="click">Click event handler, NULL for none.</param>
	public ThemedButton(string text, EventHandler<EventArgs>? click = null): this()
	{
		Text = text;
		if(click is not null) { Click += click; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Installs or removes the key handler on the window.</summary>
	private void _HookWindow()
	{
		Window? window = ((IsDefault || IsCancel) ? ParentWindow : null);

		if(window != _KeyWindow)
		{
			if(_KeyWindow is not null) { _KeyWindow.KeyDown -= _KeyWindow_KeyDown; }
			_KeyWindow = window;
			if(_KeyWindow is not null) { _KeyWindow.KeyDown += _KeyWindow_KeyDown; }
		}

		_UnhookDefaultKey?.Invoke();
		_UnhookDefaultKey = null;
		if(IsDefault && (_KeyWindow is not null)) { _UnhookDefaultKey = _PlatformServices._Current._HookDefaultKey(_KeyWindow, _PressDefault); }
	}


	/// <summary>Clicks the button for the enter key of a text field.</summary>
	/// <returns>Returns <c>true</c> if the button has been clicked.</returns>
	private bool _PressDefault()
	{
		if(!Enabled || !Visible) { return false; }

		PerformClick();
		return true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="Click"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnClick(EventArgs e)
	{
		Click?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the button is clicked.</summary>
	public event EventHandler<EventArgs>? Click;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the image that is shown before the text.</summary>
	public Image? Image
	{
		get { return _Image; }
		set
		{
			if(value == _Image) { return; }

			_Image = value;
			_UpdateSize();
		}
	}


	/// <summary>Gets or sets if the button is the default button of its window.</summary>
	/// <remarks>The default button has a border in the accent color and is clicked when the enter key is pressed in its window and no
	///          other control handles it.</remarks>
	public bool IsDefault
	{
		get { return _IsDefault; }
		set
		{
			if(value == _IsDefault) { return; }

			_IsDefault = value;
			_SetState(_PaintStates.DEFAULT, value);
			_HookWindow();
		}
	}


	/// <summary>Gets or sets if the button is the cancel button of its window.</summary>
	/// <remarks>The cancel button is clicked when the escape key is pressed in its window and no other control handles it.</remarks>
	public bool IsCancel
	{
		get { return _IsCancel; }
		set
		{
			if(value == _IsCancel) { return; }

			_IsCancel = value;
			_HookWindow();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Clicks the button.</summary>
	/// <remarks>Nothing happens if the button is disabled or invisible.</remarks>
	public void PerformClick()
	{
		if(Enabled && Visible) { OnClick(EventArgs.Empty); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the KeyDown event of the window.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _KeyWindow_KeyDown(object? sender, KeyEventArgs e)
	{
		if(e.Handled || !Enabled || !Visible) { return; }

		if((IsDefault && (e.KeyData == Keys.Enter)) || (IsCancel && (e.KeyData == Keys.Escape)))
		{
			e.Handled = true;
			PerformClick();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = _AccessibleRole.BUTTON;

		return rval;
	}



	/// <inheritdoc/>
	protected override Size _Measure()
	{
		string text = _ControlRenderer._StripMnemonic(Text);
		SizeF textSize = _ControlRenderer._MeasureText(Font, text);
		float imageWidth = ((Image is null) ? 0f : (Image.Width + ((text.Length == 0) ? 0f : _ControlRenderer._IMAGE_GAP)));
		float height = Math.Max(textSize.Height, (Image?.Height ?? 0));

		return new Size((int) Math.Ceiling(Math.Max(75f, imageWidth + textSize.Width + (2f * _ControlRenderer._BUTTON_PADDING_X))),
						(int) Math.Ceiling(height + (2f * _ControlRenderer._BUTTON_PADDING_Y)));
	}


	/// <inheritdoc/>
	protected override void _OnActivate()
	{
		OnClick(EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		_ControlRenderer._PaintButton(e.Graphics, Size, Font, _ControlRenderer._StripMnemonic(Text), ((Image is null) ? null : ThemeImages.Resolve(Image, Colors.EffectiveTheme, this)), Colors, _GetParentBack(), Enabled, _States, TextDirection.IsRightToLeft(this));
		base.OnPaint(e);
	}


	/// <inheritdoc/>
	/// <remarks>Enter clicks the focused button, like in Windows; some platforms do not pass Enter on to the window when a control
	///          has the focus, so the default button would not get it.</remarks>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || (!Enabled) || (e.KeyData != Keys.Enter)) { return; }

		e.Handled = true;
		PerformClick();
	}


	/// <inheritdoc/>
	protected override void OnLoadComplete(EventArgs e)
	{
		base.OnLoadComplete(e);
		_HookWindow();
	}


	/// <inheritdoc/>
	protected override void OnUnLoad(EventArgs e)
	{
		base.OnUnLoad(e);
		if(_KeyWindow is not null) { _KeyWindow.KeyDown -= _KeyWindow_KeyDown; }
		_KeyWindow = null;
		_UnhookDefaultKey?.Invoke();
		_UnhookDefaultKey = null;
	}
}
