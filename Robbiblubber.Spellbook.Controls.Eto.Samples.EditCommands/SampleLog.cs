namespace Robbiblubber.Spellbook.Controls.Samples.EditCommands;

using Eto.Forms;



/// <summary>This class writes the log of the sample.</summary>
public static class SampleLog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when a log entry has been written.</summary>
	public static event EventHandler<string>? Written;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the display name of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the name.</returns>
	private static string _Name(Control? control)
	{
		return ((control is null) ? "(none)" : $"{control.ID ?? "?"} ({control.GetType().Name})");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Writes a log entry.</summary>
	/// <param name="message">Message.</param>
	public static void Write(string message)
	{
		Written?.Invoke(null, $"{DateTime.Now:HH:mm:ss.fff}  {message}");
	}


	/// <summary>Gets the available commands of a provider.</summary>
	/// <param name="provider">Provider.</param>
	/// <returns>Returns the commands as text.</returns>
	public static string GetAvailableCommands(EditCommandProvider provider)
	{
		List<string> rval = Enum.GetValues<EditCommand>().Where(m => provider.GetCommand(m).Enabled).Select(m => m.ToString()).ToList();
		return ((rval.Count == 0) ? "(none)" : string.Join(", ", rval));
	}


	/// <summary>Gets the display name of the target of a provider.</summary>
	/// <param name="provider">Provider.</param>
	/// <returns>Returns the name.</returns>
	public static string GetTarget(EditCommandProvider provider)
	{
		return _Name(provider.ActiveControl);
	}


	/// <summary>Logs the events of a provider.</summary>
	/// <param name="provider">Provider.</param>
	public static void Attach(EditCommandProvider provider)
	{
		provider.Executing += (sender, e) => Write($"Executing   {e.Command} on {_Name(e.Control)}");
		provider.Executed += (sender, e) => Write($"Executed    {e.Command} on {_Name(e.Control)}");
		provider.EditStateChanged += (sender, e) => Write($"State       {_Name(provider.ActiveControl)}: {GetAvailableCommands(provider)}");
	}
}
