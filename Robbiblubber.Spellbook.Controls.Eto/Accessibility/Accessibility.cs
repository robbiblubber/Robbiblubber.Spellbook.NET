namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class provides accessible names and descriptions for controls, which screen readers announce.</summary>
/// <remarks><para>Eto.Forms has no accessibility properties of its own. This class passes them to the native controls through the
///          platform library (WPF: <c>AutomationProperties</c>, GTK: ATK). Self-drawn controls of this library use the name in their own
///          accessibility implementation; if no name is set, they use their text.</para>
///          <code>Accessibility.SetName(_ButtonSearch, "Search");
/// Accessibility.SetLabeledBy(_TextQuery, _LabelQuery);</code></remarks>
public static class Accessibility
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Entry                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class holds the accessibility settings of a control.</summary>
	private sealed class _Entry
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public members                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Accessible name, NULL if none is set.</summary>
		public string? Name = null;

		/// <summary>Accessible description, NULL if none is set.</summary>
		public string? Description = null;

		/// <summary>Label, NULL if none is set.</summary>
		public WeakReference<Control>? Label = null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Settings by control.</summary>
	private static readonly ConditionalWeakTable<Control, _Entry> _Entries = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the settings of a control, NULL if it has none.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the settings.</returns>
	private static _Entry? _Get(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);
		return (_Entries.TryGetValue(control, out _Entry? rval) ? rval : null);
	}


	/// <summary>Notifies the control of a change.</summary>
	/// <param name="control">Control.</param>
	private static void _OnChanged(Control control)
	{
		_Update(control);
		Changed?.Invoke(control, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Notifies the platform that the accessible state of a self-drawn control may have changed.</summary>
	/// <param name="control">Control.</param>
	/// <remarks>The call is cheap; the platform compares the state with the last one it has reported when it is idle.</remarks>
	internal static void _Update(Control control)
	{
		if(control is _IAccessibleControl) { _PlatformServices._Current._UpdateAccessible(control); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the accessible name, description or label of a control has been changed.</summary>
	/// <remarks>The sender is the control.</remarks>
	public static event EventHandler? Changed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the accessible name of a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="name">Name, NULL to remove it.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void SetName(Control control, string? name)
	{
		ArgumentNullException.ThrowIfNull(control);

		_Entries.GetValue(control, m => new _Entry()).Name = name;
		_PlatformServices._Current._SetAccessibleName(control, name);
		_OnChanged(control);
	}


	/// <summary>Gets the accessible name of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the name, NULL if none has been set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static string? GetName(Control control)
	{
		return _Get(control)?.Name;
	}


	/// <summary>Sets the accessible description of a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="description">Description, NULL to remove it.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void SetDescription(Control control, string? description)
	{
		ArgumentNullException.ThrowIfNull(control);

		_Entries.GetValue(control, m => new _Entry()).Description = description;
		_PlatformServices._Current._SetAccessibleDescription(control, description);
		_OnChanged(control);
	}


	/// <summary>Gets the accessible description of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the description, NULL if none has been set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static string? GetDescription(Control control)
	{
		return _Get(control)?.Description;
	}


	/// <summary>Sets the label that names a control, for example the label in front of a text box.</summary>
	/// <param name="control">Control.</param>
	/// <param name="label">Label, NULL to remove it.</param>
	/// <remarks>Screen readers announce the text of the label as the name of the control. If the label is a <see cref="Label"/> with a
	///          mnemonic, the mnemonic moves the focus to the control.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void SetLabeledBy(Control control, Control? label)
	{
		ArgumentNullException.ThrowIfNull(control);

		_Entry entry = _Entries.GetValue(control, m => new _Entry());
		Control? old = null;
		entry.Label?.TryGetTarget(out old);

		entry.Label = ((label is null) ? null : new WeakReference<Control>(label));
		_PlatformServices._Current._SetLabeledBy(control, old, label);
		_OnChanged(control);
	}


	/// <summary>Gets the label that names a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the label, NULL if none has been set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static Control? GetLabeledBy(Control control)
	{
		Control? rval = null;
		_Get(control)?.Label?.TryGetTarget(out rval);

		return rval;
	}
}
