namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class implements edit commands for <see cref="ThemedTreeView"/>.</summary>
/// <remarks>Copy copies the texts of the selected nodes, one line per node. With <see cref="ThemedTreeView.MultiSelect"/>, select all,
///          invert selection and clear selection change the selection of the visible nodes. While a node label is edited, the commands
///          are handled by the adapter of the text box.</remarks>
public class ThemedTreeViewEditAdapter: EditAdapter<ThemedTreeView>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<ThemedTreeView>                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(ThemedTreeView control, EditCommand command)
	{
		if((!control.Enabled) || control.IsEditing) { return false; }

		return command switch
		{
			EditCommand.COPY => (control.SelectedNodes.Count > 0),
			EditCommand.SELECT_ALL => (control.MultiSelect && (control.Nodes.Count > 0)),
			EditCommand.INVERT_SELECTION => (control.MultiSelect && (control.Nodes.Count > 0)),
			EditCommand.CLEAR_SELECTION => (control.SelectedNodes.Count > 0),
			_ => false
		};
	}


	/// <inheritdoc/>
	protected override void _Execute(ThemedTreeView control, EditCommand command)
	{
		switch(command)
		{
			case EditCommand.COPY:
				_Clipboard._TrySetText(string.Join(Environment.NewLine, control.SelectedNodes.Select(m => m.Text)));
				break;
			case EditCommand.SELECT_ALL:
				control.SelectAll();
				break;
			case EditCommand.INVERT_SELECTION:
				control.InvertSelection();
				break;
			case EditCommand.CLEAR_SELECTION:
				control.ClearSelection();
				break;
		}
	}
}
