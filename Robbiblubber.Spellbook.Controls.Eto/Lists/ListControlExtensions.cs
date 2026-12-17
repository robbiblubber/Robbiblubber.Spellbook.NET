namespace Robbiblubber.Spellbook.Controls;

using System.Collections;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class provides selection extensions for <see cref="GridView"/>, <see cref="TreeGridView"/> and <see cref="ListBox"/>
///          controls.</summary>
/// <remarks><para>The methods respect the selection mode of the control: on grids that only allow a single selection, inverting the
///          selection has no effect. Eto grids select whole rows, so the methods work on rows; the rows of a tree grid are the visible
///          rows, children of collapsed items are not counted.</para>
///          <para>Selecting all rows is built into Eto (<see cref="Grid.SelectAll"/>). A <see cref="ListBox"/> in Eto has a single
///          selection; the <see cref="ThemedTreeView"/> has its own selection methods.</para></remarks>
public static class ListControlExtensions
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Counts the visible rows of tree grid items.</summary>
	/// <param name="items">Items.</param>
	/// <returns>Returns the number of rows.</returns>
	private static int _CountRows(ITreeGridStore<ITreeGridItem>? items)
	{
		if(items is null) { return 0; }

		int rval = 0;
		for(int i = 0; i < items.Count; i++)
		{
			rval++;
			if(items[i].Expanded && items[i].Expandable) { rval += _CountRows(items[i] as ITreeGridStore<ITreeGridItem>); }
		}
		return rval;
	}


	/// <summary>Finds the row of a tree grid item.</summary>
	/// <param name="items">Items.</param>
	/// <param name="target">Item.</param>
	/// <param name="row">Row of the first item; returns the row after the last visible item.</param>
	/// <returns>Returns the row of the item, -1 if it is not visible.</returns>
	private static int _FindRow(ITreeGridStore<ITreeGridItem>? items, object target, ref int row)
	{
		if(items is null) { return -1; }

		for(int i = 0; i < items.Count; i++)
		{
			ITreeGridItem item = items[i];
			if(ReferenceEquals(item, target)) { return row; }

			row++;
			if(item.Expanded && item.Expandable)
			{
				int rval = _FindRow(item as ITreeGridStore<ITreeGridItem>, target, ref row);
				if(rval >= 0) { return rval; }
			}
		}
		return -1;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// extension methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the number of rows of a grid.</summary>
	/// <param name="control">Grid view or tree grid view.</param>
	/// <returns>Returns the number of rows; for a tree grid view the number of visible rows.</returns>
	public static int GetRowCount(this Grid control)
	{
		return control switch
		{
			GridView grid => grid.DataStore switch
			{
				null => 0,
				ICollection collection => collection.Count,
				IEnumerable items => items.Cast<object>().Count()
			},
			TreeGridView tree => _CountRows(tree.DataStore),
			_ => 0
		};
	}


	/// <summary>Gets the row of the item at a position.</summary>
	/// <param name="control">Grid view or tree grid view.</param>
	/// <param name="location">Position in the control, for example of a mouse event.</param>
	/// <returns>Returns the row, -1 if there is no item at the position.</returns>
	public static int GetRowAt(this Grid control, PointF location)
	{
		switch(control)
		{
			case GridView grid:
				GridCell cell = grid.GetCellAt(location);
				return (((cell is not null) && (cell.Type == GridCellType.Data)) ? cell.RowIndex : -1);
			case TreeGridView tree:
				object? item = _PlatformServices._Current._GetTreeGridItemAt(tree, location);
				if(item is null) { return -1; }

				int row = 0;
				return _FindRow(tree.DataStore, item, ref row);
			default:
				return -1;
		}
	}


	/// <summary>Returns if a grid allows selecting more than one row.</summary>
	/// <param name="control">Grid.</param>
	/// <returns>Returns <c>true</c> if multiple rows can be selected, otherwise returns <c>false</c>.</returns>
	public static bool IsMultiSelect(this Grid control)
	{
		return control.AllowMultipleSelection;
	}


	/// <summary>Clears the selection of a grid.</summary>
	/// <param name="control">Grid.</param>
	public static void ClearSelection(this Grid control)
	{
		control.UnselectAll();
	}


	/// <summary>Clears the selection of a list box.</summary>
	/// <param name="control">List box.</param>
	public static void ClearSelection(this ListBox control)
	{
		control.SelectedIndex = -1;
	}


	/// <summary>Inverts the selection of a grid.</summary>
	/// <param name="control">Grid view or tree grid view.</param>
	/// <remarks>The selection is only inverted if the grid allows selecting more than one row.</remarks>
	public static void InvertSelection(this Grid control)
	{
		int count = control.GetRowCount();
		if((!control.AllowMultipleSelection) || (count == 0)) { return; }

		HashSet<int> selected = new(control.SelectedRows);
		control.SelectedRows = Enumerable.Range(0, count).Where(m => !selected.Contains(m)).ToList();
	}


	/// <summary>Selects the row a context menu is opened for, unless it is part of the selection already.</summary>
	/// <param name="control">Grid view or tree grid view.</param>
	/// <param name="location">Position of the mouse in the control.</param>
	/// <returns>Returns <c>true</c> if the selection has been changed, otherwise returns <c>false</c>.</returns>
	/// <remarks>Call the method when the right mouse button is pressed on the grid (<see cref="Control.MouseDown"/>), so the context
	///          menu applies to what has been clicked. If the clicked row is selected, the selection is kept, so a context menu can apply
	///          to several selected rows. Otherwise the clicked row is selected alone. Clicks outside the rows are ignored.</remarks>
	public static bool SelectForContextMenu(this Grid control, PointF location)
	{
		int row = control.GetRowAt(location);
		if((row < 0) || control.SelectedRows.Contains(row)) { return false; }

		control.SelectedRows = new int[] { row };
		return true;
	}
}
