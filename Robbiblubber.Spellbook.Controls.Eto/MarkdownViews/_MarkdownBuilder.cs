namespace Robbiblubber.Spellbook.Controls;

using System.Text;

using Markdig;
using Markdig.Extensions.Alerts;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Helpers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;



/// <summary>This class reads Markdown and creates the blocks of a <see cref="MarkdownView"/>.</summary>
/// <remarks>This is the only class that uses Markdig.</remarks>
internal sealed class _MarkdownBuilder
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Indentation of a list level in units of the font size.</summary>
	private const float _LIST_INDENT = 1.7f;

	/// <summary>Indentation of a quote in units of the font size.</summary>
	private const float _QUOTE_INDENT = 1.2f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Bullets by list level.</summary>
	private static readonly string[] _Bullets = new string[] { "\u2022", "\u25E6", "\u25AA" };

	/// <summary>Parser settings.</summary>
	private static readonly MarkdownPipeline _Pipeline = new MarkdownPipelineBuilder().UsePreciseSourceLocation().UsePipeTables().UseEmphasisExtras(Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Strikethrough)
																					  .UseTaskLists().UseAutoLinks().UseAlertBlocks().Build();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Markdown text.</summary>
	private readonly string _Source;

	/// <summary>Position of the text in the whole Markdown text.</summary>
	private readonly int _Offset;

	/// <summary>Created blocks.</summary>
	private readonly List<_MarkdownBlock> _Blocks = new();

	/// <summary>Indentation of the current block.</summary>
	private float _Indent = 0f;

	/// <summary>Number of lists the current block is part of.</summary>
	private int _ListDepth = 0;

	/// <summary>List marker for the next block, NULL if there is none.</summary>
	private string? _Marker = null;

	/// <summary>Determines if the next block follows without space.</summary>
	private bool _Tight = false;

	/// <summary>Quotes the current block is part of.</summary>
	private _MarkdownQuote[] _Quotes = Array.Empty<_MarkdownQuote>();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="source">Markdown text.</param>
	/// <param name="offset">Position of the text in the whole Markdown text.</param>
	private _MarkdownBuilder(string source, int offset)
	{
		_Source = source;
		_Offset = offset;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the blocks of a Markdown text.</summary>
	/// <param name="source">Markdown text with <c>\n</c> as line breaks.</param>
	/// <param name="offset">Position of the text in the whole Markdown text.</param>
	/// <param name="tail">Returns the position where the last top-level block begins. Text that is appended can only change the blocks from
	///                    there on.</param>
	/// <param name="references">Returns if the text defines link targets, which can be used anywhere in the text.</param>
	/// <returns>Returns the blocks.</returns>
	internal static List<_MarkdownBlock> _Build(string source, int offset, out int tail, out bool references)
	{
		_MarkdownBuilder builder = new(source, offset);
		MarkdownDocument document = Markdown.Parse(source, _Pipeline);
		int last = 0;

		// The definitions are not always part of the blocks.
		references = ((document.GetData(typeof(LinkReferenceDefinitionGroup)) as LinkReferenceDefinitionGroup)?.Links.Count > 0);
		foreach(Block i in document)
		{
			if(i is not LinkReferenceDefinitionGroup) { last = Math.Max(last, i.Span.Start); }
		}
		builder._AddBlocks(document);
		tail = offset + builder._GetLineStart(last);

		return builder._Blocks;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the start of a line.</summary>
	/// <param name="position">Position in the text.</param>
	/// <returns>Returns the position of the first character of the line.</returns>
	private int _GetLineStart(int position)
	{
		return ((position <= 0) ? 0 : (_Source.LastIndexOf('\n', Math.Min(position, _Source.Length) - 1) + 1));
	}


	/// <summary>Adds the blocks of a container.</summary>
	/// <param name="container">Container.</param>
	private void _AddBlocks(ContainerBlock container)
	{
		foreach(Block i in container) { _Add(i); }
	}


	/// <summary>Adds a block with everything it contains.</summary>
	/// <param name="source">Markdown block.</param>
	private void _Add(Block source)
	{
		switch(source)
		{
			case LinkReferenceDefinitionGroup:
				break;
			case HeadingBlock heading:
				_AddText(heading, heading.Level);
				break;
			case CodeBlock code:
				_AddCode(code);
				break;
			case HtmlBlock html:
				_AddHtml(html);
				break;
			case ThematicBreakBlock:
				_AddBlock(_MarkdownBlockKind.RULE, source);
				break;
			case ListBlock list:
				if(_Marker is not null) { _AddEmpty(source); }
				_AddList(list);
				break;
			case QuoteBlock quote:
				_AddQuote(quote);
				break;
			case Table table:
				_AddTable(table);
				break;
			case ContainerBlock container:
				_AddBlocks(container);
				break;
			case LeafBlock leaf:
				if(leaf.Inline is not null) { _AddText(leaf, 0); }
				break;
		}
	}


	/// <summary>Adds an empty text, for example for a list item without content.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddEmpty(Block source)
	{
		_MarkdownBlock block = _AddBlock(_MarkdownBlockKind.TEXT, source);
		block._Pieces.Add(new _MarkdownPiece(block));
	}


	/// <summary>Adds a block with the current indentation, quotes and list marker.</summary>
	/// <param name="kind">Kind.</param>
	/// <param name="source">Markdown block.</param>
	/// <returns>Returns the block.</returns>
	private _MarkdownBlock _AddBlock(_MarkdownBlockKind kind, Block source)
	{
		_MarkdownBlock rval = new(kind)
		{
			_Indent = _Indent, _ListDepth = _ListDepth, _Marker = _Marker, _IsTight = _Tight, _Quotes = _Quotes,
			_SourceStart = _Offset + _GetLineStart(source.Span.Start), _SourceEnd = _Offset + Math.Min(_Source.Length, source.Span.End + 1)
		};

		_Blocks.Add(rval);
		_Marker = null;

		return rval;
	}


	/// <summary>Adds a paragraph or heading.</summary>
	/// <param name="source">Markdown block.</param>
	/// <param name="level">Heading level, 0 for a paragraph.</param>
	private void _AddText(LeafBlock source, int level)
	{
		_MarkdownBlock block = _AddBlock(_MarkdownBlockKind.TEXT, source);

		block._Level = level;
		_AddInlines(block, source.Inline, 0, 0);
	}


	/// <summary>Adds a code block.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddCode(CodeBlock source)
	{
		_MarkdownBlock block = _AddBlock(_MarkdownBlockKind.CODE, source);

		if((source is FencedCodeBlock fenced) && !string.IsNullOrWhiteSpace(fenced.Info)) { block._Language = fenced.Info.Trim(); }
		_AddLines(block, source);
	}


	/// <summary>Adds the lines of a block as they are.</summary>
	/// <param name="block">Block.</param>
	/// <param name="source">Markdown block.</param>
	private void _AddLines(_MarkdownBlock block, LeafBlock source)
	{
		for(int i = 0; i < source.Lines.Count; i++)
		{
			StringSlice line = source.Lines.Lines[i].Slice;
			_MarkdownPiece piece = new(block) { _Text = line.ToString() };

			piece._Spans.Add(new _MarkdownSpan(0, piece._Text.Length, _MarkdownStyle.CODE, null, _Offset + line.Start, _Offset + line.End + 1, false));
			block._Pieces.Add(piece);
		}
		if(block._Pieces.Count == 0) { block._Pieces.Add(new _MarkdownPiece(block)); }
	}


	/// <summary>Adds a block of HTML, which is shown as source text. Comments are left out.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddHtml(HtmlBlock source)
	{
		if(source.Type == HtmlBlockType.Comment) { return; }

		_MarkdownBlock block = _AddBlock(_MarkdownBlockKind.CODE, source);
		block._Language = "html";
		_AddLines(block, source);
	}


	/// <summary>Adds a list.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddList(ListBlock source)
	{
		float indent = _Indent;
		bool tight = _Tight;
		bool first = true;

		_Indent += _LIST_INDENT;
		_ListDepth++;
		foreach(Block i in source)
		{
			if(i is not ListItemBlock item) { continue; }

			TaskList? task = (item.FirstOrDefault() as ParagraphBlock)?.Inline?.FirstChild as TaskList;
			int count = _Blocks.Count;

			_Marker = ((task is not null) ? (task.Checked ? "\u2611" : "\u2610") : (source.IsOrdered ? (item.Order.ToString() + source.OrderedDelimiter) : _Bullets[(_ListDepth - 1) % _Bullets.Length]));
			_Tight = (first ? (tight || (_ListDepth > 1)) : !source.IsLoose);
			first = false;

			if(item.Count == 0) { _AddEmpty(item); }
			foreach(Block j in item)
			{
				_Add(j);
				_Tight = !source.IsLoose;
			}
			if(_Blocks.Count > count) { _Blocks[count]._SourceStart = _Offset + _GetLineStart(item.Span.Start); }
		}

		_Marker = null;
		_Tight = tight;
		_Indent = indent;
		_ListDepth--;
	}


	/// <summary>Adds a quote or an alert.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddQuote(QuoteBlock source)
	{
		_MarkdownQuote[] quotes = _Quotes;
		float indent = _Indent;
		string? alert = ((source is AlertBlock block) ? block.Kind.ToString().ToUpperInvariant() : null);

		_Quotes = quotes.Append(new _MarkdownQuote(indent, alert)).ToArray();
		_Indent += _QUOTE_INDENT;

		if(alert is not null)
		{
			_MarkdownBlock title = _AddBlock(_MarkdownBlockKind.ALERT, source);
			_MarkdownPiece piece = new(title) { _Text = MarkdownViewTexts._GetAlert(alert) };

			title._SourceEnd = title._SourceStart;
			piece._Spans.Add(new _MarkdownSpan(0, piece._Text.Length, _MarkdownStyle.BOLD, null, title._SourceStart, title._SourceStart, false));
			title._Pieces.Add(piece);
		}
		_AddBlocks(source);

		_Quotes = quotes;
		_Indent = indent;
	}


	/// <summary>Adds a table.</summary>
	/// <param name="source">Markdown block.</param>
	private void _AddTable(Table source)
	{
		_MarkdownBlock block = _AddBlock(_MarkdownBlockKind.TABLE, source);
		int columns = source.Max(m => ((m is TableRow row) ? row.Count : 0));
		int index = 0;

		block._Alignments = Enumerable.Range(0, columns).Select(m => _GetAlignment(source, m)).ToArray();
		foreach(Block i in source)
		{
			if(i is not TableRow row) { continue; }

			for(int j = 0; j < columns; j++)
			{
				int count = block._Pieces.Count;

				if((j < row.Count) && (row[j] is TableCell cell))
				{
					foreach(Block k in cell)
					{
						if(k is LeafBlock leaf) { _AddInlines(block, leaf.Inline, index, j); }
					}
				}
				if(block._Pieces.Count == count) { block._Pieces.Add(new _MarkdownPiece(block) { _Row = index, _Column = j }); }
			}
			index++;
		}
	}


	/// <summary>Gets the alignment of a table column.</summary>
	/// <param name="source">Markdown block.</param>
	/// <param name="column">Column index.</param>
	/// <returns>Returns -1 for left, 0 for centered and 1 for right.</returns>
	private static int _GetAlignment(Table source, int column)
	{
		TableColumnAlign? align = ((column < source.ColumnDefinitions.Count) ? source.ColumnDefinitions[column].Alignment : null);
		return ((align == TableColumnAlign.Center) ? 0 : ((align == TableColumnAlign.Right) ? 1 : -1));
	}


	/// <summary>Adds the pieces of a text; a hard line break begins a new piece.</summary>
	/// <param name="block">Block.</param>
	/// <param name="source">Markdown inlines.</param>
	/// <param name="row">Row in a table.</param>
	/// <param name="column">Column in a table.</param>
	private void _AddInlines(_MarkdownBlock block, ContainerInline? source, int row, int column)
	{
		_Writer writer = new(this, block, row, column);

		if(source is not null) { writer._Add(source, _MarkdownStyle.NONE, null, null); }
		writer._Finish(false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Writer                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class creates the pieces of a text.</summary>
	/// <param name="builder">Builder.</param>
	/// <param name="block">Block.</param>
	/// <param name="row">Row in a table.</param>
	/// <param name="column">Column in a table.</param>
	private sealed class _Writer(_MarkdownBuilder builder, _MarkdownBlock block, int row, int column)
	{
		/// <summary>Text of the current piece.</summary>
		private readonly StringBuilder _Text = new();

		/// <summary>Current piece.</summary>
		private _MarkdownPiece _Piece = new(block) { _Row = row, _Column = column };

		/// <summary>Determines if an image has been added.</summary>
		private bool _Added = false;


		/// <summary>Adds a text.</summary>
		/// <param name="text">Text.</param>
		/// <param name="style">Style.</param>
		/// <param name="link">Link target, NULL if the text is not a link.</param>
		/// <param name="source">Inline that is copied as Markdown.</param>
		/// <param name="exact">Determines if the characters are the same in the Markdown text.</param>
		private void _Write(string text, _MarkdownStyle style, string? link, Inline source, bool exact)
		{
			if(text.Length == 0) { return; }

			_Piece._Spans.Add(new _MarkdownSpan(_Text.Length, text.Length, style, link, builder._Offset + source.Span.Start, builder._Offset + source.Span.End + 1, exact));
			_Text.Append(text);
		}


		/// <summary>Adds inlines.</summary>
		/// <param name="container">Container.</param>
		/// <param name="style">Style.</param>
		/// <param name="link">Link target, NULL if the text is not a link.</param>
		/// <param name="outer">Outermost inline that can only be copied as a whole, NULL if there is none.</param>
		internal void _Add(ContainerInline container, _MarkdownStyle style, string? link, Inline? outer)
		{
			foreach(Inline i in container)
			{
				Inline source = (outer ?? i);

				switch(i)
				{
					case LiteralInline literal:
						string text = literal.Content.ToString();
						_Write(text, style, link, source, (outer is null) && (text.Length == literal.Span.Length));
						break;
					case CodeInline code:
						_Write(code.Content, style | _MarkdownStyle.CODE, link, source, false);
						break;
					case LineBreakInline line:
						if(line.IsHard) { _Finish(true); } else { _Write(" ", style, link, source, (outer is null)); }
						break;
					case HtmlEntityInline entity:
						_Write(entity.Transcoded.ToString(), style, link, source, false);
						break;
					case HtmlInline html:
						if(html.Tag.StartsWith("<br", StringComparison.OrdinalIgnoreCase)) { _Finish(true); }
						else if(!html.Tag.StartsWith("<!--", StringComparison.Ordinal)) { _Write(html.Tag, style, link, source, (outer is null)); }
						break;
					case AutolinkInline auto:
						_Write(auto.Url, style, (auto.IsEmail ? "mailto:" : string.Empty) + auto.Url, source, false);
						break;
					case TaskList:
						break;
					case LinkInline target:
						string? url = (target.GetDynamicUrl?.Invoke() ?? target.Url);
						if(target.IsImage) { _AddImage(target, (url ?? string.Empty), style, link, source); }
						else { _Add(target, style, (link ?? url), source); }
						break;
					case EmphasisInline emphasis:
						_Add(emphasis, style | ((emphasis.DelimiterChar == '~') ? _MarkdownStyle.STRIKETHROUGH : ((emphasis.DelimiterCount == 1) ? _MarkdownStyle.ITALIC : _MarkdownStyle.BOLD)), link, source);
						break;
					case ContainerInline other:
						_Add(other, style, link, outer);
						break;
				}
			}
		}


		/// <summary>Adds an image as a piece of its own.</summary>
		/// <param name="image">Image.</param>
		/// <param name="url">Address.</param>
		/// <param name="style">Style.</param>
		/// <param name="link">Link target, NULL if the image is not a link.</param>
		/// <param name="source">Inline that is copied as Markdown.</param>
		private void _AddImage(LinkInline image, string url, _MarkdownStyle style, string? link, Inline source)
		{
			_Added = true;
			_Finish(false);
			_Piece._Image = url;
			_Add(image, style | _MarkdownStyle.ITALIC, link, source);

			// Without alternative text, the image could not be selected.
			if(_Text.Length == 0) { _Write("\uFFFC", style, link, source, false); }
			_Finish(true);
		}


		/// <summary>Finishes the current piece and begins a new one.</summary>
		/// <param name="always">Determines if the piece is also added if it is blank and not the only one.</param>
		internal void _Finish(bool always)
		{
			if(!always && _Added && string.IsNullOrWhiteSpace(_Text.ToString()))
			{
				_Text.Clear();
				_Piece = new _MarkdownPiece(block) { _Row = row, _Column = column };
				return;
			}
			_FinishPiece();
		}


		/// <summary>Adds the current piece and begins a new one.</summary>
		private void _FinishPiece()
		{
			string text = _Text.ToString();
			int spaces = text.Length - text.TrimStart(' ').Length;

			// The task list marker and line breaks leave spaces behind.
			if((spaces > 0) && (_Piece._Spans.Count > 0) && (_Piece._Spans[0].Length > spaces))
			{
				_MarkdownSpan first = _Piece._Spans[0];

				text = text.Substring(spaces);
				_Piece._Spans[0] = first with { Length = first.Length - spaces, SourceStart = first.SourceStart + (first.IsExact ? spaces : 0) };
				for(int i = 1; i < _Piece._Spans.Count; i++) { _Piece._Spans[i] = _Piece._Spans[i] with { Start = _Piece._Spans[i].Start - spaces }; }
			}

			_Piece._Text = text;
			block._Pieces.Add(_Piece);
			_Text.Clear();
			_Piece = new _MarkdownPiece(block) { _Row = row, _Column = column };
		}
	}
}
