namespace Robbiblubber.Spellbook.Controls;

using System.Reflection;

using Eto;
using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class provides services that Eto.Forms does not offer and that the platform libraries implement.</summary>
/// <remarks>The platform library for the current platform (for example <c>Robbiblubber.Spellbook.Controls.Eto.Wpf</c>) contains a
///          class derived from this class; it is loaded when the services are used for the first time. Without a platform library,
///          the methods of this class do as much as Eto.Forms allows.</remarks>
internal class _PlatformServices
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default services.</summary>
	private static readonly _PlatformServices _Default = new();

	/// <summary>Services of the platform library, NULL if there are none or they have not been loaded yet.</summary>
	private static _PlatformServices? _Platform = null;

	/// <summary>Determines if the platform library has been searched.</summary>
	private static bool _Loaded = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static properties                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the services for the current platform.</summary>
	internal static _PlatformServices _Current
	{
		get
		{
			if((!_Loaded) && (Platform.Instance is not null))
			{
				_Loaded = true;
				_Platform = _Load();
			}
			return (_Platform ?? _Default);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads the services of the platform library.</summary>
	/// <returns>Returns the services, NULL if the platform library has none.</returns>
	private static _PlatformServices? _Load()
	{
		try
		{
			Assembly? assembly = ThemeManager._LoadPlatformLibrary();
			Type? type = assembly?.GetTypes().FirstOrDefault(m => (!m.IsAbstract) && typeof(_PlatformServices).IsAssignableFrom(m) && (m.GetConstructor(Type.EmptyTypes) is not null));

			return ((type is null) ? null : (_PlatformServices?) Activator.CreateInstance(type));
		}
		catch(Exception) { return null; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if native controls without a direction of their own take the default direction.</summary>
	internal virtual bool _InheritsDefaultDirection
	{
		get { return false; }
	}


	/// <summary>Gets if borderless popup windows must be resizable to be sized by code.</summary>
	/// <remarks>Non-resizable windows on GTK keep the size of their content and ignore smaller sizes; borderless windows show no
	///          resize frame on that platform.</remarks>
	internal virtual bool _ResizablePopups
	{
		get { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Installs a handler for exceptions on the user interface thread that allows the application to continue.</summary>
	/// <param name="handler">Handler; it gets the exception and returns TRUE if the application continues.</param>
	/// <returns>Returns TRUE if the handler has been installed, FALSE if the platform does not allow to continue after an
	///          exception.</returns>
	internal virtual bool _HookExceptions(Func<Exception, bool> handler)
	{
		return false;
	}


	/// <summary>Removes the handler installed with <see cref="_HookExceptions(Func{Exception, bool})"/>.</summary>
	internal virtual void _UnhookExceptions()
	{}


	/// <summary>Plays the system sound for a message type.</summary>
	/// <param name="type">Message type.</param>
	internal virtual void _PlaySound(MessageBoxType type)
	{}


	/// <summary>Attaches a context menu to a menu item, so that it opens when the item is right-clicked while its menu is open.</summary>
	/// <param name="item">Menu item.</param>
	/// <param name="menu">Context menu.</param>
	/// <param name="opening">Action that is called before the context menu opens.</param>
	/// <returns>Returns TRUE if the context menu has been attached, FALSE if the platform does not support context menus for menu
	///          items.</returns>
	internal virtual bool _AttachContextMenu(MenuItem item, ContextMenu menu, Action opening)
	{
		return false;
	}


	/// <summary>Updates the size and position of the menu a menu item belongs to after items have been added or removed while it
	///          is open.</summary>
	/// <param name="item">Menu item.</param>
	internal virtual void _UpdateMenu(MenuItem item)
	{}


	/// <summary>Closes the open menus a menu item belongs to.</summary>
	/// <param name="item">Menu item.</param>
	internal virtual void _CloseMenus(MenuItem item)
	{}


	/// <summary>Gets the small system icon for a file type or for folders.</summary>
	/// <param name="path">File path; the file does not need to exist.</param>
	/// <param name="folder">Determines if the icon for folders is returned.</param>
	/// <returns>Returns the icon, NULL if the platform does not provide icons.</returns>
	internal virtual Image? _GetFileIcon(string path, bool folder)
	{
		return null;
	}


	/// <summary>Adds a file to the recently used documents of the system.</summary>
	/// <param name="path">File path.</param>
	internal virtual void _AddToRecentDocuments(string path)
	{
		if(!OperatingSystem.IsWindows()) { return; }

		try
		{
			_NativeMethods._SHAddToRecentDocs(_NativeMethods._SHARD_PATHW, path);
		}
		catch(Exception ex) when ((ex is DllNotFoundException) || (ex is EntryPointNotFoundException)) {}
	}


	/// <summary>Sets the direction of the native control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="rightToLeft">Determines if the control flows from right to left.</param>
	/// <returns>Returns the direction the native child controls inherit (TRUE for right to left).</returns>
	internal virtual bool _SetDirection(Control control, bool rightToLeft)
	{
		return rightToLeft;
	}


	/// <summary>Sets the default direction of the native controls.</summary>
	/// <param name="rightToLeft">Determines if controls flow from right to left by default.</param>
	internal virtual void _SetDefaultDirection(bool rightToLeft)
	{}


	/// <summary>Sets the accessible name of a native control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="name">Name, NULL to remove it.</param>
	internal virtual void _SetAccessibleName(Control control, string? name)
	{}


	/// <summary>Sets the accessible description of a native control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="description">Description, NULL to remove it.</param>
	internal virtual void _SetAccessibleDescription(Control control, string? description)
	{}


	/// <summary>Sets the label that names a native control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="old">Previous label, NULL if there was none.</param>
	/// <param name="label">Label, NULL to remove it.</param>
	internal virtual void _SetLabeledBy(Control control, Control? old, Control? label)
	{}


	/// <summary>Creates the handler for a self-drawn control.</summary>
	/// <returns>Returns a handler whose native control has been created.</returns>
	/// <remarks>Platforms return a handler whose native control exposes the accessibility implementation of controls that implement
	///          <see cref="_IAccessibleControl"/>; the default is the handler of the platform.</remarks>
	internal virtual Drawable.IHandler _CreateDrawableHandler()
	{
		Drawable.IHandler rval = Platform.Instance.Create<Drawable.IHandler>();
		rval.Create();

		return rval;
	}


	/// <summary>Notifies the platform that the accessible state of a self-drawn control may have changed.</summary>
	/// <param name="control">Control that implements <see cref="_IAccessibleControl"/>.</param>
	internal virtual void _UpdateAccessible(Control control)
	{}


	/// <summary>Gets the native text field of a control for the edit commands.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the text field, or NULL to use the default implementation for <see cref="TextBox"/> and <see cref="TextArea"/>
	///          (other controls have no text field then).</returns>
	internal virtual _TextField? _GetTextField(Control control)
	{
		return null;
	}


	/// <summary>Returns if a control has the focus itself, not one of its child elements.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the control has the focus itself, otherwise returns <c>false</c>.</returns>
	internal virtual bool _HasOwnFocus(Control control)
	{
		return control.HasFocus;
	}


	/// <summary>Returns if the focus of the window is in a control or one of its native parts.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the control contains the focus, otherwise returns <c>false</c>.</returns>
	/// <remarks>Platforms that track the focus of a window while it is inactive or a menu is open use it here.</remarks>
	internal virtual bool _IsFocusWithin(Control control)
	{
		return control.HasFocus;
	}


	/// <summary>Lets a control handle keys before the focused control inside it.</summary>
	/// <param name="control">Control.</param>
	/// <param name="handler">Handler that is called with the keys while the focus is in the control; it returns <c>true</c> if it has
	///                       handled the keys, which the focused control then does not receive.</param>
	/// <returns>Returns an action that removes the hook, or NULL if the platform needs no hook because key events reach the parent
	///          controls before the focused control handles them.</returns>
	/// <remarks>Call the method when the control has been loaded into a window.</remarks>
	internal virtual Action? _HookPreviewKeys(Control control, Func<Keys, bool> handler)
	{
		return null;
	}


	/// <summary>Lets the default button of a window handle the enter key that a text field takes for itself.</summary>
	/// <param name="window">Window.</param>
	/// <param name="handler">Handler that is called when the enter key is pressed in a text field of the window and the field does
	///                       not use it; it returns <c>true</c> if it has handled the key.</param>
	/// <returns>Returns an action that removes the hook, or NULL if the platform needs no hook because the window gets the enter key
	///          of its text fields.</returns>
	internal virtual Action? _HookDefaultKey(Window window, Func<bool> handler)
	{
		return null;
	}


	/// <summary>Returns the item of a tree grid at a position.</summary>
	/// <param name="control">Tree grid view.</param>
	/// <param name="location">Position in the control, including the column headers.</param>
	/// <returns>Returns the item, NULL if there is none at the position.</returns>
	/// <remarks>Platforms whose tree grids expect positions below the column headers correct the position here.</remarks>
	internal virtual object? _GetTreeGridItemAt(TreeGridView control, PointF location)
	{
		return control.GetCellAt(location)?.Item;
	}


	/// <summary>Returns if a menu of the menu bar of a window is open.</summary>
	/// <param name="window">Window.</param>
	/// <returns>Returns <c>true</c> if a menu is open, otherwise returns <c>false</c>.</returns>
	internal virtual bool _IsMenuOpen(Window window)
	{
		return false;
	}


	/// <summary>Gets the screen bounds of a character of a text control.</summary>
	/// <param name="control">Text control.</param>
	/// <param name="index">Character index; the index after the last character returns the bounds of the end of the text.</param>
	/// <returns>Returns the bounds of the character in screen coordinates, or NULL if the platform cannot determine them.</returns>
	/// <remarks>The height of the bounds is the height of the line. Callers place popups below the character, or at the control if
	///          the bounds are not available.</remarks>
	internal virtual RectangleF? _GetCharacterBounds(Control control, int index)
	{
		return null;
	}


	/// <summary>Lets a handler follow the text of a number field while the user types.</summary>
	/// <param name="control">Number field.</param>
	/// <param name="handler">Handler that is called with the text whenever it changes.</param>
	/// <returns>Returns <c>true</c> if the platform reports the typed text, <c>false</c> if the value only changes when the user leaves
	///          the field or presses Enter.</returns>
	internal virtual bool _HookNumberText(NumericStepper control, Action<string> handler)
	{
		return false;
	}


	/// <summary>Makes sure that a changed padding of a control is applied to its content.</summary>
	/// <param name="control">Control.</param>
	internal virtual void _ApplyPadding(Control control)
	{}


	/// <summary>Lays out a line of text for an editor.</summary>
	/// <param name="control">Control that shows the line.</param>
	/// <param name="text">Text without line break.</param>
	/// <param name="format">Format.</param>
	/// <param name="runs">Colored parts in ascending order.</param>
	/// <returns>Returns the layout.</returns>
	internal virtual _LineLayout _CreateLineLayout(Control control, string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		return new _EtoLineLayout(text, format, runs);
	}
}
