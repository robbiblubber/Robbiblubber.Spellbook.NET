namespace Robbiblubber.Spellbook.Controls.Samples.SignatureHelp;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the signature help sample.</summary>
/// <remarks><para>The <i>Basics</i> page demonstrates the signature help on its own, with a C-like parser (strings with escapes, line and
///          block comments), overloads, a variadic parameter, nested calls and wrapping signatures.</para>
///          <para>The <i>SQL</i> page demonstrates the signature help together with the auto completion: inserting a function from the
///          auto completion list starts the signature help, an open auto completion list takes precedence for Escape and the navigation
///          keys, and the signature window inherits the colors of the auto completion provider. The source provides overloads, variadic
///          parameters, a qualifier-dependent user-defined function, a simulated latency and failures. The same parser instance tells
///          the auto completion not to start in comments and strings.</para></remarks>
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

	/// <summary>Signature help provider of the basics page.</summary>
	private readonly SignatureHelpProvider _Basics = new();

	/// <summary>Signature help provider of the SQL page.</summary>
	private readonly SignatureHelpProvider _SqlSignatures = new();

	/// <summary>Auto completion provider of the SQL page.</summary>
	private readonly AutoCompletionProvider _SqlCompletion = new();

	/// <summary>Signature source of the SQL page.</summary>
	private readonly SqlSampleSignatureSource _SignatureSource = new();

	/// <summary>SQL parser, shared by the signature help and the comment and string check of the auto completion.</summary>
	private readonly SignatureCallParser _SqlParser = new() { StringDelimiters = "'\"", LineComment = "--", BlockCommentStart = "/*", BlockCommentEnd = "*/" };

	/// <summary>SQL query.</summary>
	private readonly RichTextArea _TextQuery;

	/// <summary>Latency slider.</summary>
	private readonly Slider _SliderLatency;

	/// <summary>Latency label.</summary>
	private readonly Label _LabelLatency;

	/// <summary>Check box for keyword highlighting.</summary>
	private readonly CheckBox _ChkHighlight;

	/// <summary>Check box for the syntax check of the auto completion.</summary>
	private readonly CheckBox _ChkSyntax;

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
		Title = "Signature Help Sample";
		ClientSize = new Size(900, 700);
		Padding = new Padding(0);

		_ListLog = new ListBox() { Height = 170, Font = Fonts.Monospace(9f) };
		SampleLog.Written += _SampleLog_Written;

		TabControl tabs = new();
		tabs.Pages.Add(new TabPage(_CreateBasicsPage()) { Text = "Basics" });

		_TextQuery = new RichTextArea() { ID = "query", Font = Fonts.Monospace(10f), Wrap = false };
		_LabelLatency = new Label() { VerticalAlignment = VerticalAlignment.Center, Width = 230 };
		_SliderLatency = new Slider() { MinValue = 0, MaxValue = 2000, Value = 0, TickFrequency = 250, SnapToTick = false, Width = 160 };
		_ChkHighlight = new CheckBox() { Text = "Keyword &highlighting", Checked = true };
		_ChkSyntax = new CheckBox() { Text = "No auto &completion in comments and strings", Checked = true };
		tabs.Pages.Add(new TabPage(_CreateSqlPage()) { Text = "SQL" });

		CheckBox chkSelection = new() { Text = "Log se&lection changes", Checked = SampleLog.LogSelection };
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
			_SqlSignatures.Dispose();
			_SqlCompletion.Dispose();
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the basics page.</summary>
	/// <returns>Returns the page content.</returns>
	private Control _CreateBasicsPage()
	{
		_Basics.Source = BasicsSignatures.CreateSource();
		_Basics.Parser = new SignatureCallParser { StringDelimiters = "\"'", EscapeCharacter = '\\', LineComment = "//", BlockCommentStart = "/*", BlockCommentEnd = "*/" };
		SampleLog.Attach(_Basics, "Basics");

		TextBox textLine = new() { ID = "line", Text = "Max(" };
		_Basics.SetSignatureHelpEnabled(textLine, true);

		TextArea textCode = new() { ID = "code", Font = Fonts.Monospace(10f), AcceptsTab = false, Wrap = false };
		textCode.Text = string.Join("\n", new string[]
		{
			"// Type a function call, e.g. Max( or Round(Log(x), 2) or Format(\"{0}\", a, b)",
			"// Functions: Max, Clamp, Substring, Round, Log, Format, Now, CreateRectangle",
			string.Empty,
			"double r = Round(Clamp(value, 0, 1), 2);",
			"string s = Format(\"(a, b) = {0}, {1}\", a, b);",
			string.Empty
		});
		_Basics.SetSignatureHelpEnabled(textCode, true);

		CheckBox chkDescriptions = new() { Text = "Show &descriptions", Checked = _Basics.ShowDescriptions };
		chkDescriptions.CheckedChanged += (m, n) => _Basics.ShowDescriptions = (chkDescriptions.Checked == true);

		CheckBox chkAutoStart = new() { Text = "&Auto start (code box)", Checked = _Basics.GetAutoStart(textCode) };
		chkAutoStart.CheckedChanged += (m, n) => _Basics.SetAutoStart(textCode, chkAutoStart.Checked == true);

		DropDown cboHighlight = new() { Width = 130 };
		foreach(ListHighlightStyle i in Enum.GetValues<ListHighlightStyle>()) { cboHighlight.Items.Add(new ListItem() { Text = i.ToString(), Key = i.ToString() }); }
		cboHighlight.SelectedKey = _Basics.HighlightStyle.ToString();
		cboHighlight.SelectedIndexChanged += (m, n) => { if(Enum.TryParse(cboHighlight.SelectedKey, out ListHighlightStyle style)) { _Basics.HighlightStyle = style; } };

		NumericStepper numWidth = new() { MinValue = 100, MaxValue = 1200, Increment = 50, Value = _Basics.MaximumWidth, Width = 90 };
		numWidth.ValueChanged += (m, n) => _Basics.MaximumWidth = (int) numWidth.Value;

		TableLayout options = new() { Spacing = new Size(8, 4) };
		options.Rows.Add(new TableRow(chkDescriptions, chkAutoStart, new Label() { Text = "Highlight:", VerticalAlignment = VerticalAlignment.Center }, cboHighlight,
									  new Label() { Text = "Maximum width:", VerticalAlignment = VerticalAlignment.Center }, numWidth, new TableCell(null, true)));

		DynamicLayout rval = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		rval.AddRow(new Label() { Text = "Signature help without auto completion. \"(\" and \",\" show the signature of the call at the caret, Ctrl+Shift+Space shows it on demand. Up/Down switch between overloads, Escape closes. Strings and comments are ignored by the parser. The upper box is single-line, the lower box multi-line.", Wrap = WrapMode.Word });
		rval.AddRow(options);
		rval.AddRow(new Label() { Text = "Single &line:" });
		rval.AddRow(textLine);
		rval.AddRow(new Label() { Text = "&Code:" });
		rval.Add(textCode, yscale: true);

		return rval;
	}


	/// <summary>Creates the SQL page.</summary>
	/// <returns>Returns the page content.</returns>
	private Control _CreateSqlPage()
	{
		SampleImages.Fill(_SqlCompletion.Images);
		_SqlCompletion.SetAutoCompletionEnabled(_TextQuery, true);
		_SqlCompletion.SetTriggerCharacters(_TextQuery, ".[");
		_SqlCompletion.SetSource(_TextQuery, new SqlSampleSource());
		_SqlCompletion.Starting += _SqlCompletion_Starting;

		_SqlSignatures.Source = _SignatureSource;
		_SqlSignatures.Parser = _SqlParser;
		_SqlSignatures.AutoCompletion = _SqlCompletion;
		_SqlSignatures.SetSignatureHelpEnabled(_TextQuery, true);

		_TextQuery.Text = string.Join("\n", new string[]
		{
			"-- Try: ROUND(  CONVERT(int, Total,  COALESCE(a, b, c,  dbo.GetCustomerTotal(",
			"SELECT c.Name, SUBSTRING(c.Name, 1, 3), ROUND(SUM(o.Total), 2)",
			"FROM Customers c",
			"JOIN Orders o ON o.CustomerId = c.CustomerId",
			"WHERE "
		});
		_TextQuery.TextChanged += _TextQuery_TextChanged;

		SampleLog.Attach(_SqlSignatures, "SQL");
		SampleLog.Attach(_SqlCompletion, "SQL");

		_SliderLatency.ValueChanged += _SliderLatency_ValueChanged;
		_UpdateLatencyLabel();

		CheckBox chkThrow = new() { Text = "Signature source throws an &exception" };
		chkThrow.CheckedChanged += (m, n) => _SignatureSource.ThrowException = (chkThrow.Checked == true);

		CheckBox chkLink = new() { Text = "Lin&k auto completion", Checked = true };
		chkLink.CheckedChanged += (m, n) => _SqlSignatures.AutoCompletion = ((chkLink.Checked == true) ? _SqlCompletion : null);

		_ChkHighlight.CheckedChanged += _ChkHighlight_CheckedChanged;

		TableLayout options = new() { Spacing = new Size(8, 4) };
		options.Rows.Add(new TableRow(_LabelLatency, _SliderLatency, chkThrow, new TableCell(null, true)));
		options.Rows.Add(new TableRow(chkLink, _ChkHighlight, _ChkSyntax, null));

		DynamicLayout rval = new() { Padding = new Padding(12), Spacing = new Size(6, 6) };
		rval.AddRow(new Label() { Text = "Signature help together with auto completion. Insert a function from the list (e.g. type \"rou\" + Enter): the signature appears. While the list is open, Escape and Up/Down go to the list. Strings and comments (--, /* */) are ignored. dbo.GetCustomerTotal( uses a qualifier-dependent source.", Wrap = WrapMode.Word });
		rval.AddRow(options);
		rval.Add(_TextQuery, yscale: true);

		return rval;
	}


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
		_LabelLatency.Text = $"Signature source latency: {_SliderLatency.Value} ms";
	}


	/// <summary>Highlights the keywords of the query.</summary>
	/// <remarks>The highlighter suspends the tracking of both providers while it changes colors.</remarks>
	private void _Highlight()
	{
		if(_Highlighting) { return; }

		_Highlighting = true;
		try
		{
			Theme theme = ThemeManager.GetTheme(_TextQuery);

			using(_SqlCompletion.SuspendTracking(_TextQuery))
			using(_SqlSignatures.SuspendTracking(_TextQuery))
			{
				SqlSampleHighlighter.Highlight(_TextQuery, theme[ThemeColor.FIELD_TEXT], theme.IsDark ? Color.FromRgb(0x6CA8FF) : Colors.RoyalBlue);
			}
		}
		finally { _Highlighting = false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ValueChanged event of the latency slider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _SliderLatency_ValueChanged(object? sender, EventArgs e)
	{
		_SignatureSource.Latency = _SliderLatency.Value;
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

		using(_SqlCompletion.SuspendTracking(_TextQuery))
		using(_SqlSignatures.SuspendTracking(_TextQuery))
		{
			SqlSampleHighlighter.Clear(_TextQuery, ThemeManager.GetTheme(_TextQuery)[ThemeColor.FIELD_TEXT]);
		}
	}


	/// <summary>Handles the Starting event of the auto completion provider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Cancelling the start is cheaper and quieter than a source that returns no items: no source request, no Closed event.</remarks>
	private void _SqlCompletion_Starting(object? sender, AutoCompletionStartingEventArgs e)
	{
		if((_ChkSyntax.Checked == true) && (_SqlParser.GetSyntaxState(e.Context.Text, e.Context.CaretIndex) != SignatureCallParser.SyntaxState.CODE)) { e.Cancel = true; }
	}


	/// <summary>Handles the TextChanged event of the query.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>This handler is subscribed after the providers, so it runs after their handlers.</remarks>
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
