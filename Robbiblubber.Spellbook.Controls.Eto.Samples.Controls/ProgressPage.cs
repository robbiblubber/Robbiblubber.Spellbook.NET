namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the page of the sample that shows the <see cref="ProgressMeter"/>.</summary>
public sealed class ProgressPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scenario name for the log.</summary>
	private const string _SCENARIO = "Progress";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Main meter.</summary>
	private readonly ProgressMeter _MeterMain;

	/// <summary>Meter with a range from 50 to 150.</summary>
	private readonly ProgressMeter _MeterRange;

	/// <summary>Marquee meter.</summary>
	private readonly ProgressMeter _MeterMarquee;

	/// <summary>Thin meter without border.</summary>
	private readonly ProgressMeter _MeterThin;

	/// <summary>Vertical meters.</summary>
	private readonly ProgressMeter[] _MetersVertical;

	/// <summary>Value slider.</summary>
	private readonly Slider _SliderValue;

	/// <summary>Text style selection.</summary>
	private readonly DropDown _CboTextStyle;

	/// <summary>Check box for the enabled state.</summary>
	private readonly CheckBox _ChkEnabled;

	/// <summary>Check box for the border.</summary>
	private readonly CheckBox _ChkBorder;

	/// <summary>Check box for a green bar.</summary>
	private readonly CheckBox _ChkGreen;

	/// <summary>Check box for a large font.</summary>
	private readonly CheckBox _ChkFont;

	/// <summary>Check box for right to left.</summary>
	private readonly CheckBox _ChkRightToLeft;

	/// <summary>Timer of the simulated work.</summary>
	private readonly UITimer _TimerWork;

	/// <summary>Large font, NULL if it has not been created yet.</summary>
	private Font? _LargeFont = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ProgressPage()
	{
		_MeterMain = new ProgressMeter() { TextStyle = ProgressMeterTextStyle.PERCENT, Height = 24 };
		_MeterMain.ValueChanged += _MeterMain_ValueChanged;

		_MeterRange = new ProgressMeter() { Minimum = 50, Maximum = 150, TextStyle = ProgressMeterTextStyle.VALUE, Height = 24 };
		_MeterMarquee = new ProgressMeter() { MeterStyle = ProgressMeterStyle.MARQUEE, TextStyle = ProgressMeterTextStyle.TEXT, Text = "Working…", Height = 24 };
		_MeterThin = new ProgressMeter() { Border = BorderType.None, Height = 4 };
		_MetersVertical = new ProgressMeter[]
		{
			new() { Orientation = Orientation.Vertical, Width = 20, Height = 120 },
			new() { Orientation = Orientation.Vertical, Width = 20, Height = 120, Maximum = 200 },
			new() { Orientation = Orientation.Vertical, Width = 20, Height = 120, MeterStyle = ProgressMeterStyle.MARQUEE, MarqueeDuration = 1200 }
		};

		_SliderValue = new Slider() { MinValue = 0, MaxValue = 100, Value = 40, TickFrequency = 10 };
		_SliderValue.ValueChanged += _SliderValue_ValueChanged;

		_CboTextStyle = new DropDown() { Width = 140 };
		foreach(string i in Enum.GetNames<ProgressMeterTextStyle>()) { _CboTextStyle.Items.Add(i); }
		_CboTextStyle.SelectedIndex = (int) ProgressMeterTextStyle.PERCENT;
		_CboTextStyle.SelectedIndexChanged += _Options_Changed;

		_ChkEnabled = new CheckBox() { Text = "&Enabled", Checked = true };
		_ChkBorder = new CheckBox() { Text = "&Border", Checked = true };
		_ChkGreen = new CheckBox() { Text = "&Green bar", Checked = false };
		_ChkFont = new CheckBox() { Text = "&Large font", Checked = false };
		_ChkRightToLeft = new CheckBox() { Text = "&Right to left", Checked = false };
		foreach(CheckBox i in new CheckBox[] { _ChkEnabled, _ChkBorder, _ChkGreen, _ChkFont, _ChkRightToLeft }) { i.CheckedChanged += _Options_Changed; }

		_TimerWork = new UITimer() { Interval = 0.05 };
		_TimerWork.Elapsed += _TimerWork_Elapsed;

		TableLayout buttons = new() { Spacing = new Size(8, 4) };
		buttons.Rows.Add(new TableRow(new Button((m, n) => _MeterMain.PerformStep()) { Text = "&Step (+10)" }, new Button((m, n) => _MeterMain.Increment(-5)) { Text = "&Decrement (-5)" },
									  new Button(_ButtonSimulate_Click) { Text = "Si&mulate work" }, new TableCell(null, true)));

		TableLayout options = new() { Spacing = new Size(12, 4) };
		options.Rows.Add(new TableRow(new Label() { Text = "Text style:", VerticalAlignment = VerticalAlignment.Center }, _CboTextStyle, _ChkEnabled, _ChkBorder, _ChkGreen, _ChkFont, _ChkRightToLeft, new TableCell(null, true)));

		TableLayout vertical = new() { Spacing = new Size(12, 4) };
		vertical.Rows.Add(new TableRow(_MetersVertical[0], _MetersVertical[1], _MetersVertical[2], new TableCell(null, true)));

		DynamicLayout layout = new() { Padding = new Padding(12), Spacing = new Size(6, 8) };
		layout.AddRow(new Label() { Text = "The progress meter is drawn with the colors of the theme. Values outside the range are limited; a right-to-left meter fills from the right.", Wrap = WrapMode.Word });
		layout.AddRow(options);
		layout.AddRow(new Label() { Text = "Value (0 - 100):" });
		layout.AddRow(_SliderValue);
		layout.AddRow(buttons);
		layout.AddRow(new Label() { Text = "Percent (text style of the selection):" });
		layout.AddRow(_MeterMain);
		layout.AddRow(new Label() { Text = "Range 50 - 150, value + 50:" });
		layout.AddRow(_MeterRange);
		layout.AddRow(new Label() { Text = "Marquee with text:" });
		layout.AddRow(_MeterMarquee);
		layout.AddRow(new Label() { Text = "Thin, without border:" });
		layout.AddRow(_MeterThin);
		layout.AddRow(new Label() { Text = "Vertical (0 - 100, 0 - 200, marquee):" });
		layout.AddRow(vertical);
		layout.Add(null, yscale: true);
		Content = layout;

		_SliderValue_ValueChanged(null, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets all meters of the page.</summary>
	private IEnumerable<ProgressMeter> _Meters
	{
		get { return new ProgressMeter[] { _MeterMain, _MeterRange, _MeterMarquee, _MeterThin }.Concat(_MetersVertical); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ValueChanged event of the slider.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _SliderValue_ValueChanged(object? sender, EventArgs e)
	{
		foreach(ProgressMeter i in _Meters) { i.Value = _SliderValue.Value; }
		_MeterRange.Value = 50 + _SliderValue.Value;
	}


	/// <summary>Handles the ValueChanged event of the main meter.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _MeterMain_ValueChanged(object? sender, EventArgs e)
	{
		SampleLog.Write(_SCENARIO, $"ValueChanged   Value = {_MeterMain.Value}, Fraction = {_MeterMain.Fraction:0.00}");
		if(_SliderValue.Value != _MeterMain.Value) { _SliderValue.Value = _MeterMain.Value; }
	}


	/// <summary>Handles changes of the options.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Options_Changed(object? sender, EventArgs e)
	{
		foreach(ProgressMeter i in _Meters)
		{
			i.Enabled = (_ChkEnabled.Checked == true);
			if(i != _MeterThin) { i.Border = ((_ChkBorder.Checked == true) ? BorderType.Line : BorderType.None); }
			i.Colors.BarColor = ((_ChkGreen.Checked == true) ? Color.FromRgb(0x06B025) : null);
			if(i.TextStyle != ProgressMeterTextStyle.NONE) { i.Font = ((_ChkFont.Checked == true) ? (_LargeFont ??= new Font(SystemFont.Bold, 11f)) : SystemFonts.Default()); }
		}
		_MeterMain.TextStyle = (ProgressMeterTextStyle) Math.Max(0, _CboTextStyle.SelectedIndex);

		TextDirection.Set(this, ((_ChkRightToLeft.Checked == true) ? TextFlow.RIGHT_TO_LEFT : TextFlow.INHERIT));
	}


	/// <summary>Handles the Click event of the simulation button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonSimulate_Click(object? sender, EventArgs e)
	{
		_MeterMain.Value = 0;
		_TimerWork.Start();
		SampleLog.Write(_SCENARIO, "Simulated work started.");
	}


	/// <summary>Handles the Elapsed event of the work timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _TimerWork_Elapsed(object? sender, EventArgs e)
	{
		_MeterMain.Increment(1);
		if(_MeterMain.Value >= _MeterMain.Maximum) { _TimerWork.Stop(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_TimerWork.Stop();
			_TimerWork.Dispose();
			_LargeFont?.Dispose();
			_LargeFont = null;
		}

		base.Dispose(disposing);
	}
}
