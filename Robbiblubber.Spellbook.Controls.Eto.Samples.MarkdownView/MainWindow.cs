namespace Robbiblubber.Spellbook.Controls.Samples.MarkdownViewing;

using System.Diagnostics;
using System.IO;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Samples.CodeEditing;
using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the Markdown view sample.</summary>
/// <remarks>The window shows an article or a file, or simulates a conversation whose answers arrive in small parts.</remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of copies of the article in the large text.</summary>
	private const int _LARGE_COPIES = 100;

	/// <summary>Number of characters that arrive at once.</summary>
	private const int _PART_LENGTH = 7;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>View.</summary>
	private readonly MarkdownView _View = new();

	/// <summary>Edit commands.</summary>
	private readonly EditCommandProvider _Commands;

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Status.</summary>
	private readonly Label _LabelStatus = new();

	/// <summary>Timer that simulates the arrival of an answer.</summary>
	private readonly UITimer _Timer = new() { Interval = 0.03 };

	/// <summary>Number of characters that have arrived.</summary>
	private int _Received = 0;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MainWindow()
	{
		Title = "Markdown View Sample";
		ClientSize = new Size(900, 720);

		_Commands = new EditCommandProvider(this);
		Menu = new MenuBar(new SubMenuItem() { Text = "&Edit", Items = { _Commands.CopyCommand, _Commands.SelectAllCommand } });

		_CboTheme = new DropDown() { Width = 140 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ThemeManager.Theme.Id;
		_CboTheme.SelectedIndexChanged += (m, n) => _SelectTheme();

		TableLayout header = new() { Spacing = new Size(8, 4), Padding = new Padding(8) };
		header.Rows.Add(new TableRow(new Button((m, n) => _ShowArticles(1)) { Text = "&Article" }, new Button((m, n) => _ShowArticles(_LARGE_COPIES)) { Text = "&100 articles" },
									 new Button((m, n) => _Open()) { Text = "&Open..." }, new Button((m, n) => _Ask()) { Text = "Ask a &question" }, new TableCell(null, true), _CboTheme));

		TableLayout layout = new();
		layout.Rows.Add(new TableRow(header));
		layout.Rows.Add(new TableRow(_View) { ScaleHeight = true });
		layout.Rows.Add(new TableRow(new Panel() { Content = _LabelStatus, Padding = new Padding(8, 4) }));
		Content = layout;

		_View.BaseDirectory = AppContext.BaseDirectory;
		_View.Tokenizers["sql"] = new SqlSampleTokenizer();
		_View.SelectionChanged += (m, n) => { _LabelStatus.Text = ((_View.SelectionLength > 0) ? $"{_View.SelectionLength:N0} characters selected" : string.Empty); };
		_View.ZoomChanged += (m, n) => { _LabelStatus.Text = $"Zoom {_View.Zoom * 100f:0} %"; };
		_View.LinkClick += (m, n) => { _LabelStatus.Text = $"Link: {n.Url}"; };
		_Timer.Elapsed += (m, n) => _Receive();
		_Show(SampleText.ARTICLE);

		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows a text.</summary>
	/// <param name="markdown">Markdown text.</param>
	private void _Show(string markdown)
	{
		long start = Stopwatch.GetTimestamp();

		_Timer.Stop();
		_View.Markdown = markdown;
		_View.Focus();
		_LabelStatus.Text = $"Read in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:0.0} ms";
	}


	/// <summary>Shows the article of the sample.</summary>
	/// <param name="copies">Number of copies.</param>
	private void _ShowArticles(int copies)
	{
		_View.BaseDirectory = AppContext.BaseDirectory;
		_Show(string.Join("\n\n", Enumerable.Repeat(SampleText.ARTICLE, copies)));
	}


	/// <summary>Opens a file.</summary>
	private void _Open()
	{
		using OpenFileDialog dialog = new();
		if(dialog.ShowDialog(this) != DialogResult.Ok) { return; }

		_View.BaseDirectory = Path.GetDirectoryName(dialog.FileName);
		_Show(File.ReadAllText(dialog.FileName));
	}


	/// <summary>Adds a question and starts the answer.</summary>
	private void _Ask()
	{
		if(_Timer.Started) { return; }
		if((_View.Sections.Count > 0) && (_View.Sections[0].Title is null)) { _View.Clear(); }

		_View.AddSection("How do I get the number of orders **per customer**?", "You", true);
		_View.AddSection(string.Empty, "Joey");
		_View.ScrollToEnd();
		_View.Focus();

		_Received = 0;
		_Timer.Start();
	}


	/// <summary>Appends the next part of the answer.</summary>
	private void _Receive()
	{
		string text = SampleText.ANSWER;
		int count = Math.Min(_PART_LENGTH, text.Length - _Received);

		if(count == 0)
		{
			_Timer.Stop();
			return;
		}

		_View.Append(text.Substring(_Received, count));
		_Received += count;
	}


	/// <summary>Applies the selected theme.</summary>
	private void _SelectTheme()
	{
		if((_CboTheme.SelectedValue is ListItem item) && (item.Tag is Theme theme)) { ThemeManager.Theme = theme; }
		ThemeManager.Apply(this);
	}
}
