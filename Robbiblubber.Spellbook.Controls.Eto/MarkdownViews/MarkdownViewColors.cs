namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the color table of a <see cref="MarkdownView"/>.</summary>
/// <remarks>The table consists of a <see cref="ControlColorTable.Theme"/> and optional overrides of single colors. A color that is
///          NULL is taken from the theme. The syntax colors of code blocks are in the <see cref="MarkdownView.CodeColors"/>.</remarks>
public sealed class MarkdownViewColors: ControlColorTable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of color slots.</summary>
	private const int _SLOTS = 20;

	/// <summary>Share of the text color in the background of code.</summary>
	private const float _CODE_SHARE = 0.06f;

	/// <summary>Share of the text color in the background of highlighted sections.</summary>
	private const float _SECTION_SHARE = 0.04f;

	/// <summary>Share of the text color in lines.</summary>
	private const float _LINE_SHARE = 0.22f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MarkdownViewColors(): base(_SLOTS)
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Mixes the text color into the background.</summary>
	/// <param name="theme">Theme.</param>
	/// <param name="share">Share of the text color.</param>
	/// <returns>Returns the mixed color.</returns>
	private static Color _Mix(Theme theme, float share)
	{
		Color back = theme[ThemeColor.FIELD_BACK];
		Color fore = theme[ThemeColor.FIELD_TEXT];

		return new Color(back.R + ((fore.R - back.R) * share), back.G + ((fore.G - back.G) * share), back.B + ((fore.B - back.B) * share));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Color _GetThemeColor(Theme theme, int slot)
	{
		return (_Slot) slot switch
		{
			_Slot.BACK_COLOR => theme[ThemeColor.FIELD_BACK],
			_Slot.FORE_COLOR => theme[ThemeColor.FIELD_TEXT],
			_Slot.BORDER_COLOR => theme[ThemeColor.FIELD_BORDER],
			_Slot.FOCUS_COLOR => theme[ThemeColor.FIELD_BORDER_FOCUSED],
			_Slot.DISABLED_BACK_COLOR => theme[ThemeColor.DISABLED_BACK],
			_Slot.DISABLED_BORDER_COLOR => theme[ThemeColor.DISABLED_BORDER],
			_Slot.SELECTION_BACK_COLOR => _Rgb(theme.IsDark ? 0x264F78 : 0xADD6FF),
			_Slot.INACTIVE_SELECTION_BACK_COLOR => _Rgb(theme.IsDark ? 0x3A3D41 : 0xDDE3EA),
			_Slot.HEADING_COLOR => theme[ThemeColor.FIELD_TEXT],
			_Slot.LINK_COLOR => theme[ThemeColor.LINK],
			_Slot.MARKER_COLOR => theme[ThemeColor.GRAY_TEXT],
			_Slot.CODE_BACK_COLOR => _Mix(theme, _CODE_SHARE),
			_Slot.LINE_COLOR => _Mix(theme, _LINE_SHARE),
			_Slot.HEADER_BACK_COLOR => _Mix(theme, _CODE_SHARE),
			_Slot.SECTION_BACK_COLOR => _Mix(theme, _SECTION_SHARE),
			_Slot.NOTE_COLOR => _Rgb(theme.IsDark ? 0x4493F8 : 0x0969DA),
			_Slot.TIP_COLOR => _Rgb(theme.IsDark ? 0x3FB950 : 0x1A7F37),
			_Slot.IMPORTANT_COLOR => _Rgb(theme.IsDark ? 0xAB7DF8 : 0x8250DF),
			_Slot.WARNING_COLOR => _Rgb(theme.IsDark ? 0xD29922 : 0x9A6700),
			_Slot.CAUTION_COLOR => _Rgb(theme.IsDark ? 0xF85149 : 0xCF222E),
			_ => theme[ThemeColor.FIELD_TEXT]
		};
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


	/// <summary>Gets the effective color of a quote or alert.</summary>
	/// <param name="alert">Kind of the alert, NULL for a quote.</param>
	/// <returns>Returns the color.</returns>
	internal Color _GetAlert(string? alert)
	{
		return alert switch
		{
			null => _Get(_Slot.LINE_COLOR),
			"TIP" => _Get(_Slot.TIP_COLOR),
			"IMPORTANT" => _Get(_Slot.IMPORTANT_COLOR),
			"WARNING" => _Get(_Slot.WARNING_COLOR),
			"CAUTION" => _Get(_Slot.CAUTION_COLOR),
			_ => _Get(_Slot.NOTE_COLOR)
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the color of the background.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? BackColor
	{
		get { return _GetValue((int) _Slot.BACK_COLOR); }
		set { _SetValue((int) _Slot.BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the text.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ForeColor
	{
		get { return _GetValue((int) _Slot.FORE_COLOR); }
		set { _SetValue((int) _Slot.FORE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the border.</summary>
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


	/// <summary>Gets or sets the color of the background of the disabled control.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledBackColor
	{
		get { return _GetValue((int) _Slot.DISABLED_BACK_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the border of the disabled control.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? DisabledBorderColor
	{
		get { return _GetValue((int) _Slot.DISABLED_BORDER_COLOR); }
		set { _SetValue((int) _Slot.DISABLED_BORDER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of selected text while the control has the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? SelectionBackColor
	{
		get { return _GetValue((int) _Slot.SELECTION_BACK_COLOR); }
		set { _SetValue((int) _Slot.SELECTION_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of selected text while the control does not have the focus.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? InactiveSelectionBackColor
	{
		get { return _GetValue((int) _Slot.INACTIVE_SELECTION_BACK_COLOR); }
		set { _SetValue((int) _Slot.INACTIVE_SELECTION_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of headings.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HeadingColor
	{
		get { return _GetValue((int) _Slot.HEADING_COLOR); }
		set { _SetValue((int) _Slot.HEADING_COLOR, value); }
	}


	/// <summary>Gets or sets the color of links.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? LinkColor
	{
		get { return _GetValue((int) _Slot.LINK_COLOR); }
		set { _SetValue((int) _Slot.LINK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of list markers and the titles of sections.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? MarkerColor
	{
		get { return _GetValue((int) _Slot.MARKER_COLOR); }
		set { _SetValue((int) _Slot.MARKER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of code.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CodeBackColor
	{
		get { return _GetValue((int) _Slot.CODE_BACK_COLOR); }
		set { _SetValue((int) _Slot.CODE_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of rules, table lines and the bars of quotes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? LineColor
	{
		get { return _GetValue((int) _Slot.LINE_COLOR); }
		set { _SetValue((int) _Slot.LINE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of table headers.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? HeaderBackColor
	{
		get { return _GetValue((int) _Slot.HEADER_BACK_COLOR); }
		set { _SetValue((int) _Slot.HEADER_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the background of highlighted sections.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? SectionBackColor
	{
		get { return _GetValue((int) _Slot.SECTION_BACK_COLOR); }
		set { _SetValue((int) _Slot.SECTION_BACK_COLOR, value); }
	}


	/// <summary>Gets or sets the color of notes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? NoteColor
	{
		get { return _GetValue((int) _Slot.NOTE_COLOR); }
		set { _SetValue((int) _Slot.NOTE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of tips.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? TipColor
	{
		get { return _GetValue((int) _Slot.TIP_COLOR); }
		set { _SetValue((int) _Slot.TIP_COLOR, value); }
	}


	/// <summary>Gets or sets the color of important information.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ImportantColor
	{
		get { return _GetValue((int) _Slot.IMPORTANT_COLOR); }
		set { _SetValue((int) _Slot.IMPORTANT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of warnings.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? WarningColor
	{
		get { return _GetValue((int) _Slot.WARNING_COLOR); }
		set { _SetValue((int) _Slot.WARNING_COLOR, value); }
	}


	/// <summary>Gets or sets the color of cautions.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CautionColor
	{
		get { return _GetValue((int) _Slot.CAUTION_COLOR); }
		set { _SetValue((int) _Slot.CAUTION_COLOR, value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [enum] _Slot                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This enumeration defines the color slots.</summary>
	internal enum _Slot: int
	{
		/// <summary>The color of the background.</summary>
		BACK_COLOR = 0,

		/// <summary>The color of the text.</summary>
		FORE_COLOR = 1,

		/// <summary>The color of the border.</summary>
		BORDER_COLOR = 2,

		/// <summary>The color of the border of the focused control.</summary>
		FOCUS_COLOR = 3,

		/// <summary>The color of the background of the disabled control.</summary>
		DISABLED_BACK_COLOR = 4,

		/// <summary>The color of the border of the disabled control.</summary>
		DISABLED_BORDER_COLOR = 5,

		/// <summary>The color of the background of selected text while the control has the focus.</summary>
		SELECTION_BACK_COLOR = 6,

		/// <summary>The color of the background of selected text while the control does not have the focus.</summary>
		INACTIVE_SELECTION_BACK_COLOR = 7,

		/// <summary>The color of headings.</summary>
		HEADING_COLOR = 8,

		/// <summary>The color of links.</summary>
		LINK_COLOR = 9,

		/// <summary>The color of list markers and the titles of sections.</summary>
		MARKER_COLOR = 10,

		/// <summary>The color of the background of code.</summary>
		CODE_BACK_COLOR = 11,

		/// <summary>The color of rules, table lines and the bars of quotes.</summary>
		LINE_COLOR = 12,

		/// <summary>The color of the background of table headers.</summary>
		HEADER_BACK_COLOR = 13,

		/// <summary>The color of the background of highlighted sections.</summary>
		SECTION_BACK_COLOR = 14,

		/// <summary>The color of notes.</summary>
		NOTE_COLOR = 15,

		/// <summary>The color of tips.</summary>
		TIP_COLOR = 16,

		/// <summary>The color of important information.</summary>
		IMPORTANT_COLOR = 17,

		/// <summary>The color of warnings.</summary>
		WARNING_COLOR = 18,

		/// <summary>The color of cautions.</summary>
		CAUTION_COLOR = 19
	}
}
