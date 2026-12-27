namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;

using System.Diagnostics;

using Eto.Forms;



/// <summary>This class implements an editor that measures how long it takes to paint.</summary>
public sealed class MeasuredCodeEditor: CodeEditor
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the editor has been painted.</summary>
	public event EventHandler? Painted;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the duration of the last painting in milliseconds.</summary>
	public double PaintTime
	{
		get; private set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] CodeEditor                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		long start = Stopwatch.GetTimestamp();

		base.OnPaint(e);
		PaintTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
		Painted?.Invoke(this, EventArgs.Empty);
	}
}
