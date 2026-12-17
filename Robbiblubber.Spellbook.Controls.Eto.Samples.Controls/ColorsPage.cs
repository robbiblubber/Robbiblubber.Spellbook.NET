namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the page of the sample that shows the <see cref="ThemedColorDialog"/>, the
///          <see cref="ThemeSelector"/> and the <see cref="ThemeEditorDialog"/>.</summary>
public sealed class ColorsPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scenario name for the log.</summary>
	private const string _SCENARIO = "Colors";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Color dialog; it keeps the custom colors.</summary>
	private readonly ThemedColorDialog _Dialog = new() { Color = Color.FromArgb(0x2B, 0x6C, 0xB0) };

	/// <summary>Shows the chosen color.</summary>
	private readonly Drawable _Swatch;

	/// <summary>Shows the value of the chosen color.</summary>
	private readonly Label _LabelColor;

	/// <summary>Check box for alpha.</summary>
	private readonly CheckBox _ChkAlpha;

	/// <summary>Check box for German texts.</summary>
	private readonly CheckBox _ChkGerman;

	/// <summary>Check box for right to left.</summary>
	private readonly CheckBox _ChkRightToLeft;

	/// <summary>Theme selector.</summary>
	private readonly ThemeSelector _Selector;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ColorsPage()
	{
		_Swatch = new Drawable() { Size = new Size(64, 32) };
		_Swatch.Paint += (m, n) =>
		{
			n.Graphics.FillRectangle(Colors.White, 0f, 0f, _Swatch.Width, _Swatch.Height);
			n.Graphics.FillRectangle(Colors.Silver, 0f, 0f, _Swatch.Width / 2f, _Swatch.Height / 2f);
			n.Graphics.FillRectangle(Colors.Silver, _Swatch.Width / 2f, _Swatch.Height / 2f, _Swatch.Width / 2f, _Swatch.Height / 2f);
			n.Graphics.FillRectangle(_Dialog.Color, 0f, 0f, _Swatch.Width, _Swatch.Height);
			n.Graphics.DrawRectangle(Colors.Gray, 0.5f, 0.5f, _Swatch.Width - 1f, _Swatch.Height - 1f);
		};
		_LabelColor = new Label() { VerticalAlignment = VerticalAlignment.Center };

		ThemedButton choose = new("&Choose color...", (m, n) => _Choose());
		_ChkAlpha = new CheckBox() { Text = "Allow &alpha" };
		_ChkGerman = new CheckBox() { Text = "&German texts" };
		_ChkRightToLeft = new CheckBox() { Text = "&Right to left (application)" };
		_ChkRightToLeft.CheckedChanged += (m, n) => TextDirection.Default = ((_ChkRightToLeft.Checked == true) ? TextFlow.RIGHT_TO_LEFT : TextFlow.LEFT_TO_RIGHT);

		TableLayout dialog = new(new TableLayout(new TableRow(choose, _Swatch, _LabelColor, null)) { Spacing = new Size(12, 0) },
								 new TableLayout(new TableRow(_ChkAlpha, _ChkGerman, _ChkRightToLeft, null)) { Spacing = new Size(12, 0) }) { Spacing = new Size(0, 8) };

		_Selector = new ThemeSelector() { Width = 320 };
		_Selector.SelectedThemeChanged += (m, n) => SampleLog.Write(_SCENARIO, $"Selected theme: {_Selector.SelectedTheme.Name}");
		CheckBox autoApply = new() { Text = "Auto &apply", Checked = true };
		autoApply.CheckedChanged += (m, n) => _Selector.AutoApply = (autoApply.Checked == true);
		CheckBox link = new() { Text = "Editor &link", Checked = true };
		link.CheckedChanged += (m, n) => _Selector.ShowEditorLink = (link.Checked == true);
		ThemedButton editor = new("Theme &editor...", (m, n) =>
		{
			using ThemeEditorDialog dialog = new();
			DialogResult result = dialog.ShowDialog(this);
			SampleLog.Write(_SCENARIO, $"Editor: {result}, theme: {dialog.SelectedTheme.Name}, custom themes: {ThemeManager.CustomThemes.Count}");
		});

		TableLayout themes = new(new TableRow(new Label() { Text = "Theme:", VerticalAlignment = VerticalAlignment.Center }, _Selector, autoApply, link, editor, null)) { Spacing = new Size(12, 0) };

		DynamicLayout layout = new() { Padding = new Padding(12), Spacing = new Size(6, 8) };
		layout.AddRow(new Label() { Text = "The color dialog keeps the custom colors between calls. Clicking the lower half of the preview goes back to the original color; the hexadecimal field also takes color names like teal.", Wrap = WrapMode.Word });
		layout.AddRow(dialog);
		layout.AddRow(new Label() { Text = "The theme selector lists the built-in and the custom themes; its link and the button open the theme editor. Cancel in the editor restores all themes.", Wrap = WrapMode.Word });
		layout.AddRow(themes);
		layout.Add(null, yscale: true);
		Content = layout;

		_ShowColor();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the texts of the dialog.</summary>
	/// <param name="german">Determines if German texts are used.</param>
	private static void _SetTexts(bool german)
	{
		ThemedColorDialogTexts.Title = (german ? "Farbe" : null);
		ThemedColorDialogTexts.BasicColors = (german ? "&Grundfarben:" : null);
		ThemedColorDialogTexts.CustomColors = (german ? "&Benutzerdefinierte Farben:" : null);
		ThemedColorDialogTexts.AddCustomColor = (german ? "Zu benutzerdefinierten Farben &hinzufügen" : null);
		ThemedColorDialogTexts.Hue = (german ? "&Farbton:" : null);
		ThemedColorDialogTexts.Saturation = (german ? "&Sätt.:" : null);
		ThemedColorDialogTexts.Value = (german ? "&Hellwert:" : null);
		ThemedColorDialogTexts.Red = (german ? "&Rot:" : null);
		ThemedColorDialogTexts.Green = (german ? "Gr&ün:" : null);
		ThemedColorDialogTexts.Blue = (german ? "B&lau:" : null);
		ThemedColorDialogTexts.Alpha = (german ? "Al&pha:" : null);
		ThemedColorDialogTexts.Hex = (german ? "He&x:" : null);
		ThemedColorDialogTexts.Ok = (german ? "OK" : null);
		ThemedColorDialogTexts.Cancel = (german ? "Abbrechen" : null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows the chosen color.</summary>
	private void _ShowColor()
	{
		Color color = _Dialog.Color;
		_LabelColor.Text = $"#{color.Ab:X2}{color.Rb:X2}{color.Gb:X2}{color.Bb:X2}";
		_Swatch.Invalidate();
	}


	/// <summary>Shows the color dialog.</summary>
	private void _Choose()
	{
		_SetTexts(_ChkGerman.Checked == true);
		_Dialog.AllowAlpha = (_ChkAlpha.Checked == true);

		DialogResult result = _Dialog.ShowDialog(this);
		SampleLog.Write(_SCENARIO, $"Result: {result}, color: #{_Dialog.Color.ToArgb():X8}, custom colors: {_Dialog.CustomColors.Count(m => m.HasValue)}");
		_ShowColor();
	}
}
