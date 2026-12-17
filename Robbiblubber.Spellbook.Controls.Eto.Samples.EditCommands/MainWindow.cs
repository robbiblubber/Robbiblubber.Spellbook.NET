namespace Robbiblubber.Spellbook.Controls.Samples.EditCommands;

using System.Collections.ObjectModel;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the edit commands sample.</summary>
/// <remarks>The Edit menu, the tool bar and the context menu of the list box use the commands of an <see cref="EditCommandProvider"/>.
///          The commands work on the focused control: text controls, combo boxes, lists, the grid, the themed controls, a panel that
///          changes paste (<see cref="IEditableBearing"/>) and a note board that implements the commands itself
///          (<see cref="IEditable"/>). The log and its buttons are excluded from the commands.</remarks>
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

	/// <summary>Edit command provider.</summary>
	private readonly EditCommandProvider _Provider;

	/// <summary>List box whose delete command is handled by the application.</summary>
	private readonly ListBox _ListCities;

	/// <summary>Check box that lets the application handle delete in the list box.</summary>
	private readonly CheckBox _ChkHandleDelete;

	/// <summary>Upper case pad.</summary>
	private readonly UpperCasePad _Pad;

	/// <summary>Note board.</summary>
	private readonly NoteBoard _NoteBoard;

	/// <summary>Text box for new notes.</summary>
	private readonly TextBox _TextNewNote;

	/// <summary>Label that shows the target of the commands.</summary>
	private readonly Label _LabelTarget;

	/// <summary>Label that shows the available commands.</summary>
	private readonly Label _LabelState;

	/// <summary>Log list.</summary>
	private readonly ListBox _ListLog;

	/// <summary>Menu item for automatic updates.</summary>
	private readonly CheckMenuItem _MenuAutoUpdate;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MainWindow()
	{
		Title = "Edit Commands Sample";
		ClientSize = new Size(1100, 700);

		_Provider = new EditCommandProvider(this);
		_Provider.Querying += _Provider_Querying;
		_Provider.Executing += _Provider_Executing;
		_Provider.EditStateChanged += _Provider_EditStateChanged;

		_ListCities = new ListBox() { ID = "_ListCities", Height = 90 };
		foreach(string i in new[] { "Amsterdam", "Berlin", "Copenhagen", "Dublin", "Edinburgh", "Florence", "Geneva", "Helsinki" }) { _ListCities.Items.Add(i); }

		_ChkHandleDelete = new CheckBox() { Text = "Application handles Delete in the city list", Checked = true };
		_Pad = new UpperCasePad() { ID = "_Pad" };
		_NoteBoard = new NoteBoard() { ID = "_NoteBoard", Height = 80 };
		_TextNewNote = new TextBox() { ID = "_TextNewNote", PlaceholderText = "New note" };
		_LabelTarget = new Label() { Text = "Target: (none)" };
		_LabelState = new Label() { Text = "Available: (none)" };
		_ListLog = new ListBox() { ID = "_ListLog", Height = 90 };

		_MenuAutoUpdate = new CheckMenuItem() { Text = "&Automatic Update", Checked = true };
		_MenuAutoUpdate.CheckedChanged += _MenuAutoUpdate_CheckedChanged;

		Menu = _CreateMenu();
		ToolBar = new ToolBar() { Items = { _Provider.UndoCommand, _Provider.RedoCommand, new SeparatorToolItem(), _Provider.CutCommand, _Provider.CopyCommand, _Provider.PasteCommand, new SeparatorToolItem(), _Provider.SelectAllCommand } };
		Content = _CreateContent();

		_Provider.SetContextMenu(_ListCities, new ContextMenu(_Provider.CopyCommand, _Provider.DeleteCommand, new SeparatorMenuItem(), _Provider.ClearSelectionCommand));
		_Provider.SetEditCommandsEnabled(_ListLog, false);

		SampleLog.Written += _SampleLog_Written;
		SampleLog.Attach(_Provider);

		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the menu.</summary>
	/// <returns>Returns the menu bar.</returns>
	private MenuBar _CreateMenu()
	{
		ButtonMenuItem updateNow = new() { Text = "&Update Now" };
		updateNow.Click += _MenuUpdateNow_Click;

		return new MenuBar()
		{
			Items =
			{
				new SubMenuItem() { Text = "&Edit", Items = { _Provider.UndoCommand, _Provider.RedoCommand, new SeparatorMenuItem(), _Provider.CutCommand, _Provider.CopyCommand, _Provider.PasteCommand, _Provider.DeleteCommand, new SeparatorMenuItem(), _Provider.SelectAllCommand, _Provider.InvertSelectionCommand, _Provider.ClearSelectionCommand } },
				new SubMenuItem() { Text = "&Options", Items = { _MenuAutoUpdate, updateNow } }
			},
			QuitItem = new Command(_MenuExit_Executed) { MenuText = "E&xit", Shortcut = (Application.Instance.CommonModifier | Keys.Q) }
		};
	}


	/// <summary>Creates the content of the window.</summary>
	/// <returns>Returns the content.</returns>
	private Control _CreateContent()
	{
		ComboBox comboEditable = new() { ID = "_ComboEditable", Items = { "Vienna", "Graz", "Linz", "Salzburg", "Innsbruck" }, Text = "Klagenfurt" };
		DropDown dropDown = new() { ID = "_DropDown", Items = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" }, SelectedIndex = 2 };
		ThemedComboBox themedList = new() { ID = "_ThemedList" };
		ThemedComboBox themedCombo = new() { ID = "_ThemedCombo", DropDownStyle = ThemedComboBoxStyle.COMBO, AllowFreeText = true };
		CheckBox chkUpperCase = new() { Text = "Paste in upper case", Checked = true };
		Button buttonAdd = new() { Text = "Add Note" };
		Button buttonCopyLog = new() { Text = "Copy Log" };
		Button buttonClearLog = new() { Text = "Clear Log" };

		foreach(string i in new[] { "Red", "Green", "Blue", "Yellow" })
		{
			themedList.Items.Add(i);
			themedCombo.Items.Add(i);
		}
		themedList.SelectedIndex = 1;

		chkUpperCase.CheckedChanged += (sender, e) => _Pad.UpperCasePaste = (chkUpperCase.Checked == true);
		buttonAdd.Click += _ButtonAdd_Click;
		buttonCopyLog.Click += (sender, e) => Clipboard.Instance.Text = string.Join(Environment.NewLine, _ListLog.Items.Select(m => m.Text));
		buttonClearLog.Click += (sender, e) => _ListLog.Items.Clear();

		TableLayout text = new()
		{
			Spacing = new Size(6, 6),
			Rows =
			{
				new TableRow(new Label() { Text = "Text box:" }, new TextBox() { ID = "_TextBox", Text = "The quick brown fox jumps over the lazy dog." }),
				new TableRow(new Label() { Text = "Text area:" }, new TextArea() { ID = "_TextArea", Text = "Line one\nLine two\nLine three", Height = 80 }),
				new TableRow(new Label() { Text = "Read-only:" }, new TextBox() { ID = "_TextReadOnly", Text = "Copy works, cut and paste do not.", ReadOnly = true }),
				new TableRow(new Label() { Text = "Combo box:" }, comboEditable),
				new TableRow(new Label() { Text = "Drop-down:" }, dropDown),
				new TableRow(new Label() { Text = "Themed text box:" }, new ThemedTextBox() { ID = "_ThemedText", Text = "Themed text" }),
				new TableRow(new Label() { Text = "Themed list:" }, themedList),
				new TableRow(new Label() { Text = "Themed combo:" }, themedCombo),
				new TableRow(new Label() { Text = "Upper case pad:" }, new TableLayout(new TableRow(new TableCell(_Pad, true), chkUpperCase)) { Spacing = new Size(6, 0) }),
				new TableRow(new Label() { Text = "Excluded:" }, _CreateExcluded()),
				null
			}
		};

		TableLayout lists = new()
		{
			Spacing = new Size(6, 6),
			Rows =
			{
				new TableRow(new Label() { Text = "Grid (multiple selection, editable):" }),
				new TableRow(_CreateGrid()) { ScaleHeight = true },
				new TableRow(new Label() { Text = "Tree (multiple selection, F2 edits):" }),
				new TableRow(_CreateTree()) { ScaleHeight = true },
				new TableRow(new Label() { Text = "City list (context menu):" }),
				new TableRow(_ListCities),
				new TableRow(_ChkHandleDelete),
				new TableRow(new Label() { Text = "Note board (IEditable):" }),
				new TableRow(_NoteBoard),
				new TableRow(new TableLayout(new TableRow(new TableCell(_TextNewNote, true), buttonAdd)) { Spacing = new Size(6, 0) })
			}
		};

		return new TableLayout()
		{
			Padding = new Padding(10),
			Spacing = new Size(10, 8),
			Rows =
			{
				new TableRow(new TableLayout(new TableRow(new TableCell(new GroupBox() { Text = "Text", Content = text }, true), new TableCell(new GroupBox() { Text = "Lists", Content = lists }, true)))
				{
					Spacing = new Size(10, 0)
				})
				{ ScaleHeight = true },
				new TableRow(_LabelTarget),
				new TableRow(_LabelState),
				new TableRow(new Panel() { Content = new TableLayout(new TableRow(_ListLog), new TableRow(new StackLayout(buttonCopyLog, buttonClearLog) { Orientation = Orientation.Horizontal, Spacing = 6 })) { Spacing = new Size(0, 6) } })
			}
		};
	}


	/// <summary>Creates a text box that is excluded from the commands.</summary>
	/// <returns>Returns the text box.</returns>
	private TextBox _CreateExcluded()
	{
		TextBox rval = new() { ID = "_TextExcluded", Text = "Edit commands are disabled here; native keys still work." };

		_Provider.SetEditCommandsEnabled(rval, false);
		return rval;
	}


	/// <summary>Creates the grid.</summary>
	/// <returns>Returns the grid.</returns>
	private GridView _CreateGrid()
	{
		ObservableCollection<SampleOrder> orders = new()
		{
			new SampleOrder() { Product = "Notebook", Quantity = 3, Category = "Office", Created = new DateTime(2026, 9, 1, 9, 15, 0) },
			new SampleOrder() { Product = "Pencil", Quantity = 25, Category = "Office", Created = new DateTime(2026, 9, 2, 14, 30, 0) },
			new SampleOrder() { Product = "Coffee", Quantity = 2, Category = "Kitchen", Created = new DateTime(2026, 9, 3, 8, 0, 0) },
			new SampleOrder() { Product = "Monitor", Quantity = 1, Category = "Hardware", Created = new DateTime(2026, 9, 5, 11, 45, 0) },
			new SampleOrder() { Product = "Keyboard", Quantity = 2, Category = "Hardware", Created = new DateTime(2026, 9, 8, 16, 20, 0) },
			new SampleOrder() { Product = "Tea", Quantity = 4, Category = "Kitchen", Created = new DateTime(2026, 9, 9, 10, 5, 0) }
		};
		GridView rval = new() { ID = "_Grid", AllowMultipleSelection = true, DataStore = orders, Height = 130 };

		rval.Columns.Add(new GridColumn() { HeaderText = "Product", Editable = true, Width = 140, DataCell = new TextBoxCell(nameof(SampleOrder.Product)) });
		rval.Columns.Add(new GridColumn()
		{
			HeaderText = "Quantity",
			Editable = true,
			Width = 80,
			DataCell = new TextBoxCell() { Binding = Binding.Property((SampleOrder m) => m.Quantity).Convert(m => m.ToString(), m => (int.TryParse(m, out int value) ? value : 0)) }
		});
		rval.Columns.Add(new GridColumn() { HeaderText = "Category", Editable = true, Width = 110, DataCell = new TextBoxCell(nameof(SampleOrder.Category)) });
		rval.Columns.Add(new GridColumn()
		{
			HeaderText = "Created (read-only)",
			Width = 150,
			DataCell = new TextBoxCell() { Binding = Binding.Property((SampleOrder m) => m.Created).Convert(m => m.ToString("yyyy-MM-dd HH:mm"), m => DateTime.Now) }
		});

		return rval;
	}


	/// <summary>Creates the tree.</summary>
	/// <returns>Returns the tree.</returns>
	private ThemedTreeView _CreateTree()
	{
		ThemedTreeView rval = new() { ID = "_Tree", MultiSelect = true, LabelEdit = true, Height = 110 };
		ThemedTreeNode fruit = new("Fruit");
		ThemedTreeNode vegetables = new("Vegetables");

		foreach(string i in new[] { "Apple", "Banana", "Cherry" }) { fruit.Nodes.Add(new ThemedTreeNode(i)); }
		foreach(string i in new[] { "Carrot", "Leek", "Pepper" }) { vegetables.Nodes.Add(new ThemedTreeNode(i)); }

		rval.Nodes.Add(fruit);
		rval.Nodes.Add(vegetables);
		fruit.Expand();
		vegetables.Expand();

		return rval;
	}


	/// <summary>Returns if the application handles delete for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the application handles delete, otherwise returns <c>false</c>.</returns>
	private bool _IsAppDeleteList(Control? control)
	{
		return ((_ChkHandleDelete.Checked == true) && ReferenceEquals(control, _ListCities));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Querying event of the provider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Provider_Querying(object? sender, EditCommandQueryEventArgs e)
	{
		if((e.Command == EditCommand.DELETE) && _IsAppDeleteList(e.Control)) { e.CanExecute = (_ListCities.SelectedIndex >= 0); }
	}


	/// <summary>Handles the Executing event of the provider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Provider_Executing(object? sender, EditCommandExecuteEventArgs e)
	{
		int index = _ListCities.SelectedIndex;

		if((e.Command != EditCommand.DELETE) || (!_IsAppDeleteList(e.Control)) || (index < 0)) { return; }

		SampleLog.Write($"Handled     _ListCities: application removed '{_ListCities.Items[index].Text}'");
		_ListCities.Items.RemoveAt(index);
		_ListCities.SelectedIndex = Math.Min(index, _ListCities.Items.Count - 1);
		e.Handled = true;
	}


	/// <summary>Handles the EditStateChanged event of the provider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Provider_EditStateChanged(object? sender, EventArgs e)
	{
		_LabelTarget.Text = "Target: " + SampleLog.GetTarget(_Provider);
		_LabelState.Text = "Available: " + SampleLog.GetAvailableCommands(_Provider);
	}


	/// <summary>Handles the Click event of the add button.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonAdd_Click(object? sender, EventArgs e)
	{
		if(string.IsNullOrWhiteSpace(_TextNewNote.Text)) { return; }

		_NoteBoard.AddNote(_TextNewNote.Text.Trim());
		_TextNewNote.Text = string.Empty;
		_TextNewNote.Focus();
	}


	/// <summary>Handles the CheckedChanged event of the automatic update menu item.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuAutoUpdate_CheckedChanged(object? sender, EventArgs e)
	{
		_Provider.AutoUpdate = _MenuAutoUpdate.Checked;
		SampleLog.Write($"Option      AutoUpdate = {_Provider.AutoUpdate}");
	}


	/// <summary>Handles the Click event of the update now menu item.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuUpdateNow_Click(object? sender, EventArgs e)
	{
		_Provider.UpdateItems();
		SampleLog.Write("Option      UpdateItems()");
	}


	/// <summary>Handles the Executed event of the exit command.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuExit_Executed(object? sender, EventArgs e)
	{
		Close();
	}


	/// <summary>Handles the Written event of the sample log.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Log entry.</param>
	private void _SampleLog_Written(object? sender, string e)
	{
		if(IsDisposed) { return; }

		_ListLog.Items.Add(e);
		while(_ListLog.Items.Count > _MAX_LOG_ENTRIES) { _ListLog.Items.RemoveAt(0); }
		_ListLog.SelectedIndex = (_ListLog.Items.Count - 1);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Form                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnClosed(EventArgs e)
	{
		SampleLog.Written -= _SampleLog_Written;
		base.OnClosed(e);
	}
}
