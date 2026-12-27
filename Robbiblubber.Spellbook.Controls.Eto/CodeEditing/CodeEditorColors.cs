namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the color table of a <see cref="CodeEditor"/>.</summary>
/// <remarks>The table consists of a <see cref="ControlColorTable.Theme"/> and optional overrides of single colors. A color that is
///          NULL is taken from the theme; the syntax colors and the selection, which keeps the syntax colors readable, have one set for
///          light and one for dark themes.</remarks>
public sealed class CodeEditorColors: ControlColorTable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of color slots.</summary>
	private const int _SLOTS = 21;

	/// <summary>First slot of the syntax colors.</summary>
	private const int _SYNTAX = (int) _Slot.KEYWORD_COLOR;

	/// <summary>Share of the text color in the background of the current line.</summary>
	private const float _LINE_SHARE = 0.05f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Syntax colors of light themes.</summary>
	private static readonly int[] _Light = new int[] { 0x0000FF, 0x2B91AF, 0x795E26, 0x001080, 0xA31515, 0x098658, 0x008000, 0xB34700, 0x505050, 0xAF00DB, 0xE51400 };

	/// <summary>Syntax colors of dark themes.</summary>
	private static readonly int[] _Dark = new int[] { 0x569CD6, 0x4EC9B0, 0xDCDCAA, 0x9CDCFE, 0xCE9178, 0xB5CEA8, 0x6A9955, 0xD7BA7D, 0xB4B4B4, 0xC586C0, 0xF44747 };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public CodeEditorColors(): base(_SLOTS)
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Mixes two colors.</summary>
	/// <param name="back">Back color.</param>
	/// <param name="color">Color.</param>
	/// <param name="share">Share of the color.</param>
	/// <returns>Returns the mixed color.</returns>
	private static Color _Mix(Color back, Color color, float share)
	{
		return new Color(back.R + ((color.R - back.R) * share), back.G + ((color.G - back.G) * share), back.B + ((color.B - back.B) * share));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Color _GetThemeColor(Theme theme, int slot)
	{
		if(slot >= _SYNTAX) { return _Rgb((theme.IsDark ? _Dark : _Light)[slot - _SYNTAX]); }

		return (_Slot) slot switch
		{
			_Slot.BACK_COLOR => theme[ThemeColor.FIELD_BACK],
			_Slot.FORE_COLOR => theme[ThemeColor.FIELD_TEXT],
			_Slot.BORDER_COLOR => theme[ThemeColor.FIELD_BORDER],
			_Slot.FOCUS_COLOR => theme[ThemeColor.FIELD_BORDER_FOCUSED],
			_Slot.LINE_NUMBER_COLOR => theme[ThemeColor.GRAY_TEXT],
			_Slot.DISABLED_BACK_COLOR => theme[ThemeColor.DISABLED_BACK],
			_Slot.DISABLED_BORDER_COLOR => theme[ThemeColor.DISABLED_BORDER],
			_Slot.SELECTION_BACK_COLOR => _Rgb(theme.IsDark ? 0x264F78 : 0xADD6FF),
			_Slot.INACTIVE_SELECTION_BACK_COLOR => _Rgb(theme.IsDark ? 0x3A3D41 : 0xDDE3EA),
			_Slot.CURRENT_LINE_COLOR => _Mix(theme[ThemeColor.FIELD_BACK], theme[ThemeColor.FIELD_TEXT], _LINE_SHARE),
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


	/// <summary>Gets the effective color of a token kind.</summary>
	/// <param name="kind">Token kind.</param>
	/// <returns>Returns the color.</returns>
	internal Color _Get(CodeTokenKind kind)
	{
		return ((kind == CodeTokenKind.TEXT) ? _Get(_Slot.FORE_COLOR) : _GetEffective(_SYNTAX + (int) kind - 1));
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


	/// <summary>Gets or sets the color of plain text.</summary>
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


	/// <summary>Gets or sets the color of the background of the line with the cursor.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CurrentLineColor
	{
		get { return _GetValue((int) _Slot.CURRENT_LINE_COLOR); }
		set { _SetValue((int) _Slot.CURRENT_LINE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of the line numbers.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? LineNumberColor
	{
		get { return _GetValue((int) _Slot.LINE_NUMBER_COLOR); }
		set { _SetValue((int) _Slot.LINE_NUMBER_COLOR, value); }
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


	/// <summary>Gets or sets the color of keywords.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? KeywordColor
	{
		get { return _GetValue((int) _Slot.KEYWORD_COLOR); }
		set { _SetValue((int) _Slot.KEYWORD_COLOR, value); }
	}


	/// <summary>Gets or sets the color of data types.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? TypeColor
	{
		get { return _GetValue((int) _Slot.TYPE_COLOR); }
		set { _SetValue((int) _Slot.TYPE_COLOR, value); }
	}


	/// <summary>Gets or sets the color of functions.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? FunctionColor
	{
		get { return _GetValue((int) _Slot.FUNCTION_COLOR); }
		set { _SetValue((int) _Slot.FUNCTION_COLOR, value); }
	}


	/// <summary>Gets or sets the color of quoted names and attributes.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? NameColor
	{
		get { return _GetValue((int) _Slot.NAME_COLOR); }
		set { _SetValue((int) _Slot.NAME_COLOR, value); }
	}


	/// <summary>Gets or sets the color of string literals.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? StringColor
	{
		get { return _GetValue((int) _Slot.STRING_COLOR); }
		set { _SetValue((int) _Slot.STRING_COLOR, value); }
	}


	/// <summary>Gets or sets the color of numbers.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? NumberColor
	{
		get { return _GetValue((int) _Slot.NUMBER_COLOR); }
		set { _SetValue((int) _Slot.NUMBER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of comments.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CommentColor
	{
		get { return _GetValue((int) _Slot.COMMENT_COLOR); }
		set { _SetValue((int) _Slot.COMMENT_COLOR, value); }
	}


	/// <summary>Gets or sets the color of parameters and variables.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ParameterColor
	{
		get { return _GetValue((int) _Slot.PARAMETER_COLOR); }
		set { _SetValue((int) _Slot.PARAMETER_COLOR, value); }
	}


	/// <summary>Gets or sets the color of operators and delimiters.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? OperatorColor
	{
		get { return _GetValue((int) _Slot.OPERATOR_COLOR); }
		set { _SetValue((int) _Slot.OPERATOR_COLOR, value); }
	}


	/// <summary>Gets or sets the color of commands, directives and tags.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? CommandColor
	{
		get { return _GetValue((int) _Slot.COMMAND_COLOR); }
		set { _SetValue((int) _Slot.COMMAND_COLOR, value); }
	}


	/// <summary>Gets or sets the color of invalid text.</summary>
	/// <remarks>If the color is NULL, the color of the <see cref="ControlColorTable.Theme"/> is used.</remarks>
	public Color? ErrorColor
	{
		get { return _GetValue((int) _Slot.ERROR_COLOR); }
		set { _SetValue((int) _Slot.ERROR_COLOR, value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [enum] _Slot                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This enumeration defines the color slots.</summary>
	internal enum _Slot: int
	{
		/// <summary>The color of the background.</summary>
		BACK_COLOR = 0,

		/// <summary>The color of plain text.</summary>
		FORE_COLOR = 1,

		/// <summary>The color of the border.</summary>
		BORDER_COLOR = 2,

		/// <summary>The color of the border of the focused control.</summary>
		FOCUS_COLOR = 3,

		/// <summary>The color of the background of selected text while the control has the focus.</summary>
		SELECTION_BACK_COLOR = 4,

		/// <summary>The color of the background of selected text while the control does not have the focus.</summary>
		INACTIVE_SELECTION_BACK_COLOR = 5,

		/// <summary>The color of the background of the line with the cursor.</summary>
		CURRENT_LINE_COLOR = 6,

		/// <summary>The color of the line numbers.</summary>
		LINE_NUMBER_COLOR = 7,

		/// <summary>The color of the background of the disabled control.</summary>
		DISABLED_BACK_COLOR = 8,

		/// <summary>The color of the border of the disabled control.</summary>
		DISABLED_BORDER_COLOR = 9,

		/// <summary>The color of keywords.</summary>
		KEYWORD_COLOR = 10,

		/// <summary>The color of data types.</summary>
		TYPE_COLOR = 11,

		/// <summary>The color of functions.</summary>
		FUNCTION_COLOR = 12,

		/// <summary>The color of quoted names and attributes.</summary>
		NAME_COLOR = 13,

		/// <summary>The color of string literals.</summary>
		STRING_COLOR = 14,

		/// <summary>The color of numbers.</summary>
		NUMBER_COLOR = 15,

		/// <summary>The color of comments.</summary>
		COMMENT_COLOR = 16,

		/// <summary>The color of parameters and variables.</summary>
		PARAMETER_COLOR = 17,

		/// <summary>The color of operators and delimiters.</summary>
		OPERATOR_COLOR = 18,

		/// <summary>The color of commands, directives and tags.</summary>
		COMMAND_COLOR = 19,

		/// <summary>The color of invalid text.</summary>
		ERROR_COLOR = 20
	}
}
