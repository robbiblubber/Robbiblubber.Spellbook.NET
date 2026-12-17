namespace Robbiblubber.Spellbook.Controls;



/// <summary>Classes that provide an <see cref="IEditable"/> implementation through a property implement this interface.</summary>
/// <remarks>This allows controls to delegate edit commands to another object, for example an editor wrapper, without implementing
///          <see cref="IEditable"/> themselves.</remarks>
public interface IEditableBearing
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the object that handles edit commands, NULL if the object does not handle edit commands at the moment.</summary>
	public IEditable? Editable { get; }
}
