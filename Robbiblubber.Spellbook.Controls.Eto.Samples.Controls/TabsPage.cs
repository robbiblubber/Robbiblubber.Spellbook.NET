namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the page of the sample that shows the <see cref="ThemedTabControl"/>.</summary>
public sealed class TabsPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scenario name for the log.</summary>
	private const string _SCENARIO = "Tabs";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tab control.</summary>
	private readonly ThemedTabControl _Tabs;

	/// <summary>Alignment selection.</summary>
	private readonly DropDown _CboAlignment;

	/// <summary>Appearance selection.</summary>
	private readonly DropDown _CboAppearance;

	/// <summary>Check box for the enabled state.</summary>
	private readonly CheckBox _ChkEnabled;

	/// <summary>Check box for images.</summary>
	private readonly CheckBox _ChkImages;

	/// <summary>Check box for a large font.</summary>
	private readonly CheckBox _ChkFont;

	/// <summary>Check box for right to left.</summary>
	private readonly CheckBox _ChkRightToLeft;

	/// <summary>Images of the tabs.</summary>
	private readonly Image[] _Images;

	/// <summary>Number of pages created.</summary>
	private int _Created = 0;

	/// <summary>Large font, NULL if it has not been created yet.</summary>
	private Font? _LargeFont = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public TabsPage()
	{
		_Images = new Image[]
		{
			SampleImages.CreateBadge(Colors.RoyalBlue, "G"), SampleImages.CreateBadge(Colors.SeaGreen, "E"), SampleImages.CreateBadge(Colors.DarkOrange, "N"),
			SampleImages.CreateBadge(Colors.MediumPurple, "A"), SampleImages.CreateBadge(Colors.IndianRed, "P")
		};

		_Tabs = new ThemedTabControl();
		_Tabs.Pages.Add(new ThemedTabPage("&General", _CreateGeneralPage()) { ToolTip = "General settings" });
		_Tabs.Pages.Add(new ThemedTabPage("&Editor", _CreateEditorPage()));
		_Tabs.Pages.Add(new ThemedTabPage("&Nested tabs", _CreateNestedPage()));
		_Tabs.Pages.Add(new ThemedTabPage("&Appearance and colors", new Label() { Text = "A page with a long tab text.", Wrap = WrapMode.Word }));
		_Tabs.SelectedIndexChanged += (m, n) => SampleLog.Write(_SCENARIO, $"SelectedIndexChanged   {_Tabs.SelectedIndex}: {_Tabs.SelectedPage?.Text}");

		_CboAlignment = new DropDown() { Width = 120 };
		foreach(string i in Enum.GetNames<ThemedTabAlignment>()) { _CboAlignment.Items.Add(i); }
		_CboAlignment.SelectedIndex = 0;
		_CboAlignment.SelectedIndexChanged += _Options_Changed;

		_CboAppearance = new DropDown() { Width = 140 };
		foreach(string i in Enum.GetNames<ThemedTabAppearance>()) { _CboAppearance.Items.Add(i); }
		_CboAppearance.SelectedIndex = 0;
		_CboAppearance.SelectedIndexChanged += _Options_Changed;

		_ChkEnabled = new CheckBox() { Text = "&Enabled", Checked = true };
		_ChkImages = new CheckBox() { Text = "&Images", Checked = false };
		_ChkFont = new CheckBox() { Text = "&Large font", Checked = false };
		_ChkRightToLeft = new CheckBox() { Text = "&Right to left", Checked = false };
		foreach(CheckBox i in new CheckBox[] { _ChkEnabled, _ChkImages, _ChkFont, _ChkRightToLeft }) { i.CheckedChanged += _Options_Changed; }

		TableLayout options = new() { Spacing = new Size(12, 4) };
		options.Rows.Add(new TableRow(new Label() { Text = "Alignment:", VerticalAlignment = VerticalAlignment.Center }, _CboAlignment,
									  new Label() { Text = "Appearance:", VerticalAlignment = VerticalAlignment.Center }, _CboAppearance, _ChkEnabled, _ChkImages, _ChkFont, _ChkRightToLeft, new TableCell(null, true)));

		TableLayout buttons = new() { Spacing = new Size(8, 4) };
		buttons.Rows.Add(new TableRow(new Button(_ButtonAdd_Click) { Text = "A&dd page" }, new Button(_ButtonRemove_Click) { Text = "Re&move page" },
									  new Button((m, n) => _Tabs.Focus()) { Text = "&Focus tabs" }, new TableCell(null, true)));

		DynamicLayout layout = new() { Padding = new Padding(12), Spacing = new Size(6, 8) };
		layout.AddRow(new Label() { Text = "The tabs are drawn with the colors of the theme. When they do not fit, a button lists all tabs. Ctrl+Tab and Ctrl+Page Down switch pages anywhere in the control; the arrow keys, Home and End work when the tabs have the focus.", Wrap = WrapMode.Word });
		layout.AddRow(options);
		layout.AddRow(buttons);
		layout.Add(_Tabs, yscale: true);
		Content = layout;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the content of the general page.</summary>
	/// <returns>Returns the content.</returns>
	private static Control _CreateGeneralPage()
	{
		TableLayout rval = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		rval.Rows.Add(new TableRow(new Label() { Text = "Name:", VerticalAlignment = VerticalAlignment.Center }, new TableCell(new TextBox() { Text = "DocWelder" }, true)));
		rval.Rows.Add(new TableRow(new Label() { Text = "Author:", VerticalAlignment = VerticalAlignment.Center }, new TextBox()));
		rval.Rows.Add(new TableRow(null, new CheckBox() { Text = "Open the last document on start", Checked = true }));
		rval.Rows.Add(new TableRow() { ScaleHeight = true });

		return rval;
	}


	/// <summary>Creates the content of the editor page.</summary>
	/// <returns>Returns the content.</returns>
	private static Control _CreateEditorPage()
	{
		DynamicLayout rval = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		rval.Add(new TextArea() { Text = "Press Ctrl+Tab in here to switch to the next page." }, yscale: true);

		return rval;
	}


	/// <summary>Creates the content of the page with nested tabs.</summary>
	/// <returns>Returns the content.</returns>
	private static Control _CreateNestedPage()
	{
		ThemedTabControl nested = new() { Appearance = ThemedTabAppearance.BUTTONS };
		nested.Pages.Add(new ThemedTabPage("One", new Panel() { Padding = new Padding(12), Content = new TextBox() { Text = "Ctrl+Tab here switches the inner pages." } }));
		nested.Pages.Add(new ThemedTabPage("Two", new Panel() { Padding = new Padding(12), Content = new Label() { Text = "Second inner page." } }));
		nested.Pages.Add(new ThemedTabPage("Three", new Panel() { Padding = new Padding(12), Content = new Label() { Text = "Third inner page." } }));

		return new Panel() { Padding = new Padding(12), Content = nested };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles changes of the options.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Options_Changed(object? sender, EventArgs e)
	{
		_Tabs.Alignment = (ThemedTabAlignment) Math.Max(0, _CboAlignment.SelectedIndex);
		_Tabs.Appearance = (ThemedTabAppearance) Math.Max(0, _CboAppearance.SelectedIndex);
		_Tabs.Enabled = (_ChkEnabled.Checked == true);
		_Tabs.Font = ((_ChkFont.Checked == true) ? (_LargeFont ??= new Font(SystemFont.Bold, 11f)) : SystemFonts.Default());

		for(int i = 0; i < _Tabs.Pages.Count; i++) { _Tabs.Pages[i].Image = ((_ChkImages.Checked == true) ? _Images[i % _Images.Length] : null); }

		TextDirection.Set(this, ((_ChkRightToLeft.Checked == true) ? TextFlow.RIGHT_TO_LEFT : TextFlow.INHERIT));
	}


	/// <summary>Handles the Click event of the add button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonAdd_Click(object? sender, EventArgs e)
	{
		_Created++;
		ThemedTabPage page = new($"Page {_Created}", new Panel() { Padding = new Padding(12), Content = new Label() { Text = $"Added page {_Created}." } });
		if(_ChkImages.Checked == true) { page.Image = _Images[_Tabs.Pages.Count % _Images.Length]; }

		_Tabs.Pages.Add(page);
		_Tabs.SelectedPage = page;
		SampleLog.Write(_SCENARIO, $"Page added, {_Tabs.Pages.Count} pages.");
	}


	/// <summary>Handles the Click event of the remove button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonRemove_Click(object? sender, EventArgs e)
	{
		if(_Tabs.SelectedIndex < 0) { return; }

		ThemedTabPage page = _Tabs.Pages[_Tabs.SelectedIndex];
		_Tabs.Pages.RemoveAt(_Tabs.SelectedIndex);
		page.Dispose();
		SampleLog.Write(_SCENARIO, $"Page removed, {_Tabs.Pages.Count} pages.");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			foreach(Image i in _Images) { i.Dispose(); }
			_LargeFont?.Dispose();
			_LargeFont = null;
		}

		base.Dispose(disposing);
	}
}
