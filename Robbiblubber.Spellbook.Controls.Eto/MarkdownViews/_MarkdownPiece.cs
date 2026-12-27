namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class represents the smallest unit of a Markdown document that is laid out: a paragraph, a line of a code block or a
///          table cell.</summary>
/// <remarks>The texts of all pieces, with separators between them, are the text of the view. That is why a selection can start in one
///          piece and end in any other one.</remarks>
internal sealed class _MarkdownPiece
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="block">Block.</param>
	internal _MarkdownPiece(_MarkdownBlock block)
	{
		_Block = block;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Block.</summary>
	internal readonly _MarkdownBlock _Block;

	/// <summary>Text.</summary>
	internal string _Text = string.Empty;

	/// <summary>Styled parts, which cover the whole text.</summary>
	internal readonly List<_MarkdownSpan> _Spans = new();

	/// <summary>Address of the image the piece shows, NULL if the piece is a text. The text of an image is its alternative text.</summary>
	internal string? _Image = null;

	/// <summary>Row in a table.</summary>
	internal int _Row = 0;

	/// <summary>Column in a table.</summary>
	internal int _Column = 0;

	/// <summary>Position in the text of the view.</summary>
	internal int _Start = 0;

	/// <summary>Layout, NULL if the piece is not laid out.</summary>
	internal _LineLayout? _Layout = null;

	/// <summary>Left side in the view.</summary>
	internal float _X = 0f;

	/// <summary>Top relative to the block.</summary>
	internal float _Y = 0f;

	/// <summary>Available width.</summary>
	internal float _Width = 0f;

	/// <summary>Height of a row.</summary>
	internal float _RowHeight = 0f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the position after the text.</summary>
	internal int _End
	{
		get { return _Start + _Text.Length; }
	}


	/// <summary>Gets the height of all rows.</summary>
	internal float _Height
	{
		get { return _RowHeight * (_Layout?._RowCount ?? 1); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the part at a position.</summary>
	/// <param name="index">Position in the text of the piece.</param>
	/// <returns>Returns the part, NULL if there is none.</returns>
	internal _MarkdownSpan? _GetSpan(int index)
	{
		return _Spans.Find(m => (index >= m.Start) && (index < (m.Start + m.Length)));
	}
}
