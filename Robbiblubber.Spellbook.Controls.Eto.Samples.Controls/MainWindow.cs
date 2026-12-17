namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the sample.</summary>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of log entries.</summary>
	private const int _MAX_LOG_ENTRIES = 500;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Log list.</summary>
	private readonly ListBox _ListLog;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="page">Index of the page that is shown first.</param>
	public MainWindow(int page = 0)
	{
		Title = "Controls Sample";
		ClientSize = new Size(900, 700);
		Padding = new Padding(0);

		_ListLog = new ListBox() { Height = 150, Font = Fonts.Monospace(9f) };
		SampleLog.Written += _SampleLog_Written;

		TabControl tabs = new();
		tabs.Pages.Add(new TabPage(new ProgressPage()) { Text = "Progress meter" });
		tabs.Pages.Add(new TabPage(new PasswordPage()) { Text = "Password strength" });
		tabs.Pages.Add(new TabPage(new TabsPage()) { Text = "Tab control" });
		tabs.Pages.Add(new TabPage(new ListsPage()) { Text = "List selection" });
		tabs.Pages.Add(new TabPage(new ColorsPage()) { Text = "Colors and themes" });
		tabs.SelectedIndex = Math.Clamp(page, 0, tabs.Pages.Count - 1);

		_CboTheme = new DropDown() { Width = 160 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ThemeManager.Theme.Id;
		_CboTheme.SelectedIndexChanged += (m, n) => _SelectTheme();

		TableLayout header = new() { Spacing = new Size(8, 4) };
		header.Rows.Add(new TableRow(new Button((m, n) => _ListLog.Items.Clear()) { Text = "Clear l&og" }, new TableCell(null, true),
									 new Label() { Text = "Theme:", VerticalAlignment = VerticalAlignment.Center }, _CboTheme));

		TableLayout bottom = new() { Spacing = new Size(8, 4), Padding = new Padding(12, 4, 12, 8) };
		bottom.Rows.Add(new TableRow(header));
		bottom.Rows.Add(new TableRow(_ListLog));

		TableLayout layout = new();
		layout.Rows.Add(new TableRow(tabs) { ScaleHeight = true });
		layout.Rows.Add(new TableRow(bottom));
		Content = layout;

		ThemeManager.Apply(this);

		Closed += (m, n) => SampleLog.Written -= _SampleLog_Written;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the selected theme.</summary>
	private void _SelectTheme()
	{
		if(_CboTheme.SelectedValue is ListItem item && item.Tag is Theme theme) { ThemeManager.Theme = theme; }
		ThemeManager.Apply(this);

		SampleLog.Write("Sample", $"Theme: {ThemeManager.Theme.Name}");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Written event of the sample log.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Log entry.</param>
	private void _SampleLog_Written(object? sender, string e)
	{
		_ListLog.Items.Add(e);
		while(_ListLog.Items.Count > _MAX_LOG_ENTRIES) { _ListLog.Items.RemoveAt(0); }
		_ListLog.SelectedIndex = _ListLog.Items.Count - 1;
	}
}
