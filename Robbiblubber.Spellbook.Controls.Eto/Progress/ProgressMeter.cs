namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ProgressMeterColors._Slot;



/// <summary>This class implements a flat, self-drawn progress meter with customizable colors, optional text and a marquee style.</summary>
/// <remarks><para>Unlike <see cref="ProgressBar"/>, the meter is drawn with the colors of its color table
///          (<see cref="ThemedControlBase{T}.Colors"/>), which takes its colors from the theme of the application or its own theme, so
///          it looks the same on all platforms. Values outside the range are limited to <see cref="Minimum"/> and
///          <see cref="Maximum"/>.</para>
///          <para>A horizontal meter fills from the leading edge: from left to right, and from right to left when the
///          <see cref="TextDirection"/> of the control is right to left.</para></remarks>
public class ProgressMeter: ThemedControlBase<ProgressMeterColors>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Interval of the marquee animation in seconds.</summary>
	private const double _MARQUEE_INTERVAL = 0.03;

	/// <summary>Length of the marquee segment relative to the meter length.</summary>
	private const float _MARQUEE_LENGTH = 0.25f;

	/// <summary>Default duration of a marquee cycle in milliseconds.</summary>
	private const int _DEFAULT_MARQUEE_DURATION = 2000;

	/// <summary>Default length of the meter.</summary>
	private const int _DEFAULT_LENGTH = 100;

	/// <summary>Default thickness of the meter.</summary>
	private const int _DEFAULT_THICKNESS = 16;

	/// <summary>Minimum length and thickness of the meter.</summary>
	private const int _MINIMUM_SIZE = 2;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Minimum value.</summary>
	private int _Minimum = 0;

	/// <summary>Maximum value.</summary>
	private int _Maximum = 100;

	/// <summary>Current value.</summary>
	private int _Value = 0;

	/// <summary>Step for <see cref="PerformStep"/>.</summary>
	private int _Step = 10;

	/// <summary>Border type.</summary>
	private BorderType _Border = BorderType.Line;

	/// <summary>Orientation.</summary>
	private Orientation _Orientation = Orientation.Horizontal;

	/// <summary>Style.</summary>
	private ProgressMeterStyle _Style = ProgressMeterStyle.CONTINUOUS;

	/// <summary>Text style.</summary>
	private ProgressMeterTextStyle _TextStyle = ProgressMeterTextStyle.NONE;

	/// <summary>Duration of a marquee cycle in milliseconds.</summary>
	private int _MarqueeDuration = _DEFAULT_MARQUEE_DURATION;

	/// <summary>Position of the marquee segment, from 0 to 1.</summary>
	private float _MarqueePhase = 0f;

	/// <summary>Timer of the marquee animation, NULL if it has not been created yet.</summary>
	private UITimer? _MarqueeTimer = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ProgressMeter(): base(new ProgressMeterColors())
	{
		CanFocus = false;
		Size = new Size(_DEFAULT_LENGTH, _DEFAULT_THICKNESS);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the marquee animation should run.</summary>
	private bool _MarqueeActive
	{
		get { return ((_Style == ProgressMeterStyle.MARQUEE) && Enabled && Loaded && (!IsDisposed)); }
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


	/// <summary>Sets the value, limited to the range, and raises <see cref="ValueChanged"/> if it has changed.</summary>
	/// <param name="value">Value.</param>
	private void _SetValue(int value)
	{
		value = Math.Clamp(value, _Minimum, _Maximum);
		if(value == _Value) { return; }

		_Value = value;
		Invalidate();

		_OnValueChanged(EventArgs.Empty);
	}


	/// <summary>Starts or stops the marquee animation.</summary>
	private void _UpdateMarquee()
	{
		if(_MarqueeActive)
		{
			if(_MarqueeTimer is null)
			{
				_MarqueeTimer = new UITimer() { Interval = _MARQUEE_INTERVAL };
				_MarqueeTimer.Elapsed += _MarqueeTimer_Elapsed;
			}
			if(!_MarqueeTimer.Started) { _MarqueeTimer.Start(); }
		}
		else { _MarqueeTimer?.Stop(); }
	}


	/// <summary>Gets the area inside the border.</summary>
	/// <returns>Returns the area.</returns>
	private RectangleF _GetInnerBounds()
	{
		RectangleF rval = new(0f, 0f, Width, Height);

		if(_Border != BorderType.None) { rval.Inflate(-1f, -1f); }
		return rval;
	}


	/// <summary>Gets the bounds of the bar.</summary>
	/// <param name="inner">Area inside the border.</param>
	/// <returns>Returns the bounds, empty if no bar is displayed.</returns>
	private RectangleF _GetBarBounds(RectangleF inner)
	{
		bool vertical = (_Orientation == Orientation.Vertical);
		float length = (vertical ? inner.Height : inner.Width);
		float start, size;

		if(_Style == ProgressMeterStyle.MARQUEE)
		{
			float segment = Math.Max(1f, (float) Math.Floor(length * _MARQUEE_LENGTH));

			start = (float) Math.Floor(((length + segment) * _MarqueePhase) - segment);
			size = segment;

			if(start < 0f)
			{
				size += start;
				start = 0f;
			}
			size = Math.Min(size, length - start);
		}
		else
		{
			start = 0f;
			size = (float) Math.Round(length * Fraction);
		}

		if(size <= 0f) { return RectangleF.Empty; }

		if(vertical) { return new RectangleF(inner.Left, inner.Bottom - start - size, inner.Width, size); }

		RectangleF rval = new(inner.Left + start, inner.Top, size, inner.Height);
		return (TextDirection.IsRightToLeft(this) ? _Mirroring._Rectangle(rval, Width, true) : rval);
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


	/// <summary>Gets the displayed text.</summary>
	/// <returns>Returns the text for the <see cref="TextStyle"/>, or an empty string if no text is displayed.</returns>
	/// <remarks>Derived classes can override this method to display their own text.</remarks>
	protected virtual string _GetDisplayText()
	{
		if((_Style == ProgressMeterStyle.MARQUEE) && (_TextStyle != ProgressMeterTextStyle.TEXT)) { return string.Empty; }

		return _TextStyle switch
		{
			ProgressMeterTextStyle.PERCENT => Fraction.ToString("P0", CultureInfo.CurrentCulture),
			ProgressMeterTextStyle.VALUE => string.Format(CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", _Value, _Maximum),
			ProgressMeterTextStyle.TEXT => Text,
			_ => string.Empty
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the marquee timer is running.</summary>
	internal bool _MarqueeRunning
	{
		get { return (_MarqueeTimer?.Started ?? false); }
	}


	/// <summary>Gets the displayed text (for tests).</summary>
	internal string _DisplayText
	{
		get { return _GetDisplayText(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the value has changed.</summary>
	public event EventHandler? ValueChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the minimum value.</summary>
	/// <remarks>If the minimum is greater than the maximum, the maximum is raised to the minimum. The value is limited to the new range.</remarks>
	public int Minimum
	{
		get { return _Minimum; }
		set
		{
			if(value == _Minimum) { return; }

			_Minimum = value;
			if(_Maximum < value) { _Maximum = value; }

			Invalidate();
			_SetValue(_Value);
		}
	}


	/// <summary>Gets or sets the maximum value.</summary>
	/// <remarks>If the maximum is less than the minimum, the minimum is lowered to the maximum. The value is limited to the new range.</remarks>
	public int Maximum
	{
		get { return _Maximum; }
		set
		{
			if(value == _Maximum) { return; }

			_Maximum = value;
			if(_Minimum > value) { _Minimum = value; }

			Invalidate();
			_SetValue(_Value);
		}
	}


	/// <summary>Gets or sets the value.</summary>
	/// <remarks>Values outside the range are limited to <see cref="Minimum"/> and <see cref="Maximum"/>.</remarks>
	public int Value
	{
		get { return _Value; }
		set { _SetValue(value); }
	}


	/// <summary>Gets the progress as a fraction between 0 and 1.</summary>
	public double Fraction
	{
		get { return ((_Maximum > _Minimum) ? ((double) (_Value - _Minimum) / (_Maximum - _Minimum)) : 0d); }
	}


	/// <summary>Gets or sets the amount by which <see cref="PerformStep"/> increases the value.</summary>
	public int Step
	{
		get { return _Step; }
		set { _Step = value; }
	}


	/// <summary>Gets or sets the border type.</summary>
	/// <remarks>The default is <see cref="BorderType.Line"/>; <see cref="BorderType.Bezel"/> is drawn like <see cref="BorderType.Line"/>.</remarks>
	public BorderType Border
	{
		get { return _Border; }
		set
		{
			if(value == _Border) { return; }

			_Border = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the orientation.</summary>
	/// <remarks>A horizontal meter fills from the leading edge, a vertical meter from bottom to top. Changing the orientation swaps the
	///          width and the height of the meter.</remarks>
	public Orientation Orientation
	{
		get { return _Orientation; }
		set
		{
			if(value == _Orientation) { return; }

			_Orientation = value;
			Size = new Size(Size.Height, Size.Width);
			_UpdateSize();
		}
	}


	/// <summary>Gets or sets the style of the meter.</summary>
	/// <remarks>The property is not named <c>Style</c> like in WinForms, because <see cref="Eto.Widget.Style"/> names the Eto style of the control.</remarks>
	public ProgressMeterStyle MeterStyle
	{
		get { return _Style; }
		set
		{
			if(value == _Style) { return; }

			_Style = value;
			_MarqueePhase = 0f;
			_UpdateMarquee();
			Invalidate();
		}
	}


	/// <summary>Gets or sets the displayed text.</summary>
	/// <remarks>In marquee style, only <see cref="ProgressMeterTextStyle.TEXT"/> is displayed.</remarks>
	public ProgressMeterTextStyle TextStyle
	{
		get { return _TextStyle; }
		set
		{
			if(value == _TextStyle) { return; }

			_TextStyle = value;
			_UpdateSize();
		}
	}


	/// <summary>Gets or sets the duration of a marquee cycle in milliseconds.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than 100.</exception>
	public int MarqueeDuration
	{
		get { return _MarqueeDuration; }
		set
		{
			if(value < 100) { throw new ArgumentOutOfRangeException(nameof(value)); }
			_MarqueeDuration = value;
		}
	}


	/// <summary>Gets or sets the text, displayed with <see cref="ProgressMeterTextStyle.TEXT"/>.</summary>
	/// <remarks>Unlike other themed controls, the meter shows ampersands as they are.</remarks>
	public override string Text
	{
		get { return base.Text; }
		set { base.Text = value; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Increases the value by <see cref="Step"/>.</summary>
	public void PerformStep()
	{
		Increment(_Step);
	}


	/// <summary>Increases the value.</summary>
	/// <param name="amount">Amount, negative to decrease the value.</param>
	public void Increment(int amount)
	{
		_SetValue((int) Math.Clamp((long) _Value + amount, int.MinValue, int.MaxValue));
	}


	/// <summary>Resets the color table.</summary>
	public void ResetColors()
	{
		Colors.Reset();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Elapsed event of the marquee timer.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _MarqueeTimer_Elapsed(object? sender, EventArgs e)
	{
		if(!_MarqueeActive)
		{
			_MarqueeTimer?.Stop();
			return;
		}

		_MarqueePhase += (float) (_MARQUEE_INTERVAL * 1000d / _MarqueeDuration);
		if(_MarqueePhase > 1f) { _MarqueePhase -= 1f; }

		if(Visible) { Invalidate(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Size _Measure()
	{
		int thickness = ((_TextStyle == ProgressMeterTextStyle.NONE) ? _MINIMUM_SIZE : ((int) Math.Ceiling(Font.LineHeight) + 4));

		return ((_Orientation == Orientation.Vertical) ? new Size(thickness, _MINIMUM_SIZE) : new Size(_MINIMUM_SIZE, thickness));
	}


	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = _AccessibleRole.PROGRESS_BAR;
		rval._Name = ((_TextStyle == ProgressMeterTextStyle.TEXT) ? Text : null);
		rval._Value = ((_Style == ProgressMeterStyle.MARQUEE) ? string.Empty : Fraction.ToString("P0", CultureInfo.CurrentCulture));
		rval._Focused = false;
		rval._Invoke = null;

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		_UpdateMarquee();
	}


	/// <inheritdoc/>
	protected override void OnUnLoad(EventArgs e)
	{
		_MarqueeTimer?.Stop();
		base.OnUnLoad(e);
	}


	/// <inheritdoc/>
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		_UpdateMarquee();
	}


	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		bool enabled = Enabled;
		RectangleF inner = _GetInnerBounds();
		RectangleF bar = _GetBarBounds(inner);
		string text = _GetDisplayText();

		g.FillRectangle((enabled ? _Color(Slot.BACK_COLOR) : _Color(Slot.DISABLED_BACK_COLOR)), new RectangleF(0f, 0f, Width, Height));

		if(!bar.IsEmpty) { g.FillRectangle((enabled ? _Color(Slot.BAR_COLOR) : _Color(Slot.DISABLED_BAR_COLOR)), bar); }

		text = _ListPopup._Fit(text, Font, inner.Width - 4f);
		if(text.Length > 0)
		{
			SizeF size = _ControlRenderer._MeasureText(Font, text);
			float x = (float) Math.Round(inner.Left + ((inner.Width - size.Width) / 2f));
			float y = (float) Math.Round(inner.Top + ((inner.Height - size.Height) / 2f));

			g.DrawText(Font, (enabled ? _Color(Slot.TEXT_COLOR) : _Color(Slot.DISABLED_TEXT_COLOR)), x, y, text);

			if(enabled && (!bar.IsEmpty))
			{
				g.SaveTransform();
				g.SetClip(bar);
				g.DrawText(Font, _Color(Slot.BAR_TEXT_COLOR), x, y, text);
				g.ResetClip();
				g.RestoreTransform();
			}
		}

		if(_Border != BorderType.None) { g.DrawRectangle((enabled ? _Color(Slot.BORDER_COLOR) : _Color(Slot.DISABLED_BORDER_COLOR)), 0.5f, 0.5f, Width - 1f, Height - 1f); }

		base.OnPaint(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing && (_MarqueeTimer is not null))
		{
			_MarqueeTimer.Elapsed -= _MarqueeTimer_Elapsed;
			_MarqueeTimer.Dispose();
			_MarqueeTimer = null;
		}

		base.Dispose(disposing);
	}
}
