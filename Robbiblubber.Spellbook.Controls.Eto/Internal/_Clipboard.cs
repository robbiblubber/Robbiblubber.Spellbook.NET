namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class provides clipboard access for the edit commands.</summary>
/// <remarks>Whether the clipboard contains text is cached until the clipboard changes, because the regular updates of the edit
///          commands query it several times a second and the query is synchronous on some platforms.</remarks>
internal static class _Clipboard
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Cached result of <see cref="_ContainsText"/>, NULL if it has to be determined again.</summary>
	private static bool? _HasText = null;

	/// <summary>Determines if the Changed event of the clipboard is hooked.</summary>
	private static bool _Hooked = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the clipboard and hooks its Changed event.</summary>
	/// <returns>Returns the clipboard, or NULL if it is not available.</returns>
	private static Clipboard? _Get()
	{
		Clipboard? rval;

		try
		{
			rval = Clipboard.Instance;
		}
		catch(Exception) { return null; }

		if((rval is not null) && (!_Hooked))
		{
			try
			{
				rval.Changed += _Clipboard_Changed;
				_Hooked = true;
			}
			catch(Exception) {}
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if the clipboard contains text.</summary>
	/// <returns>Returns <c>true</c> if the clipboard contains text, otherwise returns <c>false</c>.</returns>
	internal static bool _ContainsText()
	{
		Clipboard? clipboard;

		if(_Hooked && _HasText.HasValue) { return _HasText.Value; }

		clipboard = _Get();
		try
		{
			_HasText = ((clipboard is not null) && clipboard.ContainsText);
		}
		catch(Exception) { _HasText = false; }

		return _HasText.Value;
	}


	/// <summary>Gets the text on the clipboard.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns <c>true</c> if the clipboard contains text, otherwise returns <c>false</c>.</returns>
	internal static bool _TryGetText(out string text)
	{
		Clipboard? clipboard = _Get();

		text = string.Empty;
		if(clipboard is null) { return false; }

		try
		{
			text = (clipboard.Text ?? string.Empty);
			return (text.Length > 0);
		}
		catch(Exception) { return false; }
	}


	/// <summary>Puts text on the clipboard.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns <c>true</c> if the text has been put on the clipboard, otherwise returns <c>false</c>.</returns>
	internal static bool _TrySetText(string? text)
	{
		Clipboard? clipboard;

		if(string.IsNullOrEmpty(text)) { return false; }

		clipboard = _Get();
		if(clipboard is null) { return false; }

		try
		{
			clipboard.Text = text;
			_HasText = true;
			return true;
		}
		catch(Exception) { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the clipboard.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private static void _Clipboard_Changed(object? sender, EventArgs e)
	{
		_HasText = null;
	}
}
