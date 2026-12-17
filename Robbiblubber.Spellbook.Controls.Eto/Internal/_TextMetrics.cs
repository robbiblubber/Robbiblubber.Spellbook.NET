namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class measures text.</summary>
/// <remarks><c>Font.MeasureString</c> of Eto.Gtk returns wrong widths for right-to-left text and when the default direction of GTK is
///          right to left, because it measures with a layout of the maximum width. This class measures with
///          <see cref="FormattedText"/>, which works on all platforms.</remarks>
internal static class _TextMetrics
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Formatted text used for measuring.</summary>
	[ThreadStatic]
	private static FormattedText? _Text;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Measures a single-line text.</summary>
	/// <param name="font">Font.</param>
	/// <param name="text">Text.</param>
	/// <returns>Returns the size of the text.</returns>
	internal static SizeF _Measure(Font font, string? text)
	{
		_Text ??= new FormattedText() { Wrap = FormattedTextWrapMode.None, Trimming = FormattedTextTrimming.None };

		_Text.Font = font;
		_Text.Text = (text ?? string.Empty);

		return _Text.Measure();
	}
}
