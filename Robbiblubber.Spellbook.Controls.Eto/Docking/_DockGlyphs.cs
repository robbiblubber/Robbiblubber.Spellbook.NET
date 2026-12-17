namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;



/// <summary>This class draws the built-in symbols of pane buttons.</summary>
internal static class _DockGlyphs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Size of a symbol.</summary>
	internal const float _SIZE = 16f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Draws a symbol.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="glyph">Symbol.</param>
	/// <param name="x">Left edge of the symbol.</param>
	/// <param name="y">Top edge of the symbol.</param>
	/// <param name="color">Color.</param>
	/// <param name="turned">Determines if the symbol is turned a quarter to the left, like the pin of a hidden pane.</param>
	internal static void _Draw(Graphics g, DockGlyph glyph, float x, float y, Color color, bool turned = false)
	{
		Pen pen = new(color, 1.3f);
		PointF _Pt(float px, float py) { return (turned ? new PointF(x + py, y + _SIZE - px) : new PointF(x + px, y + py)); }

		bool aa = g.AntiAlias;
		g.AntiAlias = true;

		switch(glyph)
		{
			case DockGlyph.PIN:
				g.DrawLine(pen, _Pt(4.5f, 2.5f), _Pt(11.5f, 2.5f));
				g.DrawLine(pen, _Pt(6f, 2.5f), _Pt(6f, 8f));
				g.DrawLine(pen, _Pt(10f, 2.5f), _Pt(10f, 8f));
				g.DrawLine(pen, _Pt(3f, 9f), _Pt(13f, 9f));
				g.DrawLine(pen, _Pt(8f, 9f), _Pt(8f, 14.5f));
				break;
			case DockGlyph.EDIT:
				g.DrawPolygon(pen, _Pt(3f, 13f), _Pt(3.8f, 10.2f), _Pt(10.8f, 3.2f), _Pt(12.8f, 5.2f), _Pt(5.8f, 12.2f));
				g.DrawLine(pen, _Pt(9.3f, 4.7f), _Pt(11.3f, 6.7f));
				break;
			case DockGlyph.REFRESH:
				g.DrawArc(pen, x + 3f, y + 3f, 10f, 10f, -40f, 290f);
				g.FillPolygon(color, _Pt(13.6f, 2.2f), _Pt(13.6f, 6.8f), _Pt(9.2f, 6.2f));
				break;
			case DockGlyph.ADD:
				g.DrawLine(pen, _Pt(8f, 3f), _Pt(8f, 13f));
				g.DrawLine(pen, _Pt(3f, 8f), _Pt(13f, 8f));
				break;
			case DockGlyph.MENU:
				g.DrawLine(pen, _Pt(3f, 4.5f), _Pt(13f, 4.5f));
				g.DrawLine(pen, _Pt(3f, 8f), _Pt(13f, 8f));
				g.DrawLine(pen, _Pt(3f, 11.5f), _Pt(13f, 11.5f));
				break;
			case DockGlyph.MORE:
				for(int i = 0; i < 3; i++) { g.FillEllipse(color, x + 2.6f + (i * 4f), y + 6.6f, 2.8f, 2.8f); }
				break;
			case DockGlyph.SEARCH:
				g.DrawEllipse(pen, x + 2.5f, y + 2.5f, 8f, 8f);
				g.DrawLine(new Pen(color, 1.8f), _Pt(9.7f, 9.7f), _Pt(13.5f, 13.5f));
				break;
			case DockGlyph.FILTER:
				g.DrawPolygon(pen, _Pt(2.5f, 3.5f), _Pt(13.5f, 3.5f), _Pt(9.3f, 8.5f), _Pt(9.3f, 13.2f), _Pt(6.7f, 11.8f), _Pt(6.7f, 8.5f));
				break;
			case DockGlyph.SETTINGS:
				Pen spoke = new(color, 2.2f);
				for(int i = 0; i < 8; i++)
				{
					double a = i * Math.PI / 4d;
					g.DrawLine(spoke, _Pt(8f + (float) (Math.Cos(a) * 4.6f), 8f + (float) (Math.Sin(a) * 4.6f)), _Pt(8f + (float) (Math.Cos(a) * 6.3f), 8f + (float) (Math.Sin(a) * 6.3f)));
				}
				g.DrawEllipse(pen, x + 3.4f, y + 3.4f, 9.2f, 9.2f);
				g.DrawEllipse(pen, x + 6.2f, y + 6.2f, 3.6f, 3.6f);
				break;
			case DockGlyph.DROP_DOWN:
				g.DrawLines(pen, _Pt(4f, 6f), _Pt(8f, 10f), _Pt(12f, 6f));
				break;
		}

		g.AntiAlias = aa;
	}
}
