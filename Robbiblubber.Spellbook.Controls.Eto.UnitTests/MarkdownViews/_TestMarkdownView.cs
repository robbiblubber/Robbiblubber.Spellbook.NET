namespace Robbiblubber.Spellbook.Controls.UnitTests.MarkdownViews;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class paints a view like the platform does.</summary>
internal sealed class _TestMarkdownView: MarkdownView
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Paints the view into a bitmap.</summary>
	/// <param name="size">Size of the bitmap.</param>
	internal void _Paint(Size size)
	{
		using Bitmap bitmap = new(size, PixelFormat.Format32bppRgba);
		using Graphics g = new(bitmap);

		OnPaint(new PaintEventArgs(g, new RectangleF(size)));
	}


	/// <summary>Selects a text.</summary>
	/// <param name="from">First selected text.</param>
	/// <param name="to">Last selected text.</param>
	internal void _Select(string from, string to)
	{
		int start = Text.IndexOf(from, StringComparison.Ordinal);
		Select(start, Text.IndexOf(to, start, StringComparison.Ordinal) + to.Length - start);
	}
}
