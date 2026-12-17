namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the color table of a <see cref="ThemedTreeView"/>.</summary>
/// <remarks>The table consists of a <see cref="ControlColorTable.Theme"/> and optional overrides of single colors. A color that is
///          NULL is taken from the theme: <c>tree.Colors.Theme = Theme.DARK; tree.Colors.FocusColor = Colors.Orange;</c></remarks>
public sealed class ThemedTreeViewColors: ControlColorTable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme colors of the slots.</summary>
	private static readonly ThemeColor[] _ThemeColors = new ThemeColor[]
	{
		ThemeColor.FIELD_BACK,
		ThemeColor.FIELD_TEXT,
		ThemeColor.FIELD_BORDER,
		ThemeColor.FIELD_BORDER_FOCUSED,
		ThemeColor.GLYPH,
		ThemeColor.GRAY_TEXT,
		ThemeColor.SELECTION_BACK,
		ThemeColor.SELECTION_TEXT,
		ThemeColor.INACTIVE_SELECTION_BACK,
		ThemeColor.INACTIVE_SELECTION_TEXT,
		ThemeColor.HOT_BACK,
		ThemeColor.ACCENT,
		ThemeColor.DISABLED_BACK,
		ThemeColor.DISABLED_TEXT,
		ThemeColor.DISABLED_BORDER,
		ThemeColor.ACCENT_TEXT
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTreeViewColors(): base(16)
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Color _GetThemeColor(Theme theme, int slot)
	{
		return theme[_ThemeColors[slot]];
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the effective color of a slot.</summary>
	/// <param name="slot">Color slot.</param>
	/// <returns>Returns the color override if it is set, otherwise the color of the theme.</returns>
	internal Color _Get(_Slot slot)
	{
		return _GetEffective((int) slot);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the color of the background of the control.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? BackColor
	{
		get { return _GetValue((int) _Slot.BACK_COLOR); }
		set { _SetValue((int) _Slot.BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of the nodes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ForeColor
	{
		get { return _GetValue((int) _Slot.FORE_COLOR); }
		set { _SetValue((int) _Slot.FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the border of the control.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? BorderColor
	{
		get { return _GetValue((int) _Slot.BORDER_COLOR); }
		set { _SetValue((int) _Slot.BORDER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the border of the focused control.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? FocusColor
	{
		get { return _GetValue((int) _Slot.FOCUS_COLOR); }
		set { _SetValue((int) _Slot.FOCUS_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the expand and collapse arrows.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? GlyphColor
	{
		get { return _GetValue((int) _Slot.GLYPH_COLOR); }
		set { _SetValue((int) _Slot.GLYPH_COLOR, value); }
	}


	/// <summary>Gets or sets the color of detail texts and the loading text.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DetailForeColor
	{
		get { return _GetValue((int) _Slot.DETAIL_FORE_COLOR); }
		set { _SetValue((int) _Slot.DETAIL_FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of the selected node while the control has the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? SelectionBackColor
	{
		get { return _GetValue((int) _Slot.SELECTION_BACK_COLOR); }
		set { _SetValue((int) _Slot.SELECTION_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of the selected node while the control has the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? SelectionForeColor
	{
		get { return _GetValue((int) _Slot.SELECTION_FORE_COLOR); }
		set { _SetValue((int) _Slot.SELECTION_FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of the selected node while the control does not have the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? InactiveSelectionBackColor
	{
		get { return _GetValue((int) _Slot.INACTIVE_SELECTION_BACK_COLOR); }
		set { _SetValue((int) _Slot.INACTIVE_SELECTION_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of the selected node while the control does not have the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? InactiveSelectionForeColor
	{
		get { return _GetValue((int) _Slot.INACTIVE_SELECTION_FORE_COLOR); }
		set { _SetValue((int) _Slot.INACTIVE_SELECTION_FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of the node under the mouse.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HotBackColor
	{
		get { return _GetValue((int) _Slot.HOT_BACK_COLOR); }
		set { _SetValue((int) _Slot.HOT_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of highlights such as the focus mark of a node and checked check boxes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HighlightColor
	{
		get { return _GetValue((int) _Slot.HIGHLIGHT_COLOR); }
		set { _SetValue((int) _Slot.HIGHLIGHT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of the control when it is disabled.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledBackColor
	{
		get { return _GetValue((int) _Slot.DISABLED_BACK_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of the control when it is disabled.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledForeColor
	{
		get { return _GetValue((int) _Slot.DISABLED_FORE_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the border of the control when it is disabled.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledBorderColor
	{
		get { return _GetValue((int) _Slot.DISABLED_BORDER_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_BORDER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the check mark of checked check boxes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CheckMarkColor
	{
		get { return _GetValue((int) _Slot.CHECK_MARK_COLOR); }
		set { _SetValue((int) _Slot.CHECK_MARK_COLOR, value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [enum] _Slot                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This enumeration defines the color slots.</summary>
	internal enum _Slot: int
	{
		/// <summary>The color of the background of the control.</summary>
		BACK_COLOR = 0,

		/// <summary>The color of the text of the nodes.</summary>
		FORE_COLOR = 1,

		/// <summary>The color of the border of the control.</summary>
		BORDER_COLOR = 2,

		/// <summary>The color of the border of the focused control.</summary>
		FOCUS_COLOR = 3,

		/// <summary>The color of the expand and collapse arrows.</summary>
		GLYPH_COLOR = 4,

		/// <summary>The color of detail texts and the loading text.</summary>
		DETAIL_FORE_COLOR = 5,

		/// <summary>The color of the background of the selected node while the control has the focus.</summary>
		SELECTION_BACK_COLOR = 6,

		/// <summary>The color of the text of the selected node while the control has the focus.</summary>
		SELECTION_FORE_COLOR = 7,

		/// <summary>The color of the background of the selected node while the control does not have the focus.</summary>
		INACTIVE_SELECTION_BACK_COLOR = 8,

		/// <summary>The color of the text of the selected node while the control does not have the focus.</summary>
		INACTIVE_SELECTION_FORE_COLOR = 9,

		/// <summary>The color of the background of the node under the mouse.</summary>
		HOT_BACK_COLOR = 10,

		/// <summary>The color of highlights such as the focus mark of a node and checked check boxes.</summary>
		HIGHLIGHT_COLOR = 11,

		/// <summary>The color of the background of the control when it is disabled.</summary>
		DISABLED_BACK_COLOR = 12,

		/// <summary>The color of the text of the control when it is disabled.</summary>
		DISABLED_FORE_COLOR = 13,

		/// <summary>The color of the border of the control when it is disabled.</summary>
		DISABLED_BORDER_COLOR = 14,

		/// <summary>The color of the check mark of checked check boxes.</summary>
		CHECK_MARK_COLOR = 15
	}
}
