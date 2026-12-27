namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class holds what an editor knows about a line of its text.</summary>
internal sealed class _EditorLine
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tokens, NULL if they are not available.</summary>
	internal List<CodeToken>? _Tokens = null;

	/// <summary>Tokenizer state at the start of the line, NULL if the line has not been tokenized.</summary>
	internal int? _StartState = null;

	/// <summary>Tokenizer state at the end of the line.</summary>
	internal int _EndState = 0;

	/// <summary>Layout, NULL if the line is not laid out.</summary>
	internal _LineLayout? _Layout = null;

	/// <summary>Number of rows; estimated until the line is laid out. NULL if it is unknown.</summary>
	internal int? _Rows = null;

	/// <summary>Number of columns with expanded tabs, NULL if it is unknown.</summary>
	internal int? _Columns = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Discards the layout.</summary>
	internal void _ClearLayout()
	{
		_Layout?.Dispose();
		_Layout = null;
	}
}
