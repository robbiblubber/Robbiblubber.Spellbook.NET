namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;

using ButtonSlot = Robbiblubber.Spellbook.Controls.ThemedButtonColors._Slot;
using GroupSlot = Robbiblubber.Spellbook.Controls.ThemedGroupBoxColors._Slot;
using TextBoxSlot = Robbiblubber.Spellbook.Controls.ThemedTextBoxColors._Slot;
using ToggleSlot = Robbiblubber.Spellbook.Controls.ThemedToggleColors._Slot;



/// <summary>This class draws buttons, check boxes, radio buttons, group boxes and field borders with theme colors.</summary>
/// <remarks><para>The drawing is the same as in the Windows Forms library: flat surfaces with rounded corners, an accent border for
///          the default button, rounded check boxes with a drawn check mark and switches with a sliding knob.</para>
///          <para>Eto measures and draws in logical units, so the sizes are not scaled with the resolution like in Windows
///          Forms.</para></remarks>
internal static class _ControlRenderer
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Corner radius of buttons and group boxes.</summary>
	private const float _RADIUS = 4f;

	/// <summary>Corner radius of check boxes.</summary>
	private const float _BOX_RADIUS = 3f;

	/// <summary>Size of the box or circle of check boxes and radio buttons.</summary>
	internal const float _GLYPH_SIZE = 13f;

	/// <summary>Gap between the box or circle and the text.</summary>
	internal const float _GLYPH_GAP = 6f;

	/// <summary>Width of a switch.</summary>
	internal const float _SWITCH_WIDTH = 40f;

	/// <summary>Height of a switch.</summary>
	internal const float _SWITCH_HEIGHT = 20f;

	/// <summary>Horizontal inner padding of buttons.</summary>
	internal const float _BUTTON_PADDING_X = 12f;

	/// <summary>Vertical inner padding of buttons.</summary>
	internal const float _BUTTON_PADDING_Y = 5f;

	/// <summary>Gap between image and text.</summary>
	internal const float _IMAGE_GAP = 4f;

	/// <summary>Indent of the group box caption.</summary>
	internal const float _CAPTION_INDENT = 8f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the path of a rounded rectangle.</summary>
	/// <param name="bounds">Bounds.</param>
	/// <param name="radius">Corner radius.</param>
	/// <returns>Returns the path.</returns>
	internal static IGraphicsPath _RoundedRect(RectangleF bounds, float radius)
	{
		radius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
		if(radius <= 0.5f)
		{
			GraphicsPath rval = new();
			rval.AddRectangle(bounds);
			return rval;
		}
		return GraphicsPath.GetRoundRect(bounds, radius);
	}


	/// <summary>Runs a drawing action with anti-aliasing.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="action">Action.</param>
	internal static void _Smooth(Graphics g, Action action)
	{
		bool antiAlias = g.AntiAlias;
		g.AntiAlias = true;
		try { action(); }
		finally { g.AntiAlias = antiAlias; }
	}


	/// <summary>Removes the mnemonic markers from a text.</summary>
	/// <param name="text">Text, where an ampersand marks a mnemonic and two ampersands stand for one.</param>
	/// <returns>Returns the text without markers.</returns>
	internal static string _StripMnemonic(string? text)
	{
		if(string.IsNullOrEmpty(text)) { return string.Empty; }
		return text.Replace("&&", "\u0001").Replace("&", string.Empty).Replace('\u0001', '&');
	}


	/// <summary>Measures a single-line text.</summary>
	/// <param name="font">Font.</param>
	/// <param name="text">Text without mnemonic markers.</param>
	/// <returns>Returns the size; an empty text has the height of a line.</returns>
	internal static SizeF _MeasureText(Font font, string text)
	{
		if(text.Length == 0) { return new SizeF(0f, font.LineHeight); }

		SizeF rval = _TextMetrics._Measure(font, text);
		return new SizeF((float) Math.Ceiling(rval.Width), (float) Math.Ceiling(Math.Max(rval.Height, font.LineHeight)));
	}


	/// <summary>Fills a background.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Bounds.</param>
	/// <param name="color">Color; nothing is drawn for a transparent color.</param>
	internal static void _FillBackground(Graphics g, RectangleF bounds, Color color)
	{
		if(color.A <= 0f) { return; }
		g.FillRectangle(color, bounds);
	}


	/// <summary>Draws a button face: background, border, focus border, image and text.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="size">Size of the control.</param>
	/// <param name="font">Font.</param>
	/// <param name="text">Text without mnemonic markers.</param>
	/// <param name="image">Image, NULL for none.</param>
	/// <param name="back">Back color.</param>
	/// <param name="border">Border color.</param>
	/// <param name="textColor">Text color.</param>
	/// <param name="focus">Color of the focus border.</param>
	/// <param name="parentBack">Back color behind the rounded corners.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="states">States.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	internal static void _PaintButtonFace(Graphics g, SizeF size, Font font, string text, Image? image, Color back, Color border, Color textColor, Color focus, Color parentBack, bool enabled, _PaintStates states, bool rightToLeft = false)
	{
		_FillBackground(g, new RectangleF(size), parentBack);
		if((size.Width < 2f) || (size.Height < 2f)) { return; }

		RectangleF bounds = new(0.5f, 0.5f, size.Width - 1f, size.Height - 1f);
		_Smooth(g, () =>
		{
			IGraphicsPath path = _RoundedRect(bounds, _RADIUS);
			g.FillPath(back, path);
			g.DrawPath(border, path);

			if(states.HasFlag(_PaintStates.DEFAULT))
			{
				g.DrawPath(border, _RoundedRect(RectangleF.Inflate(bounds, -1f, -1f), Math.Max(1f, _RADIUS - 1f)));
			}
			if(states.HasFlag(_PaintStates.FOCUSED))
			{
				g.DrawPath(focus, _RoundedRect(RectangleF.Inflate(bounds, -2.5f, -2.5f), Math.Max(1f, _RADIUS - 2f)));
			}
		});

		SizeF textSize = _MeasureText(font, text);
		float gap = (((image is null) || (text.Length == 0)) ? 0f : _IMAGE_GAP);
		float width = ((image?.Width ?? 0) + gap + ((text.Length == 0) ? 0f : textSize.Width));
		float x = (float) Math.Round((size.Width - width) / 2f);
		float textX = (rightToLeft ? x : (x + (image?.Width ?? 0) + gap));

		if(image is not null)
		{
			if(rightToLeft) { x += (((text.Length == 0) ? 0f : textSize.Width) + gap); }

			float y = (float) Math.Round((size.Height - image.Height) / 2f);
			if(enabled) { g.DrawImage(image, x, y); }
			else
			{
				g.DrawImage(image, x, y);
				g.FillRectangle(new Color(back, 0.6f), x, y, image.Width, image.Height);
			}
		}
		if(text.Length > 0) { g.DrawText(font, textColor, textX, (float) Math.Round((size.Height - textSize.Height) / 2f), text); }
	}


	/// <summary>Draws a button with the colors of a color table.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="size">Size of the control.</param>
	/// <param name="font">Font.</param>
	/// <param name="text">Text without mnemonic markers.</param>
	/// <param name="image">Image, NULL for none.</param>
	/// <param name="colors">Color table.</param>
	/// <param name="parentBack">Back color behind the rounded corners.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="states">States.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	internal static void _PaintButton(Graphics g, SizeF size, Font font, string text, Image? image, ThemedButtonColors colors, Color parentBack, bool enabled, _PaintStates states, bool rightToLeft = false)
	{
		Color back, border, textColor;
		if(!enabled)
		{
			back = colors._Get(ButtonSlot.DISABLED_BACK_COLOR);
			border = colors._Get(ButtonSlot.DISABLED_BORDER_COLOR);
			textColor = colors._Get(ButtonSlot.DISABLED_TEXT_COLOR);
			states &= ~(_PaintStates.FOCUSED | _PaintStates.HOT | _PaintStates.PRESSED | _PaintStates.DEFAULT);
		}
		else
		{
			back = (states.HasFlag(_PaintStates.PRESSED) ? colors._Get(ButtonSlot.PRESSED_BACK_COLOR) : (states.HasFlag(_PaintStates.HOT) ? colors._Get(ButtonSlot.HOT_BACK_COLOR) : colors._Get(ButtonSlot.BACK_COLOR)));
			border = (states.HasFlag(_PaintStates.DEFAULT) ? colors._Get(ButtonSlot.DEFAULT_BORDER_COLOR) : colors._Get(ButtonSlot.BORDER_COLOR));
			textColor = colors._Get(ButtonSlot.TEXT_COLOR);
		}
		_PaintButtonFace(g, size, font, text, image, back, border, textColor, colors._Get(ButtonSlot.FOCUS_COLOR), parentBack, enabled, states, rightToLeft);
	}


	/// <summary>Gets the colors of the box or circle of a check box or radio button.</summary>
	/// <param name="colors">Color table.</param>
	/// <param name="back">Back color of the control.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="check">Check state: <c>true</c>, <c>false</c> or NULL for indeterminate.</param>
	/// <param name="states">States.</param>
	/// <param name="boxBack">Returns the back color of the box.</param>
	/// <param name="boxBorder">Returns the border color of the box.</param>
	/// <param name="mark">Returns the color of the check mark.</param>
	internal static void _GetGlyphColors(ThemedToggleColors colors, Color back, bool enabled, bool? check, _PaintStates states, out Color boxBack, out Color boxBorder, out Color mark)
	{
		bool isChecked = (check != false);
		if(!enabled)
		{
			boxBack = (isChecked ? colors._Get(ToggleSlot.DISABLED_CHECKED_BACK_COLOR) : back);
			boxBorder = (isChecked ? boxBack : colors._Get(ToggleSlot.DISABLED_BOX_BORDER_COLOR));
			mark = colors._Get(ToggleSlot.DISABLED_CHECK_MARK_COLOR);
		}
		else if(isChecked)
		{
			boxBack = (states.HasFlag(_PaintStates.PRESSED) ? colors._Get(ToggleSlot.CHECKED_PRESSED_BACK_COLOR) : (states.HasFlag(_PaintStates.HOT) ? colors._Get(ToggleSlot.CHECKED_HOT_BACK_COLOR) : colors._Get(ToggleSlot.CHECKED_BACK_COLOR)));
			boxBorder = boxBack;
			mark = colors._Get(ToggleSlot.CHECK_MARK_COLOR);
		}
		else
		{
			boxBack = (states.HasFlag(_PaintStates.PRESSED) ? colors._Get(ToggleSlot.PRESSED_BOX_BACK_COLOR) : (states.HasFlag(_PaintStates.HOT) ? colors._Get(ToggleSlot.HOT_BOX_BACK_COLOR) : colors._Get(ToggleSlot.BOX_BACK_COLOR)));
			boxBorder = colors._Get(ToggleSlot.BOX_BORDER_COLOR);
			mark = colors._Get(ToggleSlot.CHECK_MARK_COLOR);
		}
	}


	/// <summary>Draws a check box, a switch or a radio button.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="size">Size of the control.</param>
	/// <param name="font">Font.</param>
	/// <param name="text">Text without mnemonic markers.</param>
	/// <param name="colors">Color table.</param>
	/// <param name="back">Back color of the control.</param>
	/// <param name="check">Check state: <c>true</c>, <c>false</c> or NULL for indeterminate.</param>
	/// <param name="radio">Determines if a radio button is drawn.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="states">States.</param>
	/// <param name="switchPosition">Position of the knob from 0 (off) to 1 (on) to draw a switch, NULL for a box.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	internal static void _PaintToggle(Graphics g, SizeF size, Font font, string text, ThemedToggleColors colors, Color back, bool? check, bool radio, bool enabled, _PaintStates states, float? switchPosition = null, bool rightToLeft = false)
	{
		if(!enabled) { states &= ~(_PaintStates.FOCUSED | _PaintStates.HOT | _PaintStates.PRESSED); }
		_FillBackground(g, new RectangleF(size), back);

		SizeF glyphSize = (switchPosition.HasValue ? new SizeF(_SWITCH_WIDTH, _SWITCH_HEIGHT) : new SizeF(_GLYPH_SIZE, _GLYPH_SIZE));
		RectangleF glyph = new(new PointF((rightToLeft ? (size.Width - 1f - glyphSize.Width) : 1f), (float) Math.Round((size.Height - glyphSize.Height) / 2f)), glyphSize);

		_GetGlyphColors(colors, back, enabled, check, states, out Color boxBack, out Color boxBorder, out Color mark);
		if(switchPosition.HasValue) { _DrawSwitch(g, glyph, check, (rightToLeft ? (1f - switchPosition.Value) : switchPosition.Value), (enabled && states.HasFlag(_PaintStates.HOT)), boxBack, boxBorder, mark); }
		else { _DrawGlyph(g, glyph, check, radio, boxBack, boxBorder, mark); }

		if(text.Length == 0) { return; }

		SizeF textSize = _MeasureText(font, text);
		PointF location = new((rightToLeft ? (glyph.Left - _GLYPH_GAP - textSize.Width) : (glyph.Right + _GLYPH_GAP)), (float) Math.Round((size.Height - textSize.Height) / 2f));
		g.DrawText(font, (enabled ? colors._Get(ToggleSlot.TEXT_COLOR) : colors._Get(ToggleSlot.DISABLED_TEXT_COLOR)), location, text);

		if(states.HasFlag(_PaintStates.FOCUSED))
		{
			RectangleF focus = new(location.X - 2f, location.Y, textSize.Width + 4f, textSize.Height);
			g.DrawRectangle(new Pen(colors._Get(ToggleSlot.FOCUS_COLOR), 1f) { DashStyle = DashStyles.Dot }, focus.X + 0.5f, focus.Y + 0.5f, focus.Width - 1f, focus.Height - 1f);
		}
	}


	/// <summary>Draws a check box as switch: a rounded track with a knob.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="bounds">Bounds of the track.</param>
	/// <param name="check">Check state.</param>
	/// <param name="position">Position of the knob from 0 (off) to 1 (on).</param>
	/// <param name="hot">Determines if the mouse is over the control.</param>
	/// <param name="trackBack">Back color of the track.</param>
	/// <param name="trackBorder">Border color of the track.</param>
	/// <param name="mark">Color of the knob when the switch is on.</param>
	internal static void _DrawSwitch(Graphics g, RectangleF bounds, bool? check, float position, bool hot, Color trackBack, Color trackBorder, Color mark)
	{
		_Smooth(g, () =>
		{
			RectangleF track = new(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
			IGraphicsPath path = _RoundedRect(track, track.Height / 2f);
			g.FillPath(trackBack, path);
			g.DrawPath(trackBorder, path);

			float p = Math.Clamp(position, 0f, 1f);
			float knob = (track.Height * (hot ? 0.7f : 0.6f));
			float margin = ((track.Height - knob) / 2f);
			float x = track.X + margin + ((track.Width - knob - (2f * margin)) * p);
			float y = track.Y + margin;
			g.FillEllipse(((check == false) ? trackBorder : mark), x, y, knob, knob);
		});
	}


	/// <summary>Draws the box of a check box or the circle of a radio button.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="glyph">Bounds of the box or circle.</param>
	/// <param name="check">Check state: <c>true</c>, <c>false</c> or NULL for indeterminate.</param>
	/// <param name="radio">Determines if a radio button is drawn.</param>
	/// <param name="boxBack">Back color of the box.</param>
	/// <param name="boxBorder">Border color of the box.</param>
	/// <param name="mark">Color of the check mark or dot.</param>
	internal static void _DrawGlyph(Graphics g, RectangleF glyph, bool? check, bool radio, Color boxBack, Color boxBorder, Color mark)
	{
		_Smooth(g, () =>
		{
			RectangleF box = new(glyph.X + 0.5f, glyph.Y + 0.5f, glyph.Width - 1f, glyph.Height - 1f);
			if(radio)
			{
				g.FillEllipse(boxBack, box);
				g.DrawEllipse(boxBorder, box);
				if(check == true)
				{
					float dot = (box.Width * 0.42f);
					g.FillEllipse(mark, box.X + ((box.Width - dot) / 2f), box.Y + ((box.Height - dot) / 2f), dot, dot);
				}
				return;
			}

			IGraphicsPath path = _RoundedRect(box, _BOX_RADIUS);
			g.FillPath(boxBack, path);
			g.DrawPath(boxBorder, path);

			if(check == true)
			{
				using Pen pen = new(mark, 1.6f) { LineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
				g.DrawLines(pen, new PointF[]
				{
					new(box.X + (box.Width * 0.24f), box.Y + (box.Height * 0.52f)),
					new(box.X + (box.Width * 0.42f), box.Y + (box.Height * 0.70f)),
					new(box.X + (box.Width * 0.76f), box.Y + (box.Height * 0.32f))
				});
			}
			else if(check is null)
			{
				g.FillRectangle(mark, box.X + (box.Width * 0.25f), box.Y + ((box.Height - 1.6f) / 2f), box.Width * 0.5f, 1.6f);
			}
		});
	}


	/// <summary>Draws a group box: background, frame and caption.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="size">Size of the control.</param>
	/// <param name="font">Font.</param>
	/// <param name="text">Caption without mnemonic markers.</param>
	/// <param name="colors">Color table.</param>
	/// <param name="back">Back color.</param>
	/// <param name="enabled">Determines if the control is enabled.</param>
	/// <param name="rightToLeft">Determines if the control is drawn from right to left.</param>
	internal static void _PaintGroupBox(Graphics g, SizeF size, Font font, string text, ThemedGroupBoxColors colors, Color back, bool enabled, bool rightToLeft = false)
	{
		_FillBackground(g, new RectangleF(size), back);

		SizeF caption = _MeasureText(font, text);
		float top = (float) Math.Floor(caption.Height / 2f);
		if((size.Width > 2f) && (size.Height > (top + 2f)))
		{
			_Smooth(g, () => g.DrawPath((enabled ? colors._Get(GroupSlot.BORDER_COLOR) : colors._Get(GroupSlot.DISABLED_BORDER_COLOR)),
										_RoundedRect(new RectangleF(0.5f, top + 0.5f, size.Width - 1f, size.Height - top - 1f), _RADIUS)));
		}
		if(text.Length == 0) { return; }

		float width = Math.Min(caption.Width, Math.Max(0f, size.Width - (2f * _CAPTION_INDENT)));
		RectangleF bounds = new((rightToLeft ? (size.Width - _CAPTION_INDENT - width) : _CAPTION_INDENT), 0f, width, caption.Height);
		g.FillRectangle(((back.A > 0f) ? back : colors.EffectiveTheme[ThemeColor.BACK]), RectangleF.Inflate(bounds, 3f, 0f));
		g.SetClip(bounds);
		g.DrawText(font, (enabled ? colors._Get(GroupSlot.TEXT_COLOR) : colors._Get(GroupSlot.DISABLED_TEXT_COLOR)), bounds.Location, text);
		g.ResetClip();
	}


	/// <summary>Draws the border of an input field.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="size">Size of the field.</param>
	/// <param name="colors">Color table.</param>
	/// <param name="back">Back color of the field.</param>
	/// <param name="outer">Back color around the rounded corners.</param>
	/// <param name="enabled">Determines if the field is enabled.</param>
	/// <param name="states">States: <see cref="_PaintStates.HOT"/> and <see cref="_PaintStates.FOCUSED"/> are used.</param>
	/// <remarks>The focused field gets a second line at the bottom in the focus color, like the text fields of Windows 11.</remarks>
	internal static void _PaintFieldBorder(Graphics g, SizeF size, ThemedTextBoxColors colors, Color back, Color outer, bool enabled, _PaintStates states)
	{
		_FillBackground(g, new RectangleF(size), outer);
		if((size.Width < 2f) || (size.Height < 2f)) { return; }

		Color border = (!enabled ? colors._Get(TextBoxSlot.DISABLED_BORDER_COLOR) : (states.HasFlag(_PaintStates.FOCUSED) ? colors._Get(TextBoxSlot.FOCUS_COLOR) : (states.HasFlag(_PaintStates.HOT) ? colors._Get(TextBoxSlot.HOT_BORDER_COLOR) : colors._Get(TextBoxSlot.BORDER_COLOR))));
		RectangleF bounds = new(0.5f, 0.5f, size.Width - 1f, size.Height - 1f);
		_Smooth(g, () =>
		{
			IGraphicsPath path = _RoundedRect(bounds, _RADIUS);
			g.FillPath(back, path);
			g.DrawPath(border, path);
		});
		if(enabled && states.HasFlag(_PaintStates.FOCUSED)) { g.FillRectangle(border, _RADIUS, size.Height - 2f, size.Width - (2f * _RADIUS), 1f); }
	}
}
