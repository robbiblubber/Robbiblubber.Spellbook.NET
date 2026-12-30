namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;



/// <summary>This class describes the place of a pane that has been closed, so that it can be shown there again.</summary>
internal sealed class _DockPlace
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="area">Area.</param>
	internal _DockPlace(DockArea area)
	{
		_Area = area;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reads a place from a layout.</summary>
	/// <param name="source">Source element.</param>
	/// <returns>Returns the place, NULL if it is not valid.</returns>
	internal static _DockPlace? _Read(DdnElement source)
	{
		int area = source["area"];

		if(!Enum.IsDefined((DockArea) area) || string.IsNullOrEmpty(source["id"])) { return null; }
		return new _DockPlace((DockArea) area)
		{
			_Size = Math.Max((int) source["size"], 1),
			_AutoHide = source["autohide"],
			_Bounds = new Rectangle(source["x"], source["y"], source["width"], source["height"])
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area.</summary>
	internal DockArea _Area
	{
		get;
	}


	/// <summary>Gets the width or height of a pane at an edge.</summary>
	internal int _Size
	{
		get; init;
	} = 1;


	/// <summary>Gets if the pane has been hidden at its edge.</summary>
	internal bool _AutoHide
	{
		get; init;
	} = false;


	/// <summary>Gets the bounds of the floating window in screen coordinates.</summary>
	internal Rectangle _Bounds
	{
		get; init;
	} = Rectangle.Empty;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Writes the place to a layout.</summary>
	/// <param name="target">Target element.</param>
	internal void _Write(DdnElement target)
	{
		target["area"] = (int) _Area;
		if(_Area == DockArea.FLOAT)
		{
			target["x"] = _Bounds.X;
			target["y"] = _Bounds.Y;
			target["width"] = _Bounds.Width;
			target["height"] = _Bounds.Height;
		}
		else if(_Area != DockArea.DOCUMENT)
		{
			target["size"] = _Size;
			target["autohide"] = _AutoHide;
		}
	}
}
