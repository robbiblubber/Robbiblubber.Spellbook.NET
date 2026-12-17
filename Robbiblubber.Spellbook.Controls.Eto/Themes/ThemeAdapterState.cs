namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Reflection;
using System.Runtime.CompilerServices;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class remembers the original state of a themed control.</summary>
/// <remarks><para>Theme adapters change properties only through <see cref="ApplyColor(object, string, ThemeColor?)"/> and
///          <see cref="SetValue(object, string, object?)"/>. The first change of a property remembers its original value; when the theme
///          manager restores the control, all properties get their original values back. Properties are addressed by name, so they can
///          belong to the control or to another object of the control.</para>
///          <para>Eto does not tell if a color has been set explicitly, and some platforms do not report the current value of a color
///          reliably after the control has been shown (GTK text boxes, for example). Unlike the Windows Forms library, themed
///          properties are therefore always set; a color that the application sets after the control has been themed is replaced with
///          the next theme change.</para></remarks>
public sealed class ThemeAdapterState
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Original values by target and property.</summary>
	private readonly Dictionary<(object Target, string Property), _Original> _Originals = new(new _KeyComparer());

	/// <summary>Restore actions by key.</summary>
	private readonly Dictionary<string, Action> _Restores = new();

	/// <summary>Unsubscribe actions by key.</summary>
	private readonly Dictionary<string, Action> _Unsubscribes = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="control">Control.</param>
	internal ThemeAdapterState(Control control)
	{
		Control = control;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a writable property.</summary>
	/// <param name="target">Object.</param>
	/// <param name="property">Property name.</param>
	/// <returns>Returns the property.</returns>
	/// <exception cref="ArgumentException">Thrown when the object does not have a readable and writable property of this name.</exception>
	private static PropertyInfo _GetProperty(object target, string property)
	{
		PropertyInfo? rval = target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public);
		if((rval is null) || !rval.CanRead || !rval.CanWrite) { throw new ArgumentException($"The type {target.GetType().Name} does not have a writable property {property}.", nameof(property)); }
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets a property and remembers its original value.</summary>
	/// <param name="target">Object.</param>
	/// <param name="property">Property name.</param>
	/// <param name="value">Value.</param>
	private void _Set(object target, string property, object? value)
	{
		if(!_Originals.TryGetValue((target, property), out _Original? original))
		{
			original = new _Original(target, _GetProperty(target, property));
			_Originals.Add((target, property), original);
		}

		original.Set(value);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the theme that has been resolved for the control when the theme was last applied.</summary>
	internal Theme? _Resolved
	{
		get; set;
	}


	/// <summary>Gets the number of remembered properties.</summary>
	internal int _Count
	{
		get { return _Originals.Count; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Restores all properties, runs the restore actions and removes the subscriptions.</summary>
	internal void _Restore()
	{
		foreach(_Original i in _Originals.Values) { i.Restore(); }
		_Originals.Clear();

		foreach(Action i in _Restores.Values) { i(); }
		_Restores.Clear();

		foreach(Action i in _Unsubscribes.Values) { i(); }
		_Unsubscribes.Clear();
		Theme = null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the control.</summary>
	public Control Control
	{
		get;
	}


	/// <summary>Gets the theme that is applied to the control, NULL if the control is in its original state.</summary>
	public Theme? Theme
	{
		get; internal set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets a color property to a color of the theme.</summary>
	/// <param name="target">Object, usually the control.</param>
	/// <param name="property">Name of a property of type <see cref="Color"/>.</param>
	/// <param name="role">Color role, NULL to restore the original value.</param>
	/// <returns>Returns <c>true</c> if the color has been set.</returns>
	/// <exception cref="InvalidOperationException">Thrown when no theme is applied.</exception>
	public bool ApplyColor(object target, string property, ThemeColor? role)
	{
		if(Theme is null) { throw new InvalidOperationException("No theme is applied."); }

		if(role is not ThemeColor r)
		{
			if(_Originals.Remove((target, property), out _Original? original)) { original.Restore(); }
			return true;
		}
		_Set(target, property, Theme[r]);
		return true;
	}


	/// <summary>Sets a property to a value.</summary>
	/// <param name="target">Object, usually the control.</param>
	/// <param name="property">Property name.</param>
	/// <param name="value">Value.</param>
	public void SetValue(object target, string property, object? value)
	{
		_Set(target, property, value);
	}


	/// <summary>Subscribes an event handler once; the handler is unsubscribed when the control is restored.</summary>
	/// <param name="key">Key that identifies the subscription.</param>
	/// <param name="subscribe">Action that subscribes the handler.</param>
	/// <param name="unsubscribe">Action that unsubscribes the handler.</param>
	public void Subscribe(string key, Action subscribe, Action unsubscribe)
	{
		if(_Unsubscribes.ContainsKey(key)) { return; }

		subscribe();
		_Unsubscribes.Add(key, unsubscribe);
	}


	/// <summary>Registers an action that is run when the control is restored.</summary>
	/// <param name="key">Key that identifies the action; a later registration with the same key replaces the action.</param>
	/// <param name="restore">Action.</param>
	public void OnRestore(string key, Action restore)
	{
		_Restores[key] = restore;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Original                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class holds the original value of a property.</summary>
	private sealed class _Original
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="target">Object.</param>
		/// <param name="property">Property.</param>
		public _Original(object target, PropertyInfo property)
		{
			Target = target;
			Property = property;
			Value = property.GetValue(target);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the object.</summary>
		public object Target
		{
			get;
		}


		/// <summary>Gets the property.</summary>
		public PropertyInfo Property
		{
			get;
		}


		/// <summary>Gets the original value.</summary>
		public object? Value
		{
			get;
		}


		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public methods                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Sets the property.</summary>
		/// <param name="value">Value.</param>
		public void Set(object? value)
		{
			Property.SetValue(Target, value);
		}


		/// <summary>Restores the original value.</summary>
		public void Restore()
		{
			Property.SetValue(Target, Value);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _KeyComparer                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class compares property keys by the identity of their objects.</summary>
	private sealed class _KeyComparer: IEqualityComparer<(object Target, string Property)>
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] IEqualityComparer                                                                                //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		public bool Equals((object Target, string Property) x, (object Target, string Property) y)
		{
			return (ReferenceEquals(x.Target, y.Target) && (x.Property == y.Property));
		}


		/// <inheritdoc/>
		public int GetHashCode((object Target, string Property) obj)
		{
			return HashCode.Combine(RuntimeHelpers.GetHashCode(obj.Target), obj.Property);
		}
	}
}
