namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the page of the sample that shows the <see cref="PasswordStrengthIndicator"/>.</summary>
public sealed class PasswordPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scenario name for the log.</summary>
	private const string _SCENARIO = "Password";

	/// <summary>Minimum length of the sample password policy.</summary>
	private const int _POLICY_LENGTH = 12;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sample passwords.</summary>
	private static readonly string[] _Samples = new string[]
	{
		"a", "password", "Password1!", "P@ssw0rd", "Sommer2024!", "qwertz123", "aaaaaaaaaaaa", "abcdefgh", "Aa1!Aa1!", "aB3$eF", "MyDog2015",
		"ilovemycat", "Xk9#mP2$", "Xk9#mP2$vL", "Tr0ub4dor&3", "Xk9#mP2$vLq7", "Xk9#mP2$vLq7!wZ4", "correct horse battery staple"
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Hidden password box.</summary>
	private readonly PasswordBox _TextPassword;

	/// <summary>Visible password box.</summary>
	private readonly TextBox _TextVisible;

	/// <summary>Panel that holds the current password box.</summary>
	private readonly Panel _PanelPassword;

	/// <summary>Indicator with text.</summary>
	private readonly PasswordStrengthIndicator _Indicator1;

	/// <summary>Indicator on a gradient background.</summary>
	private readonly PasswordStrengthIndicator _Indicator2;

	/// <summary>Gradient background of the second indicator.</summary>
	private readonly Drawable _PanelBack;

	/// <summary>Label that shows the rating.</summary>
	private readonly Label _LabelRate;

	/// <summary>Check box for the visible password.</summary>
	private readonly CheckBox _ChkShow;

	/// <summary>Check box for the enabled state.</summary>
	private readonly CheckBox _ChkEnabled;

	/// <summary>Check box for rounded corners.</summary>
	private readonly CheckBox _ChkRounded;

	/// <summary>Check box for a large font.</summary>
	private readonly CheckBox _ChkFont;

	/// <summary>Check box for German texts.</summary>
	private readonly CheckBox _ChkGerman;

	/// <summary>Check box for the sample policy.</summary>
	private readonly CheckBox _ChkPolicy;

	/// <summary>Check box for right to left.</summary>
	private readonly CheckBox _ChkRightToLeft;

	/// <summary>Box spacing.</summary>
	private readonly NumericStepper _NumSpacing;

	/// <summary>Large font, NULL if it has not been created yet.</summary>
	private Font? _LargeFont = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public PasswordPage()
	{
		_TextPassword = new PasswordBox();
		_TextVisible = new TextBox();
		_TextPassword.TextChanged += (m, n) => { if(_TextVisible.Text != _TextPassword.Text) { _TextVisible.Text = _TextPassword.Text; } };
		_TextVisible.TextChanged += (m, n) => { if(_TextPassword.Text != _TextVisible.Text) { _TextPassword.Text = _TextVisible.Text; } };
		_PanelPassword = new Panel() { Content = _TextPassword };

		_Indicator1 = new PasswordStrengthIndicator() { ShowText = true, Height = 18 };
		_Indicator1.Rating += _Indicator_Rating;
		_Indicator1.ValueChanged += _Indicator1_ValueChanged;
		_Indicator1.ValueEvaluated += _Indicator1_ValueEvaluated;

		_Indicator2 = new PasswordStrengthIndicator() { Height = 10 };
		_Indicator2.Rating += _Indicator_Rating;

		_PanelBack = new Drawable() { Padding = new Padding(16, 20), Content = _Indicator2 };
		_PanelBack.Paint += _PanelBack_Paint;

		_LabelRate = new Label() { Text = " \n " };

		DropDown cboSamples = new() { Width = 260 };
		foreach(string i in _Samples) { cboSamples.Items.Add(i); }
		cboSamples.SelectedIndexChanged += (m, n) => { if(cboSamples.SelectedValue is IListItem item) { _TextVisible.Text = item.Text; } };

		_ChkShow = new CheckBox() { Text = "&Show password", Checked = false };
		_ChkEnabled = new CheckBox() { Text = "&Enabled", Checked = true };
		_ChkRounded = new CheckBox() { Text = "R&ounded corners", Checked = true };
		_ChkFont = new CheckBox() { Text = "&Large font", Checked = false };
		_ChkGerman = new CheckBox() { Text = "&German texts", Checked = false };
		_ChkPolicy = new CheckBox() { Text = $"&Policy: at most weak below {_POLICY_LENGTH} characters", Checked = false };
		_ChkRightToLeft = new CheckBox() { Text = "&Right to left", Checked = false };
		_NumSpacing = new NumericStepper() { MinValue = 0, MaxValue = 20, Value = 4, Width = 70 };

		foreach(CheckBox i in new CheckBox[] { _ChkShow, _ChkEnabled, _ChkRounded, _ChkFont, _ChkGerman, _ChkPolicy, _ChkRightToLeft }) { i.CheckedChanged += _Options_Changed; }
		_NumSpacing.ValueChanged += _Options_Changed;

		TableLayout input = new() { Spacing = new Size(8, 4) };
		input.Rows.Add(new TableRow(new Label() { Text = "Password:", VerticalAlignment = VerticalAlignment.Center }, new TableCell(_PanelPassword, true), _ChkShow));
		input.Rows.Add(new TableRow(new Label() { Text = "Samples:", VerticalAlignment = VerticalAlignment.Center }, cboSamples, null));

		TableLayout options = new() { Spacing = new Size(12, 4) };
		options.Rows.Add(new TableRow(_ChkEnabled, _ChkRounded, _ChkFont, _ChkGerman, _ChkRightToLeft, new TableCell(null, true)));
		TableLayout options2 = new() { Spacing = new Size(12, 4) };
		options2.Rows.Add(new TableRow(_ChkPolicy, new Label() { Text = "Box spacing:", VerticalAlignment = VerticalAlignment.Center }, _NumSpacing, new TableCell(null, true)));

		DynamicLayout layout = new() { Padding = new Padding(12), Spacing = new Size(6, 8) };
		layout.AddRow(new Label() { Text = "Both indicators rate the password box (Source). The upper one shows the strength as text, the lower one has square boxes on a gradient background, which shows between the boxes.", Wrap = WrapMode.Word });
		layout.AddRow(input);
		layout.AddRow(options);
		layout.AddRow(options2);
		layout.AddRow(_Indicator1);
		layout.AddRow(_PanelBack);
		layout.AddRow(_LabelRate);
		layout.Add(null, yscale: true);
		Content = layout;

		_Options_Changed(null, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the texts of an indicator.</summary>
	/// <param name="indicator">Indicator.</param>
	/// <param name="german">Determines if German texts are used.</param>
	private static void _SetTexts(PasswordStrengthIndicator indicator, bool german)
	{
		indicator.NoneText = (german ? "Kein Passwort" : string.Empty);
		indicator.VeryWeakText = (german ? "Sehr schwach" : "Very weak");
		indicator.WeakText = (german ? "Schwach" : "Weak");
		indicator.FairText = (german ? "Mittel" : "Fair");
		indicator.GoodText = (german ? "Gut" : "Good");
		indicator.StrongText = (german ? "Stark" : "Strong");
		indicator.VeryStrongText = (german ? "Sehr stark" : "Very strong");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Rating event of the indicators.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Indicator_Rating(object? sender, PasswordRatingEventArgs e)
	{
		if((_ChkPolicy.Checked == true) && (e.Password.Length < _POLICY_LENGTH) && (e.Strength > PasswordStrength.WEAK)) { e.Strength = PasswordStrength.WEAK; }
	}


	/// <summary>Handles the ValueChanged event of the first indicator.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Indicator1_ValueChanged(object? sender, EventArgs e)
	{
		SampleLog.Write(_SCENARIO, $"ValueChanged   {_Indicator1.Value}");
	}


	/// <summary>Handles the ValueEvaluated event of the first indicator.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Indicator1_ValueEvaluated(object? sender, EventArgs e)
	{
		PasswordStrength rated = PasswordStrengthIndicator.Rate(_TextVisible.Text);
		_LabelRate.Text = $"Heuristic: {rated}\nValue: {_Indicator1.Value}" + ((rated != _Indicator1.Value) ? " (policy)" : string.Empty);
	}


	/// <summary>Handles changes of the options.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Options_Changed(object? sender, EventArgs e)
	{
		Control box = ((_ChkShow.Checked == true) ? _TextVisible : _TextPassword);
		if(_PanelPassword.Content != box)
		{
			_PanelPassword.Content = box;
			ThemeManager.Apply(box);
		}

		foreach(PasswordStrengthIndicator i in new PasswordStrengthIndicator[] { _Indicator1, _Indicator2 })
		{
			i.Source = box;
			i.Enabled = (_ChkEnabled.Checked == true);
			i.UseRoundedCorners = ((_ChkRounded.Checked == true) && (i == _Indicator1));
			i.BoxSpacing = (int) _NumSpacing.Value;
			i.Font = ((_ChkFont.Checked == true) ? (_LargeFont ??= new Font(SystemFont.Bold, 11f)) : SystemFonts.Default());
			_SetTexts(i, (_ChkGerman.Checked == true));
			i.Evaluate(_TextVisible.Text);
		}

		TextDirection.Set(this, ((_ChkRightToLeft.Checked == true) ? TextFlow.RIGHT_TO_LEFT : TextFlow.INHERIT));
	}


	/// <summary>Handles the Paint event of the gradient background.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _PanelBack_Paint(object? sender, PaintEventArgs e)
	{
		bool dark = ThemeManager.GetTheme(_PanelBack).IsDark;
		RectangleF bounds = new(0f, 0f, _PanelBack.Width, _PanelBack.Height);

		if(dark)
		{
			e.Graphics.FillRectangle(Color.FromRgb(0x202020), bounds);
			return;
		}

		using LinearGradientBrush brush = new(Color.FromRgb(0xB3E5FC), Color.FromRgb(0xF8BBD0), bounds.TopLeft, bounds.TopRight);
		e.Graphics.FillRectangle(brush, bounds);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_LargeFont?.Dispose();
			_LargeFont = null;
		}

		base.Dispose(disposing);
	}
}
