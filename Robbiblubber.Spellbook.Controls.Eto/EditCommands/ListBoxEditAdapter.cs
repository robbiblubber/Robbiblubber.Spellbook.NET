namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements edit commands for <see cref="ListBox"/>.</summary>
/// <remarks>The Eto list box only supports single selection, so the adapter supports copy (the text of the selected item) and clear
///          selection.</remarks>
public class ListBoxEditAdapter: EditAdapter<ListBox>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<ListBox>                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(ListBox control, EditCommand command)
	{
		if(!control.Enabled) { return false; }

		return command switch
		{
			EditCommand.COPY => (control.SelectedIndex >= 0),
			EditCommand.CLEAR_SELECTION => (control.SelectedIndex >= 0),
			_ => false
		};
	}


	/// <inheritdoc/>
	protected override void _Execute(ListBox control, EditCommand command)
	{
		object? item = control.SelectedValue;
		string? text;

		switch(command)
		{
			case EditCommand.COPY:
				try
				{
					text = (control.ItemTextBinding?.GetValue(item) ?? item?.ToString());
				}
				catch(Exception) { text = item?.ToString(); }
				_Clipboard._TrySetText(text);
				break;
			case EditCommand.CLEAR_SELECTION:
				control.SelectedIndex = -1;
				break;
		}
	}
}
