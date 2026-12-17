namespace Robbiblubber.Spellbook.Controls;

using System.Collections;
using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class implements edit commands for <see cref="GridView"/> and <see cref="TreeGridView"/>.</summary>
/// <remarks><para>Copy copies the selected rows as tab-separated text, one line per row, with the visible columns in display order.
///          Select all, invert selection and clear selection change the row selection.</para>
///          <para>Paste is supported for a <see cref="GridView"/> with editable columns: the lines of the clipboard text are written to
///          the rows from the first selected row on; a single line is written to all selected rows. Text copied from the same grid
///          (with all visible columns) is pasted into the same columns, otherwise the values start at the first editable column. A
///          header line or row number column copied from a spreadsheet is skipped. Text, check box and image text cells are written
///          through their bindings; read-only columns are skipped.</para>
///          <para>While a cell is being edited, the adapter does not handle any command, so the cell editor handles its keys
///          itself.</para></remarks>
public class GridViewEditAdapter: EditAdapter<Grid>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Grids whose editing state is tracked, with their state.</summary>
	private static readonly ConditionalWeakTable<Grid, StrongBox<bool>> _Editing = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Splits a clipboard text into rows and cells.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the rows.</returns>
	internal static string[][] _SplitText(string text)
	{
		string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');

		if(normalized.EndsWith('\n')) { normalized = normalized.Substring(0, normalized.Length - 1); }
		return normalized.Split('\n').Select(m => m.Split('\t')).ToArray();
	}


	/// <summary>Removes a header row and a row header column from pasted rows.</summary>
	/// <param name="rows">Rows.</param>
	/// <param name="headers">Column headers.</param>
	/// <returns>Returns the rows without headers.</returns>
	internal static string[][] _StripHeaders(string[][] rows, IList<string> headers)
	{
		string[][] rval = rows;

		if((rval.Length > 0) && rval.All(m => (m.Length == (headers.Count + 1)) && (m[0].Length == 0)))
		{
			rval = rval.Select(m => m.Skip(1).ToArray()).ToArray();
		}

		if((rval.Length > 1) && rval[0].All(m => headers.Contains(m))) { rval = rval.Skip(1).ToArray(); }

		return rval;
	}


	/// <summary>Gets the text of a cell.</summary>
	/// <param name="column">Column.</param>
	/// <param name="item">Row item.</param>
	/// <returns>Returns the text.</returns>
	internal static string _GetCellText(GridColumn column, object? item)
	{
		try
		{
			return column.DataCell switch
			{
				TextBoxCell m => (m.Binding?.GetValue(item) ?? string.Empty),
				ImageTextCell m => (m.TextBinding?.GetValue(item) ?? string.Empty),
				CheckBoxCell m => (m.Binding?.GetValue(item)?.ToString() ?? string.Empty),
				ComboBoxCell m => (m.Binding?.GetValue(item)?.ToString() ?? string.Empty),
				_ => string.Empty
			};
		}
		catch(Exception) { return string.Empty; }
	}


	/// <summary>Returns if the cells of a column can be written.</summary>
	/// <param name="column">Column.</param>
	/// <returns>Returns <c>true</c> if the column is editable and its cells can be written, otherwise returns <c>false</c>.</returns>
	internal static bool _IsWritable(GridColumn column)
	{
		if((!column.Editable) || (!column.Visible)) { return false; }

		return column.DataCell switch
		{
			TextBoxCell m => (m.Binding is not null),
			ImageTextCell m => (m.TextBinding is not null),
			CheckBoxCell m => (m.Binding is not null),
			_ => false
		};
	}


	/// <summary>Sets the text of a cell.</summary>
	/// <param name="column">Column.</param>
	/// <param name="item">Row item.</param>
	/// <param name="text">Text.</param>
	internal static void _SetCellText(GridColumn column, object? item, string text)
	{
		if(!_IsWritable(column)) { return; }

		try
		{
			switch(column.DataCell)
			{
				case TextBoxCell m:
					m.Binding.SetValue(item, text);
					break;
				case ImageTextCell m:
					m.TextBinding.SetValue(item, text);
					break;
				case CheckBoxCell m:
					if(bool.TryParse(text.Trim(), out bool value)) { m.Binding.SetValue(item, value); }
					break;
			}
		}
		catch(Exception ex) when ((ex is FormatException) || (ex is ArgumentException) || (ex is InvalidCastException) || (ex is InvalidOperationException) || (ex is NotSupportedException)) {}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if a cell of a grid is being edited.</summary>
	/// <param name="control">Grid.</param>
	/// <returns>Returns <c>true</c> if a cell is being edited, otherwise returns <c>false</c>.</returns>
	/// <remarks>The editing state is tracked from the first call on. Some platforms do not report cancelled edits, so the state is also
	///          reset when the grid itself has the focus again.</remarks>
	private static bool _IsEditing(Grid control)
	{
		if(_Editing.TryGetValue(control, out StrongBox<bool>? rval))
		{
			if(rval.Value && _PlatformServices._Current._HasOwnFocus(control)) { rval.Value = false; }
			return rval.Value;
		}

		rval = new StrongBox<bool>(false);
		_Editing.Add(control, rval);
		control.CellEditing += _Grid_CellEditing;
		control.CellEdited += _Grid_CellEdited;

		return false;
	}


	/// <summary>Gets the visible columns of a grid in display order.</summary>
	/// <param name="control">Grid.</param>
	/// <returns>Returns the columns.</returns>
	private static List<GridColumn> _GetColumns(Grid control)
	{
		return control.Columns.Where(m => m.Visible).OrderBy(m => m.DisplayIndex).ToList();
	}


	/// <summary>Gets the items of a grid view.</summary>
	/// <param name="control">Grid view.</param>
	/// <returns>Returns the items.</returns>
	private static IList _GetItems(GridView control)
	{
		if(control.DataStore is IList rval) { return rval; }
		return (control.DataStore?.ToList() ?? new List<object>());
	}


	/// <summary>Gets the selected items of a grid in row order.</summary>
	/// <param name="control">Grid.</param>
	/// <returns>Returns the items.</returns>
	private static List<object?> _GetSelectedItems(Grid control)
	{
		IList items;

		if(control is not GridView view) { return control.SelectedItems.ToList<object?>(); }

		items = _GetItems(view);
		return view.SelectedRows.Where(m => (m >= 0) && (m < items.Count)).Distinct().Order().Select(m => items[m]).ToList();
	}


	/// <summary>Returns if a grid has items.</summary>
	/// <param name="control">Grid.</param>
	/// <returns>Returns <c>true</c> if the grid has items or the number of items is unknown, otherwise returns <c>false</c>.</returns>
	private static bool _HasItems(Grid control)
	{
		if(control is GridView view) { return (view.DataStore?.Any() ?? false); }
		return true;
	}


	/// <summary>Pastes text into a grid view.</summary>
	/// <param name="control">Grid view.</param>
	/// <param name="text">Text.</param>
	private static void _Paste(GridView control, string text)
	{
		List<GridColumn> columns = _GetColumns(control);
		string[][] values = _StripHeaders(_SplitText(text), columns.Select(m => m.HeaderText ?? string.Empty).ToList());
		IList items = _GetItems(control);
		List<int> rows = control.SelectedRows.Where(m => (m >= 0) && (m < items.Count)).Distinct().Order().ToList();
		int first;

		if((rows.Count == 0) || (values.Length == 0)) { return; }

		if((values.Length > 1) || (rows.Count == 1)) { rows = Enumerable.Range(rows[0], Math.Min(values.Length, items.Count - rows[0])).ToList(); }

		first = ((values.Max(m => m.Length) == columns.Count) ? 0 : Math.Max(0, columns.FindIndex(_IsWritable)));

		for(int i = 0; i < rows.Count; i++)
		{
			string[] line = values[i % values.Length];

			for(int j = 0; (j < line.Length) && ((first + j) < columns.Count); j++) { _SetCellText(columns[first + j], items[rows[i]], line[j]); }
		}

		control.ReloadData(rows);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<Grid>                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(Grid control, EditCommand command)
	{
		if((!control.Enabled) || _IsEditing(control)) { return false; }

		return command switch
		{
			EditCommand.COPY => control.SelectedRows.Any(),
			EditCommand.PASTE => ((control is GridView) && control.SelectedRows.Any() && control.Columns.Any(_IsWritable) && _Clipboard._ContainsText()),
			EditCommand.SELECT_ALL => (control.AllowMultipleSelection && _HasItems(control)),
			EditCommand.INVERT_SELECTION => (control.AllowMultipleSelection && (control is GridView) && _HasItems(control)),
			EditCommand.CLEAR_SELECTION => control.SelectedRows.Any(),
			_ => false
		};
	}


	/// <inheritdoc/>
	protected override void _Execute(Grid control, EditCommand command)
	{
		List<GridColumn> columns;
		HashSet<int> selected;
		string text;

		switch(command)
		{
			case EditCommand.COPY:
				columns = _GetColumns(control);
				text = string.Join(Environment.NewLine, _GetSelectedItems(control).Select(m => string.Join("\t", columns.Select(n => _GetCellText(n, m)))));
				_Clipboard._TrySetText(text);
				break;
			case EditCommand.PASTE:
				if(_Clipboard._TryGetText(out text)) { _Paste((GridView) control, text); }
				break;
			case EditCommand.SELECT_ALL:
				control.SelectAll();
				break;
			case EditCommand.INVERT_SELECTION:
				selected = control.SelectedRows.ToHashSet();
				control.SelectedRows = Enumerable.Range(0, _GetItems((GridView) control).Count).Where(m => !selected.Contains(m)).ToList();
				break;
			case EditCommand.CLEAR_SELECTION:
				control.UnselectAll();
				break;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the CellEditing event of tracked grids.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private static void _Grid_CellEditing(object? sender, GridViewCellEventArgs e)
	{
		if((sender is Grid grid) && _Editing.TryGetValue(grid, out StrongBox<bool>? state)) { state.Value = true; }
	}


	/// <summary>Handles the CellEdited event of tracked grids.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private static void _Grid_CellEdited(object? sender, GridViewCellEventArgs e)
	{
		if((sender is Grid grid) && _Editing.TryGetValue(grid, out StrongBox<bool>? state)) { state.Value = false; }
	}
}
