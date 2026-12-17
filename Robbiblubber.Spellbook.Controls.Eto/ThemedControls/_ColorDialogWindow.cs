namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;
using System.Reflection;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the window of <see cref="ThemedColorDialog"/>.</summary>
/// <remarks><para>The window shows the basic colors and the custom colors on the left, the saturation and value area with the hue
///          slider (and the alpha slider) in the middle, and the preview with the number fields and the hexadecimal value on the
///          right. All parts follow each other: changing one changes the others.</para>
///          <para>The window keeps the color as hue, saturation and value, so the hue survives grays and the saturation survives
///          black.</para></remarks>
internal sealed class _ColorDialogWindow: Dialog<bool>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Margin.</summary>
	private const int _MARGIN = 12;

	/// <summary>Gap between the columns.</summary>
	private const int _COLUMN_GAP = 16;

	/// <summary>Number of columns of the color grids.</summary>
	private const int _COLUMNS = 12;

	/// <summary>Size of the saturation and value area.</summary>
	private const int _SPECTRUM_SIZE = 220;

	/// <summary>Width of a slider.</summary>
	private const int _SLIDER_WIDTH = 22;

	/// <summary>Gap before a slider.</summary>
	private const int _SLIDER_GAP = 6;

	/// <summary>Space that the sliders reach above and below the saturation and value area.</summary>
	private const int _SLIDER_OVERLAP = 4;

	/// <summary>Height of the preview.</summary>
	private const int _PREVIEW_HEIGHT = 56;

	/// <summary>Width of a number field.</summary>
	private const int _FIELD_WIDTH = 64;

	/// <summary>Gap between the number fields.</summary>
	private const int _FIELD_GAP = 8;

	/// <summary>Width of a button.</summary>
	private const int _BUTTON_WIDTH = 88;

	/// <summary>Gap between buttons.</summary>
	private const int _BUTTON_GAP = 8;

	/// <summary>Padding of the button bar.</summary>
	private const int _FOOTER_PADDING = 12;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of custom colors.</summary>
	internal const int _CUSTOM_COUNT = 24;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Basic colors.</summary>
	private static readonly Color?[] _BasicColors = _CreateBasicColors();

	/// <summary>Named colors by their lower case names.</summary>
	private static readonly Lazy<Dictionary<string, Color>> _NamedColors = new(_CreateNamedColors);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the color can be transparent.</summary>
	private readonly bool _AllowAlpha;

	/// <summary>Color that the dialog has been opened with.</summary>
	private readonly Color _Original;

	/// <summary>Button bar.</summary>
	private readonly Drawable _Footer;

	/// <summary>Color.</summary>
	private _HsvColor _Hsv;

	/// <summary>Determines if the controls are being updated.</summary>
	private bool _Updating = false;

	/// <summary>Custom color that "Add to custom colors" sets if no custom color is selected and none is empty.</summary>
	private int _NextCustom = 0;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Basic colors.</summary>
	internal readonly _ColorSwatches _BasicSwatches;

	/// <summary>Custom colors.</summary>
	internal readonly _ColorSwatches _CustomSwatches;

	/// <summary>Button "Add to custom colors".</summary>
	internal readonly ThemedButton _ButtonAdd;

	/// <summary>Saturation and value area.</summary>
	internal readonly _ColorSpectrum _Spectrum;

	/// <summary>Hue slider.</summary>
	internal readonly _ColorSlider _HueSlider;

	/// <summary>Alpha slider, NULL if the color cannot be transparent.</summary>
	internal readonly _ColorSlider? _AlphaSlider;

	/// <summary>Preview.</summary>
	internal readonly _ColorPreview _Preview;

	/// <summary>Hue field.</summary>
	internal readonly NumericStepper _NumberHue;

	/// <summary>Saturation field.</summary>
	internal readonly NumericStepper _NumberSaturation;

	/// <summary>Value field.</summary>
	internal readonly NumericStepper _NumberValue;

	/// <summary>Red field.</summary>
	internal readonly NumericStepper _NumberRed;

	/// <summary>Green field.</summary>
	internal readonly NumericStepper _NumberGreen;

	/// <summary>Blue field.</summary>
	internal readonly NumericStepper _NumberBlue;

	/// <summary>Alpha field, NULL if the color cannot be transparent.</summary>
	internal readonly NumericStepper? _NumberAlpha;

	/// <summary>Hexadecimal value.</summary>
	internal readonly TextBox _TextHex;

	/// <summary>OK button.</summary>
	internal readonly ThemedButton _ButtonOk;

	/// <summary>Cancel button.</summary>
	internal readonly ThemedButton _ButtonCancel;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="color">Color.</param>
	/// <param name="customColors">Custom colors, NULL for empty cells.</param>
	/// <param name="allowAlpha">Determines if the color can be transparent.</param>
	/// <param name="title">Title, NULL for the default title.</param>
	/// <param name="theme">Theme, NULL for the theme of the application.</param>
	/// <param name="hasOwner">Determines if the window has an owner.</param>
	internal _ColorDialogWindow(Color color, Color?[] customColors, bool allowAlpha, string? title, Theme? theme, bool hasOwner)
	{
		_AllowAlpha = allowAlpha;
		_Original = (allowAlpha ? color : new Color(color, 1f));
		_Hsv = _HsvColor.FromColor(_Original);

		Title = (title ?? ThemedColorDialogTexts.Title);
		Resizable = false;
		Minimizable = Maximizable = false;
		ShowInTaskbar = !hasOwner;
		Result = false;

		string name(string text) => _ControlRenderer._StripMnemonic(text).TrimEnd(':', ' ');

		Label label(string text, Control target)
		{
			Label rval = new() { Text = text, VerticalAlignment = VerticalAlignment.Center };
			Accessibility.SetLabeledBy(target, rval);
			return rval;
		}

		NumericStepper number(int maximum)
		{
			NumericStepper rval = new() { MinValue = 0, MaxValue = maximum, DecimalPlaces = 0, Width = _FIELD_WIDTH };
			rval.ValueChanged += _Number_ValueChanged;
			_PlatformServices._Current._HookNumberText(rval, text => _Number_TextChanged(rval, text));
			return rval;
		}

		_BasicSwatches = new _ColorSwatches(_BasicColors, _COLUMNS, name(ThemedColorDialogTexts.BasicColors));

		Color?[] custom = new Color?[_CUSTOM_COUNT];
		Array.Copy(customColors, custom, Math.Min(customColors.Length, _CUSTOM_COUNT));
		_CustomSwatches = new _ColorSwatches(custom, _COLUMNS, name(ThemedColorDialogTexts.CustomColors));
		_ButtonAdd = new ThemedButton(ThemedColorDialogTexts.AddCustomColor);

		TableLayout left = new(_BasicSwatches,
							   new TableLayout(label(ThemedColorDialogTexts.CustomColors, _CustomSwatches)) { Padding = new Padding(0, _MARGIN, 0, 0) },
							   _CustomSwatches,
							   new TableLayout(_ButtonAdd) { Padding = new Padding(0, _BUTTON_GAP, 0, 0) },
							   null);

		_Spectrum = new _ColorSpectrum(name(ThemedColorDialogTexts.Saturation) + " / " + name(ThemedColorDialogTexts.Value)) { Size = new Size(_SPECTRUM_SIZE, _SPECTRUM_SIZE) };
		_HueSlider = new _ColorSlider(false, name(ThemedColorDialogTexts.Hue)) { Size = new Size(_SLIDER_WIDTH, _SPECTRUM_SIZE + (2 * _SLIDER_OVERLAP)) };
		TableRow sliders = new(new TableLayout(_Spectrum) { Padding = new Padding(0, _SLIDER_OVERLAP) }, _HueSlider);
		if(allowAlpha)
		{
			_AlphaSlider = new _ColorSlider(true, name(ThemedColorDialogTexts.Alpha)) { Size = new Size(_SLIDER_WIDTH, _SPECTRUM_SIZE + (2 * _SLIDER_OVERLAP)) };
			sliders.Cells.Add(_AlphaSlider);
		}
		TableLayout middle = new(new TableLayout(sliders) { Spacing = new Size(_SLIDER_GAP, 0) }, null);

		_Preview = new _ColorPreview() { Height = _PREVIEW_HEIGHT };
		_NumberHue = number(360);
		_NumberSaturation = number(100);
		_NumberValue = number(100);
		_NumberRed = number(255);
		_NumberGreen = number(255);
		_NumberBlue = number(255);
		_TextHex = new TextBox() { MaxLength = 32, Width = _FIELD_WIDTH };

		TableLayout hsv = new() { Spacing = new Size(_FIELD_GAP, _FIELD_GAP / 2) };
		hsv.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Hue, _NumberHue), _NumberHue));
		hsv.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Saturation, _NumberSaturation), _NumberSaturation));
		hsv.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Value, _NumberValue), _NumberValue));
		hsv.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Hex, _TextHex), _TextHex));
		hsv.Rows.Add(null);

		TableLayout rgb = new() { Spacing = new Size(_FIELD_GAP, _FIELD_GAP / 2) };
		rgb.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Red, _NumberRed), _NumberRed));
		rgb.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Green, _NumberGreen), _NumberGreen));
		rgb.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Blue, _NumberBlue), _NumberBlue));
		if(allowAlpha)
		{
			_NumberAlpha = number(255);
			rgb.Rows.Add(new TableRow(label(ThemedColorDialogTexts.Alpha, _NumberAlpha), _NumberAlpha));
		}
		rgb.Rows.Add(null);

		TableLayout fields = new(new TableRow(hsv, rgb)) { Padding = new Padding(0, _MARGIN, 0, 0), Spacing = new Size(2 * _FIELD_GAP, 0) };
		TableLayout right = new(_Preview, fields, null);

		TableLayout body = new() { Padding = _MARGIN, Spacing = new Size(_COLUMN_GAP, 0) };
		body.Rows.Add(new TableRow(label(ThemedColorDialogTexts.BasicColors, _BasicSwatches), null, null));
		body.Rows.Add(new TableRow(left, middle, right));

		_ButtonOk = new ThemedButton(ThemedColorDialogTexts.Ok, _ButtonOk_Click) { IsDefault = true };
		_ButtonCancel = new ThemedButton(ThemedColorDialogTexts.Cancel, (s, e) => Close(false)) { IsCancel = true };
		_ButtonOk.Width = Math.Max(_BUTTON_WIDTH, _ButtonOk.MinimumSize.Width);
		_ButtonCancel.Width = Math.Max(_BUTTON_WIDTH, _ButtonCancel.MinimumSize.Width);

		_Footer = new Drawable() { Padding = _FOOTER_PADDING, Content = new TableLayout(new TableRow(new TableCell(null, true), _ButtonOk, _ButtonCancel)) { Spacing = new Size(_BUTTON_GAP, 0) } };
		_Footer.Paint += _Footer_Paint;

		Content = new TableLayout(new TableRow(body) { ScaleHeight = true }, _Footer);

		_Preview.OriginalColor = _Original;
		_Update(null);

		_BasicSwatches.ColorPicked += _Swatches_ColorPicked;
		_CustomSwatches.ColorPicked += _Swatches_ColorPicked;
		_ButtonAdd.Click += _ButtonAdd_Click;
		_Spectrum.ValueChanged += _Spectrum_ValueChanged;
		_HueSlider.ValueChanged += _HueSlider_ValueChanged;
		if(_AlphaSlider is not null) { _AlphaSlider.ValueChanged += _AlphaSlider_ValueChanged; }
		_Preview.OriginalClicked += _Preview_OriginalClicked;
		_TextHex.TextChanged += _TextHex_TextChanged;
		_TextHex.LostFocus += _TextHex_LostFocus;

		ThemeManager.Apply(this, theme);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the basic colors.</summary>
	/// <returns>Returns twelve hues in six shades and twelve grays.</returns>
	private static Color?[] _CreateBasicColors()
	{
		(double Saturation, double Value)[] shades = { (0.25d, 1d), (0.5d, 1d), (1d, 1d), (1d, 0.75d), (1d, 0.5d), (1d, 0.25d) };
		List<Color?> rval = new();

		foreach((double saturation, double value) in shades)
		{
			for(int i = 0; i < _COLUMNS; i++) { rval.Add(new _HsvColor(i * (360d / _COLUMNS), saturation, value).ToColor()); }
		}
		for(int i = 0; i < _COLUMNS; i++) { rval.Add(new _HsvColor(0d, 0d, 1d - (i / (double) (_COLUMNS - 1))).ToColor()); }

		return rval.ToArray();
	}


	/// <summary>Creates the table of named colors.</summary>
	/// <returns>Returns the colors of <see cref="Colors"/> by their lower case names.</returns>
	private static Dictionary<string, Color> _CreateNamedColors()
	{
		Dictionary<string, Color> rval = new(StringComparer.OrdinalIgnoreCase);

		foreach(PropertyInfo i in typeof(Colors).GetProperties(BindingFlags.Public | BindingFlags.Static))
		{
			if((i.PropertyType == typeof(Color)) && (i.GetValue(null) is Color color)) { rval[i.Name] = color; }
		}

		return rval;
	}


	/// <summary>Sets the value of a number field.</summary>
	/// <param name="number">Number field.</param>
	/// <param name="value">Value.</param>
	private static void _SetNumber(NumericStepper number, double value)
	{
		number.Value = Math.Clamp(Math.Round(value), number.MinValue, number.MaxValue);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Converts a color to its hexadecimal value.</summary>
	/// <param name="color">Color.</param>
	/// <param name="allowAlpha">Determines if the alpha is written for transparent colors.</param>
	/// <returns>Returns the text, for example <c>#2B2B2B</c> or <c>#802B2B2B</c>.</returns>
	internal static string _ToText(Color color, bool allowAlpha)
	{
		return ((allowAlpha && (color.Ab < 255)) ? $"#{color.Ab:X2}{color.Rb:X2}{color.Gb:X2}{color.Bb:X2}" : $"#{color.Rb:X2}{color.Gb:X2}{color.Bb:X2}");
	}


	/// <summary>Converts a text to a color.</summary>
	/// <param name="text">Text: a hexadecimal value with or without #, with three, six or (with alpha) eight digits, or the name of a
	///                    color like <c>teal</c>.</param>
	/// <param name="allowAlpha">Determines if the color can be transparent.</param>
	/// <param name="color">Returns the color.</param>
	/// <returns>Returns <c>true</c> if the text is a color, otherwise <c>false</c>.</returns>
	internal static bool _TryParseColor(string? text, bool allowAlpha, out Color color)
	{
		color = Colors.Transparent;
		text = text?.Trim();
		if(string.IsNullOrEmpty(text)) { return false; }

		string digits = (text.StartsWith('#') ? text.Substring(1) : text);
		if((digits.Length is 3 or 6 or 8) && digits.All(Uri.IsHexDigit))
		{
			if((digits.Length == 8) && !allowAlpha) { return false; }
			if(digits.Length == 3) { digits = string.Concat(digits.Select(m => new string(m, 2))); }

			uint value = uint.Parse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			if(digits.Length == 6) { value |= 0xFF000000; }

			color = Color.FromArgb(unchecked((int) value));
			return true;
		}

		if(text.StartsWith('#') || !_NamedColors.Value.TryGetValue(text, out Color named)) { return false; }
		if(!allowAlpha && (named.Ab < 255)) { return false; }

		color = named;
		return true;
	}


	/// <summary>Fills an area with a color; transparent colors are drawn on a checkerboard.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Area.</param>
	/// <param name="color">Color.</param>
	internal static void _FillColor(Graphics g, RectangleF bounds, Color color)
	{
		if(color.Ab < 255) { _DrawChecker(g, bounds); }
		g.FillRectangle(color, bounds);
	}


	/// <summary>Draws a checkerboard that shows transparency.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Area.</param>
	internal static void _DrawChecker(Graphics g, RectangleF bounds)
	{
		const float SIZE = 4f;
		Color gray = Color.FromArgb(204, 204, 204);

		g.FillRectangle(Colors.White, bounds);
		for(int y = 0; (bounds.Top + (y * SIZE)) < bounds.Bottom; y++)
		{
			for(int x = (y % 2); (bounds.Left + (x * SIZE)) < bounds.Right; x += 2)
			{
				RectangleF cell = RectangleF.Intersect(new RectangleF(bounds.Left + (x * SIZE), bounds.Top + (y * SIZE), SIZE, SIZE), bounds);
				if((cell.Width > 0f) && (cell.Height > 0f)) { g.FillRectangle(gray, cell); }
			}
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the color.</summary>
	/// <param name="color">Color.</param>
	/// <param name="source">Control that the color comes from, NULL for none.</param>
	private void _SetColor(Color color, object? source)
	{
		if(!_AllowAlpha) { color = new Color(color, 1f); }

		_Hsv = _HsvColor.FromColor(color, _Hsv);
		_Update(source);
	}


	/// <summary>Shows the color in all controls except the one that it comes from.</summary>
	/// <param name="source">Control that the color comes from, NULL for none.</param>
	private void _Update(object? source)
	{
		_Updating = true;
		try
		{
			Color color = _Color;

			_Spectrum.Hue = _Hsv.Hue;
			_Spectrum.Saturation = _Hsv.Saturation;
			_Spectrum.Value = _Hsv.Value;
			_HueSlider.Value = _Hsv.Hue;
			if(_AlphaSlider is not null)
			{
				_AlphaSlider.Value = _Hsv.Alpha;
				_AlphaSlider.Color = color;
			}
			_Preview.NewColor = color;

			if(source != _NumberHue) { _SetNumber(_NumberHue, _Hsv.Hue); }
			if(source != _NumberSaturation) { _SetNumber(_NumberSaturation, _Hsv.Saturation * 100d); }
			if(source != _NumberValue) { _SetNumber(_NumberValue, _Hsv.Value * 100d); }
			if(source != _NumberRed) { _SetNumber(_NumberRed, color.Rb); }
			if(source != _NumberGreen) { _SetNumber(_NumberGreen, color.Gb); }
			if(source != _NumberBlue) { _SetNumber(_NumberBlue, color.Bb); }
			if((_NumberAlpha is not null) && (source != _NumberAlpha)) { _SetNumber(_NumberAlpha, color.Ab); }
			if(source != _TextHex) { _TextHex.Text = _ToText(color, _AllowAlpha); }

			if(source != _BasicSwatches) { _BasicSwatches.SelectedIndex = _BasicSwatches.IndexOf(color); }
		}
		finally { _Updating = false; }
	}


	/// <summary>Applies the value of a number field.</summary>
	/// <param name="number">Number field.</param>
	/// <param name="value">Value.</param>
	private void _Apply(NumericStepper number, int value)
	{
		Color color = _Color;
		if(number == _NumberHue) { _Hsv = new _HsvColor(value, _Hsv.Saturation, _Hsv.Value, _Hsv.Alpha); }
		else if(number == _NumberSaturation) { _Hsv = new _HsvColor(_Hsv.Hue, value / 100d, _Hsv.Value, _Hsv.Alpha); }
		else if(number == _NumberValue) { _Hsv = new _HsvColor(_Hsv.Hue, _Hsv.Saturation, value / 100d, _Hsv.Alpha); }
		else if(number == _NumberRed) { _Hsv = _HsvColor.FromColor(Color.FromArgb(value, color.Gb, color.Bb, color.Ab), _Hsv); }
		else if(number == _NumberGreen) { _Hsv = _HsvColor.FromColor(Color.FromArgb(color.Rb, value, color.Bb, color.Ab), _Hsv); }
		else if(number == _NumberBlue) { _Hsv = _HsvColor.FromColor(Color.FromArgb(color.Rb, color.Gb, value, color.Ab), _Hsv); }
		else if(number == _NumberAlpha) { _Hsv = new _HsvColor(_Hsv.Hue, _Hsv.Saturation, _Hsv.Value, value); }

		_Update(number);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds the color to the custom colors: sets the selected custom color, otherwise the first empty one, otherwise the
	///          next one.</summary>
	internal void _AddCustomColor()
	{
		int index = _CustomSwatches.SelectedIndex;
		if(index < 0) { index = Array.FindIndex(_CustomSwatches.Colors, m => !m.HasValue); }
		if(index < 0) { index = _NextCustom; }

		_CustomSwatches.SetColor(index, _Color);
		_CustomSwatches.SelectedIndex = index;
		_NextCustom = ((index + 1) % _CustomSwatches.Count);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color.</summary>
	internal Color _Color
	{
		get
		{
			Color rval = _Hsv.ToColor();
			return (_AllowAlpha ? rval : new Color(rval, 1f));
		}
	}


	/// <summary>Gets the custom colors.</summary>
	internal Color?[] _CustomColors
	{
		get { return _CustomSwatches.Colors; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ColorPicked event of the color grids.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Swatches_ColorPicked(object? sender, EventArgs e)
	{
		if((sender is not _ColorSwatches swatches) || (swatches.SelectedColor is not Color color)) { return; }

		if(swatches == _BasicSwatches) { _CustomSwatches.SelectedIndex = -1; }
		_SetColor(color, swatches);
	}


	/// <summary>Handles the Click event of the button "Add to custom colors".</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonAdd_Click(object? sender, EventArgs e)
	{
		_AddCustomColor();
	}


	/// <summary>Handles the ValueChanged event of the saturation and value area.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Spectrum_ValueChanged(object? sender, EventArgs e)
	{
		if(_Updating) { return; }

		_Hsv = new _HsvColor(_Hsv.Hue, _Spectrum.Saturation, _Spectrum.Value, _Hsv.Alpha);
		_Update(_Spectrum);
	}


	/// <summary>Handles the ValueChanged event of the hue slider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _HueSlider_ValueChanged(object? sender, EventArgs e)
	{
		if(_Updating) { return; }

		_Hsv = new _HsvColor(_HueSlider.Value, _Hsv.Saturation, _Hsv.Value, _Hsv.Alpha);
		_Update(_HueSlider);
	}


	/// <summary>Handles the ValueChanged event of the alpha slider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _AlphaSlider_ValueChanged(object? sender, EventArgs e)
	{
		if(_Updating || (_AlphaSlider is null)) { return; }

		_Hsv = new _HsvColor(_Hsv.Hue, _Hsv.Saturation, _Hsv.Value, (int) Math.Round(_AlphaSlider.Value));
		_Update(_AlphaSlider);
	}


	/// <summary>Handles the ValueChanged event of the number fields.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Number_ValueChanged(object? sender, EventArgs e)
	{
		if(_Updating || (sender is not NumericStepper number)) { return; }

		_Apply(number, (int) Math.Round(number.Value));
	}


	/// <summary>Handles typed text of the number fields: a valid value takes effect at once.</summary>
	/// <param name="number">Number field.</param>
	/// <param name="text">Text.</param>
	/// <remarks>The text also changes when the value is set; the value changes when the user leaves the field.</remarks>
	private void _Number_TextChanged(NumericStepper number, string text)
	{
		if(_Updating || !int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int value)) { return; }
		if((value < number.MinValue) || (value > number.MaxValue)) { return; }

		_Apply(number, value);
	}


	/// <summary>Handles the TextChanged event of the hexadecimal value: a valid value takes effect at once.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _TextHex_TextChanged(object? sender, EventArgs e)
	{
		if(_Updating || !_TryParseColor(_TextHex.Text, _AllowAlpha, out Color color)) { return; }

		_SetColor(color, _TextHex);
	}


	/// <summary>Handles the LostFocus event of the hexadecimal value: shows the value of the color.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _TextHex_LostFocus(object? sender, EventArgs e)
	{
		_Updating = true;
		_TextHex.Text = _ToText(_Color, _AllowAlpha);
		_Updating = false;
	}


	/// <summary>Handles the OriginalClicked event of the preview: goes back to the original color.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Preview_OriginalClicked(object? sender, EventArgs e)
	{
		_SetColor(_Original, null);
	}


	/// <summary>Handles the Click event of the OK button: closes the window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonOk_Click(object? sender, EventArgs e)
	{
		Close(true);
	}


	/// <summary>Handles the Paint event of the button bar: draws a separator line at the top.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Footer_Paint(object? sender, PaintEventArgs e)
	{
		e.Graphics.FillRectangle(ThemeManager.GetTheme(this)[ThemeColor.SEPARATOR], 0f, 0f, _Footer.Width, 1f);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Dialog                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		_Spectrum.Focus();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing) { _Footer.Paint -= _Footer_Paint; }

		base.Dispose(disposing);
	}
}
