namespace Robbiblubber.Spellbook.Controls;

using Eto;
using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTextBoxColors._Slot;



/// <summary>This class implements a text box that uses the colors of a theme.</summary>
/// <remarks><para>The text box hosts a native Eto <see cref="Eto.Forms.TextBox"/> without border (<see cref="TextBox"/>), so editing,
///          selection, undo and the context menu stay native. It sets the back and text colors of the native text box from its color
///          table (<see cref="Colors"/>) and draws a rounded border around it in the border color of the theme: lighter while the mouse
///          is over it, in the focus color with an accent line while it has the focus. Read-only and disabled text boxes use the
///          read-only and disabled colors.</para>
///          <para>On WPF, the native text box is transparent and shows the field background that this control draws, because WPF draws
///          disabled text boxes with its own background otherwise.</para>
///          <para>The selection is drawn by the platform in its own selection colors.</para></remarks>
public class ThemedTextBox: Drawable, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal padding between border and text.</summary>
	private const int _PADDING_X = 7;

	/// <summary>Vertical padding between border and text.</summary>
	private const int _PADDING_Y = 4;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Interaction states.</summary>
	private _PaintStates _States = _PaintStates.NONE;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTextBox()
	{
		Colors = new ThemedTextBoxColors();
		Colors.Changed += Colors_Changed;

		TextBox = new TextBox() { ShowBorder = false };
		TextBox.GotFocus += TextBox_GotFocus;
		TextBox.LostFocus += TextBox_LostFocus;
		TextBox.MouseEnter += TextBox_MouseEnter;
		TextBox.MouseLeave += TextBox_MouseLeave;
		TextBox.TextChanged += TextBox_TextChanged;

		Padding = new Padding(_PADDING_X, _PADDING_Y);
		Content = TextBox;
		_ApplyColors();
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	public ThemedTextBox(string text): this()
	{
		TextBox.Text = text;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the colors of the native text box.</summary>
	private void _ApplyColors()
	{
		Color back = (Platform.Instance.IsWpf ? new Color(0f, 0f, 0f, 0f) : _GetFieldBack());
		Color fore = (!Enabled ? Colors._Get(Slot.DISABLED_FORE_COLOR) : (TextBox.ReadOnly ? Colors._Get(Slot.READ_ONLY_FORE_COLOR) : Colors._Get(Slot.FORE_COLOR)));

		if(TextBox.BackgroundColor != back) { TextBox.BackgroundColor = back; }
		if(TextBox.TextColor != fore) { TextBox.TextColor = fore; }
		Invalidate();
	}


	/// <summary>Gets the back color of the field.</summary>
	/// <returns>Returns the back color for the current state.</returns>
	private Color _GetFieldBack()
	{
		return (!Enabled ? Colors._Get(Slot.DISABLED_BACK_COLOR) : (TextBox.ReadOnly ? Colors._Get(Slot.READ_ONLY_BACK_COLOR) : Colors._Get(Slot.BACK_COLOR)));
	}


	/// <summary>Gets the back color behind the control.</summary>
	/// <returns>Returns the background color of the nearest parent that has a visible background color, otherwise the back color of
	///          the effective theme.</returns>
	/// <remarks>A control can be drawn once more after its form has been disposed, so disposed parents are left out.</remarks>
	private Color _GetParentBack()
	{
		for(Control? i = Parent; i is not null; i = i.Parent)
		{
			if(!i.IsDisposed && (i.BackgroundColor.A > 0f)) { return i.BackgroundColor; }
		}
		return Colors.EffectiveTheme[ThemeColor.BACK];
	}


	/// <summary>Sets or clears an interaction state and repaints the control if it has changed.</summary>
	/// <param name="state">State.</param>
	/// <param name="value">Determines if the state is set.</param>
	private void _SetState(_PaintStates state, bool value)
	{
		_PaintStates states = (value ? (_States | state) : (_States & ~state));
		if(states == _States) { return; }

		_States = states;
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the text has changed.</summary>
	public event EventHandler<EventArgs>? TextChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color table.</summary>
	public ThemedTextBoxColors Colors
	{
		get;
	}


	/// <summary>Gets the native text box.</summary>
	/// <remarks>Use the native text box for properties that this class does not expose, like the selection, the maximum length or
	///          the alignment. Its back and text colors are set by this control.</remarks>
	public TextBox TextBox
	{
		get;
	}


	/// <summary>Gets or sets the text.</summary>
	public string Text
	{
		get { return TextBox.Text; }
		set { TextBox.Text = value; }
	}


	/// <summary>Gets or sets the text that is shown while the text box is empty.</summary>
	public string PlaceholderText
	{
		get { return TextBox.PlaceholderText; }
		set { TextBox.PlaceholderText = value; }
	}


	/// <summary>Gets or sets if the text is read-only.</summary>
	public bool ReadOnly
	{
		get { return TextBox.ReadOnly; }
		set
		{
			TextBox.ReadOnly = value;
			_ApplyColors();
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
		_ApplyColors();
	}


	/// <summary>Handles the GotFocus event of the native text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void TextBox_GotFocus(object? sender, EventArgs e)
	{
		_SetState(_PaintStates.FOCUSED, true);
	}


	/// <summary>Handles the LostFocus event of the native text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void TextBox_LostFocus(object? sender, EventArgs e)
	{
		_SetState(_PaintStates.FOCUSED, false);
	}


	/// <summary>Handles the MouseEnter event of the native text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void TextBox_MouseEnter(object? sender, MouseEventArgs e)
	{
		_SetState(_PaintStates.HOT, true);
	}


	/// <summary>Handles the MouseLeave event of the native text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void TextBox_MouseLeave(object? sender, MouseEventArgs e)
	{
		_SetState(_PaintStates.HOT, false);
	}


	/// <summary>Handles the TextChanged event of the native text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void TextBox_TextChanged(object? sender, EventArgs e)
	{
		TextChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		_ControlRenderer._PaintFieldBorder(e.Graphics, Size, Colors, _GetFieldBack(), _GetParentBack(), Enabled, _States);
		base.OnPaint(e);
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
		TextBox.Focus();
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		_ApplyColors();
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
		get { return false; }
	}
}
