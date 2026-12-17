namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class implements edit commands for <see cref="ThemedComboBox"/>.</summary>
/// <remarks>While the text box of a combo box (<see cref="ThemedComboBoxStyle.COMBO"/>) has the focus, the commands are handled by the
///          adapter of the text box. Otherwise, copy copies the displayed text, and paste selects the item with the text on the
///          clipboard (first line).</remarks>
public class ThemedComboBoxEditAdapter: EditAdapter<ThemedComboBox>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<ThemedComboBox>                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(ThemedComboBox control, EditCommand command)
	{
		if(!control.Enabled) { return false; }

		return command switch
		{
			EditCommand.COPY => (control.Text.Length > 0),
			EditCommand.PASTE => ((!control.ReadOnly) && _Clipboard._ContainsText()),
			_ => false
		};
	}


	/// <inheritdoc/>
	protected override void _Execute(ThemedComboBox control, EditCommand command)
	{
		string text;

		switch(command)
		{
			case EditCommand.COPY:
				_Clipboard._TrySetText(control.Text);
				break;
			case EditCommand.PASTE:
				if(_Clipboard._TryGetText(out text)) { control.Text = TextBoxEditAdapter._FirstLine(text); }
				break;
		}
	}
}
