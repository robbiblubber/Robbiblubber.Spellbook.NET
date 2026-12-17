namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the color grids of <see cref="ThemedColorDialog"/>.</summary>
/// <remarks>The grid shows its colors in rows; NULL is an empty cell. The user picks a color with the mouse or moves through the grid
///          with the arrow keys, Home and End, which picks the color as well.</remarks>
internal sealed class _ColorSwatches: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Size of a cell.</summary>
	internal const int _CELL_SIZE = 18;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gap between the cell and its swatch.</summary>
	private const float _GAP = 2f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Accessible name.</summary>
	private readonly string _Name;

	/// <summary>Colors.</summary>
	private readonly Color?[] _Colors;

	/// <summary>Keys of the accessible elements of the cells.</summary>
	private readonly object[] _Keys;

	/// <summary>Index of the selected cell, -1 if no cell is selected.</summary>
	private int _Selected = -1;

	/// <summary>Index of the cell under the mouse, -1 if there is none.</summary>
	private int _Hot = -1;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="colors">Colors.</param>
	/// <param name="columns">Number of columns.</param>
	/// <param name="name">Accessible name.</param>
	public _ColorSwatches(Color?[] colors, int columns, string name): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		CanFocus = true;

		_Colors = (Color?[]) colors.Clone();
		_Keys = _Colors.Select(m => new object()).ToArray();
		_Name = name;
		Columns = columns;
		Size = GridSize;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user has picked a color.</summary>
	public event EventHandler? ColorPicked;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the bounds of a cell.</summary>
	/// <param name="index">Index.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _GetCellBounds(int index)
	{
		int column = (index % Columns);
		if(TextDirection.IsRightToLeft(this)) { column = (Columns - 1 - column); }

		return new RectangleF(column * _CELL_SIZE, (index / Columns) * _CELL_SIZE, _CELL_SIZE, _CELL_SIZE);
	}


	/// <summary>Gets the cell at a point.</summary>
	/// <param name="point">Point in client coordinates.</param>
	/// <returns>Returns the index, -1 if there is no cell.</returns>
	private int _GetCellAt(PointF point)
	{
		if((point.X < 0f) || (point.Y < 0f) || (point.X >= (Columns * _CELL_SIZE))) { return -1; }

		int column = (int) (point.X / _CELL_SIZE);
		if(TextDirection.IsRightToLeft(this)) { column = (Columns - 1 - column); }
		int rval = ((((int) (point.Y / _CELL_SIZE)) * Columns) + column);

		return ((rval < _Colors.Length) ? rval : -1);
	}


	/// <summary>Picks a cell as the user has chosen it.</summary>
	/// <param name="index">Index.</param>
	private void _Pick(int index)
	{
		if((index < 0) || (index >= _Colors.Length)) { return; }

		SelectedIndex = index;
		if(_Colors[index].HasValue) { ColorPicked?.Invoke(this, EventArgs.Empty); }
	}


	/// <summary>Sets the cell under the mouse.</summary>
	/// <param name="index">Index, -1 for none.</param>
	private void _SetHot(int index)
	{
		if(index == _Hot) { return; }

		_Hot = index;
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the number of columns.</summary>
	public int Columns
	{
		get;
	}


	/// <summary>Gets the number of cells.</summary>
	public int Count
	{
		get { return _Colors.Length; }
	}


	/// <summary>Gets the size the grid needs for its cells.</summary>
	public Size GridSize
	{
		get { return new Size(Columns * _CELL_SIZE, ((_Colors.Length + Columns - 1) / Columns) * _CELL_SIZE); }
	}


	/// <summary>Gets or sets the index of the selected cell, -1 if no cell is selected.</summary>
	public int SelectedIndex
	{
		get { return _Selected; }
		set
		{
			if((value < -1) || (value >= _Colors.Length)) { value = -1; }
			if(value == _Selected) { return; }

			_Selected = value;
			Invalidate();
		}
	}


	/// <summary>Gets the color of the selected cell, NULL if no cell or an empty cell is selected.</summary>
	public Color? SelectedColor
	{
		get { return ((_Selected >= 0) ? _Colors[_Selected] : null); }
	}


	/// <summary>Gets a copy of the colors.</summary>
	public Color?[] Colors
	{
		get { return (Color?[]) _Colors.Clone(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the color of a cell.</summary>
	/// <param name="index">Index.</param>
	/// <param name="color">Color, NULL for an empty cell.</param>
	public void SetColor(int index, Color? color)
	{
		_Colors[index] = color;
		Invalidate();
	}


	/// <summary>Finds a color.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the index of the first cell with the color, -1 if there is none.</returns>
	public int IndexOf(Color color)
	{
		int argb = color.ToArgb();
		return Array.FindIndex(_Colors, m => (m.HasValue && (m.Value.ToArgb() == argb)));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Theme theme = ThemeManager.GetTheme(this);
		Graphics g = e.Graphics;
		Color border = theme[ThemeColor.FIELD_BORDER];

		g.Clear(theme[ThemeColor.BACK]);
		for(int i = 0; i < _Colors.Length; i++)
		{
			RectangleF cell = _GetCellBounds(i);
			RectangleF swatch = RectangleF.Inflate(cell, -_GAP, -_GAP);

			if(_Colors[i] is Color color) { _ColorDialogWindow._FillColor(g, swatch, color); }
			g.DrawRectangle(border, swatch.Left + 0.5f, swatch.Top + 0.5f, swatch.Width - 1f, swatch.Height - 1f);

			if(i == _Selected)
			{
				using Pen pen = new(theme[HasFocus ? ThemeColor.ACCENT : ThemeColor.TEXT], _GAP);
				g.DrawRectangle(pen, cell.Left + (_GAP / 2f), cell.Top + (_GAP / 2f), cell.Width - _GAP, cell.Height - _GAP);
			}
			else if((i == _Hot) && Enabled)
			{
				g.DrawRectangle(theme[ThemeColor.GLYPH], cell.Left + 1.5f, cell.Top + 1.5f, cell.Width - 3f, cell.Height - 3f);
			}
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
		_Pick(_GetCellAt(e.Location));
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		_SetHot(_GetCellAt(e.Location));
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_SetHot(-1);
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || (e.Modifiers != Keys.None)) { return; }

		int current = Math.Max(_Selected, 0);
		int forward = (TextDirection.IsRightToLeft(this) ? -1 : 1);
		int index;
		switch(e.Key)
		{
			case Keys.Left: index = (current - forward); break;
			case Keys.Right: index = (current + forward); break;
			case Keys.Up: index = (current - Columns); break;
			case Keys.Down: index = (current + Columns); break;
			case Keys.Home: index = 0; break;
			case Keys.End: index = (_Colors.Length - 1); break;
			case Keys.Space: index = current; break;
			default: return;
		}

		if(_Selected < 0) { index = current; }
		_Pick(Math.Clamp(index, 0, _Colors.Length - 1));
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
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The grid is exposed as a list; each cell is a list item named by its hexadecimal value.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		_AccessibleElement rval = new(this, _AccessibleRole.LIST, _Name) { _Enabled = Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height) };

		for(int i = 0; i < _Colors.Length; i++)
		{
			int index = i;
			rval._Children.Add(new _AccessibleElement(_Keys[i], _AccessibleRole.LIST_ITEM, ((_Colors[i] is Color color) ? _ColorDialogWindow._ToText(color, true) : "-"))
							   {
								   _Enabled = Enabled,
								   _Selectable = true,
								   _Selected = (i == _Selected),
								   _Focused = (HasFocus && (i == Math.Max(_Selected, 0))),
								   _Bounds = _GetCellBounds(i),
								   _Select = () => _Pick(index)
							   });
		}

		return rval;
	}
}
