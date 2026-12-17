namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the color table of a <see cref="DockPanel"/>.</summary>
/// <remarks>The table consists of a <see cref="ControlColorTable.Theme"/> and optional overrides of single colors. A color that is
///          NULL is taken from the theme: <c>dock.Colors.Theme = Theme.DARK; dock.Colors.AccentColor = Colors.Orange;</c></remarks>
public sealed class DockPanelColors: ControlColorTable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme colors of the slots.</summary>
	private static readonly ThemeColor[] _ThemeColors = new ThemeColor[]
	{
		ThemeColor.BACK,
		ThemeColor.GRAY_TEXT,
		ThemeColor.BACK,
		ThemeColor.TEXT,
		ThemeColor.HOT_BACK,
		ThemeColor.ACCENT,
		ThemeColor.SEPARATOR,
		ThemeColor.SEPARATOR,
		ThemeColor.GLYPH,
		ThemeColor.DISABLED_TEXT,
		ThemeColor.ACCENT,
		ThemeColor.ACCENT
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public DockPanelColors(): base(12)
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

	/// <summary>Gets or sets the color of the background of the dock panel and of the tab strips.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? BackColor
	{
		get { return _GetValue((int) _Slot.BACK_COLOR); }
		set { _SetValue((int) _Slot.BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of inactive tabs.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? TabTextColor
	{
		get { return _GetValue((int) _Slot.TAB_TEXT_COLOR); }
		set { _SetValue((int) _Slot.TAB_TEXT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of the selected tab.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ActiveTabBackColor
	{
		get { return _GetValue((int) _Slot.ACTIVE_TAB_BACK_COLOR); }
		set { _SetValue((int) _Slot.ACTIVE_TAB_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text of the selected tab.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ActiveTabTextColor
	{
		get { return _GetValue((int) _Slot.ACTIVE_TAB_TEXT_COLOR); }
		set { _SetValue((int) _Slot.ACTIVE_TAB_TEXT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of a tab under the mouse.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HotTabBackColor
	{
		get { return _GetValue((int) _Slot.HOT_TAB_BACK_COLOR); }
		set { _SetValue((int) _Slot.HOT_TAB_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the marker of the selected tab in the active group.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? AccentColor
	{
		get { return _GetValue((int) _Slot.ACCENT_COLOR); }
		set { _SetValue((int) _Slot.ACCENT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the marker of the selected tab in inactive groups.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? InactiveMarkerColor
	{
		get { return _GetValue((int) _Slot.INACTIVE_MARKER_COLOR); }
		set { _SetValue((int) _Slot.INACTIVE_MARKER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the line between the tab strip and the content.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? BorderColor
	{
		get { return _GetValue((int) _Slot.BORDER_COLOR); }
		set { _SetValue((int) _Slot.BORDER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the symbols of the close buttons and the pane buttons.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? GlyphColor
	{
		get { return _GetValue((int) _Slot.GLYPH_COLOR); }
		set { _SetValue((int) _Slot.GLYPH_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the symbols of disabled pane buttons.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledGlyphColor
	{
		get { return _GetValue((int) _Slot.DISABLED_GLYPH_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_GLYPH_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the symbols of checked pane buttons.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CheckedGlyphColor
	{
		get { return _GetValue((int) _Slot.CHECKED_GLYPH_COLOR); }
		set { _SetValue((int) _Slot.CHECKED_GLYPH_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the preview of the drop position while a pane is dragged.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HintColor
	{
		get { return _GetValue((int) _Slot.HINT_COLOR); }
		set { _SetValue((int) _Slot.HINT_COLOR, value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [enum] _Slot                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This enumeration defines the color slots.</summary>
	internal enum _Slot: int
	{
		/// <summary>The color of the background of the dock panel and of the tab strips.</summary>
		BACK_COLOR = 0,

		/// <summary>The color of the text of inactive tabs.</summary>
		TAB_TEXT_COLOR = 1,

		/// <summary>The color of the background of the selected tab.</summary>
		ACTIVE_TAB_BACK_COLOR = 2,

		/// <summary>The color of the text of the selected tab.</summary>
		ACTIVE_TAB_TEXT_COLOR = 3,

		/// <summary>The color of the background of a tab under the mouse.</summary>
		HOT_TAB_BACK_COLOR = 4,

		/// <summary>The color of the marker of the selected tab in the active group.</summary>
		ACCENT_COLOR = 5,

		/// <summary>The color of the marker of the selected tab in inactive groups.</summary>
		INACTIVE_MARKER_COLOR = 6,

		/// <summary>The color of the line between the tab strip and the content.</summary>
		BORDER_COLOR = 7,

		/// <summary>The color of the symbols of the close buttons and the pane buttons.</summary>
		GLYPH_COLOR = 8,

		/// <summary>The color of the symbols of disabled pane buttons.</summary>
		DISABLED_GLYPH_COLOR = 9,

		/// <summary>The color of the symbols of checked pane buttons.</summary>
		CHECKED_GLYPH_COLOR = 10,

		/// <summary>The color of the preview of the drop position while a pane is dragged.</summary>
		HINT_COLOR = 11
	}
}
