namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class provides the text direction (left to right or right to left) of windows and controls.</summary>
/// <remarks><para>Eto.Forms has no right-to-left support of its own. This class sets the direction of the native controls through the
///          platform library (WPF: <c>FlowDirection</c>, GTK: the widget direction), so native controls and layouts are mirrored, and
///          the self-drawn controls of this library mirror themselves.</para>
///          <para>The direction is inherited: a control without a direction of its own takes the direction of its parent, and a window
///          takes <see cref="Default"/>. Controls that are added later get the direction when the theme manager themes them, or when
///          <see cref="Apply(Control)"/> is called.</para>
///          <code>TextDirection.Default = TextFlow.RIGHT_TO_LEFT;       // whole application, e.g. for Arabic or Hebrew
/// TextDirection.Set(_CodeEditor, TextFlow.LEFT_TO_RIGHT);       // source code stays left to right</code></remarks>
public static class TextDirection
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Directions set for controls.</summary>
	private static readonly ConditionalWeakTable<Control, StrongBox<TextFlow>> _Directions = new();

	/// <summary>Controls whose native direction has been set; the value is the direction their native child controls inherit (TRUE
	///          for right to left).</summary>
	private static readonly ConditionalWeakTable<Control, StrongBox<bool>> _Native = new();

	/// <summary>Direction self-drawn controls have last been notified of.</summary>
	private static readonly ConditionalWeakTable<Control, StrongBox<bool>> _Notified = new();

	/// <summary>Default direction.</summary>
	private static TextFlow _Default = TextFlow.LEFT_TO_RIGHT;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the child controls of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the child controls.</returns>
	private static Control[] _GetChildren(Control control)
	{
		return ((control is Container container) ? container.VisualControls.ToArray() : Array.Empty<Control>());
	}


	/// <summary>Gets the native direction a control inherits from its parent controls.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns TRUE if the native control inherits right to left.</returns>
	private static bool _GetInherited(Control control)
	{
		for(Control? i = control.Parent; i is not null; i = i.Parent)
		{
			if(_Native.TryGetValue(i, out StrongBox<bool>? native)) { return native.Value; }
		}
		return (_PlatformServices._Current._InheritsDefaultDirection && (_Default == TextFlow.RIGHT_TO_LEFT));
	}


	/// <summary>Applies the direction to a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <param name="inherited">Native direction the control inherits.</param>
	/// <param name="recurse">Determines if the child controls are processed.</param>
	private static void _Apply(Control control, bool inherited, bool recurse)
	{
		if(control.IsDisposed) { return; }

		bool rightToLeft = IsRightToLeft(control);
		bool children = inherited;

		if(_Native.TryGetValue(control, out StrongBox<bool>? native) || (rightToLeft != inherited) || (rightToLeft && (control is Drawable)))
		{
			children = _PlatformServices._Current._SetDirection(control, rightToLeft);
			_Native.AddOrUpdate(control, new StrongBox<bool>(children));
		}

		bool notified = (_Notified.TryGetValue(control, out StrongBox<bool>? last) ? last.Value : false);
		if(notified != rightToLeft)
		{
			_Notified.AddOrUpdate(control, new StrongBox<bool>(rightToLeft));
			if(control is _IDirectionAware aware) { aware._OnDirectionChanged(rightToLeft); }
			if(control is Drawable drawable) { drawable.Invalidate(); }
		}

		if(!recurse) { return; }
		foreach(Control i in _GetChildren(control)) { _Apply(i, children, true); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the direction to a single control, for example when the theme manager themes it.</summary>
	/// <param name="control">Control.</param>
	internal static void _ApplyControl(Control control)
	{
		_Apply(control, _GetInherited(control), false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the direction of a control or the default direction has been changed.</summary>
	/// <remarks>The sender is the control, NULL for the default direction.</remarks>
	public static event EventHandler? Changed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the default direction of all windows.</summary>
	/// <remarks>Setting this property applies the direction to all open windows. <see cref="TextFlow.INHERIT"/> is the same as
	///          <see cref="TextFlow.LEFT_TO_RIGHT"/>.</remarks>
	public static TextFlow Default
	{
		get { return _Default; }
		set
		{
			if(value == TextFlow.INHERIT) { value = TextFlow.LEFT_TO_RIGHT; }
			if(value == _Default) { return; }

			_Default = value;
			_PlatformServices._Current._SetDefaultDirection(value == TextFlow.RIGHT_TO_LEFT);

			if(Application.Instance is Application app)
			{
				foreach(Window i in app.Windows) { Apply(i); }
			}
			Changed?.Invoke(null, EventArgs.Empty);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the direction of a control and applies it to the control and its child controls.</summary>
	/// <param name="control">Control, for example a window.</param>
	/// <param name="flow">Direction, <see cref="TextFlow.INHERIT"/> to take it from the parent control.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void Set(Control control, TextFlow flow)
	{
		ArgumentNullException.ThrowIfNull(control);

		if(flow == TextFlow.INHERIT)
		{
			_Directions.Remove(control);
		}
		else { _Directions.AddOrUpdate(control, new StrongBox<TextFlow>(flow)); }

		Apply(control);
		Changed?.Invoke(control, EventArgs.Empty);
	}


	/// <summary>Gets the direction that has been set for a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the direction, <see cref="TextFlow.INHERIT"/> if the control has none of its own.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static TextFlow Get(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);
		return (_Directions.TryGetValue(control, out StrongBox<TextFlow>? rval) ? rval.Value : TextFlow.INHERIT);
	}


	/// <summary>Gets the effective direction of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <see cref="TextFlow.LEFT_TO_RIGHT"/> or <see cref="TextFlow.RIGHT_TO_LEFT"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static TextFlow GetEffective(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);

		for(Control? i = control; i is not null; i = i.Parent)
		{
			if(_Directions.TryGetValue(i, out StrongBox<TextFlow>? flow)) { return flow.Value; }
		}
		return _Default;
	}


	/// <summary>Returns if a control flows from right to left.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns TRUE if the effective direction of the control is right to left.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static bool IsRightToLeft(Control control)
	{
		return (GetEffective(control) == TextFlow.RIGHT_TO_LEFT);
	}


	/// <summary>Applies the effective direction to a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <remarks>Call this method for controls that have been added to a window after it has been themed or after the direction has
	///          been set, if the window is not themed.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void Apply(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);
		_Apply(control, _GetInherited(control), true);
	}


	/// <summary>Mirrors a rectangle horizontally within a width if a control flows from right to left.</summary>
	/// <param name="control">Control.</param>
	/// <param name="x">Left edge in left-to-right layout.</param>
	/// <param name="width">Width of the rectangle.</param>
	/// <param name="containerWidth">Width of the area the rectangle is in, usually the width of the control.</param>
	/// <returns>Returns the left edge for the effective direction.</returns>
	/// <remarks>Self-drawn controls lay out for left to right and mirror their rectangles with this method.</remarks>
	public static float Mirror(Control control, float x, float width, float containerWidth)
	{
		return (IsRightToLeft(control) ? (containerWidth - x - width) : x);
	}
}
