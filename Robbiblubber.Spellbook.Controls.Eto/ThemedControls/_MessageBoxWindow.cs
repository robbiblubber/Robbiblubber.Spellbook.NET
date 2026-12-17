namespace Robbiblubber.Spellbook.Controls;

using System.ComponentModel;
using System.Text;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the window of <see cref="ThemedMessageBox"/>.</summary>
/// <remarks>The window is laid out like a Windows message box: icon and text at the top, the buttons right-aligned at the bottom below
///          a separator line.</remarks>
internal sealed class _MessageBoxWindow: Dialog<DialogResult>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Logical maximum width of the text.</summary>
	private const int _MAX_TEXT_WIDTH = 460;

	/// <summary>Logical minimum width of the client area.</summary>
	private const int _MIN_WIDTH = 220;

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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Message text.</summary>
	private readonly string _Message;

	/// <summary>Message type.</summary>
	private readonly MessageBoxType _Type;

	/// <summary>Result when the window is closed without a button, NULL if it cannot be closed without a button.</summary>
	private readonly DialogResult? _CancelResult;

	/// <summary>Buttons.</summary>
	private readonly List<ThemedButton> _ButtonList = new();

	/// <summary>Button that has the focus when the window is shown.</summary>
	private readonly ThemedButton _DefaultButton;

	/// <summary>Button bar.</summary>
	private readonly Drawable _Footer;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Message text.</param>
	/// <param name="caption">Caption.</param>
	/// <param name="buttons">Buttons.</param>
	/// <param name="type">Message type.</param>
	/// <param name="defaultButton">Default button.</param>
	/// <param name="theme">Theme, NULL for the theme of the application.</param>
	/// <param name="hasOwner">Determines if the window has an owner.</param>
	internal _MessageBoxWindow(string text, string caption, MessageBoxButtons buttons, MessageBoxType type, MessageBoxDefaultButton defaultButton, Theme? theme, bool hasOwner)
	{
		_Message = text;
		_Type = type;
		_CancelResult = _GetCancelResult(buttons);

		Title = caption;
		Resizable = false;
		Minimizable = Maximizable = false;
		ShowInTaskbar = !hasOwner;
		Closeable = _CancelResult.HasValue;
		Result = (_CancelResult ?? DialogResult.None);
		MinimumSize = new Size(_MIN_WIDTH, 0);

		Label label = new() { Text = text, Wrap = WrapMode.Word, UseMnemonic = false };
		FormattedText measure = new() { Text = text, Font = label.Font, MaximumWidth = _MAX_TEXT_WIDTH, Wrap = FormattedTextWrapMode.Word };
		SizeF textSize = measure.Measure();
		int textWidth = (int) Math.Ceiling(Math.Min(textSize.Width + 1f, _MAX_TEXT_WIDTH));
		int maxTextHeight = (int) (Screen.FromPoint(Mouse.Position).WorkingArea.Height * 2f / 3f);
		label.Width = textWidth;

		Control textControl = label;
		if(textSize.Height > maxTextHeight)
		{
			textControl = new Scrollable() { Content = label, Border = BorderType.None, ExpandContentWidth = true, Height = maxTextHeight, Width = (textWidth + 24) };
		}

		TableLayout header = new() { Padding = _MARGIN, Spacing = new Size(_ICON_GAP, 0) };
		TableLayout textCell = new(new TableRow() { ScaleHeight = true }, new TableRow(textControl), new TableRow() { ScaleHeight = true });
		if(_GetIcon(type, text) is _MessageIcon icon)
		{
			header.Rows.Add(new TableRow(new TableLayout(icon, null), new TableCell(textCell, true)));
		}
		else { header.Rows.Add(new TableRow(new TableCell(textCell, true))); }

		DialogResult[] results = _GetResults(buttons);
		TableRow buttonRow = new(new TableCell(null, true));
		foreach(DialogResult i in results)
		{
			DialogResult result = i;
			ThemedButton button = new(ThemedMessageBoxTexts._Get(i), (s, e) => Close(result));
			button.Width = Math.Max(_BUTTON_WIDTH, button.MinimumSize.Width);
			if(_CancelResult == i) { button.IsCancel = true; }

			_ButtonList.Add(button);
			buttonRow.Cells.Add(button);
		}

		DialogResult target = defaultButton switch
		{
			MessageBoxDefaultButton.Yes => DialogResult.Yes,
			MessageBoxDefaultButton.No => DialogResult.No,
			MessageBoxDefaultButton.Cancel => DialogResult.Cancel,
			_ => results[0]
		};
		int index = Array.IndexOf(results, target);
		_DefaultButton = _ButtonList[(index < 0) ? 0 : index];
		_DefaultButton.IsDefault = true;

		_Footer = new Drawable() { Padding = _FOOTER_PADDING, Content = new TableLayout(buttonRow) { Spacing = new Size(_BUTTON_GAP, 0) } };
		_Footer.Paint += _Footer_Paint;

		Content = new TableLayout(new TableRow(header) { ScaleHeight = true }, _Footer);

		ThemeManager.Apply(this, theme);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dialog results of the buttons.</summary>
	/// <param name="buttons">Buttons.</param>
	/// <returns>Returns the results in the order of the buttons.</returns>
	private static DialogResult[] _GetResults(MessageBoxButtons buttons)
	{
		return buttons switch
		{
			MessageBoxButtons.OKCancel => new[] { DialogResult.Ok, DialogResult.Cancel },
			MessageBoxButtons.YesNoCancel => new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel },
			MessageBoxButtons.YesNo => new[] { DialogResult.Yes, DialogResult.No },
			_ => new[] { DialogResult.Ok }
		};
	}


	/// <summary>Gets the result when the window is closed with Esc or the close button.</summary>
	/// <param name="buttons">Buttons.</param>
	/// <returns>Returns the result, NULL if the window cannot be closed without a button.</returns>
	private static DialogResult? _GetCancelResult(MessageBoxButtons buttons)
	{
		return buttons switch
		{
			MessageBoxButtons.OK => DialogResult.Ok,
			MessageBoxButtons.YesNo => null,
			_ => DialogResult.Cancel
		};
	}


	/// <summary>Gets the icon for a message type.</summary>
	/// <param name="type">Message type.</param>
	/// <param name="text">Message text.</param>
	/// <returns>Returns the icon control, NULL for none.</returns>
	/// <remarks>Information messages without text have no icon.</remarks>
	private static _MessageIcon? _GetIcon(MessageBoxType type, string text)
	{
		return (((type == MessageBoxType.Information) && (text.Length == 0)) ? null : new _MessageIcon(type));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the buttons.</summary>
	internal IReadOnlyList<ThemedButton> _Buttons
	{
		get { return _ButtonList; }
	}


	/// <summary>Gets if the window can be closed without a button.</summary>
	internal bool _Closable
	{
		get { return _CancelResult.HasValue; }
	}


	/// <summary>Gets the message type.</summary>
	internal MessageBoxType _MessageType
	{
		get { return _Type; }
	}


	/// <summary>Gets the text that Ctrl+C copies, in the format of Windows message boxes.</summary>
	internal string _CopyText
	{
		get
		{
			const string LINE = "---------------------------";
			string nl = Environment.NewLine;
			StringBuilder rval = new();

			rval.Append(LINE).Append(nl).Append(Title).Append(nl).Append(LINE).Append(nl);
			rval.Append(_Message).Append(nl).Append(LINE).Append(nl);
			rval.Append(string.Join("   ", _ButtonList.Select(m => _ControlRenderer._StripMnemonic(m.Text)))).Append("   ").Append(nl).Append(LINE).Append(nl);

			return rval.ToString();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Paint event of the button bar: draws a separator line at the top.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Footer_Paint(object? sender, PaintEventArgs e)
	{
		e.Graphics.FillRectangle(ThemeManager.GetTheme(this)[ThemeColor.SEPARATOR], 0f, 0f, _Footer.Width, 1f);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Dialog                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		if((e.KeyData == (Application.Instance.CommonModifier | Keys.C)) || (e.KeyData == (Keys.Control | Keys.Insert)))
		{
			try
			{
				Clipboard.Instance.Text = _CopyText;
			}
			catch(Exception) {}
			e.Handled = true;
			return;
		}

		base.OnKeyDown(e);
	}


	/// <inheritdoc/>
	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);

		_DefaultButton.Focus();
		_PlatformServices._Current._PlaySound(_Type);
	}


	/// <inheritdoc/>
	protected override void OnClosing(CancelEventArgs e)
	{
		if((!_CancelResult.HasValue) && (Result == DialogResult.None)) { e.Cancel = true; }

		base.OnClosing(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing) { _Footer.Paint -= _Footer_Paint; }

		base.Dispose(disposing);
	}
}
