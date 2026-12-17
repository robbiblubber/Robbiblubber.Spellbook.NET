namespace Robbiblubber.Spellbook.Controls;



/// <summary>Self-drawn controls that provide their own accessibility implementation implement this interface.</summary>
/// <remarks>The control calls <see cref="Accessibility._Update(Eto.Forms.Control)"/> when its accessible state may have changed, for
///          example when it paints; the platform library compares the snapshots and notifies screen readers of the changes.</remarks>
internal interface _IAccessibleControl
{
	/// <summary>Returns a snapshot of the accessible state of the control.</summary>
	/// <returns>Returns the element that represents the control.</returns>
	internal _AccessibleElement _GetAccessibleElement();
}
