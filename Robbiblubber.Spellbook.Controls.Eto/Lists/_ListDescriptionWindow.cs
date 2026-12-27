namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the window that shows the description of the item selected in a drop-down list.</summary>
/// <remarks>The window is a borderless window next to the list that does not take the focus. It shows the description word-wrapped
///          and is at most half as high as the screen.</remarks>
internal sealed class _ListDescriptionWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Padding around the text.</summary>
	private const float _PADDING = 6f;

	/// <summary>Gap between the list and the window.</summary>
	private const float _GAP = 2f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Drawing surface.</summary>
	private readonly Drawable _Canvas;

	/// <summary>Formatted description.</summary>
	private readonly FormattedText _Text = new() { Wrap = FormattedTextWrapMode.Word, Trimming = FormattedTextTrimming.WordEllipsis };

	/// <summary>Own copy of the text font, NULL if no font has been set.</summary>
	private Font? _Font = null;

	/// <summary>Background color.</summary>
	private Color _Back;

	/// <summary>Border color.</summary>
	private Color _Border;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	internal _ListDescriptionWindow()
	{
		WindowStyle = WindowStyle.None;
		Resizable = _PlatformServices._Current._ResizablePopups;
		Minimizable = false;
		Maximizable = false;
		ShowInTaskbar = false;
		Topmost = true;
		CanFocus = false;
		ShowActivated = false;
		Padding = new Padding(0);

		_Canvas = new Drawable() { CanFocus = false };
		_Canvas.Paint += _Canvas_Paint;
		Content = _Canvas;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows a description next to a list.</summary>
	/// <param name="listBounds">Bounds of the list in screen coordinates.</param>
	/// <param name="description">Description.</param>
	/// <param name="font">Font.</param>
	/// <param name="back">Background color.</param>
	/// <param name="fore">Text color.</param>
	/// <param name="border">Border color.</param>
	/// <param name="maximumWidth">Maximum width of the window.</param>
	/// <param name="owner">Window of the control that shows the list.</param>
	/// <param name="rightToLeft">Determines if the list is drawn from right to left.</param>
	/// <remarks>The window is shown right of the list, or left of it if there is not enough space on the screen. If the list is drawn
	///          from right to left, the sides are swapped and the text is aligned right.</remarks>
	internal void _ShowFor(RectangleF listBounds, string description, Font font, Color back, Color fore, Color border, float maximumWidth, Window? owner, bool rightToLeft = false)
	{
		RectangleF area = Screen.FromPoint(listBounds.Location).WorkingArea;

		_Back = back;
		_Border = border;
		_Text.Text = description.Replace(".", ".\u200B");												// allow line breaks in qualified names
		if((_Font is null) || (_Font.FamilyName != font.FamilyName) || (_Font.Size != font.Size) || (_Font.FontStyle != font.FontStyle))
		{
			// the window keeps its own copy of the font, see _ListPopup._SetFont()
			_Font?.Dispose();
			_Text.Font = _Font = new Font(font.Family, font.Size, font.FontStyle, font.FontDecoration);
		}
		_Text.ForegroundBrush = new SolidBrush(fore);
		_Text.Alignment = (rightToLeft ? FormattedTextAlignment.Right : FormattedTextAlignment.Left);
		_Text.MaximumSize = new SizeF(Math.Max(1f, maximumWidth - (2f * _PADDING) - 2f), float.MaxValue);

		SizeF text = _Text.Measure();
		float width = (float) Math.Ceiling(text.Width + (2f * _PADDING) + 2f);
		float height = (float) Math.Ceiling(Math.Min(text.Height + (2f * _PADDING) + 2f, area.Height / 2f));
		_Text.MaximumSize = new SizeF(width - (2f * _PADDING) - 2f, height - (2f * _PADDING) - 2f);

		float x;
		if(rightToLeft)
		{
			x = listBounds.Left - _GAP - width;
			if(x < area.Left) { x = listBounds.Right + _GAP; }
			x = Math.Min(x, Math.Max(area.Left, area.Right - width));
		}
		else
		{
			x = listBounds.Right + _GAP;
			if((x + width) > area.Right) { x = listBounds.Left - _GAP - width; }
		}
		x = Math.Max(area.Left, x);

		float y = listBounds.Top;
		if((y + height) > area.Bottom) { y = area.Bottom - height; }

		Rectangle bounds = Rectangle.Round(new RectangleF(x, y, width, height));
		BackgroundColor = back;
		bool visible = Visible;
		if(Bounds != bounds) { Bounds = bounds; }

		// GTK handles pending keys while the size changes; one of them may have closed the window
		if(visible && !Visible) { return; }

		if(!Visible)
		{
			Owner = owner;
			Show();
		}
		_Canvas.Invalidate();
	}


	/// <summary>Hides the window.</summary>
	internal void _Hide()
	{
		if(Visible) { Visible = false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when a key is pressed while the window has the keyboard focus.</summary>
	/// <remarks>Some platforms give the keyboard focus to the window although it is not activated; the keys are passed on to the control
	///          that has opened the list.</remarks>
	internal event EventHandler<KeyEventArgs>? _KeyPressed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Paint event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_Paint(object? sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;

		g.Clear(_Back);
		g.DrawText(_Text, new PointF(1f + _PADDING, 1f + _PADDING));
		g.DrawRectangle(_Border, 0f, 0f, _Canvas.Width - 1f, _Canvas.Height - 1f);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Window                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		_KeyPressed?.Invoke(this, e);
		if(!e.Handled) { base.OnKeyDown(e); }
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_Font?.Dispose();
			_Font = null;
		}
		base.Dispose(disposing);
	}
}
