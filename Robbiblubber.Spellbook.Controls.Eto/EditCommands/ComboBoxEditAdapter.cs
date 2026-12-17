namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements edit commands for <see cref="DropDown"/> and <see cref="ComboBox"/>.</summary>
/// <remarks><para>For an editable <see cref="ComboBox"/>, the commands work on the text box of the combo box like in a
///          <see cref="TextBox"/>, as far as the platform gives access to it (Windows and GTK). Otherwise, copy copies the text of the
///          selected item and paste replaces the text of an editable combo box with the first line of the clipboard text.</para></remarks>
public class ComboBoxEditAdapter: EditAdapter<DropDown>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the displayed text of a drop-down.</summary>
	/// <param name="control">Drop-down.</param>
	/// <returns>Returns the text.</returns>
	private static string _GetText(DropDown control)
	{
		if(control is ComboBox combo) { return (combo.Text ?? string.Empty); }
		if(control.SelectedIndex < 0) { return string.Empty; }

		try
		{
			return (control.ItemTextBinding?.GetValue(control.SelectedValue) ?? control.SelectedValue?.ToString() ?? string.Empty);
		}
		catch(Exception) { return (control.SelectedValue?.ToString() ?? string.Empty); }
	}


	/// <summary>Returns if the text of a drop-down can be edited.</summary>
	/// <param name="control">Drop-down.</param>
	/// <returns>Returns <c>true</c> if the control is an editable combo box, otherwise returns <c>false</c>.</returns>
	private static bool _IsEditable(DropDown control)
	{
		return ((control is ComboBox combo) && (!combo.ReadOnly));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<DropDown>                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(DropDown control, EditCommand command)
	{
		if(!control.Enabled) { return false; }

		if(_IsEditable(control) && (_TextField._Get(control) is _TextField field)) { return TextBoxEditAdapter._CanExecuteText(field, command); }

		return command switch
		{
			EditCommand.COPY => (_GetText(control).Length > 0),
			EditCommand.PASTE => (_IsEditable(control) && _Clipboard._ContainsText()),
			_ => false
		};
	}


	/// <inheritdoc/>
	protected override void _Execute(DropDown control, EditCommand command)
	{
		string text;

		if(_IsEditable(control) && (_TextField._Get(control) is _TextField field))
		{
			TextBoxEditAdapter._ExecuteText(field, command);
			return;
		}

		switch(command)
		{
			case EditCommand.COPY:
				_Clipboard._TrySetText(_GetText(control));
				break;
			case EditCommand.PASTE:
				if(_Clipboard._TryGetText(out text)) { ((ComboBox) control).Text = TextBoxEditAdapter._FirstLine(text); }
				break;
		}
	}
}
