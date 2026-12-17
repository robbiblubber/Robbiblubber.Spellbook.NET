namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the preview of <see cref="ThemedColorDialog"/>.</summary>
/// <remarks>The upper half shows the new color, the lower half the color that the dialog has been opened with. Clicking the lower half
///          raises <see cref="OriginalClicked"/>, so the dialog can go back to the original color.</remarks>
internal sealed class _ColorPreview: Drawable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>New color.</summary>
	private Color _NewColor = Colors.Black;

	/// <summary>Original color.</summary>
	private Color _OriginalColor = Colors.Black;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public _ColorPreview(): base()
	{
		CanFocus = false;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user has clicked the original color.</summary>
	public event EventHandler? OriginalClicked;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area of the new color.</summary>
	private RectangleF _NewArea
	{
		get { return new RectangleF(1f, 1f, Width - 2f, (float) Math.Floor((Height - 2f) / 2f)); }
	}


	/// <summary>Gets the area of the original color.</summary>
	private RectangleF _OriginalArea
	{
		get
		{
			RectangleF area = _NewArea;
			return new RectangleF(1f, area.Bottom, Width - 2f, Height - 1f - area.Bottom);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the new color.</summary>
	public Color NewColor
	{
		get { return _NewColor; }
		set
		{
			if(_NewColor == value) { return; }

			_NewColor = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets the original color.</summary>
	public Color OriginalColor
	{
		get { return _OriginalColor; }
		set
		{
			_OriginalColor = value;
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

		g.Clear(theme[ThemeColor.BACK]);
		_ColorDialogWindow._FillColor(g, _NewArea, _NewColor);
		_ColorDialogWindow._FillColor(g, _OriginalArea, _OriginalColor);
		g.DrawRectangle(theme[ThemeColor.FIELD_BORDER], 0.5f, 0.5f, Width - 1f, Height - 1f);

		base.OnPaint(e);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if((e.Buttons != MouseButtons.Primary) || !_OriginalArea.Contains(e.Location)) { return; }

		OriginalClicked?.Invoke(this, EventArgs.Empty);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		Invalidate();
	}
}
