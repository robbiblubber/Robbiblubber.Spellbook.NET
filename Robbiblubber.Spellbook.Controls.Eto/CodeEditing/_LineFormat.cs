namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class describes how the lines of an editor are laid out.</summary>
/// <param name="Font">Font.</param>
/// <param name="Color">Color of text without a run.</param>
/// <param name="TabWidth">Width of a tab.</param>
/// <param name="WrapWidth">Width at which lines are wrapped, NULL if they are not wrapped.</param>
/// <param name="Baseline">Distance of the baseline from the top of a row.</param>
internal sealed record _LineFormat(Font Font, Color Color, float TabWidth, float? WrapWidth, float Baseline);
