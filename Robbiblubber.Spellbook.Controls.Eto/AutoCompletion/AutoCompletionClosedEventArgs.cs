namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class provides event arguments for the <see cref="AutoCompletionProvider.Closed"/> event.</summary>
public sealed class AutoCompletionClosedEventArgs: EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="control">Control.</param>
	/// <param name="reason">Close reason.</param>
	/// <param name="exception">Exception that caused the session to end.</param>
	public AutoCompletionClosedEventArgs(TextControl control, AutoCompletionCloseReason reason, Exception? exception = null): base()
	{
		Control = control;
		Reason = reason;
		Exception = exception;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the control.</summary>
	public TextControl Control
	{
		get;
	}


	/// <summary>Gets the reason the session has ended.</summary>
	public AutoCompletionCloseReason Reason
	{
		get;
	}


	/// <summary>Gets the exception that caused the session to end.</summary>
	/// <remarks>This property is only set if <see cref="Reason"/> is <see cref="AutoCompletionCloseReason.ERROR"/>.</remarks>
	public Exception? Exception
	{
		get;
	}
}
