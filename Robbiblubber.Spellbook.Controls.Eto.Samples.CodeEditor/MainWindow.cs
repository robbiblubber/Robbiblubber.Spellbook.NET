namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Samples.SignatureHelp;
using Robbiblubber.Spellbook.Controls.Themes;

using System.IO;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the code editor sample.</summary>
/// <remarks>The window shows a <see cref="CodeEditor"/> with SQL colors, auto completion and signature help, switches
///          for its settings and the edit commands in the menu.
///          The status line shows the position of the cursor and how long the last painting took.</remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of lines of the large text.</summary>
	private const int _LARGE_LINES = 50000;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Editor.</summary>
	private readonly MeasuredCodeEditor _Editor = new() { Tokenizer = new SqlSampleTokenizer() };

	/// <summary>Auto completion.</summary>
	private readonly AutoCompletionProvider _Completion = new();

	/// <summary>Signature help.</summary>
	private readonly SignatureHelpProvider _Signatures = new();

	/// <summary>Finds the call at the cursor and recognizes strings and comments.</summary>
	private readonly StatementParser _Parser = new();

	/// <summary>Edit commands.</summary>
	private readonly EditCommandProvider _Commands;

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Position of the cursor.</summary>
	private readonly Label _LabelPosition = new();

	/// <summary>Paint time.</summary>
	private readonly Label _LabelTime = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MainWindow()
	{
		Title = "Code Editor Sample";
		ClientSize = new Size(1000, 680);

		_Commands = new EditCommandProvider(this);
		Menu = new MenuBar(new SubMenuItem()
		{
			Text = "&Edit",
			Items = { _Commands.UndoCommand, _Commands.RedoCommand, new SeparatorMenuItem(), _Commands.CutCommand, _Commands.CopyCommand, _Commands.PasteCommand,
					  new SeparatorMenuItem(), _Commands.SelectAllCommand }
		});

		_CboTheme = new DropDown() { Width = 140 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ThemeManager.Theme.Id;
		_CboTheme.SelectedIndexChanged += (m, n) => _SelectTheme();

		TableLayout header = new() { Spacing = new Size(8, 4), Padding = new Padding(8) };
		header.Rows.Add(new TableRow(new Button((m, n) => _Show(SampleText.SCRIPT)) { Text = "&Script" }, new Button((m, n) => _Show(SampleText.CreateLarge(_LARGE_LINES))) { Text = "50,000 &lines" },
									 new Button((m, n) => _Open()) { Text = "&Open..." },
									 _CreateSwitch("&Word wrap", false, m => _Editor.WordWrap = m), _CreateSwitch("Line &numbers", true, m => _Editor.ShowLineNumbers = m),
									 _CreateSwitch("&Read-only", false, m => _Editor.ReadOnly = m), _CreateSwitch("S&paces for tabs", false, m => _Editor.InsertSpaces = m),
									 new TableCell(null, true), _CboTheme));

		TableLayout footer = new() { Spacing = new Size(16, 4), Padding = new Padding(8, 4) };
		footer.Rows.Add(new TableRow(new TableCell(_LabelPosition, true), _LabelTime));

		TableLayout layout = new();
		layout.Rows.Add(new TableRow(header));
		layout.Rows.Add(new TableRow(_Editor) { ScaleHeight = true });
		layout.Rows.Add(new TableRow(footer));
		Content = layout;

		_Editor.SelectionChanged += (m, n) => _UpdatePosition();
		_Editor.ZoomChanged += (m, n) => _UpdatePosition();
		_Editor.Painted += (m, n) => Application.Instance.AsyncInvoke(_UpdateTime);
		_InitializeCompletion();
		_Show(SampleText.SCRIPT);

		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Connects auto completion and signature help to the editor.</summary>
	/// <remarks>The sources are the ones of the signature help sample, where they work with a text area.</remarks>
	private void _InitializeCompletion()
	{
		SampleImages.Fill(_Completion.Images);
		_Completion.Source = new StatementSource(new SqlSampleSource());
		_Completion.Starting += _Completion_Starting;
		_Completion.SetTriggerCharacters(_Editor, ".[");
		_Completion.SetAutoCompletionEnabled(_Editor, true);

		_Signatures.Source = new SqlSampleSignatureSource();
		_Signatures.Parser = _Parser;
		_Signatures.AutoCompletion = _Completion;
		_Signatures.SetSignatureHelpEnabled(_Editor, true);
	}


	/// <summary>Creates a check box for a setting of the editor.</summary>
	/// <param name="text">Text.</param>
	/// <param name="value">Initial value.</param>
	/// <param name="set">Method that sets the value.</param>
	/// <returns>Returns the check box.</returns>
	private CheckBox _CreateSwitch(string text, bool value, Action<bool> set)
	{
		CheckBox rval = new() { Text = text, Checked = value };

		rval.CheckedChanged += (m, n) => set(rval.Checked == true);
		return rval;
	}


	/// <summary>Shows a text.</summary>
	/// <param name="text">Text.</param>
	private void _Show(string text)
	{
		_Editor.Text = text;
		_Editor.Focus();
	}


	/// <summary>Opens a file.</summary>
	private void _Open()
	{
		using OpenFileDialog dialog = new();
		if(dialog.ShowDialog(this) == DialogResult.Ok) { _Show(File.ReadAllText(dialog.FileName)); }
	}


	/// <summary>Applies the selected theme.</summary>
	private void _SelectTheme()
	{
		if((_CboTheme.SelectedValue is ListItem item) && (item.Tag is Theme theme)) { ThemeManager.Theme = theme; }
		ThemeManager.Apply(this);
	}


	/// <summary>Shows the position of the cursor and the zoom factor.</summary>
	private void _UpdatePosition()
	{
		string selection = ((_Editor.SelectionLength > 0) ? $", {_Editor.SelectionLength:N0} selected" : string.Empty);
		_LabelPosition.Text = $"Line {_Editor.CaretLine + 1:N0} of {_Editor.LineCount:N0}, column {_Editor.CaretColumn + 1:N0}{selection}, zoom {_Editor.Zoom * 100f:0} %";
	}


	/// <summary>Shows the paint time.</summary>
	private void _UpdateTime()
	{
		_LabelTime.Text = $"Painted in {_Editor.PaintTime:0.0} ms";
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Starting event of the auto completion.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>There is no list in strings and comments.</remarks>
	private void _Completion_Starting(object? sender, AutoCompletionStartingEventArgs e)
	{
		if(!_Parser.IsCode(e.Context.Text, e.Context.CaretIndex)) { e.Cancel = true; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Form                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_Signatures.Dispose();
			_Completion.Dispose();
		}
		base.Dispose(disposing);
	}
}
