namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class represents a section of a <see cref="MarkdownView"/>, for example a message of a conversation.</summary>
/// <remarks>Every section is a Markdown document of its own, but a selection can reach over several sections.</remarks>
public sealed class MarkdownSection
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>View.</summary>
	private readonly MarkdownView _View;

	/// <summary>Markdown text.</summary>
	private string _Markdown = string.Empty;

	/// <summary>Position where the last top-level block begins.</summary>
	private int _Tail = 0;

	/// <summary>Determines if the text defines link targets, so that every change can have an effect on the whole text.</summary>
	private bool _References = false;

	/// <summary>Title.</summary>
	private string? _Title = null;

	/// <summary>Determines if the section is highlighted.</summary>
	private bool _Highlighted = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="view">View.</param>
	/// <param name="markdown">Markdown text.</param>
	/// <param name="title">Title, NULL for none.</param>
	/// <param name="highlighted">Determines if the section is highlighted.</param>
	internal MarkdownSection(MarkdownView view, string markdown, string? title, bool highlighted)
	{
		_View = view;
		_Title = title;
		_Highlighted = highlighted;
		_SetMarkdown(markdown);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Blocks.</summary>
	internal readonly List<_MarkdownBlock> _Blocks = new();

	/// <summary>Block of the title, NULL if there is none.</summary>
	internal _MarkdownBlock? _TitleBlock = null;

	/// <summary>Top in the document.</summary>
	internal float _Top = 0f;

	/// <summary>Bottom in the document.</summary>
	internal float _Bottom = 0f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Converts line breaks to <c>\n</c>.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the converted text.</returns>
	private static string _Normalize(string text)
	{
		return text.Replace("\r", string.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the Markdown text and creates the blocks.</summary>
	/// <param name="markdown">Markdown text.</param>
	private void _SetMarkdown(string markdown)
	{
		foreach(_MarkdownBlock i in _Blocks) { i._ClearLayout(); }
		_Blocks.Clear();

		_Markdown = _Normalize(markdown);
		_Blocks.AddRange(_MarkdownBuilder._Build(_Markdown, 0, out _Tail, out _References));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the Markdown text.</summary>
	/// <remarks>Line breaks are returned as <c>\n</c>.</remarks>
	public string Markdown
	{
		get { return _Markdown; }
		set
		{
			_SetMarkdown(value ?? string.Empty);
			_View._UpdateBlocks();
		}
	}


	/// <summary>Gets or sets the title that is shown above the text, NULL for none.</summary>
	public string? Title
	{
		get { return _Title; }
		set
		{
			_Title = value;
			_TitleBlock?._ClearLayout();
			_TitleBlock = null;
			_View._UpdateBlocks();
		}
	}


	/// <summary>Gets or sets if the section has a background of its own.</summary>
	public bool Highlighted
	{
		get { return _Highlighted; }
		set
		{
			_Highlighted = value;
			_View._UpdateBlocks();
		}
	}


	/// <summary>Gets or sets an object with additional information.</summary>
	public object? Tag
	{
		get; set;
	} = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Appends Markdown text.</summary>
	/// <param name="markdown">Markdown text.</param>
	/// <remarks>Only the last block is read and laid out again, so that a text can be appended in small parts while it is received. The
	///          view stays at its end if it has been scrolled there.</remarks>
	public void Append(string markdown)
	{
		if(string.IsNullOrEmpty(markdown)) { return; }

		string text = _Markdown + _Normalize(markdown);
		int start = _Tail;

		if(!_References)
		{
			List<_MarkdownBlock> blocks = _MarkdownBuilder._Build(text.Substring(start), start, out int tail, out bool references);
			if(!references)
			{
				int index = _Blocks.FindIndex(m => m._SourceStart >= start);
				if(index >= 0)
				{
					for(int i = index; i < _Blocks.Count; i++) { _Blocks[i]._ClearLayout(); }
					_Blocks.RemoveRange(index, _Blocks.Count - index);
				}
				_Blocks.AddRange(blocks);
				_Markdown = text;
				_Tail = tail;
				_View._UpdateBlocks();
				return;
			}
		}

		_SetMarkdown(text);
		_View._UpdateBlocks();
	}
}
