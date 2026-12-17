namespace Robbiblubber.Spellbook.Controls.Samples.Controls;



/// <summary>This class writes the events of the sample controls to the log of the sample.</summary>
public static class SampleLog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when a log entry has been written.</summary>
	public static event EventHandler<string>? Written;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Writes a log entry.</summary>
	/// <param name="scenario">Scenario.</param>
	/// <param name="message">Message.</param>
	public static void Write(string scenario, string message)
	{
		Written?.Invoke(null, $"{DateTime.Now:HH:mm:ss.fff}  [{scenario}]  {message}");
	}
}
