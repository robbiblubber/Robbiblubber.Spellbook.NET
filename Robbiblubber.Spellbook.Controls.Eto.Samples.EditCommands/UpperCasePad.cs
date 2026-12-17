namespace Robbiblubber.Spellbook.Controls.Samples.EditCommands;

using Eto.Forms;



/// <summary>This class implements a text pad that pastes in upper case.</summary>
/// <remarks>The panel implements <see cref="IEditableBearing"/>: while <see cref="UpperCasePaste"/> is set, its editable object handles
///          the commands and changes paste; otherwise the text box is handled by its adapter.</remarks>
public sealed class UpperCasePad: Panel, IEditableBearing
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text box.</summary>
	private readonly TextBox _TextPad;

	/// <summary>Editable object.</summary>
	private readonly _UpperCaseEditable _Editable;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public UpperCasePad()
	{
		_TextPad = new TextBox() { ID = "_TextPad", PlaceholderText = "Paste here (upper case)" };
		_Editable = new _UpperCaseEditable(_TextPad);
		Content = _TextPad;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if paste converts the text to upper case.</summary>
	public bool UpperCasePaste
	{
		get; set;
	} = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IEditableBearing                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public IEditable? Editable
	{
		get { return (UpperCasePaste ? _Editable : null); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _UpperCaseEditable                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the edit commands of the pad.</summary>
	private sealed class _UpperCaseEditable: IEditable
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Text box.</summary>
		private readonly TextBox _Text;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="text">Text box.</param>
		public _UpperCaseEditable(TextBox text)
		{
			_Text = text;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private properties                                                                                           //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the adapter of the text box.</summary>
		private IEditAdapter? _Adapter
		{
			get { return EditAdapters.Find(_Text); }
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] IEditable                                                                                        //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		public event EventHandler? EditStateChanged
		{
			add {}
			remove {}
		}


		/// <inheritdoc/>
		public bool CanExecute(EditCommand command)
		{
			return (_Adapter?.CanExecute(_Text, command) ?? false);
		}


		/// <inheritdoc/>
		public void Execute(EditCommand command)
		{
			string? text;

			if(!CanExecute(command)) { return; }

			if(command == EditCommand.PASTE)
			{
				text = Clipboard.Instance.Text;
				if(string.IsNullOrEmpty(text)) { return; }

				int start = _Text.Selection.Start;
				string current = _Text.Text ?? string.Empty;
				int length = Math.Max(0, _Text.Selection.Length());
				string paste = text.ToUpperInvariant().Split('\n')[0].TrimEnd('\r');

				_Text.Text = current.Substring(0, start) + paste + current.Substring(Math.Min(current.Length, start + length));
				_Text.CaretIndex = start + paste.Length;
			}
			else { _Adapter?.Execute(_Text, command); }
		}
	}
}
