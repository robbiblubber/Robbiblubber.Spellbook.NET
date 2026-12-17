namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the icon of message boxes and the exception dialog.</summary>
/// <remarks>The icons are drawn in the colors of the theme, so they look the same on every platform: a blue circle with an "i" for
///          information, a blue circle with a question mark for questions, a yellow triangle with an exclamation mark for warnings and
///          a red circle with a cross for errors.</remarks>
internal sealed class _MessageIcon: Drawable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Logical size of the icon.</summary>
	internal const int _SIZE = 32;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Message type.</summary>
	private readonly MessageBoxType _Type;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="type">Message type.</param>
	internal _MessageIcon(MessageBoxType type)
	{
		_Type = type;
		Size = new Size(_SIZE, _SIZE);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Draws a vertical bar with round ends.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="color">Color.</param>
	/// <param name="x">Horizontal center.</param>
	/// <param name="top">Top.</param>
	/// <param name="bottom">Bottom.</param>
	/// <param name="width">Width.</param>
	private static void _DrawBar(Graphics g, Color color, float x, float top, float bottom, float width)
	{
		using Pen pen = new(color, width) { LineCap = PenLineCap.Round };
		g.DrawLine(pen, x, top, x, bottom);
	}


	/// <summary>Draws a dot.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="color">Color.</param>
	/// <param name="x">Horizontal center.</param>
	/// <param name="y">Vertical center.</param>
	/// <param name="radius">Radius.</param>
	private static void _DrawDot(Graphics g, Color color, float x, float y, float radius)
	{
		g.FillEllipse(color, (x - radius), (y - radius), (2f * radius), (2f * radius));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Draws an icon.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Bounds.</param>
	/// <param name="type">Message type.</param>
	/// <param name="theme">Theme.</param>
	internal static void _Draw(Graphics g, RectangleF bounds, MessageBoxType type, Theme theme)
	{
		g.AntiAlias = true;

		float s = Math.Min(bounds.Width, bounds.Height);
		float x = (bounds.X + (bounds.Width / 2f));
		float y = (bounds.Y + (bounds.Height / 2f));
		Color white = Colors.White;

		if(type == MessageBoxType.Warning)
		{
			Color dark = Color.FromArgb(0x20, 0x20, 0x20);
			PointF[] triangle = new[] { new PointF(x, (bounds.Y + (s * 0.06f))), new PointF((bounds.X + (s * 0.98f)), (bounds.Y + (s * 0.92f))), new PointF((bounds.X + (s * 0.02f)), (bounds.Y + (s * 0.92f))) };
			using(GraphicsPath path = new())
			{
				path.AddLines(triangle);
				path.CloseFigure();
				g.FillPath(theme[ThemeColor.WARNING], path);
				using Pen pen = new(theme[ThemeColor.WARNING], (s * 0.08f)) { LineJoin = PenLineJoin.Round };
				g.DrawPath(pen, path);
			}
			_DrawBar(g, dark, x, (bounds.Y + (s * 0.38f)), (bounds.Y + (s * 0.64f)), (s * 0.11f));
			_DrawDot(g, dark, x, (bounds.Y + (s * 0.79f)), (s * 0.065f));
			return;
		}

		Color back = ((type == MessageBoxType.Error) ? theme[ThemeColor.ERROR] : theme[ThemeColor.ACCENT]);
		g.FillEllipse(back, (x - (s / 2f)), (y - (s / 2f)), s, s);

		switch(type)
		{
			case MessageBoxType.Error:
				using(Pen pen = new(white, (s * 0.1f)) { LineCap = PenLineCap.Round })
				{
					float d = (s * 0.18f);
					g.DrawLine(pen, (x - d), (y - d), (x + d), (y + d));
					g.DrawLine(pen, (x + d), (y - d), (x - d), (y + d));
				}
				break;
			case MessageBoxType.Question:
				using(Font font = new(SystemFont.Bold, (s * 0.45f)))
				{
					SizeF size = g.MeasureString(font, "?");
					g.DrawText(font, white, (x - (size.Width / 2f)), (y - (size.Height / 2f)), "?");
				}
				break;
			default:
				_DrawDot(g, white, x, (bounds.Y + (s * 0.28f)), (s * 0.07f));
				_DrawBar(g, white, x, (bounds.Y + (s * 0.45f)), (bounds.Y + (s * 0.74f)), (s * 0.12f));
				break;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Drawable                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		_Draw(e.Graphics, new RectangleF(0f, 0f, Width, Height), _Type, ThemeManager.GetTheme(this));
	}
}
