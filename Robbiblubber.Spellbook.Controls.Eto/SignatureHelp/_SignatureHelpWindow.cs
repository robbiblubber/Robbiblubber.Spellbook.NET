namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the window that displays a signature.</summary>
/// <remarks>The window shows the signature with the active parameter highlighted, the description of the signature and the description
///          of the active parameter. If the function has several signatures, an indicator (▲ 2/3 ▼) allows switching between them.
///          Long signatures wrap before a parameter. The window is a borderless window that does not take the focus; it is placed
///          above the line of the call, or below if there is no space above.</remarks>
internal sealed class _SignatureHelpWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Padding.</summary>
	private const float _PADDING = 5f;

	/// <summary>Vertical gap between sections.</summary>
	private const float _SECTION_GAP = 4f;

	/// <summary>Gap between window and text line.</summary>
	private const float _LINE_GAP = 2f;

	/// <summary>Indentation of wrapped signature lines.</summary>
	private const float _WRAP_INDENT = 16f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Drawing surface.</summary>
	private readonly Drawable _Canvas;

	/// <summary>Signature text runs.</summary>
	private readonly List<_Run> _Runs = new();

	/// <summary>Formatted signature description, NULL if no description is displayed.</summary>
	private FormattedText? _Description = null;

	/// <summary>Position of the signature description.</summary>
	private PointF _DescriptionLocation = PointF.Empty;

	/// <summary>Label of the active parameter, NULL if no parameter description is displayed.</summary>
	private string? _ParameterLabel = null;

	/// <summary>Position of the active parameter label.</summary>
	private PointF _ParameterLabelLocation = PointF.Empty;

	/// <summary>Formatted description of the active parameter, NULL if no parameter description is displayed.</summary>
	private FormattedText? _ParameterDescription = null;

	/// <summary>Position of the active parameter description.</summary>
	private PointF _ParameterDescriptionLocation = PointF.Empty;

	/// <summary>Bounds of the "previous signature" arrow.</summary>
	private RectangleF _PreviousBounds = RectangleF.Empty;

	/// <summary>Bounds of the "next signature" arrow.</summary>
	private RectangleF _NextBounds = RectangleF.Empty;

	/// <summary>Own copy of the font.</summary>
	/// <remarks>The font of a control may wrap a font description that the platform frees when the style of the control changes (GTK),
	///          so the window keeps its own copy.</remarks>
	private Font _Font = SystemFonts.Default();

	/// <summary>Determines if <see cref="_Font"/> is an own copy that is disposed with the window.</summary>
	/// <remarks>The initial font is the cached system font, which must not be disposed.</remarks>
	private bool _FontOwned = false;

	/// <summary>Fonts by style and decoration.</summary>
	private readonly Dictionary<(FontStyle Style, FontDecoration Decoration), Font> _Fonts = new();

	/// <summary>Colors.</summary>
	private Color _Back = SystemColors.ControlBackground, _Fore = SystemColors.ControlText, _Detail = SystemColors.DisabledText, _Highlight = SystemColors.Highlight, _Border = SystemColors.ControlText;

	/// <summary>Highlight style.</summary>
	private ListHighlightStyle _HighlightStyle = ListHighlightStyle.BOLD;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	internal _SignatureHelpWindow()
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
		_Canvas.MouseDown += _Canvas_MouseDown;
		Content = _Canvas;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Measures the width of a single-line text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="font">Font.</param>
	/// <returns>Returns the width.</returns>
	private static float _Measure(string text, Font font)
	{
		return ((text.Length == 0) ? 0f : _TextMetrics._Measure(font, text).Width);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the font.</summary>
	/// <param name="font">Font.</param>
	private void _SetFont(Font font)
	{
		if((font.FamilyName == _Font.FamilyName) && (font.Size == _Font.Size) && (font.FontStyle == _Font.FontStyle) && (font.FontDecoration == _Font.FontDecoration)) { return; }

		Font previous = _Font;
		bool owned = _FontOwned;

		_Font = new Font(font.Family, font.Size, font.FontStyle, font.FontDecoration);
		_FontOwned = true;

		_Description = _ParameterDescription = null;
		_Runs.Clear();
		if(owned) { previous.Dispose(); }
		_ClearFonts();
	}


	/// <summary>Gets a font for a font style.</summary>
	/// <param name="style">Font style.</param>
	/// <param name="decoration">Font decoration.</param>
	/// <returns>Returns the font.</returns>
	private Font _GetFont(FontStyle style, FontDecoration decoration = FontDecoration.None)
	{
		if((style == _Font.FontStyle) && (decoration == _Font.FontDecoration)) { return _Font; }

		if(!_Fonts.TryGetValue((style, decoration), out Font? rval))
		{
			rval = new Font(_Font.Family, _Font.Size, style, decoration);
			_Fonts.Add((style, decoration), rval);
		}

		return rval;
	}


	/// <summary>Disposes all cached fonts.</summary>
	private void _ClearFonts()
	{
		foreach(Font i in _Fonts.Values) { i.Dispose(); }
		_Fonts.Clear();
	}


	/// <summary>Gets font and color of the active parameter.</summary>
	/// <returns>Returns font and color.</returns>
	private (Font Font, Color Color) _GetActiveStyle()
	{
		return _HighlightStyle switch
		{
			ListHighlightStyle.BOLD => (_GetFont(FontStyle.Bold), _Fore),
			ListHighlightStyle.UNDERLINE => (_GetFont(_Font.FontStyle, FontDecoration.Underline), _Fore),
			ListHighlightStyle.COLOR => (_GetFont(FontStyle.Bold), _Highlight),
			_ => (_Font, _Fore)
		};
	}


	/// <summary>Creates the wrapping units of a signature.</summary>
	/// <param name="signature">Signature.</param>
	/// <param name="parameterIndex">Index of the active parameter, -1 for none.</param>
	/// <returns>Returns the units; each unit is a list of text pieces that is kept on one line.</returns>
	private List<List<(string Text, Font Font, Color Color)>> _CreateUnits(SignatureInfo signature, int parameterIndex)
	{
		List<List<(string Text, Font Font, Color Color)>> rval = new();
		(Font Font, Color Color) active = _GetActiveStyle();
		List<(string Text, Font Font, Color Color)> current = new() { (signature.Name + signature.OpenText, _Font, _Fore) };

		for(int i = 0; i < signature.Parameters.Count; i++)
		{
			if(i > 0)
			{
				rval.Add(current);
				current = [];
			}

			current.Add((signature.Parameters[i].Label, ((i == parameterIndex) ? active.Font : _Font), ((i == parameterIndex) ? active.Color : _Fore)));
			current.Add((((i + 1) < signature.Parameters.Count) ? signature.SeparatorText : signature.CloseText, _Font, _Fore));
		}

		if(signature.Parameters.Count == 0) { current.Add((signature.CloseText, _Font, _Fore)); }
		rval.Add(current);

		if(!string.IsNullOrEmpty(signature.Suffix)) { rval.Add(new List<(string Text, Font Font, Color Color)> { (" " + signature.Suffix, _Font, _Detail) }); }

		return rval;
	}


	/// <summary>Creates a formatted, word-wrapped text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="width">Maximum width.</param>
	/// <returns>Returns the formatted text.</returns>
	private FormattedText _CreateText(string text, float width)
	{
		return new FormattedText() { Text = text.Replace("\r", string.Empty), Font = _Font, ForegroundBrush = new SolidBrush(_Fore), Wrap = FormattedTextWrapMode.Word,
									 Trimming = FormattedTextTrimming.None, MaximumSize = new SizeF(Math.Max(1f, width), float.MaxValue) };
	}


	/// <summary>Lays out the window content.</summary>
	/// <param name="signature">Signature.</param>
	/// <param name="signatureIndex">Index of the signature.</param>
	/// <param name="signatureCount">Number of signatures.</param>
	/// <param name="parameterIndex">Index of the active parameter, -1 for none.</param>
	/// <param name="showDescriptions">Determines if descriptions are displayed.</param>
	/// <param name="maximumWidth">Maximum window width without the border.</param>
	/// <returns>Returns the content size without the border.</returns>
	private SizeF _Layout(SignatureInfo signature, int signatureIndex, int signatureCount, int parameterIndex, bool showDescriptions, float maximumWidth)
	{
		List<List<(string Text, Font Font, Color Color)>> units = _CreateUnits(signature, parameterIndex);
		float lineHeight = (float) Math.Ceiling(_Font.LineHeight);
		float left = _PADDING, x, y = _PADDING, width = 0f, contentWidth;
		SignatureParameter? parameter = (((parameterIndex >= 0) && (parameterIndex < signature.Parameters.Count)) ? signature.Parameters[parameterIndex] : null);
		string? description;

		_Runs.Clear();
		_PreviousBounds = _NextBounds = RectangleF.Empty;

		if(signatureCount > 1)
		{
			string counter = $" {signatureIndex + 1}/{signatureCount} ";
			float arrow = _Measure("▲", _Font);

			_PreviousBounds = new RectangleF(left, y, arrow, lineHeight);
			_Runs.Add(new _Run("▲", _Font, _Detail, new PointF(left, y)));
			left += arrow;

			_Runs.Add(new _Run(counter, _Font, _Detail, new PointF(left, y)));
			left += _Measure(counter, _Font);

			_NextBounds = new RectangleF(left, y, arrow, lineHeight);
			_Runs.Add(new _Run("▼", _Font, _Detail, new PointF(left, y)));
			left += arrow + _PADDING;
		}

		contentWidth = Math.Max(left + (_WRAP_INDENT * 4f), maximumWidth - _PADDING);
		x = left;

		foreach(List<(string Text, Font Font, Color Color)> i in units)
		{
			float unitWidth = i.Sum(m => _Measure(m.Text, m.Font));

			if(((x + unitWidth) > contentWidth) && (x > (left + _WRAP_INDENT)))
			{
				x = left + _WRAP_INDENT;
				y += lineHeight;
			}

			foreach((string Text, Font Font, Color Color) j in i)
			{
				_Runs.Add(new _Run(j.Text, j.Font, j.Color, new PointF(x, y)));
				x += _Measure(j.Text, j.Font);
			}

			width = Math.Max(width, x);
		}

		y += lineHeight;
		width = Math.Min(Math.Max(width, _PADDING), contentWidth);

		description = ((showDescriptions && (!string.IsNullOrWhiteSpace(signature.Description))) ? signature.Description : null);
		_Description = _ParameterDescription = null;
		_ParameterLabel = null;

		if(description is not null)
		{
			float natural = _Measure(description.Replace("\r", string.Empty).Split('\n').MaxBy(m => m.Length) ?? string.Empty, _Font);
			width = Math.Min(contentWidth, Math.Max(width, _PADDING + natural));
		}

		if(showDescriptions && (parameter is not null) && (!string.IsNullOrWhiteSpace(parameter.Description)))
		{
			_ParameterLabel = parameter.Label + ": ";
			width = Math.Min(contentWidth, Math.Max(width, _PADDING + _Measure(_ParameterLabel, _GetFont(FontStyle.Bold)) + _Measure(parameter.Description, _Font)));
		}

		width = (float) Math.Ceiling(width);

		if(description is not null)
		{
			_Description = _CreateText(description, width - _PADDING);

			y += _SECTION_GAP;
			_DescriptionLocation = new PointF(_PADDING, y);
			y += (float) Math.Ceiling(_Description.Measure().Height);
		}

		if((_ParameterLabel is not null) && (parameter is not null))
		{
			float labelWidth = _Measure(_ParameterLabel, _GetFont(FontStyle.Bold));
			float textLeft = (((labelWidth * 2f) < (width - _PADDING)) ? (_PADDING + labelWidth) : _PADDING);
			float textTop = ((textLeft == _PADDING) ? (y + _SECTION_GAP + lineHeight) : (y + _SECTION_GAP));

			_ParameterDescription = _CreateText(parameter.Description!, width - textLeft);

			y += _SECTION_GAP;
			_ParameterLabelLocation = new PointF(_PADDING, y);
			_ParameterDescriptionLocation = new PointF(textLeft, textTop);
			y = textTop + (float) Math.Ceiling(_ParameterDescription.Measure().Height);
		}

		return new SizeF(width + _PADDING, (float) Math.Ceiling(y + _PADDING));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user has clicked the "previous signature" arrow.</summary>
	internal event EventHandler? _PreviousClicked;

	/// <summary>Occurs when the user has clicked the "next signature" arrow.</summary>
	internal event EventHandler? _NextClicked;

	/// <summary>Occurs when a key is pressed while the window has the keyboard focus.</summary>
	/// <remarks>Some platforms give the keyboard focus to the window although it is not activated; the keys are passed on to the control
	///          that shows the signature help.</remarks>
	internal event EventHandler<KeyEventArgs>? _KeyPressed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies font and colors.</summary>
	/// <param name="font">Font.</param>
	/// <param name="back">Back color.</param>
	/// <param name="fore">Fore color.</param>
	/// <param name="detail">Fore color of counter and suffix.</param>
	/// <param name="highlight">Highlight color.</param>
	/// <param name="highlightStyle">Highlight style of the active parameter.</param>
	/// <param name="border">Border color.</param>
	internal void _ApplyStyle(Font font, Color back, Color fore, Color detail, Color highlight, ListHighlightStyle highlightStyle, Color border)
	{
		_SetFont(font);

		_Back = back;
		_Fore = fore;
		_Detail = detail;
		_Highlight = highlight;
		_HighlightStyle = highlightStyle;
		_Border = border;

		BackgroundColor = _Back;
	}


	/// <summary>Shows a signature.</summary>
	/// <param name="anchor">Screen bounds of the anchor character; the height is the line height.</param>
	/// <param name="signature">Signature.</param>
	/// <param name="signatureIndex">Index of the signature.</param>
	/// <param name="signatureCount">Number of signatures.</param>
	/// <param name="parameterIndex">Index of the active parameter, -1 for none.</param>
	/// <param name="showDescriptions">Determines if descriptions are displayed.</param>
	/// <param name="maximumWidth">Maximum window width.</param>
	/// <param name="owner">Owner window.</param>
	internal void _ShowSignature(RectangleF anchor, SignatureInfo signature, int signatureIndex, int signatureCount, int parameterIndex, bool showDescriptions, float maximumWidth, Window? owner)
	{
		RectangleF area = Screen.FromPoint(anchor.Location).WorkingArea;
		SizeF content = _Layout(signature, signatureIndex, signatureCount, parameterIndex, showDescriptions, Math.Min(maximumWidth, area.Width) - 2f);
		SizeF size = new(content.Width + 2f, content.Height + 2f);
		float x = anchor.Left - _PADDING - 1f;
		float y = anchor.Top - _LINE_GAP - size.Height;

		if(y < area.Top) { y = anchor.Bottom + _LINE_GAP; }
		x = Math.Max(area.Left, Math.Min(x, area.Right - size.Width));

		Rectangle bounds = Rectangle.Round(new RectangleF(x, y, size.Width, size.Height));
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
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Paint event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_Paint(object? sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;

		g.Clear(_Back);

		foreach(_Run i in _Runs) { g.DrawText(i.Font, i.Color, 1f + i.Location.X, 1f + i.Location.Y, i.Text); }

		if(_Description is not null) { g.DrawText(_Description, new PointF(1f + _DescriptionLocation.X, 1f + _DescriptionLocation.Y)); }

		if((_ParameterLabel is not null) && (_ParameterDescription is not null))
		{
			g.DrawText(_GetFont(FontStyle.Bold), _Fore, 1f + _ParameterLabelLocation.X, 1f + _ParameterLabelLocation.Y, _ParameterLabel);
			g.DrawText(_ParameterDescription, new PointF(1f + _ParameterDescriptionLocation.X, 1f + _ParameterDescriptionLocation.Y));
		}

		g.DrawRectangle(_Border, 0f, 0f, _Canvas.Width - 1f, _Canvas.Height - 1f);
	}


	/// <summary>Handles the MouseDown event of the drawing surface.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Canvas_MouseDown(object? sender, MouseEventArgs e)
	{
		if(e.Buttons != MouseButtons.Primary) { return; }

		PointF location = new(e.Location.X - 1f, e.Location.Y - 1f);

		if(_PreviousBounds.Contains(location))
		{
			_PreviousClicked?.Invoke(this, EventArgs.Empty);
			e.Handled = true;
		}
		else if(_NextBounds.Contains(location))
		{
			_NextClicked?.Invoke(this, EventArgs.Empty);
			e.Handled = true;
		}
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
			_Description = _ParameterDescription = null;
			_Runs.Clear();
			_ClearFonts();
			if(_FontOwned) { _Font.Dispose(); }
		}
		base.Dispose(disposing);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [struct] _Run                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This struct represents a text run of the signature line.</summary>
	/// <param name="Text">Text.</param>
	/// <param name="Font">Font.</param>
	/// <param name="Color">Color.</param>
	/// <param name="Location">Location relative to the content area.</param>
	private readonly record struct _Run(string Text, Font Font, Color Color, PointF Location);
}
