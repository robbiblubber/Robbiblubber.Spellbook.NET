namespace Robbiblubber.Spellbook.Controls;

using System.ComponentModel;
using System.Media;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the exception dialog of <see cref="ExceptionHandler"/>.</summary>
/// <remarks>The window shows an icon and the message at the top, the details below when they are expanded, and the buttons at the
///          bottom: Details and Copy on the left, Report Error, Exit and Continue on the right. Continue (or Exit if the application
///          cannot continue) is the default and the cancel button. The dialog result is <see cref="DialogResult.OK"/> for Continue
///          and <see cref="DialogResult.Abort"/> for Exit.</remarks>
[SupportedOSPlatform("windows")]
internal sealed class _ExceptionWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Logical width of the client area.</summary>
	private const int _WIDTH = 540;

	/// <summary>Logical height of the details.</summary>
	private const int _DETAILS_HEIGHT = 260;

	/// <summary>Logical size of the icon.</summary>
	private const int _ICON_SIZE = 32;

	/// <summary>Logical margin around icon and text.</summary>
	private const int _MARGIN = 20;

	/// <summary>Logical gap between icon and text.</summary>
	private const int _ICON_GAP = 12;

	/// <summary>Logical minimum width of a button.</summary>
	private const int _BUTTON_WIDTH = 88;

	/// <summary>Logical height of a button.</summary>
	private const int _BUTTON_HEIGHT = 28;

	/// <summary>Logical gap between buttons.</summary>
	private const int _BUTTON_GAP = 8;

	/// <summary>Logical padding of the button bar.</summary>
	private const int _FOOTER_PADDING = 12;

	/// <summary>Gap between the message and the option, in logical units.</summary>
	private const int _OPTION_GAP = 12;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Exception.</summary>
	private readonly Exception _Exception;

	/// <summary>Context of the exception.</summary>
	private readonly string? _Context;

	/// <summary>Details text.</summary>
	private readonly string _DetailsText;

	/// <summary>Message label.</summary>
	private readonly Label _Label;

	/// <summary>Details text box.</summary>
	private readonly ThemedTextBox _Details;

	/// <summary>Button bar.</summary>
	private readonly Panel _Footer;

	/// <summary>Icon image, NULL if it could not be loaded.</summary>
	private readonly Bitmap? _IconImage;

	/// <summary>Height of the client area without the details.</summary>
	private readonly int _CollapsedHeight;

	/// <summary>Height of the details.</summary>
	private readonly int _DetailsHeight;

	/// <summary>Determines if the details are shown.</summary>
	private bool _Expanded = false;

	/// <summary>Check box of the option, NULL if there is none.</summary>
	private readonly ThemedCheckBox? _Option;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context of the exception, NULL if unknown.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <param name="theme">Theme, NULL for the theme of the theme manager.</param>
	/// <param name="hasOwner">Determines if the window has an owner.</param>
	/// <param name="note">Note below the message, NULL for none.</param>
	/// <param name="option">Text of a check box below the message, NULL for none.</param>
	internal _ExceptionWindow(Exception exception, string? context, bool canContinue, Theme? theme, bool hasOwner, string? note = null,
							  string? option = null)
	{
		_Exception = exception;
		_Context = context;
		_DetailsText = ExceptionHandler.GetDetails(exception, context);

		SuspendLayout();
		AutoScaleMode = AutoScaleMode.None;
		Font = (SystemFonts.MessageBoxFont ?? Control.DefaultFont);
		Text = ExceptionHandler._Caption;
		FormBorderStyle = FormBorderStyle.Sizable;
		MinimizeBox = MaximizeBox = false;
		ShowIcon = false;
		ShowInTaskbar = !hasOwner;
		StartPosition = (hasOwner ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen);
		KeyPreview = true;

		float scale = (DeviceDpi / 96f);
		int s(int value) => (int) Math.Round(value * scale);

		int iconSize = s(_ICON_SIZE);
		try
		{
			using Icon icon = SystemIcons.GetStockIcon(StockIconId.Error, iconSize);
			_IconImage = icon.ToBitmap();
		}
		catch(Exception) { iconSize = 0; } // no icon then

		int width = s(_WIDTH);
		int iconGap = ((iconSize > 0) ? s(_ICON_GAP) : 0);
		int textWidth = (width - (2 * s(_MARGIN)) - iconSize - iconGap);
		TextFormatFlags flags = (TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
		string text = _GetMessage(exception, canContinue, note);
		int maxTextHeight = (Screen.FromPoint(Cursor.Position).WorkingArea.Height / 2);
		Size textSize = TextRenderer.MeasureText(text, Font, new Size(textWidth, int.MaxValue), flags);
		int textHeight = Math.Min(textSize.Height, maxTextHeight);
		int optionHeight = 0;
		if(!string.IsNullOrWhiteSpace(option))
		{
			_Option = new ThemedCheckBox() { Text = option, AutoSize = true, TabIndex = 3 };
			optionHeight = (s(_OPTION_GAP) + _Option.PreferredSize.Height);
		}
		int headerHeight = (Math.Max(iconSize, textHeight + optionHeight) + (2 * s(_MARGIN)));

		// the panels get their final width before the anchored controls are added, so that the anchors keep the positions
		Panel header = new() { Dock = DockStyle.Top, Width = width, Height = headerHeight };
		if(_IconImage is not null)
		{
			header.Controls.Add(new PictureBox()
			{
				Image = _IconImage, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(s(_MARGIN), s(_MARGIN), iconSize, iconSize), TabStop = false
			});
		}
		Panel textPanel = new()
		{
			Bounds = new Rectangle(s(_MARGIN) + iconSize + iconGap, s(_MARGIN), textWidth, textHeight),
			Anchor = (AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right),
			AutoScroll = (textSize.Height > textHeight)
		};
		_Label = new Label()
		{
			AutoSize = false, UseMnemonic = false, Text = text,
			Size = new Size(textWidth - (textPanel.AutoScroll ? SystemInformation.VerticalScrollBarWidth : 0), textSize.Height)
		};
		textPanel.Controls.Add(_Label);
		header.Controls.Add(textPanel);
		if(_Option is not null)
		{
			_Option.Location = new Point(textPanel.Left, (textPanel.Bottom + s(_OPTION_GAP)));
			header.Controls.Add(_Option);
		}

		_DetailsHeight = s(_DETAILS_HEIGHT);
		_Details = new ThemedTextBox()
		{
			Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill,
			Font = new Font(FontFamily.GenericMonospace, Font.SizeInPoints), Text = _DetailsText.Replace("\r\n", "\n").Replace("\n", "\r\n"),
			Visible = false, TabIndex = 10
		};
		Panel detailsPanel = new() { Dock = DockStyle.Fill, Padding = new Padding(s(_FOOTER_PADDING), 0, s(_FOOTER_PADDING), s(_FOOTER_PADDING)) };
		detailsPanel.Controls.Add(_Details);

		Size buttonSize = new(s(_BUTTON_WIDTH), s(_BUTTON_HEIGHT));
		int footerHeight = (buttonSize.Height + (2 * s(_FOOTER_PADDING)));
		_Footer = new Panel() { Dock = DockStyle.Bottom, Width = width, Height = footerHeight };
		_Footer.Paint += _Footer_Paint;

		ThemedButton newButton(string caption, int x, bool right)
		{
			int w = Math.Max(buttonSize.Width, TextRenderer.MeasureText(caption.Replace("&", string.Empty), Font).Width + s(24));
			ThemedButton rval = new() { Text = caption, Size = new Size(w, buttonSize.Height) };
			rval.Location = new Point((right ? (x - w) : x), s(_FOOTER_PADDING));
			if(right) { rval.Anchor = (AnchorStyles.Top | AnchorStyles.Right); }
			_Footer.Controls.Add(rval);
			return rval;
		}

		int left = s(_FOOTER_PADDING);
		_ButtonDetails = newButton(ExceptionHandlerTexts.Details, left, false);
		_ButtonDetails.TabIndex = 4;
		_ButtonDetails.Click += _ButtonDetails_Click;
		left = (_ButtonDetails.Right + s(_BUTTON_GAP));
		_ButtonCopy = newButton(ExceptionHandlerTexts.Copy, left, false);
		_ButtonCopy.TabIndex = 5;
		_ButtonCopy.Click += _ButtonCopy_Click;

		int right = (width - s(_FOOTER_PADDING));
		_ButtonContinue = null;
		if(canContinue)
		{
			_ButtonContinue = newButton(ExceptionHandlerTexts.Continue, right, true);
			_ButtonContinue.DialogResult = DialogResult.OK;
			_ButtonContinue.TabIndex = 0;
			right = (_ButtonContinue.Left - s(_BUTTON_GAP));
		}
		_ButtonExit = newButton(ExceptionHandlerTexts.Exit, right, true);
		_ButtonExit.DialogResult = DialogResult.Abort;
		_ButtonExit.TabIndex = 1;
		right = (_ButtonExit.Left - s(_BUTTON_GAP));
		_ButtonReport = null;
		if(ExceptionHandler._CanReport)
		{
			_ButtonReport = newButton(ExceptionHandlerTexts.Report, right, true);
			_ButtonReport.TabIndex = 2;
			_ButtonReport.Click += _ButtonReport_Click;
		}

		Controls.Add(detailsPanel);
		Controls.Add(header);
		Controls.Add(_Footer);

		_CollapsedHeight = (headerHeight + footerHeight);
		ClientSize = new Size(width, _CollapsedHeight);
		MinimumSize = Size;

		AcceptButton = (_ButtonContinue ?? _ButtonExit);
		CancelButton = (_ButtonContinue ?? _ButtonExit);
		ActiveControl = (Control) AcceptButton;

		ResumeLayout(false);
		ThemeManager.Apply(this, theme);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the message.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <param name="note">Note, NULL for none.</param>
	/// <returns>Returns the message.</returns>
	private static string _GetMessage(Exception exception, bool canContinue, string? note)
	{
		StringBuilder rval = new();

		rval.Append(ExceptionHandlerTexts.Message);
		if(!canContinue) { rval.Append(' ').Append(ExceptionHandlerTexts.Fatal); }
		rval.Append("\n\n").Append(exception.Message);
		if(!string.IsNullOrWhiteSpace(note)) { rval.Append("\n\n").Append(note); }
		if(canContinue) { rval.Append("\n\n").Append(ExceptionHandlerTexts.Hint); }
		if(ExceptionHandler._LogFile is string file) { rval.Append("\n\n").Append(ExceptionHandlerTexts.Log).Append('\n').Append(file); }

		return rval.ToString();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Copies the details to the clipboard.</summary>
	private void _Copy()
	{
		try
		{
			Clipboard.SetText(_DetailsText);
		}
		catch(Exception ex) when (ex is ExternalException or ThreadStateException) {} // the clipboard is used by another program
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the Continue button, NULL if the application cannot continue.</summary>
	internal ThemedButton? _ButtonContinue
	{
		get;
	}


	/// <summary>Gets the Exit button.</summary>
	internal ThemedButton _ButtonExit
	{
		get;
	}


	/// <summary>Gets the Report Error button, NULL if there is no handler for <see cref="ExceptionHandler.ReportRequested"/>.</summary>
	internal ThemedButton? _ButtonReport
	{
		get;
	}


	/// <summary>Gets the Details button.</summary>
	internal ThemedButton _ButtonDetails
	{
		get;
	}


	/// <summary>Gets the Copy button.</summary>
	internal ThemedButton _ButtonCopy
	{
		get;
	}


	/// <summary>Gets the message.</summary>
	internal string _MessageText
	{
		get { return _Label.Text; }
	}


	/// <summary>Gets the details.</summary>
	internal string _DetailsContent
	{
		get { return _DetailsText; }
	}


	/// <summary>Gets the check box of the option, NULL if there is none.</summary>
	internal ThemedCheckBox? _OptionBox
	{
		get { return _Option; }
	}


	/// <summary>Gets if the check box of the option is checked; FALSE if there is none.</summary>
	internal bool _OptionChecked
	{
		get { return (_Option?.Checked ?? false); }
	}


	/// <summary>Gets or sets if the details are shown.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	internal bool _DetailsShown
	{
		get { return _Expanded; }
		set
		{
			if(value == _Expanded) return;

			_Expanded = value;
			_Details.Visible = value;
			MinimumSize = Size.Empty;
			ClientSize = new Size(ClientSize.Width, (_CollapsedHeight + (value ? _DetailsHeight : 0)));
			MinimumSize = new Size(Width, (value ? (Height - _DetailsHeight + (_DetailsHeight / 2)) : Height));
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Paint event of the button bar: draws a separator line at the top.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Footer_Paint(object? sender, PaintEventArgs e)
	{
		using Pen pen = new(ThemeManager.GetTheme(this)[ThemeColor.SEPARATOR]);
		e.Graphics.DrawLine(pen, 0, 0, _Footer.Width, 0);
	}


	/// <summary>Handles the Click event of the Details button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonDetails_Click(object? sender, EventArgs e)
	{
		_DetailsShown = !_DetailsShown;
	}


	/// <summary>Handles the Click event of the Copy button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonCopy_Click(object? sender, EventArgs e)
	{
		_Copy();
	}


	/// <summary>Handles the Click event of the Report Error button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonReport_Click(object? sender, EventArgs e)
	{
		ExceptionHandler._RequestReport(this, _Exception, _Context, _DetailsText);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Form                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if(((keyData == (Keys.Control | Keys.C)) || (keyData == (Keys.Control | Keys.Insert))) && (!(_Details.Focused && (_Details.SelectionLength > 0))))
		{
			_Copy();
			return true;
		}

		return base.ProcessCmdKey(ref msg, keyData);
	}


	/// <inheritdoc/>
	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		SystemSounds.Hand.Play();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_IconImage?.Dispose();
			_Details.Font.Dispose();
		}
		base.Dispose(disposing);
	}
}
