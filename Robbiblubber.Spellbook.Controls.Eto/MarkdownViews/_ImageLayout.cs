namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class shows an image in place of its alternative text.</summary>
/// <remarks>The image is selected as a whole.</remarks>
internal sealed class _ImageLayout: _LineLayout
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Image.</summary>
	private readonly Image _Image;

	/// <summary>Length of the alternative text.</summary>
	private readonly int _Length;

	/// <summary>Size.</summary>
	private readonly SizeF _Size;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="image">Image.</param>
	/// <param name="length">Length of the alternative text.</param>
	/// <param name="size">Size in which the image is shown.</param>
	internal _ImageLayout(Image image, int length, SizeF size)
	{
		_Image = image;
		_Length = length;
		_Size = size;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _LineLayout                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override int _RowCount
	{
		get { return 1; }
	}


	/// <inheritdoc/>
	internal override float _Width
	{
		get { return _Size.Width; }
	}


	/// <inheritdoc/>
	internal override int _GetRowStart(int row)
	{
		return 0;
	}


	/// <inheritdoc/>
	internal override float _GetX(int row, int index)
	{
		return ((index > 0) ? _Size.Width : 0f);
	}


	/// <inheritdoc/>
	internal override int _GetIndex(int row, float x)
	{
		return ((x > (_Size.Width / 2f)) ? _Length : 0);
	}


	/// <inheritdoc/>
	internal override IEnumerable<(float X, float Width)> _GetAreas(int row, int start, int end)
	{
		return ((end > start) ? new (float, float)[] { (0f, _Size.Width) } : Array.Empty<(float, float)>());
	}


	/// <inheritdoc/>
	internal override void _Draw(Graphics g, int row, float x, float y)
	{
		g.ImageInterpolation = ImageInterpolation.High;
		g.DrawImage(_Image, x, y, _Size.Width, _Size.Height);
	}
}
