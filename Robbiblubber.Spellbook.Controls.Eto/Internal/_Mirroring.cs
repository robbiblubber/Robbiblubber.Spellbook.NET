namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class helps self-drawn controls to draw from right to left.</summary>
/// <remarks><para>A control lays out and draws for left to right as usual. For right to left, it mirrors the graphics with
///          <see cref="_Begin(Graphics, float, bool)"/>, so all shapes, positions and alignments are mirrored, and draws text and
///          images with <see cref="_DrawText(Graphics, bool, Font, Color, float, float, string)"/> and
///          <see cref="_DrawImage(Graphics, bool, Image, RectangleF)"/>, which flip them back so they stay readable. Mouse positions are
///          mirrored with <see cref="_Point(PointF, float, bool)"/> before hit testing.</para></remarks>
internal static class _Mirroring
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Mirrors the graphics horizontally if the control is drawn from right to left.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="width">Width of the control.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	/// <remarks>Call <see cref="_End(Graphics, bool)"/> when the control has been drawn.</remarks>
	internal static void _Begin(Graphics g, float width, bool rightToLeft)
	{
		if(!rightToLeft) { return; }

		g.SaveTransform();
		g.TranslateTransform(width, 0f);
		g.ScaleTransform(-1f, 1f);
	}


	/// <summary>Restores the graphics after <see cref="_Begin(Graphics, float, bool)"/>.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	internal static void _End(Graphics g, bool rightToLeft)
	{
		if(rightToLeft) { g.RestoreTransform(); }
	}


	/// <summary>Draws text that stays readable in mirrored graphics.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="rightToLeft">Determines if the graphics are mirrored.</param>
	/// <param name="font">Font.</param>
	/// <param name="color">Color.</param>
	/// <param name="x">Left edge in left-to-right layout.</param>
	/// <param name="y">Top edge.</param>
	/// <param name="text">Text.</param>
	/// <returns>Returns the width of the text.</returns>
	internal static float _DrawText(Graphics g, bool rightToLeft, Font font, Color color, float x, float y, string text)
	{
		float rval = _TextMetrics._Measure(font, text).Width;

		if(!rightToLeft)
		{
			g.DrawText(font, color, x, y, text);
			return rval;
		}

		g.SaveTransform();
		g.TranslateTransform(x + rval, y);
		g.ScaleTransform(-1f, 1f);
		g.DrawText(font, color, 0f, 0f, text);
		g.RestoreTransform();

		return rval;
	}


	/// <summary>Draws an image that stays unmirrored in mirrored graphics.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="rightToLeft">Determines if the graphics are mirrored.</param>
	/// <param name="image">Image.</param>
	/// <param name="bounds">Bounds in left-to-right layout.</param>
	internal static void _DrawImage(Graphics g, bool rightToLeft, Image image, RectangleF bounds)
	{
		if(!rightToLeft)
		{
			g.DrawImage(image, bounds);
			return;
		}

		g.SaveTransform();
		g.TranslateTransform(bounds.Right, bounds.Y);
		g.ScaleTransform(-1f, 1f);
		g.DrawImage(image, 0f, 0f, bounds.Width, bounds.Height);
		g.RestoreTransform();
	}


	/// <summary>Mirrors a point, for example a mouse position, into left-to-right layout.</summary>
	/// <param name="point">Point.</param>
	/// <param name="width">Width of the control.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	/// <returns>Returns the point in left-to-right layout.</returns>
	internal static PointF _Point(PointF point, float width, bool rightToLeft)
	{
		return (rightToLeft ? new PointF(width - point.X, point.Y) : point);
	}


	/// <summary>Mirrors a rectangle between left-to-right layout and the control.</summary>
	/// <param name="bounds">Rectangle.</param>
	/// <param name="width">Width of the control.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	/// <returns>Returns the mirrored rectangle.</returns>
	internal static RectangleF _Rectangle(RectangleF bounds, float width, bool rightToLeft)
	{
		return (rightToLeft ? new RectangleF(width - bounds.Right, bounds.Y, bounds.Width, bounds.Height) : bounds);
	}
}
