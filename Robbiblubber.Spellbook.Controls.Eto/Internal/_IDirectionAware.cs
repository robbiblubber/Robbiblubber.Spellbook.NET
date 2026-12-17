namespace Robbiblubber.Spellbook.Controls;



/// <summary>Self-drawn controls that need more than a repaint when their text direction changes implement this interface.</summary>
internal interface _IDirectionAware
{
	/// <summary>Called when the text direction of the control has changed.</summary>
	/// <param name="rightToLeft">Determines if the control flows from right to left.</param>
	internal void _OnDirectionChanged(bool rightToLeft);
}
