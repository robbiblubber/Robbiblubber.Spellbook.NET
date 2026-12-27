namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class describes a quote or alert that contains blocks.</summary>
/// <param name="indent">Indentation in units of the font size.</param>
/// <param name="alert">Kind of the alert in upper case, NULL for a quote.</param>
internal sealed class _MarkdownQuote(float indent, string? alert)
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the indentation in units of the font size.</summary>
	internal float _Indent
	{
		get { return indent; }
	}


	/// <summary>Gets the kind of the alert in upper case, NULL for a quote.</summary>
	internal string? _Alert
	{
		get { return alert; }
	}
}
