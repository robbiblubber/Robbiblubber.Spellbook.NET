namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;



/// <summary>This class passes only the statement at the cursor to another source.</summary>
/// <remarks>A script can have many thousand lines, but the SQL source of the sample reads all of the text it gets with every request.
///          The statement is enough for it, because it only needs the tables of the same query.</remarks>
public sealed class StatementSource: IAutoCompletionSource
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Source that gets the statement.</summary>
	private readonly IAutoCompletionSource _Source;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="source">Source that gets the statement.</param>
	public StatementSource(IAutoCompletionSource source)
	{
		_Source = source;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IAutoCompletionSource                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public async ValueTask<AutoCompletionResult?> GetItemsAsync(AutoCompletionContext context, CancellationToken cancellationToken)
	{
		int start = StatementParser.GetStart(context.Text, context.WordStart);
		int end = context.Text.IndexOf(';', context.CaretIndex);
		string statement = ((end < 0) ? context.Text[start..] : context.Text[start..end]);

		AutoCompletionContext part = new(context.Control, statement, context.CaretIndex - start, context.WordStart - start, context.Qualifier, context.Trigger, context.TriggerCharacter);
		AutoCompletionResult? result = await _Source.GetItemsAsync(part, cancellationToken);

		if(result?.ReplaceStart is null) { return result; }
		return new AutoCompletionResult(result.Items)
		{
			ReplaceStart = result.ReplaceStart + start, ReplaceLength = result.ReplaceLength, IsIncomplete = result.IsIncomplete,
			MatchMode = result.MatchMode, FilterMode = result.FilterMode, CaseSensitive = result.CaseSensitive
		};
	}
}
