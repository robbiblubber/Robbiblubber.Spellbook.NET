namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class counts clicks at the same position, because the platforms do not report triple clicks.</summary>
internal sealed class _ClickCounter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Time in milliseconds in which clicks count as double or triple clicks.</summary>
	private const long _TIME = 500;

	/// <summary>Distance in which clicks count as double or triple clicks.</summary>
	private const float _DISTANCE = 4f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of consecutive clicks.</summary>
	private int _Clicks = 0;

	/// <summary>Time of the last click.</summary>
	private long _Time = 0;

	/// <summary>Position of the last click.</summary>
	private PointF _Location = PointF.Empty;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Counts a click.</summary>
	/// <param name="location">Location of the click.</param>
	/// <param name="twice">Determines if the platform has reported a double click.</param>
	/// <returns>Returns the number of clicks, 0 if the click has already been counted.</returns>
	/// <remarks>Some platforms report the second click as a click and as a double click, others only as a double click.</remarks>
	internal int _Count(PointF location, bool twice)
	{
		long time = Environment.TickCount64;
		bool near = (((time - _Time) <= _TIME) && (location.Distance(_Location) <= _DISTANCE));

		if(twice)
		{
			if(near && (_Clicks == 2)) { return 0; }
			_Clicks = 2;
		}
		else { _Clicks = (near ? ((_Clicks % 3) + 1) : 1); }

		_Time = time;
		_Location = location;
		return _Clicks;
	}
}
