namespace Robbiblubber.Spellbook.Controls;

using System.Text;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the exception dialog of <see cref="ExceptionHandler"/>.</summary>
/// <remarks>The window shows an icon and the message at the top, the details below when they are expanded, and the buttons at the
///          bottom: Details and Copy on the left, Report Error, Exit and Continue on the right. Continue (or Exit if the application
///          cannot continue) is the default and the cancel button. The dialog result is <see cref="DialogResult.Ok"/> for Continue
///          and <see cref="DialogResult.Abort"/> for Exit.</remarks>
internal sealed class _ExceptionWindow: Dialog<DialogResult>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Logical width of the client area.</summary>
	private const int _WIDTH = 540;

	/// <summary>Logical height of the details.</summary>
	private const int _DETAILS_HEIGHT = 260;

	/// <summary>Logical margin around icon and text.</summary>
	private const int _MARGIN = 20;

	/// <summary>Logical gap between icon and text.</summary>
	private const int _ICON_GAP = 12;

	/// <summary>Logical minimum width of a button.</summary>
	private const int _BUTTON_WIDTH = 88;

	/// <summary>Logical gap between buttons.</summary>
	private const int _BUTTON_GAP = 8;

	/// <summary>Logical padding of the button bar.</summary>
	private const int _FOOTER_PADDING = 12;

	/// <summary>Logical gap between the message and the option.</summary>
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

	/// <summary>Details text area.</summary>
	private readonly TextArea _Details;

	/// <summary>Button bar.</summary>
	private readonly Drawable _Footer;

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

		Title = ExceptionHandler._Caption;
		Resizable = true;
		Minimizable = Maximizable = false;
		ShowInTaskbar = !hasOwner;
		Result = (canContinue ? DialogResult.Ok : DialogResult.Abort);

		int textWidth = (_WIDTH - (2 * _MARGIN) - _MessageIcon._SIZE - _ICON_GAP);
		string text = _GetMessage(exception, canContinue, note);
		_Label = new Label() { Text = text, Wrap = WrapMode.Word, UseMnemonic = false, Width = textWidth };
		FormattedText measure = new() { Text = text, Font = _Label.Font, MaximumWidth = textWidth, Wrap = FormattedTextWrapMode.Word };
		int maxTextHeight = (int) (Screen.FromPoint(Mouse.Position).WorkingArea.Height / 2f);

		Control textControl = _Label;
		if(measure.Measure().Height > maxTextHeight)
		{
			textControl = new Scrollable() { Content = _Label, Border = BorderType.None, ExpandContentWidth = true, Height = maxTextHeight };
		}

		TableLayout textCell = new() { Spacing = new Size(0, _OPTION_GAP) };
		textCell.Rows.Add(new TableRow(textControl));
		if(!string.IsNullOrWhiteSpace(option))
		{
			_Option = new ThemedCheckBox(option);
			textCell.Rows.Add(new TableRow(new TableLayout(new TableRow(_Option, null))));
		}

		TableLayout header = new() { Padding = _MARGIN, Spacing = new Size(_ICON_GAP, 0) };
		header.Rows.Add(new TableRow(new TableLayout(new _MessageIcon(MessageBoxType.Error), null), new TableCell(textCell, true)));

		_Details = new TextArea()
		{
			ReadOnly = true, Wrap = false, Text = _DetailsText, Font = new Font(FontFamilies.Monospace, SystemFonts.Default().Size), Visible = false,
			Height = _DETAILS_HEIGHT
		};

		ThemedButton newButton(string caption, EventHandler<EventArgs> click)
		{
			ThemedButton rval = new(caption, click);
			rval.Width = Math.Max(_BUTTON_WIDTH, rval.MinimumSize.Width);
			return rval;
		}

		_ButtonDetails = newButton(ExceptionHandlerTexts.Details, _ButtonDetails_Click);
		_ButtonCopy = newButton(ExceptionHandlerTexts.Copy, _ButtonCopy_Click);
		_ButtonReport = (ExceptionHandler._CanReport ? newButton(ExceptionHandlerTexts.Report, _ButtonReport_Click) : null);
		_ButtonExit = newButton(ExceptionHandlerTexts.Exit, (s, e) => Close(DialogResult.Abort));
		_ButtonContinue = (canContinue ? newButton(ExceptionHandlerTexts.Continue, (s, e) => Close(DialogResult.Ok)) : null);

		ThemedButton main = (_ButtonContinue ?? _ButtonExit);
		main.IsDefault = main.IsCancel = true;

		TableRow buttonRow = new(_ButtonDetails, _ButtonCopy, new TableCell(null, true));
		if(_ButtonReport is not null) { buttonRow.Cells.Add(_ButtonReport); }
		buttonRow.Cells.Add(_ButtonExit);
		if(_ButtonContinue is not null) { buttonRow.Cells.Add(_ButtonContinue); }

		_Footer = new Drawable() { Padding = _FOOTER_PADDING, Content = new TableLayout(buttonRow) { Spacing = new Size(_BUTTON_GAP, 0) } };
		_Footer.Paint += _Footer_Paint;

		TableLayout details = new() { Padding = new Padding(_FOOTER_PADDING, 0, _FOOTER_PADDING, _FOOTER_PADDING) };
		details.Rows.Add(new TableRow(_Details) { ScaleHeight = true });

		Content = new TableLayout(new TableRow(header), new TableRow(details) { ScaleHeight = true }, new TableRow(_Footer));
		Width = _WIDTH;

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
			Clipboard.Instance.Text = _DetailsText;
		}
		catch(Exception) {} // the clipboard is used by another program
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
	internal bool _DetailsShown
	{
		get { return _Expanded; }
		set
		{
			if(value == _Expanded) return;

			_Expanded = value;
			Size size = ClientSize;
			_Details.Visible = value;
			ClientSize = new Size(size.Width, (size.Height + (value ? _DETAILS_HEIGHT : -_DETAILS_HEIGHT)));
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
		e.Graphics.FillRectangle(ThemeManager.GetTheme(this)[ThemeColor.SEPARATOR], 0f, 0f, _Footer.Width, 1f);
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
	// [override] Dialog                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		bool copy = ((e.KeyData == (Application.Instance.CommonModifier | Keys.C)) || (e.KeyData == (Keys.Control | Keys.Insert)));
		if(copy && (!(_Details.HasFocus && (!string.IsNullOrEmpty(_Details.SelectedText)))))
		{
			_Copy();
			e.Handled = true;
			return;
		}

		base.OnKeyDown(e);
	}


	/// <inheritdoc/>
	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);

		(_ButtonContinue ?? _ButtonExit).Focus();
		_PlatformServices._Current._PlaySound(MessageBoxType.Error);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_Footer.Paint -= _Footer_Paint;
			_Details.Font.Dispose();
		}
		base.Dispose(disposing);
	}
}
