namespace Robbiblubber.Spellbook.Controls.Samples.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Docking;
using Robbiblubber.Spellbook.Controls.Themes;

using System.IO;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the docking sample.</summary>
/// <remarks><para>The window shows a dock panel with an explorer, a properties pane, an output pane and two documents. Tabs can be
///          dragged to other places, out of the window and back; the buttons save and restore the layout.</para>
///          <para>Each window stands for a connection. All windows share one dock space and the scope of each dock panel is its
///          connection, so the tool panes stay in their own window, while documents can be dragged from one window to another. The
///          properties pane may only dock at the edges or float.</para>
///          <para>The Edit menu uses an <see cref="EditCommandProvider"/>; it works on the focused control of the window, of a
///          floating pane or of an auto-hide pane.</para></remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Dock space shared by all windows.</summary>
	private static readonly DockSpace _Space = new();

	/// <summary>Open windows.</summary>
	private static readonly List<MainWindow> _Windows = new();

	/// <summary>Number of connections that have been opened.</summary>
	private static int _Connections = 0;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Status label.</summary>
	private readonly Label _LabelStatus;

	/// <summary>Explorer pane.</summary>
	private readonly ExplorerPane _Explorer = new();

	/// <summary>Output pane.</summary>
	private readonly OutputPane _Output = new();

	/// <summary>Number of documents that have been created.</summary>
	private static int _Documents = 0;

	/// <summary>Saved layout.</summary>
	private DdnElement? _Layout = null;

	/// <summary>Recently opened files.</summary>
	private readonly RecentFileList _Recent;

	/// <summary>Window layout provider.</summary>
	private readonly WindowLayoutProvider _WindowLayout;

	/// <summary>Edit command provider.</summary>
	private readonly EditCommandProvider _Edit;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="themeId">Identifier of the initial theme, NULL for the automatic theme.</param>
	public MainWindow(string? themeId)
	{
		_Connections++;
		Connection = "Connection " + _Connections.ToString();
		Title = "Spellbook Controls for Eto: Docking - " + Connection;
		Size = new Size(1000, 680);
		Padding = new Padding(0);
		ThemeManager.WindowIcon = SampleIcons.APP;

		if(ThemeManager.Find("green") is null)
		{
			Theme green = new("green", "Green", Theme.DARK);
			green.SetValue(ThemeColor.ACCENT, Color.FromRgb(0x6CCB5F));
			green.SetValue(ThemeColor.BACK, Color.FromRgb(0x1C2420));
			green.SetValue(ThemeColor.FIELD_BACK, Color.FromRgb(0x25302A));
			green.SetValue(ThemeColor.BUTTON_BACK, Color.FromRgb(0x2A362F));
			ThemeManager.Add(green);
		}

		_CboTheme = new DropDown() { Width = 160 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ((ThemeManager.Find(themeId ?? string.Empty) is Theme initial) ? initial.Id : Theme.AUTO.Id);
		_CboTheme.SelectedIndexChanged += (m, n) => _SelectTheme();

		_LabelStatus = new Label() { Wrap = WrapMode.None, VerticalAlignment = VerticalAlignment.Center };

		Dock = new DockPanel() { Space = _Space, Scope = Connection };
		Dock.ActiveContentChanged += (m, n) => _LabelStatus.Text = "Active: " + (n.Content?.Title ?? "none");
		Dock.ContentClosed += (m, n) => _LabelStatus.Text = "Closed: " + n.Content?.Title;
		Dock.ButtonClick += (m, n) => _LabelStatus.Text = n.Content?.Title + ": " + n.Button.Id + (n.Button.Checkable ? (n.Button.Checked ? " (on)" : " (off)") : string.Empty);

		TableLayout toolbar = new() { Spacing = new Size(6, 0), Padding = new Padding(8, 6) };
		toolbar.Rows.Add(new TableRow(new ThemedButton("New connection", (m, n) => NewConnection()) { Image = SampleIcons.DATABASE },
									  new ThemedButton("New document", (m, n) => NewDocument()) { Image = SampleIcons.NEW },
									  new Button((m, n) => Dock.Show(_Output)) { Text = "Output", Image = SampleIcons.OUTPUT },
									  new ThemedButton("Explorer", (m, n) => Dock.Show(_Explorer)),
									  new ThemedButton("Save layout", (m, n) => SaveLayout()),
									  new ThemedButton("Load layout", (m, n) => LoadLayout()),
									  null));

		// The status and the theme selector are shown in a status bar, so the tool bar fits into narrow windows.
		TableLayout statusBar = new() { Spacing = new Size(6, 0), Padding = new Padding(8, 3) };
		statusBar.Rows.Add(new TableRow(new TableCell(_LabelStatus, true),
										new Label() { Text = "Theme:", Wrap = WrapMode.None, VerticalAlignment = VerticalAlignment.Center }, _CboTheme));

		SubMenuItem recent = new() { Text = "&Recent files" };

		_Edit = new EditCommandProvider(this);

		// The menu bar is filled before it is assigned: macOS adds its system menus when the menu bar is assigned, and merges them
		// with menus of the same name only if they exist then. The sample has its own edit and close commands.
		MenuBar menu = new();
		foreach(string i in new string[] { "mac_performClose", "mac_undo", "mac_redo", "mac_cut", "mac_copy", "mac_paste", "mac_delete", "mac_selectAll" })
		{
			if(menu.SystemCommands.FirstOrDefault(m => m.ID == i) is Command command) { menu.SystemCommands.Remove(command); }
		}
		menu.Items.Add(new SubMenuItem() { Text = "&File", Items = { new ButtonMenuItem((m, n) => NewConnection()) { Text = "New &connection", Image = SampleIcons.DATABASE },
																	   new ButtonMenuItem((m, n) => NewDocument()) { Text = "New &document", Image = SampleIcons.NEW, Shortcut = Application.Instance.CommonModifier | Keys.N },
																	   new ButtonMenuItem((m, n) => _OpenFile()) { Text = "&Open...", Shortcut = Application.Instance.CommonModifier | Keys.O },
																	   recent,
																	   new SeparatorMenuItem(),
																	   new ButtonMenuItem() { Text = "&Print", Enabled = false },
																	   new ButtonMenuItem((m, n) => Close()) { Text = "&Close", Shortcut = Application.Instance.CommonModifier | Keys.W } } });
		menu.Items.Add(new SubMenuItem() { Text = "&Edit", Items = { _Edit.UndoCommand, _Edit.RedoCommand, new SeparatorMenuItem(), _Edit.CutCommand, _Edit.CopyCommand, _Edit.PasteCommand, _Edit.DeleteCommand, new SeparatorMenuItem(), _Edit.SelectAllCommand, _Edit.InvertSelectionCommand, _Edit.ClearSelectionCommand } });
		menu.Items.Add(new SubMenuItem() { Text = "&View", Items = { new ButtonMenuItem((m, n) => Dock.Show(_Explorer)) { Text = "&Explorer", Image = SampleIcons.FOLDER },
																	   new ButtonMenuItem((m, n) => Dock.Show(_Output)) { Text = "&Output", Image = SampleIcons.OUTPUT } } });
		Menu = menu;

		TableLayout layout = new();
		layout.Rows.Add(new TableRow(toolbar));
		layout.Rows.Add(new TableRow(Dock) { ScaleHeight = true });
		layout.Rows.Add(new TableRow(statusBar));
		Content = layout;

		Dock.Show(_Explorer);
		Dock.Show(new PropertiesPane());
		Dock.Show(_Output);
		NewDocument();
		NewDocument();

		_Recent = new RecentFileList() { MenuItem = recent, DisplayStyle = RecentFileDisplayStyle.FULL_PATH, AddToSystemRecent = true };
		_Recent.ItemSelected += _Recent_ItemSelected;

		_WindowLayout = new WindowLayoutProvider(this) { LayoutName = "docking" };

		_SelectTheme();
		_Windows.Add(this);
		Closed += (m, n) =>
		{
			_Windows.Remove(this);
			_Recent.Dispose();
			_WindowLayout.Dispose();
			_Edit.Dispose();
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the selected theme.</summary>
	private void _SelectTheme()
	{
		if(_CboTheme.SelectedValue is ListItem item && item.Tag is Theme theme) { ThemeManager.Theme = theme; }
		foreach(MainWindow i in _Windows)
		{
			if(i != this) { i._CboTheme.SelectedKey = _CboTheme.SelectedKey; }
		}
		ThemeManager.Apply(this);
	}


	/// <summary>Returns the form for an identifier of a saved layout.</summary>
	/// <param name="id">Identifier.</param>
	/// <returns>Returns the form.</returns>
	private Form? _Resolve(string id)
	{
		return id switch
		{
			"explorer" => _Explorer,
			"properties" => new PropertiesPane(),
			"output" => _Output,
			_ => null
		};
	}


	/// <summary>Lets the user select a file and opens it.</summary>
	private void _OpenFile()
	{
		using OpenFileDialog dialog = new() { Title = "Open" };

		if(dialog.ShowDialog(this) == DialogResult.Ok) { OpenFile(dialog.FileName); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the name of the connection the window stands for.</summary>
	public string Connection
	{
		get;
	}


	/// <summary>Gets the dock panel.</summary>
	public DockPanel Dock
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Opens a new window for another connection.</summary>
	/// <returns>Returns the window.</returns>
	public MainWindow NewConnection()
	{
		MainWindow rval = new(_CboTheme.SelectedKey) { Location = Location + new Size(60, 60) };
		rval.Show();

		return rval;
	}


	/// <summary>Creates a new document.</summary>
	/// <returns>Returns the document.</returns>
	public DocumentForm NewDocument()
	{
		_Documents++;
		DocumentForm rval = new("Document " + _Documents.ToString() + ".md", "# Document " + _Documents.ToString() + "\n\nDrag the tabs around: to the edges of the window, to the sides of\nother panes, into other tab groups or out of the window.\n");
		Dock.Show(rval);
		Dock.SetScope(rval, DockPanel.ANY_SCOPE);

		return rval;
	}


	/// <summary>Saves the layout.</summary>
	public void SaveLayout()
	{
		_Layout = Dock.SaveLayout();
		_LabelStatus.Text = "Layout saved.";
	}


	/// <summary>Restores the saved layout.</summary>
	public void LoadLayout()
	{
		if(_Layout is null)
		{
			_LabelStatus.Text = "No layout saved.";
			return;
		}

		Dock.LoadLayout(_Layout, _Resolve);
		_LabelStatus.Text = "Layout loaded.";
	}


	/// <summary>Opens a file as document and adds it to the recent files.</summary>
	/// <param name="fileName">File name.</param>
	/// <returns>Returns the document.</returns>
	public DocumentForm OpenFile(string fileName)
	{
		DocumentForm rval = new(Path.GetFileName(fileName), File.ReadAllText(fileName));

		Dock.Show(rval);
		Dock.SetScope(rval, DockPanel.ANY_SCOPE);
		_Recent.Add(fileName);
		_LabelStatus.Text = "Opened " + fileName;

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ItemSelected event of the recent files: opens the file or offers to remove a missing file.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Recent_ItemSelected(object? sender, RecentItemEventArgs e)
	{
		if(e.Available == false)
		{
			e.Remove = (ThemedMessageBox.Show(this, "The file \"" + e.Item.Key + "\" does not exist. Remove it from the list?", "Recent files", MessageBoxButtons.YesNo, MessageBoxType.Question) == DialogResult.Yes);
			return;
		}

		OpenFile(e.Item.Key);
	}
}
