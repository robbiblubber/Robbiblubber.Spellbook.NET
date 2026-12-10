namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;



/// <summary>This class provides data for the <see cref="ExceptionHandler.ExceptionOccurred"/> event.</summary>
/// <remarks>Handlers can suppress the dialog with <see cref="ShowDialog"/>; then <see cref="Action"/> determines what happens. They can
///          add a note to the dialog (<see cref="Note"/>) and a check box (<see cref="Option"/>), whose state
///          <see cref="ExceptionHandler.DialogClosed"/> reports in <see cref="OptionChecked"/>.</remarks>
[SupportedOSPlatform("windows")]
public class ExceptionOccurredEventArgs: EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the exception has occurred, NULL if unknown.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <param name="repeated">Determines if the same exception has been shown a short time ago.</param>
	public ExceptionOccurredEventArgs(Exception exception, string? context, bool canContinue, bool repeated)
	{
		ArgumentNullException.ThrowIfNull(exception);

		Exception = exception;
		Context = context;
		CanContinue = canContinue;
		Repeated = repeated;
		ShowDialog = !repeated;
		Action = (canContinue ? ExceptionAction.CONTINUE : ExceptionAction.EXIT);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the exception.</summary>
	public Exception Exception
	{
		get;
	}


	/// <summary>Gets a short description of where the exception has occurred, NULL if unknown.</summary>
	public string? Context
	{
		get;
	}


	/// <summary>Gets if the application can continue after the exception.</summary>
	public bool CanContinue
	{
		get;
	}


	/// <summary>Gets if the same exception has been shown a short time ago (see <see cref="ExceptionHandler.RepeatInterval"/>).</summary>
	public bool Repeated
	{
		get;
	}


	/// <summary>Gets or sets if the exception dialog is shown; by default it is shown unless the exception is repeated.</summary>
	public bool ShowDialog
	{
		get; set;
	}


	/// <summary>Gets or sets what happens if the dialog is not shown; by default the application continues if it can.</summary>
	/// <remarks>If the application cannot continue, it ends in any case.</remarks>
	public ExceptionAction Action
	{
		get; set;
	}


	/// <summary>Gets or sets a note that the dialog shows below the message of the exception, NULL for none.</summary>
	/// <remarks>For example the component that has caused the exception.</remarks>
	public string? Note
	{
		get; set;
	}


	/// <summary>Gets or sets the text of a check box that the dialog shows below the message, NULL for none.</summary>
	/// <remarks>The check box is not checked when the dialog opens; <see cref="ExceptionHandler.DialogClosed"/> reports its state in
	///          <see cref="OptionChecked"/>.</remarks>
	public string? Option
	{
		get; set;
	}


	/// <summary>Gets or sets if the check box of <see cref="Option"/> has been checked when the dialog was closed.</summary>
	public bool OptionChecked
	{
		get; set;
	}
}
