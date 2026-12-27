namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class represents a laid out line of text, which consists of several rows if it is wrapped.</summary>
/// <remarks>The platform libraries implement it with the text engine of the platform (<see cref="_PlatformServices._CreateLineLayout"/>).
///          An editor keeps the layouts of its visible lines, so that painting does not lay out the text again.</remarks>
internal abstract class _LineLayout: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the number of rows, at least 1.</summary>
	internal abstract int _RowCount
	{
		get;
	}


	/// <summary>Gets the width of the widest row.</summary>
	internal abstract float _Width
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the position of the first character of a row.</summary>
	/// <param name="row">Row index.</param>
	/// <returns>Returns the position in the line.</returns>
	internal abstract int _GetRowStart(int row);


	/// <summary>Gets the horizontal position of a character.</summary>
	/// <param name="row">Row index.</param>
	/// <param name="index">Position in the line; the end of the row is allowed.</param>
	/// <returns>Returns the distance from the left side of the row.</returns>
	internal abstract float _GetX(int row, int index);


	/// <summary>Gets the position between two characters that is next to a horizontal position.</summary>
	/// <param name="row">Row index.</param>
	/// <param name="x">Distance from the left side of the row.</param>
	/// <returns>Returns the position in the line.</returns>
	internal abstract int _GetIndex(int row, float x);


	/// <summary>Gets the areas that a part of a row covers.</summary>
	/// <param name="row">Row index.</param>
	/// <param name="start">Start position in the line.</param>
	/// <param name="end">End position in the line.</param>
	/// <returns>Returns the areas; text with mixed directions can have more than one.</returns>
	internal abstract IEnumerable<(float X, float Width)> _GetAreas(int row, int start, int end);


	/// <summary>Draws a row.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="row">Row index.</param>
	/// <param name="x">Left side of the row.</param>
	/// <param name="y">Top of the row.</param>
	internal abstract void _Draw(Graphics g, int row, float x, float y);


	/// <summary>Gets the row that contains a position.</summary>
	/// <param name="index">Position in the line.</param>
	/// <returns>Returns the row index; a position between two rows belongs to the second one.</returns>
	internal int _GetRowAt(int index)
	{
		int rval = 0;

		while((rval < (_RowCount - 1)) && (_GetRowStart(rval + 1) <= index)) { rval++; }
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public virtual void Dispose()
	{}
}
