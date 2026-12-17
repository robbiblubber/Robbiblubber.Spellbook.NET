namespace Robbiblubber.Spellbook.Controls.Samples.AutoCompletion;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the auto completion sample.</summary>
/// <remarks>The <i>Basics</i> page shows a text box and a text area with the provider defaults and a few settings per control. The
///          <i>SQL</i> page uses a context-sensitive asynchronous source in a rich text area with keyword highlighting, simulated
///          latency and usage ranking. All provider events are written to the log.</remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of log entries.</summary>
	private const int _MAX_LOG_ENTRIES = 2000;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Provider of the basics page.</summary>
	private readonly AutoCompletionProvider _Basics = new();

	/// <summary>Provider of the SQL page.</summary>
	private readonly AutoCompletionProvider _Sql = new();

	/// <summary>Source of the SQL page.</summary>
	private readonly SqlSampleSource _SqlSource = new();

	/// <summary>SQL query.</summary>
	private readonly RichTextArea _TextQuery;

	/// <summary>Latency slider.</summary>
	private readonly Slider _SliderLatency;

	/// <summary>Latency label.</summary>
	private readonly Label _LabelLatency;

	/// <summary>Check box for keyword highlighting.</summary>
	private readonly CheckBox _ChkHighlight;

	/// <summary>Check box for the tracking suspension while highlighting.</summary>
	private readonly CheckBox _ChkSuspend;

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Log list.</summary>
	private readonly ListBox _ListLog;

	/// <summary>Determines if the query is being highlighted.</summary>
	private bool _Highlighting = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MainWindow()
	{
		Title = "Auto Completion Sample";
		ClientSize = new Size(900, 680);
		Padding = new Padding(0);

		SampleImages.Fill(_Basics.Images);
		SampleImages.Fill(_Sql.Images);

		TextBox textCountry = new() { ID = "country" };
		_Basics.SetAutoCompletionEnabled(textCountry, true);
		_Basics.SetSource(textCountry, new AutoCompletionItemSource(SampleData.Countries));

		TextArea textLanguage = new() { ID = "languages", Height = 90, AcceptsTab = false };
		_Basics.SetAutoCompletionEnabled(textLanguage, true);
		_Basics.SetFilterMode(textLanguage, ListFilterMode.SELECT);
		_Basics.SetWordCharacters(textLanguage, "_#+-");
		_Basics.SetSource(textLanguage, new AutoCompletionItemSource(SampleData.CreateLanguageItems()));

		TextBox textType = new() { ID = "types" };
		_Basics.SetAutoCompletionEnabled(textType, true);
		_Basics.SetMatchMode(textType, ListMatchMode.FUZZY);
		_Basics.SetSource(textType, new AutoCompletionItemSource(SampleData.CreateTypeItems()));

		SampleLog.Attach(_Basics, "Basics");

		DynamicLayout basics = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		basics.AddRow(new Label() { Text = "The first box uses the provider defaults (prefix matching, filtered list). The text area overrides the filter mode to SELECT: all items stay visible, the best match is selected. The third box matches fuzzy and shows images and descriptions. Ctrl+Space opens the list at any time.", Wrap = WrapMode.Word });
		basics.AddRow(new Label() { Text = "&Country (prefix, FILTER mode):" });
		basics.AddRow(textCountry);
		basics.AddRow(new Label() { Text = "Programming &languages (multiline, SELECT mode, detail, word characters \"_#+-\"):" });
		basics.AddRow(textLanguage);
		basics.AddRow(new Label() { Text = "&Types of the core library (fuzzy, images, descriptions, italic abstract classes):" });
		basics.AddRow(textType);
		basics.Add(null, yscale: true);

		_TextQuery = new RichTextArea() { ID = "query", Font = Fonts.Monospace(10f), Wrap = false };
		_Sql.SetAutoCompletionEnabled(_TextQuery, true);
		_Sql.SetTriggerCharacters(_TextQuery, ".[");
		_Sql.SetSource(_TextQuery, _SqlSource);
		_TextQuery.Text = "SELECT c.Name, o.Total\nFROM Customers c\nJOIN Orders o ON o.CustomerId = c.CustomerId\nWHERE ";
		_TextQuery.TextChanged += _TextQuery_TextChanged;
		SampleLog.Attach(_Sql, "SQL");

		_LabelLatency = new Label() { VerticalAlignment = VerticalAlignment.Center, Width = 170 };
		_SliderLatency = new Slider() { MinValue = 0, MaxValue = 2000, Value = 0, TickFrequency = 250, SnapToTick = false, Width = 160 };
		_SliderLatency.ValueChanged += _SliderLatency_ValueChanged;
		_UpdateLatencyLabel();

		CheckBox chkThrow = new() { Text = "Source throws an &exception" };
		chkThrow.CheckedChanged += (m, n) => _SqlSource.ThrowException = (chkThrow.Checked == true);

		_ChkHighlight = new CheckBox() { Text = "Keyword &highlighting", Checked = true };
		_ChkHighlight.CheckedChanged += _ChkHighlight_CheckedChanged;

		_ChkSuspend = new CheckBox() { Text = "Use &SuspendTracking" };

		CheckBox chkUsage = new() { Text = "&Usage ranking", Checked = true };
		chkUsage.CheckedChanged += (m, n) => _Sql.UsageRanking = (chkUsage.Checked == true);

		TableLayout options = new() { Spacing = new Size(8, 4), Padding = new Padding(0, 4, 0, 0) };
		options.Rows.Add(new TableRow(_LabelLatency, _SliderLatency, chkThrow, new TableCell(null, true)));
		options.Rows.Add(new TableRow(_ChkHighlight, _ChkSuspend, chkUsage, null));

		TableLayout usage = new() { Spacing = new Size(8, 4), Padding = new Padding(0, 0, 0, 4) };
		usage.Rows.Add(new TableRow(new Button((m, n) => _ExportUsage()) { Text = "E&xport usage" }, new Button((m, n) => _ImportUsage()) { Text = "I&mport usage" },
									new Button((m, n) => { _Sql.UsageHistory.Clear(); SampleLog.Write("SQL", "Usage history cleared."); }) { Text = "Clea&r usage" }, new TableCell(null, true)));

		DynamicLayout sql = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		sql.AddRow(new Label() { Text = "Context-sensitive SQL: tables after FROM/JOIN, columns after \"alias.\", columns, functions and keywords in SELECT/WHERE/ON, keywords elsewhere. \"[\" lists bracketed table names (custom replace range). Functions place the caret between the parentheses. Use the latency slider to test the loading indicator and cancellation.", Wrap = WrapMode.Word });
		sql.AddRow(options);
		sql.AddRow(usage);
		sql.Add(_TextQuery, yscale: true);

		TabControl tabs = new();
		tabs.Pages.Add(new TabPage(basics) { Text = "Basics" });
		tabs.Pages.Add(new TabPage(sql) { Text = "SQL" });

		_ListLog = new ListBox() { Height = 170, Font = Fonts.Monospace(9f) };
		SampleLog.Written += _SampleLog_Written;

		CheckBox chkSelection = new() { Text = "Log se&lection changes" };
		chkSelection.CheckedChanged += (m, n) => SampleLog.LogSelection = (chkSelection.Checked == true);

		_CboTheme = new DropDown() { Width = 160 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ThemeManager.Theme.Id;
		_CboTheme.SelectedIndexChanged += (m, n) => _SelectTheme();

		TableLayout header = new() { Spacing = new Size(8, 4) };
		header.Rows.Add(new TableRow(chkSelection, new Button((m, n) => _ListLog.Items.Clear()) { Text = "Clear l&og" }, new TableCell(null, true),
									 new Label() { Text = "Theme:", VerticalAlignment = VerticalAlignment.Center }, _CboTheme));

		TableLayout bottom = new() { Spacing = new Size(8, 4), Padding = new Padding(12, 4, 12, 8) };
		bottom.Rows.Add(new TableRow(header));
		bottom.Rows.Add(new TableRow(_ListLog));

		TableLayout layout = new();
		layout.Rows.Add(new TableRow(tabs) { ScaleHeight = true });
		layout.Rows.Add(new TableRow(bottom));
		Content = layout;

		_Highlight();
		ThemeManager.Apply(this);

		Closed += (m, n) =>
		{
			SampleLog.Written -= _SampleLog_Written;
			_Basics.Dispose();
			_Sql.Dispose();
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the selected theme.</summary>
	private void _SelectTheme()
	{
		if(_CboTheme.SelectedValue is ListItem item && item.Tag is Theme theme) { ThemeManager.Theme = theme; }
		ThemeManager.Apply(this);
		if(_ChkHighlight.Checked == true) { _Highlight(); }
	}


	/// <summary>Updates the latency label.</summary>
	private void _UpdateLatencyLabel()
	{
		_LabelLatency.Text = $"Simulated latency: {_SliderLatency.Value} ms";
	}


	/// <summary>Highlights the keywords of the query.</summary>
	private void _Highlight()
	{
		if(_Highlighting) { return; }

		_Highlighting = true;
		try
		{
			Theme theme = ThemeManager.GetTheme(_TextQuery);

			using(IDisposable? suspension = ((_ChkSuspend.Checked == true) ? _Sql.SuspendTracking(_TextQuery) : null))
			{
				SqlSampleHighlighter.Highlight(_TextQuery, theme[ThemeColor.FIELD_TEXT], theme.IsDark ? Color.FromRgb(0x6CA8FF) : Colors.RoyalBlue);
			}
		}
		finally { _Highlighting = false; }
	}


	/// <summary>Exports the usage history to the clipboard.</summary>
	private void _ExportUsage()
	{
		string data = _Sql.UsageHistory.Export();
		string[] entries = data.Split('\n', StringSplitOptions.RemoveEmptyEntries);

		if(data.Length == 0)
		{
			SampleLog.Write("SQL", "Usage history is empty.");
			return;
		}

		Clipboard.Instance.Text = data;
		SampleLog.Write("SQL", $"Usage history exported to the clipboard ({entries.Length} entries):");
		foreach(string i in entries) { SampleLog.Write("SQL", "    " + i.Replace('\t', ' ')); }
	}


	/// <summary>Imports the usage history from the clipboard.</summary>
	private void _ImportUsage()
	{
		if(!Clipboard.Instance.ContainsText)
		{
			SampleLog.Write("SQL", "The clipboard does not contain text.");
			return;
		}

		_Sql.UsageHistory.Import(Clipboard.Instance.Text);
		SampleLog.Write("SQL", "Usage history imported from the clipboard.");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ValueChanged event of the latency slider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _SliderLatency_ValueChanged(object? sender, EventArgs e)
	{
		_SqlSource.Latency = _SliderLatency.Value;
		_UpdateLatencyLabel();
	}


	/// <summary>Handles the CheckedChanged event of the highlighting check box.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ChkHighlight_CheckedChanged(object? sender, EventArgs e)
	{
		if(_ChkHighlight.Checked == true)
		{
			_Highlight();
			return;
		}

		using(_Sql.SuspendTracking(_TextQuery))
		{
			SqlSampleHighlighter.Clear(_TextQuery, ThemeManager.GetTheme(_TextQuery)[ThemeColor.FIELD_TEXT]);
		}
	}


	/// <summary>Handles the TextChanged event of the query.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _TextQuery_TextChanged(object? sender, EventArgs e)
	{
		if(_ChkHighlight.Checked == true) { _Highlight(); }
	}


	/// <summary>Handles the Written event of the sample log.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Log entry.</param>
	private void _SampleLog_Written(object? sender, string e)
	{
		Application.Instance.AsyncInvoke(() =>
		{
			_ListLog.Items.Add(e);
			while(_ListLog.Items.Count > _MAX_LOG_ENTRIES) { _ListLog.Items.RemoveAt(0); }
			_ListLog.SelectedIndex = _ListLog.Items.Count - 1;
		});
	}
}
