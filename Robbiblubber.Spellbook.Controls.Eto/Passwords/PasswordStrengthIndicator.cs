namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.PasswordStrengthColors._Slot;



/// <summary>This control displays the strength of a password as a row of boxes and can evaluate the text of a source control.</summary>
/// <remarks><para>The indicator has six boxes, one for each strength from <see cref="PasswordStrength.VERY_WEAK"/> to
///          <see cref="PasswordStrength.VERY_STRONG"/>; the filled boxes take the color of the strength (a traffic light from red to
///          green by default). <see cref="PasswordStrength.NONE"/> fills no box.</para>
///          <para>If a <see cref="Source"/> is set, its text is rated whenever it changes: the built-in heuristic (<see cref="Rate"/>)
///          provides a strength, which handlers of the <see cref="Rating"/> event can replace.</para>
///          <para>When the <see cref="TextDirection"/> of the control is right to left, the boxes fill from the right and the text is
///          displayed to their left.</para></remarks>
public class PasswordStrengthIndicator: ThemedControlBase<PasswordStrengthColors>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of boxes.</summary>
	private const int _BOX_COUNT = 6;

	/// <summary>Default spacing between the boxes.</summary>
	private const int _DEFAULT_BOX_SPACING = 4;

	/// <summary>Default corner radius.</summary>
	private const int _DEFAULT_CORNER_RADIUS = 3;

	/// <summary>Spacing between the boxes and the text.</summary>
	private const int _TEXT_SPACING = 8;

	/// <summary>Default width of the box area.</summary>
	private const int _DEFAULT_WIDTH = 140;

	/// <summary>Default height.</summary>
	private const int _DEFAULT_HEIGHT = 16;

	/// <summary>Minimum height without text.</summary>
	private const int _MINIMUM_HEIGHT = 4;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Value.</summary>
	private PasswordStrength _Value = PasswordStrength.NONE;

	/// <summary>Spacing between the boxes.</summary>
	private int _BoxSpacing = _DEFAULT_BOX_SPACING;

	/// <summary>Determines if the boxes have rounded corners.</summary>
	private bool _UseRoundedCorners = true;

	/// <summary>Corner radius.</summary>
	private int _CornerRadius = _DEFAULT_CORNER_RADIUS;

	/// <summary>Determines if the strength is displayed as text.</summary>
	private bool _ShowText = false;

	/// <summary>Texts of the strengths, from <see cref="PasswordStrength.NONE"/> to <see cref="PasswordStrength.VERY_STRONG"/>.</summary>
	private readonly string[] _Texts = [string.Empty, "Very weak", "Weak", "Fair", "Good", "Strong", "Very strong"];

	/// <summary>Source control.</summary>
	private Control? _Source = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public PasswordStrengthIndicator(): base(new PasswordStrengthColors())
	{
		CanFocus = false;
		Size = new Size(_DEFAULT_WIDTH, _DEFAULT_HEIGHT);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a color of the color table.</summary>
	/// <param name="slot">Color slot.</param>
	/// <returns>Returns the color.</returns>
	private Color _Color(Slot slot)
	{
		return Colors._Get(slot);
	}


	/// <summary>Gets the text index of a strength.</summary>
	/// <param name="strength">Strength.</param>
	/// <returns>Returns the index in the text array.</returns>
	private static int _TextIndex(PasswordStrength strength)
	{
		return (Math.Clamp((int) strength, -1, 5) + 1);
	}


	/// <summary>Sets the text of a strength.</summary>
	/// <param name="strength">Strength.</param>
	/// <param name="value">Text.</param>
	private void _SetText(PasswordStrength strength, string? value)
	{
		_Texts[_TextIndex(strength)] = (value ?? string.Empty);
		_UpdateSize();
	}


	/// <summary>Gets the text of a source control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the text, NULL if there is no control.</returns>
	private static string? _GetSourceText(Control? control)
	{
		return control switch
		{
			TextControl text => text.Text,
			ThemedTextBox themed => themed.Text,
			_ => null
		};
	}


	/// <summary>Attaches the source control.</summary>
	/// <param name="control">Control.</param>
	private void _AttachSource(Control? control)
	{
		if(control is TextControl text) { text.TextChanged += _Source_TextChanged; }
		else if(control is ThemedTextBox themed) { themed.TextChanged += _Source_TextChanged; }
	}


	/// <summary>Detaches the source control.</summary>
	/// <param name="control">Control.</param>
	private void _DetachSource(Control? control)
	{
		if(control is TextControl text) { text.TextChanged -= _Source_TextChanged; }
		else if(control is ThemedTextBox themed) { themed.TextChanged -= _Source_TextChanged; }
	}


	/// <summary>Gets the width of the text column.</summary>
	/// <returns>Returns the width including the spacing, or 0 if no text is displayed.</returns>
	private float _GetTextWidth()
	{
		if(!_ShowText) { return 0f; }

		float rval = 0f;
		foreach(string i in _Texts)
		{
			if(i.Length > 0) { rval = Math.Max(rval, _ControlRenderer._MeasureText(Font, i).Width); }
		}

		return ((rval == 0f) ? 0f : (rval + _TEXT_SPACING));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="ValueChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnValueChanged(EventArgs e)
	{
		ValueChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="ValueEvaluated"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnValueEvaluated(EventArgs e)
	{
		ValueEvaluated?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Rating"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnRating(PasswordRatingEventArgs e)
	{
		Rating?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="ColorRequested"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnColorRequested(PasswordColorEventArgs e)
	{
		ColorRequested?.Invoke(this, e);
	}


	/// <summary>Gets the fill color of the filled boxes.</summary>
	/// <returns>Returns the color of the strength from the color table, possibly changed by <see cref="ColorRequested"/>.</returns>
	protected virtual Color _GetFillColor()
	{
		PasswordColorEventArgs e = new(_Value, Colors._GetFill(_Value));
		_OnColorRequested(e);

		return e.Color;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the bounds of the boxes (for tests).</summary>
	/// <param name="width">Width of the box area.</param>
	/// <param name="spacing">Spacing between the boxes.</param>
	/// <returns>Returns the left position and width of every box.</returns>
	/// <remarks>The remaining pixels are distributed over the boxes, so the last box ends at the right edge of the area.</remarks>
	internal static (int Left, int Width)[] _GetBoxes(int width, int spacing)
	{
		(int Left, int Width)[] rval = new (int, int)[_BOX_COUNT];

		for(int i = 0; i < _BOX_COUNT; i++)
		{
			int left = (int) Math.Round((double) i * (width + spacing) / _BOX_COUNT);
			int right = (int) Math.Round((double) (i + 1) * (width + spacing) / _BOX_COUNT) - spacing;

			rval[i] = (left, Math.Max(0, right - left));
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the <see cref="Value"/> has changed.</summary>
	public event EventHandler? ValueChanged;


	/// <summary>Occurs when the text of the source control has been evaluated, also if the value has not changed.</summary>
	public event EventHandler? ValueEvaluated;


	/// <summary>Occurs when a password is rated; event handlers can replace the strength determined by the built-in heuristic.</summary>
	public event EventHandler<PasswordRatingEventArgs>? Rating;


	/// <summary>Occurs when the fill color of the boxes is requested; event handlers can replace the color.</summary>
	public event EventHandler<PasswordColorEventArgs>? ColorRequested;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the password strength.</summary>
	/// <remarks>Values outside the range are limited to <see cref="PasswordStrength.NONE"/> and <see cref="PasswordStrength.VERY_STRONG"/>.</remarks>
	public PasswordStrength Value
	{
		get { return _Value; }
		set
		{
			value = (PasswordStrength) Math.Clamp((int) value, (int) PasswordStrength.NONE, (int) PasswordStrength.VERY_STRONG);
			if(value == _Value) { return; }

			_Value = value;
			Invalidate();

			_OnValueChanged(EventArgs.Empty);
		}
	}


	/// <summary>Gets or sets the spacing between the boxes.</summary>
	public int BoxSpacing
	{
		get { return _BoxSpacing; }
		set
		{
			value = Math.Max(0, value);
			if(value == _BoxSpacing) { return; }

			_BoxSpacing = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets if the boxes have rounded corners.</summary>
	public bool UseRoundedCorners
	{
		get { return _UseRoundedCorners; }
		set
		{
			if(value == _UseRoundedCorners) { return; }

			_UseRoundedCorners = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the corner radius.</summary>
	public int CornerRadius
	{
		get { return _CornerRadius; }
		set
		{
			value = Math.Max(0, value);
			if(value == _CornerRadius) { return; }

			_CornerRadius = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets if the strength is displayed as text next to the boxes.</summary>
	public bool ShowText
	{
		get { return _ShowText; }
		set
		{
			if(value == _ShowText) { return; }

			_ShowText = value;
			_UpdateSize();
		}
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.NONE"/>.</summary>
	public string NoneText
	{
		get { return _Texts[0]; }
		set { _SetText(PasswordStrength.NONE, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.VERY_WEAK"/>.</summary>
	public string VeryWeakText
	{
		get { return _Texts[1]; }
		set { _SetText(PasswordStrength.VERY_WEAK, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.WEAK"/>.</summary>
	public string WeakText
	{
		get { return _Texts[2]; }
		set { _SetText(PasswordStrength.WEAK, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.FAIR"/>.</summary>
	public string FairText
	{
		get { return _Texts[3]; }
		set { _SetText(PasswordStrength.FAIR, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.GOOD"/>.</summary>
	public string GoodText
	{
		get { return _Texts[4]; }
		set { _SetText(PasswordStrength.GOOD, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.STRONG"/>.</summary>
	public string StrongText
	{
		get { return _Texts[5]; }
		set { _SetText(PasswordStrength.STRONG, value); }
	}


	/// <summary>Gets or sets the text for <see cref="PasswordStrength.VERY_STRONG"/>.</summary>
	public string VeryStrongText
	{
		get { return _Texts[6]; }
		set { _SetText(PasswordStrength.VERY_STRONG, value); }
	}


	/// <summary>Gets the text of the current strength.</summary>
	public string StrengthText
	{
		get { return _Texts[_TextIndex(_Value)]; }
	}


	/// <summary>Gets or sets the source control whose text is rated automatically.</summary>
	/// <remarks>The source can be a <see cref="TextControl"/> like <see cref="TextBox"/> or <see cref="PasswordBox"/>, or a
	///          <see cref="ThemedTextBox"/>.</remarks>
	/// <exception cref="ArgumentException">Thrown when the control is of another type.</exception>
	public Control? Source
	{
		get { return _Source; }
		set
		{
			if(ReferenceEquals(_Source, value)) { return; }
			if((value is not null) && (value is not TextControl) && (value is not ThemedTextBox)) { throw new ArgumentException("The source must be a text control or a themed text box.", nameof(value)); }

			_DetachSource(_Source);
			_Source = value;
			_AttachSource(_Source);

			Evaluate(_GetSourceText(_Source));
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Rates a password with the built-in heuristic.</summary>
	/// <param name="password">Password.</param>
	/// <returns>Returns the estimated strength; <see cref="PasswordStrength.NONE"/> for an empty password.</returns>
	/// <remarks><para>The heuristic estimates the entropy of the password from its length and character classes. Repetitions,
	///          sequences, keyboard patterns, repeated blocks and years count only a quarter; common passwords (also with
	///          substitutions like <c>P@ssw0rd</c> or appended digits like <c>Sommer2024!</c>) are very weak.</para>
	///          <para>The heuristic is a guide for the user, not a security check. Use the <see cref="Rating"/> event to apply a password
	///          policy or another rating.</para></remarks>
	public static PasswordStrength Rate(string? password)
	{
		return _PasswordRater._Rate(password);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Rates a password and sets the <see cref="Value"/>.</summary>
	/// <param name="password">Password.</param>
	/// <remarks>The built-in heuristic (<see cref="Rate"/>) determines the strength; handlers of the <see cref="Rating"/> event can
	///          replace it. An empty password is <see cref="PasswordStrength.NONE"/> without raising <see cref="Rating"/>. Raises
	///          <see cref="ValueEvaluated"/>.</remarks>
	public void Evaluate(string? password)
	{
		PasswordStrength strength = Rate(password);

		if(!string.IsNullOrEmpty(password))
		{
			PasswordRatingEventArgs e = new(password, strength);
			_OnRating(e);
			strength = e.Strength;
		}

		Value = strength;
		_OnValueEvaluated(EventArgs.Empty);
	}


	/// <summary>Sets the fill color of all strengths.</summary>
	/// <param name="color">Color, NULL for the colors of the theme.</param>
	public void SetFillColors(Color? color)
	{
		Colors._SetAllFills(color);
	}


	/// <summary>Resets the color table.</summary>
	public void ResetColors()
	{
		Colors.Reset();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the TextChanged event of the source control.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Source_TextChanged(object? sender, EventArgs e)
	{
		Evaluate(_GetSourceText(_Source));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Size _Measure()
	{
		float text = _GetTextWidth();
		int height = (_ShowText ? ((int) Math.Ceiling(Font.LineHeight) + 2) : _MINIMUM_HEIGHT);

		return new Size((_BOX_COUNT * 2) + (int) Math.Ceiling(text), height);
	}


	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		string text = StrengthText;

		rval._Role = _AccessibleRole.LEVEL_BAR;
		rval._Name = null;
		rval._Value = ((text.Length > 0) ? text : _Value.ToString());
		rval._Focused = false;
		rval._Invoke = null;

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The control has no background of its own, so the parent shows between the boxes.</remarks>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		bool enabled = Enabled;
		bool rightToLeft = TextDirection.IsRightToLeft(this);
		float textWidth = _GetTextWidth();
		int boxArea = (int) Math.Floor(Width - textWidth);

		if((boxArea > _BOX_COUNT) && (Height > 1))
		{
			int filled = (int) _Value + 1;
			float radius = (_UseRoundedCorners ? _CornerRadius : 0f);
			Color empty = _Color(Slot.EMPTY_COLOR);
			Color fill = (enabled ? _GetFillColor() : _Color(Slot.DISABLED_FILL_COLOR));
			Color border = (enabled ? _Color(Slot.BORDER_COLOR) : _Color(Slot.DISABLED_BORDER_COLOR));
			(int Left, int Width)[] boxes = _GetBoxes(boxArea, _BoxSpacing);

			_Mirroring._Begin(g, Width, rightToLeft);
			_ControlRenderer._Smooth(g, () =>
			{
				for(int i = 0; i < _BOX_COUNT; i++)
				{
					RectangleF rect = new(boxes[i].Left + 0.5f, 0.5f, boxes[i].Width - 1f, Height - 1f);
					if((rect.Width <= 0f) || (rect.Height <= 0f)) { continue; }

					IGraphicsPath path = _ControlRenderer._RoundedRect(rect, radius);
					g.FillPath(((i < filled) ? fill : empty), path);
					g.DrawPath(border, path);
				}
			});

			if(textWidth > 0f)
			{
				string text = _ListPopup._Fit(StrengthText, Font, textWidth - _TEXT_SPACING);
				SizeF size = _ControlRenderer._MeasureText(Font, text);
				float y = (float) Math.Round((Height - size.Height) / 2f);

				if(text.Length > 0) { _Mirroring._DrawText(g, rightToLeft, Font, (enabled ? _Color(Slot.TEXT_COLOR) : _Color(Slot.DISABLED_TEXT_COLOR)), boxArea + _TEXT_SPACING, y, text); }
			}
			_Mirroring._End(g, rightToLeft);
		}

		base.OnPaint(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_DetachSource(_Source);
			_Source = null;
		}

		base.Dispose(disposing);
	}
}
