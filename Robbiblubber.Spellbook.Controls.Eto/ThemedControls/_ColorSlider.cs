namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the vertical hue and alpha sliders of <see cref="ThemedColorDialog"/>.</summary>
/// <remarks>The hue slider shows the hues from 0 at the top to 360 at the bottom; the alpha slider shows its color from opaque at
///          the top to transparent at the bottom. The user moves the slider with the mouse or with the arrow keys (Shift and
///          Page Up/Down for steps of ten).</remarks>
internal sealed class _ColorSlider: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Inset of the color area.</summary>
	private const float _INSET = 4f;

	/// <summary>Half height of the marker.</summary>
	private const float _MARKER = 3f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Accessible name.</summary>
	private readonly string _Name;

	/// <summary>Value.</summary>
	private double _Value = 0d;

	/// <summary>Color of the alpha slider.</summary>
	private Color _Color = Colors.Black;

	/// <summary>Determines if the left mouse button has been pressed on the control.</summary>
	private bool _Dragging = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="alpha">Determines if the slider is an alpha slider, otherwise a hue slider.</param>
	/// <param name="name">Accessible name.</param>
	public _ColorSlider(bool alpha, string name): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		CanFocus = true;
		IsAlpha = alpha;
		_Name = name;
		_Value = (alpha ? 255d : 0d);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user has changed the value.</summary>
	public event EventHandler? ValueChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the value as the user has chosen it.</summary>
	/// <param name="value">Value.</param>
	private void _SetByUser(double value)
	{
		value = Math.Clamp(value, 0d, Maximum);
		if(value == _Value) { return; }

		_Value = value;
		Invalidate();
		ValueChanged?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Sets the value from a point.</summary>
	/// <param name="point">Point in client coordinates.</param>
	private void _SetFromPoint(PointF point)
	{
		RectangleF area = _Area;
		if(area.Height <= 1f) { return; }

		double position = Math.Clamp((point.Y - area.Top) / (double) (area.Height - 1f), 0d, 1d);
		_SetByUser((IsAlpha ? (1d - position) : position) * Maximum);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area that shows the colors.</summary>
	private RectangleF _Area
	{
		get { return new RectangleF(_INSET + 1f, _INSET + 1f, Width - (2f * _INSET) - 2f, Height - (2f * _INSET) - 2f); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the slider is an alpha slider.</summary>
	public bool IsAlpha
	{
		get;
	}


	/// <summary>Gets the maximum value: 360 for the hue, 255 for the alpha.</summary>
	public double Maximum
	{
		get { return (IsAlpha ? 255d : 360d); }
	}


	/// <summary>Gets or sets the value.</summary>
	public double Value
	{
		get { return _Value; }
		set
		{
			value = Math.Clamp(value, 0d, Maximum);
			if(_Value == value) { return; }

			_Value = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the color of the alpha slider.</summary>
	public Color Color
	{
		get { return _Color; }
		set
		{
			if(_Color == value) { return; }

			_Color = value;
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
			if(IsAlpha)
			{
				_ColorDialogWindow._DrawChecker(g, area);
				Color opaque = new(_Color, 1f);
				using LinearGradientBrush brush = new(opaque, new Color(opaque, 0f), new PointF(area.Left, area.Top), new PointF(area.Left, area.Bottom));
				g.FillRectangle(brush, area);
			}
			else
			{
				int rows = (int) Math.Ceiling(area.Height);
				for(int i = 0; i < rows; i++)
				{
					g.FillRectangle(new _HsvColor(360d * i / Math.Max(1, rows - 1), 1d, 1d).ToColor(), area.Left, area.Top + i, area.Width, Math.Min(1f, area.Bottom - area.Top - i));
				}
			}

			g.DrawRectangle(theme[ThemeColor.FIELD_BORDER], area.Left - 0.5f, area.Top - 0.5f, area.Width + 1f, area.Height + 1f);

			double position = (_Value / Maximum);
			if(IsAlpha) { position = (1d - position); }
			float y = (area.Top + (float) Math.Round(position * (area.Height - 1f)));

			using Pen pen = new(theme[HasFocus ? ThemeColor.ACCENT : ThemeColor.TEXT], 2f);
			g.DrawRectangle(pen, 2f, y - _MARKER, Width - 4f, 2f * _MARKER);
		}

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

		double step = (e.Shift ? 10d : 1d);
		double down = (IsAlpha ? -1d : 1d);
		switch(e.Key)
		{
			case Keys.Up: _SetByUser(Math.Round(_Value) - (down * step)); break;
			case Keys.Down: _SetByUser(Math.Round(_Value) + (down * step)); break;
			case Keys.PageUp: _SetByUser(Math.Round(_Value) - (down * 10d)); break;
			case Keys.PageDown: _SetByUser(Math.Round(_Value) + (down * 10d)); break;
			case Keys.Home: _SetByUser(IsAlpha ? Maximum : 0d); break;
			case Keys.End: _SetByUser(IsAlpha ? 0d : Maximum); break;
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
	/// <remarks>The slider is exposed as a slider with its value.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		return new _AccessibleElement(this, _AccessibleRole.SLIDER, _Name)
			   {
				   _Value = Math.Round(_Value).ToString(CultureInfo.CurrentCulture),
				   _Enabled = Enabled,
				   _Focused = HasFocus,
				   _Bounds = new RectangleF(0f, 0f, Width, Height)
			   };
	}
}
