namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class provides the zoom factors that a control reaches with the keys and the mouse wheel.</summary>
internal sealed class _ZoomSteps
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Zoom factors.</summary>
	private static readonly float[] _Factors = new float[] { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f, 1.1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f, 3.5f, 4f };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Mouse wheel movement that has not been enough for a step yet.</summary>
	private float _Delta = 0f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Limits a zoom factor.</summary>
	/// <param name="zoom">Zoom factor.</param>
	/// <returns>Returns the limited factor.</returns>
	internal static float _Limit(float zoom)
	{
		return Math.Clamp(zoom, _Factors[0], _Factors[^1]);
	}


	/// <summary>Gets the next zoom factor.</summary>
	/// <param name="zoom">Current zoom factor.</param>
	/// <param name="larger">Determines if the next larger factor is returned.</param>
	/// <returns>Returns the factor.</returns>
	internal static float _Step(float zoom, bool larger)
	{
		return (larger ? _Factors.FirstOrDefault(m => m > (zoom + 0.001f), _Factors[^1]) : _Factors.LastOrDefault(m => m < (zoom - 0.001f), _Factors[0]));
	}


	/// <summary>Gets the zoom factor for a key.</summary>
	/// <param name="e">Event arguments of the key.</param>
	/// <param name="zoom">Current zoom factor.</param>
	/// <returns>Returns the factor, NULL if the key does not zoom.</returns>
	internal static float? _FromKey(KeyEventArgs e, float zoom)
	{
		Keys common = (Application.Instance?.CommonModifier ?? Keys.Control);

		if((e.Modifiers & ~Keys.Shift) != common) { return null; }

		// Shift is needed for the plus sign on some keyboards.
		if((e.Key == Keys.Equal) || (e.Key == Keys.Add)) { return _Step(zoom, true); }
		if(e.Modifiers != common) { return null; }
		if((e.Key == Keys.Minus) || (e.Key == Keys.Subtract)) { return _Step(zoom, false); }

		return (((e.Key == Keys.D0) || (e.Key == Keys.Keypad0)) ? 1f : null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the zoom factor after the mouse wheel has been moved.</summary>
	/// <param name="delta">Movement.</param>
	/// <param name="zoom">Current zoom factor.</param>
	/// <returns>Returns the factor.</returns>
	/// <remarks>Touchpads report small movements, which are added up to steps.</remarks>
	internal float _FromWheel(float delta, float zoom)
	{
		_Delta = ((Math.Sign(_Delta) == -Math.Sign(delta)) ? 0f : _Delta) + delta;
		if(Math.Abs(_Delta) < 0.99f) { return zoom; }

		bool larger = (_Delta > 0f);
		_Delta = 0f;
		return _Step(zoom, larger);
	}
}
