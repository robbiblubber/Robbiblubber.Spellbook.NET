namespace Robbiblubber.Spellbook.Controls.Samples.Themes;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the themes sample.</summary>
/// <remarks>The window shows the themed controls of the library next to the standard Eto controls, which the theme manager themes
///          with its adapters. The drop-down list switches the theme of the application.</remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Countries of the combo box in combo mode.</summary>
	private static readonly string[] _COUNTRIES = { "Austria", "Belgium", "Bulgaria", "Croatia", "Cyprus", "Czechia", "Denmark", "Estonia", "Finland", "France", "Germany", "Greece", "Hungary", "Ireland", "Italy", "Latvia", "Lithuania", "Luxembourg", "Malta", "Netherlands", "Poland", "Portugal", "Romania", "Slovakia", "Slovenia", "Spain", "Sweden", "Switzerland", "United Kingdom", "United States" };

	/// <summary>Tables found by the search source of the sample.</summary>
	private static readonly string[] _TABLES = { "Customers", "CustomerAddresses", "CustomerContacts", "Orders", "OrderItems", "OrderHistory", "Invoices", "InvoiceItems", "Products", "ProductCategories", "Suppliers", "Shipments", "AuditLog", "Users", "UserRoles" };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme selection.</summary>
	private readonly DropDown _CboTheme;

	/// <summary>Status label.</summary>
	private readonly Label _LabelStatus;

	/// <summary>Check box that enables the themed controls.</summary>
	private readonly ThemedCheckBox _ChkEnabled;

	/// <summary>Panel with the themed controls.</summary>
	private readonly ThemedGroupBox _GroupThemed;

	/// <summary>Panel with the standard controls.</summary>
	private readonly ThemedGroupBox _GroupStandard;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="themeId">Identifier of the initial theme, NULL for the automatic theme.</param>
	public MainWindow(string? themeId)
	{
		Title = "Spellbook Controls for Eto: Themes";
		Padding = new Padding(12);
		MinimumSize = new Size(820, 560);

		Theme green = new("green", "Green", Theme.DARK);
		green.SetValue(ThemeColor.ACCENT, Color.FromRgb(0x6CCB5F));
		green.SetValue(ThemeColor.ACCENT_HOT, Color.FromRgb(0x7FD673));
		green.SetValue(ThemeColor.ACCENT_PRESSED, Color.FromRgb(0x5AB04E));
		green.SetValue(ThemeColor.FIELD_BORDER_FOCUSED, Color.FromRgb(0x6CCB5F));
		green.SetValue(ThemeColor.BACK, Color.FromRgb(0x1C2420));
		green.SetValue(ThemeColor.FIELD_BACK, Color.FromRgb(0x25302A));
		green.SetValue(ThemeColor.BUTTON_BACK, Color.FromRgb(0x2A362F));
		ThemeManager.Add(green);

		_CboTheme = new DropDown() { Width = 200 };
		foreach(Theme i in ThemeManager.Themes) { _CboTheme.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		_CboTheme.SelectedKey = ((ThemeManager.Find(themeId ?? string.Empty) is Theme initial) ? initial.Id : Theme.AUTO.Id);
		_CboTheme.SelectedIndexChanged += _CboTheme_SelectedIndexChanged;

		_LabelStatus = new Label();
		_ChkEnabled = new ThemedCheckBox("&Enabled") { Checked = true, DisplayStyle = ThemedCheckBoxStyle.SWITCH };
		_ChkEnabled.CheckedChanged += _ChkEnabled_CheckedChanged;

		ThemedCheckBox checkRightToLeft = new("&Right to left") { DisplayStyle = ThemedCheckBoxStyle.SWITCH };
		checkRightToLeft.CheckedChanged += (_, __) => TextDirection.Set(this, ((checkRightToLeft.Checked == true) ? TextFlow.RIGHT_TO_LEFT : TextFlow.INHERIT));

		_GroupThemed = new ThemedGroupBox("Themed controls", _CreateThemedControls());
		_GroupStandard = new ThemedGroupBox("Standard Eto controls", _CreateStandardControls());

		ThemedButton buttonOk = new("OK", (_, __) => _LabelStatus.Text = "OK clicked.") { IsDefault = true };
		ThemedButton buttonCancel = new("Cancel", (_, __) => _LabelStatus.Text = "Cancel clicked.") { IsCancel = true };
		ThemedButton buttonDialogs = new("&Dialogs\u2026", _ButtonDialogs_Click);

		TableLayout header = new() { Spacing = new Size(8, 0) };
		header.Rows.Add(new TableRow(new Label() { Text = "Theme:", VerticalAlignment = VerticalAlignment.Center }, _CboTheme, new TableCell(null, true), checkRightToLeft, _ChkEnabled));

		TableLayout footer = new() { Spacing = new Size(8, 0) };
		footer.Rows.Add(new TableRow(buttonDialogs, new TableCell(_LabelStatus, true), buttonOk, buttonCancel));

		TableLayout body = new() { Spacing = new Size(12, 0) };
		body.Rows.Add(new TableRow(new TableCell(_GroupThemed, true), new TableCell(_GroupStandard, true)) { ScaleHeight = true });

		Content = new TableLayout()
		{
			Spacing = new Size(0, 12),
			Rows = { header, new TableRow(body) { ScaleHeight = true }, footer }
		};

		ThemeManager.ThemeChanged += _ThemeManager_ThemeChanged;
		_SelectTheme();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the themed controls.</summary>
	/// <returns>Returns a layout with the controls.</returns>
	private Control _CreateThemedControls()
	{
		ThemedTextBox text = new("Themed text box") { PlaceholderText = "Type something" };
		ThemedTextBox readOnly = new("Read-only text box") { ReadOnly = true };
		ThemedTextBox empty = new() { PlaceholderText = "Placeholder text" };

		ThemedComboBox combo = new() { ShowDetailInDisplay = true, ShowDescriptions = true, FocusStyle = ThemedComboBoxFocusStyle.BORDER | ThemedComboBoxFocusStyle.LINE };
		combo.Items.Add(new ThemedListItem("Customers", _CreateImage(Color.FromRgb(0x3B82F6))) { Detail = "dbo", Description = "All customers with their addresses, contacts and payment terms. Inactive customers are kept for the order history." });
		combo.Items.Add(new ThemedListItem("Orders", _CreateImage(Color.FromRgb(0x22C55E))) { Detail = "sales", Description = "Orders of all customers; an order has one or more order items." });
		combo.Items.Add(new ThemedListItem("Invoices", _CreateImage(Color.FromRgb(0xF59E0B))) { Detail = "sales", FontStyle = FontStyle.Bold });
		combo.Items.Add(new ThemedListItem("Audit log", _CreateImage(Color.FromRgb(0x6B7280))) { Detail = "sys", ForeColor = Color.FromRgb(0xDC2626) });
		for(int i = 1; i <= 20; i++) { combo.Items.Add(new ThemedListItem("Table " + i.ToString(), _CreateImage(Color.FromRgb(0x8B5CF6))) { Detail = "tmp" }); }
		combo.SelectedIndex = 0;
		combo.SelectionChangeCommitted += (_, __) => _LabelStatus.Text = "Combo box: " + combo.Text;

		ThemedComboBox comboReadOnly = new() { ReadOnly = true, Items = { "Read-only combo box", "Second item" }, SelectedIndex = 0 };

		ThemedComboBox comboEdit = new() { DropDownStyle = ThemedComboBoxStyle.COMBO, DefaultImage = _CreateImage(Color.FromRgb(0x9CA3AF)) };
		foreach(string i in _COUNTRIES) { comboEdit.Items.Add(new ThemedListItem(i)); }
		comboEdit.Text = "Austria";
		comboEdit.SelectionChangeCommitted += (_, __) => _LabelStatus.Text = "Combo mode: " + comboEdit.Text + " (index " + comboEdit.SelectedIndex.ToString() + ")";

		ThemedComboBox comboSource = new() { ShowDescriptions = true, DropDownStyle = ThemedComboBoxStyle.COMBO, SearchDelay = 150, HighlightStyle = ListHighlightStyle.COLOR, MatchMode = ListMatchMode.CONTAINS };
		comboSource.SearchSource = new AutoCompletionDelegateSource(_SearchTablesAsync);
		comboSource.ResolveImage += (_, e) => e.Image = ((e.Item is null) ? null : _CreateImage(Color.FromRgb(0x0EA5E9)));
		comboSource.SelectionChangeCommitted += (_, __) => _LabelStatus.Text = "Search source: " + comboSource.Text;

		ThemedTreeView tree = new() { CheckBoxes = true, CascadeChecks = true, MultiSelect = true, LabelEdit = true, AllowNodeDrag = true, AllowDrop = true, Height = 150 };
		ThemedTreeNode tables = tree.Nodes.Add("Tables");
		foreach(string i in new[] { "Customers", "Orders", "Invoices" })
		{
			ThemedTreeNode table = new(i, _CreateImage(Color.FromRgb(0x3B82F6))) { Detail = "table", ToolTip = "Table " + i };
			foreach(string j in new[] { "Id", "Name", "Created" }) { table.Nodes.Add(new ThemedTreeNode(j) { Detail = "column" }); }
			tables.Nodes.Add(table);
		}
		ThemedTreeNode views = tree.Nodes.Add("Views");
		views.Nodes.Add(new ThemedTreeNode("ActiveCustomersWithOpenOrdersAndUnpaidInvoices", _CreateImage(Color.FromRgb(0x22C55E))) { Detail = "view" });
		views.Nodes.Add(new ThemedTreeNode("Statistics") { ShowCheckBox = false, ForeColor = Color.FromRgb(0x6B7280) });
		tables.Expand();
		tree.Nodes[0].Nodes[0].Checked = true;
		tree.AfterCheck += (_, e) => _LabelStatus.Text = "Checked: " + string.Join(", ", tree.GetCheckedNodes().Select(m => m.Text));
		tree.SelectionChanged += (_, __) => _LabelStatus.Text = "Selected: " + string.Join(", ", tree.SelectedNodes.Select(m => m.Text));
		tree.AfterLabelEdit += (_, e) => _LabelStatus.Text = ((e.Label is null) ? "Rename canceled" : ("Renamed " + e.Node.Text + " to " + e.Label));

		ThemedCheckBox check = new("Check box") { Checked = true };
		ThemedCheckBox three = new("Three-state check box") { ThreeState = true, Checked = null };
		ThemedCheckBox toggle = new("Switch") { DisplayStyle = ThemedCheckBoxStyle.SWITCH, Checked = true };
		ThemedCheckBox toggleOff = new("Switch (off)") { DisplayStyle = ThemedCheckBoxStyle.SWITCH };

		ThemedRadioButton radio1 = new("Radio button 1") { Checked = true };
		ThemedRadioButton radio2 = new("Radio button 2");
		ThemedRadioButton radio3 = new("Radio button 3");

		ThemedButton button = new("&Button", (_, __) => _LabelStatus.Text = "Themed button clicked.");
		ThemedButton disabled = new("Disabled") { Enabled = false };

		StackLayout radios = new(radio1, radio2, radio3) { Spacing = 4 };
		StackLayout buttons = new(button, disabled) { Orientation = Orientation.Horizontal, Spacing = 8 };

		return new StackLayout(text, readOnly, empty, combo, comboReadOnly, comboEdit, comboSource, tree, check, three, toggle, toggleOff, radios, buttons)
		{
			Spacing = 8,
			HorizontalContentAlignment = HorizontalAlignment.Stretch
		};
	}


	/// <summary>Searches the sample tables (search source of the combo box in combo mode).</summary>
	/// <param name="context">Search context.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Returns the tables that contain the text, after a short delay that simulates a database query.</returns>
	private static async ValueTask<AutoCompletionResult?> _SearchTablesAsync(AutoCompletionContext context, CancellationToken cancellationToken)
	{
		await Task.Delay(600, cancellationToken);

		List<IAutoCompletionItem> rval = new();
		foreach(string i in _TABLES)
		{
			if(i.Contains(context.Text, StringComparison.OrdinalIgnoreCase)) { rval.Add(new AutoCompletionItem(i) { Detail = "table", Description = "Table " + i + " of the sample database." }); }
		}
		return new AutoCompletionResult(rval);
	}


	/// <summary>Creates a sample image.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns a 16 x 16 image with a rounded square in the color.</returns>
	private static Image _CreateImage(Color color)
	{
		Bitmap rval = new(16, 16, PixelFormat.Format32bppRgba);
		using(Graphics g = new(rval))
		{
			g.AntiAlias = true;
			g.FillPath(color, GraphicsPath.GetRoundRect(new RectangleF(2f, 2f, 12f, 12f), 3f));
			g.DrawPath(new Pen(Color.FromRgb(0x1F2937), 1f), GraphicsPath.GetRoundRect(new RectangleF(2.5f, 2.5f, 11f, 11f), 3f));
		}
		return rval;
	}


	/// <summary>Creates the standard controls.</summary>
	/// <returns>Returns a layout with the controls.</returns>
	private Control _CreateStandardControls()
	{
		TextBox text = new() { Text = "Eto text box" };
		TextArea area = new() { Text = "Eto text area\nwith two lines", Height = 50 };
		CheckBox check = new() { Text = "Eto check box", Checked = true };
		RadioButton radio = new() { Text = "Eto radio button", Checked = true };
		Button button = new() { Text = "Eto button" };
		button.Click += (_, __) => _LabelStatus.Text = "Eto button clicked.";

		DropDown drop = new() { Items = { "Eto drop-down", "Second item" }, SelectedIndex = 0 };
		ListBox list = new() { Items = { "List item 1", "List item 2", "List item 3" }, SelectedIndex = 1, Height = 64 };

		GridView grid = new() { Height = 90, DataStore = new[] { new[] { "Alpha", "1" }, new[] { "Beta", "2" }, new[] { "Gamma", "3" } } };
		grid.Columns.Add(new GridColumn() { HeaderText = "Name", DataCell = new TextBoxCell(0), Width = 140 });
		grid.Columns.Add(new GridColumn() { HeaderText = "Value", DataCell = new TextBoxCell(1), Width = 80 });

		return new StackLayout(new Label() { Text = "Eto label" }, text, area, check, radio, button, drop, list, grid)
		{
			Spacing = 8,
			HorizontalContentAlignment = HorizontalAlignment.Stretch
		};
	}


	/// <summary>Selects the theme of the drop-down list.</summary>
	private void _SelectTheme()
	{
		if(_CboTheme.SelectedValue is ListItem item && item.Tag is Theme theme) { ThemeManager.Theme = theme; }
		ThemeManager.Apply(this);
		_LabelStatus.Text = $"Theme: {ThemeManager.Theme.Name}{(ThemeManager.Theme.IsDark ? " (dark)" : string.Empty)}, grid adapter: {ThemeManager.GetAdapter(typeof(GridView))?.GetType().Name ?? "none"}";
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Click event of the Dialogs button: shows a menu with message boxes and exceptions.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonDialogs_Click(object? sender, EventArgs e)
	{
		const string LONG = "The quick brown fox jumps over the lazy dog. ";

		void result(DialogResult value) { _LabelStatus.Text = ("Message box: " + value + "."); }

		ContextMenu menu = new();
		menu.Items.Add(new ButtonMenuItem((_, __) => result(ThemedMessageBox.Show(this, "The document has been saved.", "Themes"))) { Text = "Information" });
		menu.Items.Add(new ButtonMenuItem((_, __) => result(ThemedMessageBox.Show(this, "Save changes to \"readme.md\"?", "Themes", MessageBoxButtons.YesNoCancel, MessageBoxType.Question))) { Text = "Question" });
		menu.Items.Add(new ButtonMenuItem((_, __) => result(ThemedMessageBox.Show(this, "The file is read-only. Overwrite it anyway?", "Themes", MessageBoxButtons.OKCancel, MessageBoxType.Warning, MessageBoxDefaultButton.Cancel))) { Text = "Warning" });
		menu.Items.Add(new ButtonMenuItem((_, __) => result(ThemedMessageBox.Show(this, "The connection has been lost. Try again?", "Themes", MessageBoxButtons.YesNo, MessageBoxType.Error))) { Text = "Error (Yes/No)" });
		menu.Items.Add(new ButtonMenuItem((_, __) => result(ThemedMessageBox.Show(this, string.Concat(Enumerable.Repeat(LONG, 40)), "Themes"))) { Text = "Long text" });
		menu.Items.Add(new SeparatorMenuItem());
		menu.Items.Add(new ButtonMenuItem((_, __) =>
		{
			try
			{
				throw new InvalidOperationException("The sample has thrown an exception on purpose.");
			}
			catch(Exception ex) { _LabelStatus.Text = ("Exception handler: " + ExceptionHandler.Handle(ex, "Dialogs menu", this) + "."); }
		}) { Text = "Handled exception" });
		menu.Items.Add(new ButtonMenuItem((_, __) => throw new NotSupportedException("Nobody has caught this exception.")) { Text = "Unhandled exception" });
		menu.Items.Add(new ButtonMenuItem((_, __) => Task.Run(() => throw new TimeoutException("A background task has failed.")).Forget("background task")) { Text = "Failed background task" });

		ThemeManager.Apply(menu, this);
		menu.Show((Control) sender!);
	}


	/// <summary>Handles the SelectedIndexChanged event of the theme selection.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CboTheme_SelectedIndexChanged(object? sender, EventArgs e)
	{
		_SelectTheme();
	}


	/// <summary>Handles the CheckedChanged event of the check box that enables the themed controls.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ChkEnabled_CheckedChanged(object? sender, EventArgs e)
	{
		_GroupThemed.Enabled = (_ChkEnabled.Checked == true);
		_GroupStandard.Enabled = (_ChkEnabled.Checked == true);
	}


	/// <summary>Handles the ThemeChanged event of the theme manager.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ThemeManager_ThemeChanged(object? sender, EventArgs e)
	{
		Invalidate(true);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Window                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnClosed(EventArgs e)
	{
		ThemeManager.ThemeChanged -= _ThemeManager_ThemeChanged;
		base.OnClosed(e);
	}
}
