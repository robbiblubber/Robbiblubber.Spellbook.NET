namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the saturation and value area of <see cref="ThemedColorDialog"/>.</summary>
/// <remarks>The area shows the colors of one hue: the saturation grows from left to right, the value from bottom to top. The user picks
///          a color with the mouse or with the arrow keys (Shift for steps of ten percent).</remarks>
internal sealed class _ColorSpectrum: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Radius of the marker.</summary>
	private const float _MARKER = 5f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Accessible name.</summary>
	private readonly string _Name;

	/// <summary>Hue in degrees.</summary>
	private double _Hue = 0d;

	/// <summary>Saturation, 0 to 1.</summary>
	private double _Saturation = 1d;

	/// <summary>Value, 0 to 1.</summary>
	private double _Value = 1d;

	/// <summary>Determines if the left mouse button has been pressed on the control.</summary>
	private bool _Dragging = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="name">Accessible name.</param>
	public _ColorSpectrum(string name): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		CanFocus = true;
		_Name = name;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user has changed the saturation or the value.</summary>
	public event EventHandler? ValueChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets saturation and value as the user has chosen them.</summary>
	/// <param name="saturation">Saturation.</param>
	/// <param name="value">Value.</param>
	private void _SetByUser(double saturation, double value)
	{
		saturation = Math.Clamp(saturation, 0d, 1d);
		value = Math.Clamp(value, 0d, 1d);
		if((saturation == _Saturation) && (value == _Value)) { return; }

		_Saturation = saturation;
		_Value = value;
		Invalidate();
		ValueChanged?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Sets saturation and value from a point.</summary>
	/// <param name="point">Point in client coordinates.</param>
	private void _SetFromPoint(PointF point)
	{
		RectangleF area = _Area;
		if((area.Width <= 1f) || (area.Height <= 1f)) { return; }

		_SetByUser((point.X - area.Left) / (double) (area.Width - 1f), 1d - ((point.Y - area.Top) / (double) (area.Height - 1f)));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area that shows the colors.</summary>
	private RectangleF _Area
	{
		get { return new RectangleF(1f, 1f, Width - 2f, Height - 2f); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the hue in degrees.</summary>
	public double Hue
	{
		get { return _Hue; }
		set
		{
			if(_Hue == value) { return; }

			_Hue = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the saturation, 0 to 1.</summary>
	public double Saturation
	{
		get { return _Saturation; }
		set
		{
			value = Math.Clamp(value, 0d, 1d);
			if(_Saturation == value) { return; }

			_Saturation = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the value, 0 to 1.</summary>
	public double Value
	{
		get { return _Value; }
		set
		{
			value = Math.Clamp(value, 0d, 1d);
			if(_Value == value) { return; }

			_Value = value;
			Invalidate();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Theme theme = ThemeManager.GetTheme(this);
		Graphics g = e.Graphics;
		RectangleF area = _Area;

		g.Clear(theme[ThemeColor.BACK]);
		if((area.Width > 0f) && (area.Height > 0f))
		{
			Color hue = new _HsvColor(_Hue, 1d, 1d).ToColor();
			using(LinearGradientBrush brush = new(Colors.White, hue, new PointF(area.Left, area.Top), new PointF(area.Right, area.Top)))
			{
				g.FillRectangle(brush, area);
			}
			using(LinearGradientBrush brush = new(new Color(Colors.Black, 0f), Colors.Black, new PointF(area.Left, area.Top), new PointF(area.Left, area.Bottom)))
			{
				g.FillRectangle(brush, area);
			}

			float x = (area.Left + (float) Math.Round(_Saturation * (area.Width - 1f)) + 0.5f);
			float y = (area.Top + (float) Math.Round((1d - _Value) * (area.Height - 1f)) + 0.5f);
			RectangleF marker = new(x - _MARKER, y - _MARKER, 2f * _MARKER, 2f * _MARKER);

			g.SetClip(area);
			bool antiAlias = g.AntiAlias;
			g.AntiAlias = true;
			using(Pen pen = new(Colors.Black, 3f)) { g.DrawEllipse(pen, marker); }
			using(Pen pen = new(Colors.White, 1f)) { g.DrawEllipse(pen, marker); }
			g.AntiAlias = antiAlias;
			g.ResetClip();
		}

		g.DrawRectangle(theme[HasFocus ? ThemeColor.FIELD_BORDER_FOCUSED : ThemeColor.FIELD_BORDER], 0.5f, 0.5f, Width - 1f, Height - 1f);

		base.OnPaint(e);
		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(e.Buttons != MouseButtons.Primary) { return; }

		Focus();
		_Dragging = true;
		_SetFromPoint(e.Location);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if(_Dragging) { _SetFromPoint(e.Location); }
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		_Dragging = false;
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || e.Control || e.Alt) { return; }

		double step = (e.Shift ? 0.1d : 0.01d);
		switch(e.Key)
		{
			case Keys.Left: _SetByUser(_Saturation - step, _Value); break;
			case Keys.Right: _SetByUser(_Saturation + step, _Value); break;
			case Keys.Up: _SetByUser(_Saturation, _Value + step); break;
			case Keys.Down: _SetByUser(_Saturation, _Value - step); break;
			default: return;
		}
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		_Dragging = false;
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The area is exposed as a slider; its value names saturation and value in percent.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		string saturation = _ControlRenderer._StripMnemonic(ThemedColorDialogTexts.Saturation).TrimEnd(':', ' ');
		string value = _ControlRenderer._StripMnemonic(ThemedColorDialogTexts.Value).TrimEnd(':', ' ');

		return new _AccessibleElement(this, _AccessibleRole.SLIDER, _Name)
			   {
				   _Value = string.Format(CultureInfo.CurrentCulture, "{0} {1:P0}, {2} {3:P0}", saturation, _Saturation, value, _Value),
				   _Enabled = Enabled,
				   _Focused = HasFocus,
				   _Bounds = new RectangleF(0f, 0f, Width, Height)
			   };
	}
}
