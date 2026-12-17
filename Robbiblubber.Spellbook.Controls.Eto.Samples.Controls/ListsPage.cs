namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the page of the sample that shows the <see cref="ListControlExtensions"/>.</summary>
public sealed class ListsPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scenario name for the log.</summary>
	private const string _SCENARIO = "Lists";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Grid view.</summary>
	private readonly GridView _Grid;

	/// <summary>Tree grid view.</summary>
	private readonly TreeGridView _Tree;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ListsPage()
	{
		_Grid = new GridView() { AllowMultipleSelection = true, DataStore = Enumerable.Range(1, 30).Select(m => new string[] { $"Item {m}", ((m % 3) == 0) ? "Table" : "View" }).ToList() };
		_Grid.Columns.Add(new GridColumn() { HeaderText = "Name", DataCell = new TextBoxCell(0), Width = 160 });
		_Grid.Columns.Add(new GridColumn() { HeaderText = "Type", DataCell = new TextBoxCell(1), Width = 100 });
		_Grid.MouseDown += _Control_MouseDown;
		_Grid.ContextMenu = _CreateMenu(_Grid);

		TreeGridItemCollection items = new();
		for(int i = 1; i <= 4; i++)
		{
			TreeGridItem parent = new($"Schema {i}") { Expanded = (i <= 2) };
			for(int j = 1; j <= 4; j++) { parent.Children.Add(new TreeGridItem($"Table {i}.{j}")); }
			items.Add(parent);
		}
		_Tree = new TreeGridView() { AllowMultipleSelection = true, DataStore = items };
		_Tree.Columns.Add(new GridColumn() { HeaderText = "Object", DataCell = new TextBoxCell(0), Width = 200 });
		_Tree.MouseDown += _Control_MouseDown;
		_Tree.ContextMenu = _CreateMenu(_Tree);

		_Grid.SelectedRowsChanged += (m, n) => SampleLog.Write(_SCENARIO, $"Grid rows: {string.Join(", ", _Grid.SelectedRows.Order())}");
		_Tree.SelectedRowsChanged += (m, n) => SampleLog.Write(_SCENARIO, $"Tree rows: {string.Join(", ", _Tree.SelectedRows.Order())}");

		TableLayout lists = new() { Spacing = new Size(12, 6) };
		lists.Rows.Add(new TableRow(_CreateButtons(_Grid), _CreateButtons(_Tree)));
		lists.Rows.Add(new TableRow(new TableCell(_Grid, true), new TableCell(_Tree, true)) { ScaleHeight = true });

		DynamicLayout layout = new() { Padding = new Padding(12), Spacing = new Size(6, 8) };
		layout.AddRow(new Label() { Text = "Selection extensions for grids. A right click keeps a selection that contains the clicked row, otherwise it selects the clicked row; then the context menu opens. The rows of the tree are the visible rows.", Wrap = WrapMode.Word });
		layout.Add(lists, yscale: true);
		Content = layout;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the buttons for a grid.</summary>
	/// <param name="grid">Grid.</param>
	/// <returns>Returns the buttons.</returns>
	private Control _CreateButtons(Grid grid)
	{
		TableLayout rval = new() { Spacing = new Size(6, 4) };
		rval.Rows.Add(new TableRow(new Button((m, n) => grid.SelectAll()) { Text = "Select all" }, new Button((m, n) => grid.InvertSelection()) { Text = "Invert" },
								   new Button((m, n) => grid.ClearSelection()) { Text = "Clear" }, new Button((m, n) => SampleLog.Write(_SCENARIO, $"{grid.GetType().Name}: {grid.GetRowCount()} rows")) { Text = "Count" }, null));
		return rval;
	}


	/// <summary>Creates the context menu of a grid.</summary>
	/// <param name="grid">Grid.</param>
	/// <returns>Returns the menu.</returns>
	private ContextMenu _CreateMenu(Grid grid)
	{
		ContextMenu rval = new();
		rval.Items.Add(new ButtonMenuItem((m, n) => SampleLog.Write(_SCENARIO, $"Menu for rows {string.Join(", ", grid.SelectedRows.Order())}")) { Text = "Show selected rows" });
		rval.Items.Add(new ButtonMenuItem((m, n) => grid.InvertSelection()) { Text = "Invert selection" });

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the MouseDown event of the grids.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Control_MouseDown(object? sender, MouseEventArgs e)
	{
		if((e.Buttons != MouseButtons.Alternate) || (sender is not Grid grid)) { return; }

		bool changed = grid.SelectForContextMenu(e.Location);
		SampleLog.Write(_SCENARIO, $"Right click on row {grid.GetRowAt(e.Location)}, selection {(changed ? "changed" : "kept")}");
	}
}
