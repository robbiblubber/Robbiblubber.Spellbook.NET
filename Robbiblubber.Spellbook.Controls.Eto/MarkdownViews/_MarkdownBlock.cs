namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class represents a block of a Markdown document.</summary>
/// <remarks>Nested structures like lists and quotes are resolved: a block knows its indentation, its list marker and the quotes it is
///          part of.</remarks>
internal sealed class _MarkdownBlock
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="kind">Kind.</param>
	internal _MarkdownBlock(_MarkdownBlockKind kind)
	{
		_Kind = kind;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Kind.</summary>
	internal readonly _MarkdownBlockKind _Kind;

	/// <summary>Pieces.</summary>
	internal readonly List<_MarkdownPiece> _Pieces = new();

	/// <summary>Heading level, 0 if the block is not a heading.</summary>
	internal int _Level = 0;

	/// <summary>Indentation in units of the font size.</summary>
	internal float _Indent = 0f;

	/// <summary>List marker, NULL if there is none.</summary>
	internal string? _Marker = null;

	/// <summary>Number of lists the block is part of.</summary>
	internal int _ListDepth = 0;

	/// <summary>Determines if the block follows the previous one without space, like the items of most lists.</summary>
	internal bool _IsTight = false;

	/// <summary>Quotes the block is part of, from the outside to the inside.</summary>
	internal IReadOnlyList<_MarkdownQuote> _Quotes = Array.Empty<_MarkdownQuote>();

	/// <summary>Language of a code block, NULL if it is not known.</summary>
	internal string? _Language = null;

	/// <summary>Alignments of the columns of a table: -1 for left, 0 for centered and 1 for right.</summary>
	internal int[] _Alignments = Array.Empty<int>();

	/// <summary>Position in the Markdown text.</summary>
	internal int _SourceStart = 0;

	/// <summary>Position in the Markdown text after the block.</summary>
	internal int _SourceEnd = 0;

	/// <summary>Section, NULL until the block is shown.</summary>
	internal MarkdownSection? _Section = null;

	/// <summary>Top in the document.</summary>
	internal float _Y = 0f;

	/// <summary>Height.</summary>
	internal float _Height = 0f;

	/// <summary>Space above the block.</summary>
	internal float _Space = 0f;

	/// <summary>Left sides of the columns of a table and the right side of the last one.</summary>
	internal float[] _Columns = Array.Empty<float>();

	/// <summary>Tops of the rows of a table and the bottom of the last one, relative to the block.</summary>
	internal float[] _Rows = Array.Empty<float>();

	/// <summary>Width the block has been laid out for, NULL if it is not laid out.</summary>
	internal float? _LayoutWidth = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Discards the layouts.</summary>
	internal void _ClearLayout()
	{
		_LayoutWidth = null;
		foreach(_MarkdownPiece i in _Pieces)
		{
			i._Layout?.Dispose();
			i._Layout = null;
		}
	}
}
