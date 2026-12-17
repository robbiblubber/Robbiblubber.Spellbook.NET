namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Reflection;
using System.Runtime.CompilerServices;

using Eto;
using Eto.Drawing;
using Eto.Forms;
using EtoThemes = Eto.Forms.Themes;



/// <summary>This class manages the theme of the application and the custom themes.</summary>
/// <remarks><para>All color tables that do not have their own <see cref="ControlColorTable.Theme"/> use <see cref="Theme"/>. Changing
///          the theme takes effect immediately; controls repaint themselves.</para>
///          <para>Custom themes are registered with <see cref="Add(Theme)"/>. <see cref="Load(IThemeStore?)"/> and
///          <see cref="Save(IThemeStore?)"/> read and write the custom themes and the selected theme, by default with a
///          <see cref="DdnThemeStore"/>:</para>
///          <code>ThemeManager.Load();
///ThemeManager.Apply(mainWindow);</code>
///          <para><see cref="Apply(Control, Theme?)"/> applies the theme to standard Eto controls, for example to a window and all its
///          child controls, with the theme adapters (<see cref="IThemeAdapter"/>). Eto does not report controls that are added to a
///          container later; call <see cref="Apply(Control, Theme?)"/> for the window again after its content has changed.</para>
///          <para>With <see cref="SetsColorMode"/>, the theme manager switches the native controls of the platform to their dark or
///          light appearance (<see cref="Application.Theme"/>), so scroll bars, native buttons and menus match the theme as far as the
///          platform supports it.</para>
///          <para>The theme manager and the themes are used on the user interface thread.</para></remarks>
public static class ThemeManager
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme of the application.</summary>
	private static Theme _Theme = Theme.AUTO;

	/// <summary>Custom themes.</summary>
	private static readonly List<Theme> _CustomThemes = new();

	/// <summary>Built-in themes.</summary>
	private static readonly Theme[] _BuiltInThemes = new[] { Theme.SYSTEM, Theme.AUTO, Theme.LIGHT, Theme.DARK };

	/// <summary>Color tables, notified when their theme changes.</summary>
	private static readonly _WeakList<ControlColorTable> _Tables = new();

	/// <summary>Application whose theme changes are handled, NULL if no handler has been installed.</summary>
	private static Application? _HookedApplication = null;

	/// <summary>Registered theme adapters by control type, NULL if the built-in adapters have not been registered yet.</summary>
	private static Dictionary<Type, IThemeAdapter?>? _Adapters = null;

	/// <summary>Determines if the theme adapters of the platform library have been looked for.</summary>
	private static bool _PlatformDiscovered = false;

	/// <summary>Control types whose adapters have been registered by the application.</summary>
	private static readonly HashSet<Type> _UserAdapters = new();

	/// <summary>Theme adapters by control type, including derived types.</summary>
	private static readonly Dictionary<Type, IThemeAdapter?> _AdapterCache = new();

	/// <summary>Registered menu adapters by menu type.</summary>
	private static readonly Dictionary<Type, IThemeMenuAdapter> _MenuAdapters = new();

	/// <summary>States of themed controls.</summary>
	private static readonly ConditionalWeakTable<Control, ThemeAdapterState> _States = new();

	/// <summary>Themes of the roots, NULL for the inherited theme.</summary>
	private static readonly ConditionalWeakTable<Control, StrongBox<Theme?>> _RootThemes = new();

	/// <summary>Controls that the theme has been applied to with <see cref="Apply(Control, Theme?)"/>.</summary>
	private static readonly _WeakList<Control> _Roots = new();

	/// <summary>Determines if the theme manager sets the native theme of the application.</summary>
	private static bool _SetsColorMode = true;

	/// <summary>Determines if the theme manager is changing the native theme of the application.</summary>
	private static bool _UpdatingColorMode = false;

	/// <summary>Icon of windows that have no icon of their own, NULL for none.</summary>
	private static Icon? _WindowIcon = null;

	/// <summary>Default icons that the theme manager has given to windows.</summary>
	private static readonly ConditionalWeakTable<Window, Icon> _DefaultIcons = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Installs the handler for theme changes of the platform and sets the initial native theme of the application.</summary>
	/// <remarks>Nothing happens before the Eto application has been created; the method is called again with every theme change and
	///          every <see cref="Apply(Control, Theme?)"/>.</remarks>
	private static void _HookSystemEvents()
	{
		Application? app = Application.Instance;
		if((app is null) || (app == _HookedApplication)) { return; }

		if(_HookedApplication is not null) { _HookedApplication.ThemeChanged -= _Application_ThemeChanged; }
		_HookedApplication = app;
		try
		{
			app.ThemeChanged += _Application_ThemeChanged;
		}
		catch(Exception) {}
		_UpdateColorMode();
	}


	/// <summary>Raises the notifications for a theme change.</summary>
	/// <param name="theme">Theme that has changed, NULL if the theme of the application has been replaced.</param>
	private static void _Notify(Theme? theme)
	{
		if((theme is null) || (theme == _Theme)) { _UpdateColorMode(); }

		foreach(Control i in _Roots._ToList())
		{
			if(i.IsDisposed) { _Roots._Remove(i); continue; }

			Theme rootTheme = GetTheme(i);
			if((theme is null) || (rootTheme == theme) || rootTheme.DependsOn(theme)) { _ApplyTree(i, rootTheme); }
		}

		foreach(ControlColorTable i in _Tables._ToList())
		{
			if((theme is null) ? ((i.Theme is null) && (i._AmbientTheme is null)) : i.EffectiveTheme.DependsOn(theme)) { i._OnThemeChanged(); }
		}

		if((theme is null) || _Theme.DependsOn(theme)) { ThemeChanged?.Invoke(null, EventArgs.Empty); }
	}


	/// <summary>Sets the native theme of the application according to its theme.</summary>
	/// <remarks>The system theme uses the setting of the operating system, other themes the dark or the light native theme. Platforms
	///          that do not support native themes are left alone.</remarks>
	private static void _UpdateColorMode()
	{
		if(!_SetsColorMode || _UpdatingColorMode) { return; }

		Application? app = Application.Instance;
		if(app is null) { return; }

		try
		{
			Eto.Forms.Theme? native = (_Theme.IsSystem ? EtoThemes.System : (_Theme.IsDark ? EtoThemes.Dark : EtoThemes.Light));
			if((native is null) || (app.Theme == native)) { return; }

			_UpdatingColorMode = true;
			app.Theme = native;
		}
		catch(Exception) {}
		finally { _UpdatingColorMode = false; }
	}


	/// <summary>Registers the built-in theme adapters if necessary.</summary>
	/// <returns>Returns the registered adapters.</returns>
	private static Dictionary<Type, IThemeAdapter?> _GetAdapters()
	{
		if(_Adapters is null)
		{
			_Adapters = new();
			_Discover(typeof(ThemeManager).Assembly.GetTypes(), false);
		}
		if(!_PlatformDiscovered && (Platform.Instance is not null))
		{
			_PlatformDiscovered = true;
			if(_LoadPlatformLibrary() is Assembly assembly) { _Discover(assembly.GetTypes(), false); }
		}
		return _Adapters;
	}


	/// <summary>Registers the theme adapters among a set of types.</summary>
	/// <param name="types">Types.</param>
	/// <param name="user">Determines if the adapters are registered by the application; adapters of the libraries do not replace
	///                    them.</param>
	private static void _Discover(IEnumerable<Type> types, bool user)
	{
		Dictionary<Type, IThemeAdapter?> adapters = (_Adapters ??= new());
		foreach(Type i in types)
		{
			if(i.IsAbstract || i.IsInterface || (i.GetConstructor(Type.EmptyTypes) is null)) { continue; }
			if(!typeof(IThemeAdapter).IsAssignableFrom(i) && !typeof(IThemeMenuAdapter).IsAssignableFrom(i)) { continue; }

			ThemeAdapterAttribute[] attributes = i.GetCustomAttributes<ThemeAdapterAttribute>(false).ToArray();
			if(attributes.Length == 0) { continue; }

			object instance = Activator.CreateInstance(i)!;
			foreach(ThemeAdapterAttribute j in attributes)
			{
				if((instance is IThemeMenuAdapter menuAdapter) && typeof(Menu).IsAssignableFrom(j.ControlType)) { _MenuAdapters[j.ControlType] = menuAdapter; }
			}
			if(instance is not IThemeAdapter adapter) { continue; }

			foreach(ThemeAdapterAttribute j in attributes)
			{
				if(!typeof(Control).IsAssignableFrom(j.ControlType)) { continue; }
				if(!user && _UserAdapters.Contains(j.ControlType)) { continue; }

				_CheckAdapter(j.ControlType, adapter);
				adapters[j.ControlType] = adapter;
				if(user) { _UserAdapters.Add(j.ControlType); }
			}
		}
		_AdapterCache.Clear();
	}


	/// <summary>Checks if an adapter can theme a control type.</summary>
	/// <param name="controlType">Control type.</param>
	/// <param name="adapter">Adapter.</param>
	/// <exception cref="ArgumentException">Thrown when the adapter is derived from <see cref="ThemeAdapter{T}"/> for a control type
	///                                      that the control type is not derived from.</exception>
	private static void _CheckAdapter(Type controlType, IThemeAdapter adapter)
	{
		for(Type? i = adapter.GetType(); i is not null; i = i.BaseType)
		{
			if(!i.IsGenericType || (i.GetGenericTypeDefinition() != typeof(ThemeAdapter<>))) { continue; }

			Type supported = i.GetGenericArguments()[0];
			if(!supported.IsAssignableFrom(controlType))
			{
				throw new ArgumentException($"The adapter {adapter.GetType().Name} supports {supported.Name} and cannot theme {controlType.Name}.");
			}
			return;
		}
	}


	/// <summary>Gets the child controls of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the child controls, including the pages of tab controls and the panels of splitters.</returns>
	private static Control[] _GetChildren(Control control)
	{
		return ((control is Container container) ? container.VisualControls.ToArray() : Array.Empty<Control>());
	}


	/// <summary>Applies a theme to a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <param name="theme">Theme.</param>
	private static void _ApplyTree(Control control, Theme theme)
	{
		if(control.IsDisposed) { return; }
		if(_RootThemes.TryGetValue(control, out StrongBox<Theme?>? root) && (root.Value is not null)) { theme = root.Value; }

		TextDirection._ApplyControl(control);

		IThemeAdapter? adapter = GetAdapter(control.GetType());
		_ApplyControl(control, theme, adapter);

		if((control is Container) && !control.Loaded && _States.TryGetValue(control, out ThemeAdapterState? state))
		{
			state.Subscribe("manager-load", () => control.LoadComplete += _Control_LoadComplete, () => control.LoadComplete -= _Control_LoadComplete);
		}

		if((adapter?.IncludesChildren(control) ?? true) && ((control as IThemedControl)?.ThemesChildren ?? true))
		{
			foreach(Control i in _GetChildren(control)) { _ApplyTree(i, theme); }
		}
	}


	/// <summary>Gives a window the default icon if it has no icon of its own.</summary>
	/// <param name="window">Window.</param>
	private static void _ApplyWindowIcon(Window window)
	{
		Icon? current = window.Icon;
		bool usesDefault = ((current is null) || (_DefaultIcons.TryGetValue(window, out Icon? given) && (ThemeImages.GetOriginal(current) == given)));

		if(!usesDefault)
		{
			_DefaultIcons.Remove(window);
			return;
		}
		if(_WindowIcon is null) { return; }

		if((current is null) || (ThemeImages.GetOriginal(current) != _WindowIcon)) { window.Icon = ThemeImages._ForWindow(_WindowIcon); }
		_DefaultIcons.AddOrUpdate(window, _WindowIcon);
	}


	/// <summary>Applies a theme to a single control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="adapter">Adapter, NULL if no adapter is registered for the control type.</param>
	private static void _ApplyControl(Control control, Theme theme, IThemeAdapter? adapter)
	{
		ThemeAdapterState state = _States.GetValue(control, m => new ThemeAdapterState(m));
		state._Resolved = theme;

		if(control is IThemedControl themed) { themed.ThemeColors._AmbientTheme = theme; }
		if(control is Window iconWindow) { _ApplyWindowIcon(iconWindow); }
		if(theme.IsSystem)
		{
			state._Restore();
			return;
		}

		state.Theme = theme;
		ThemeImages._Apply(control, theme, state);
		if(adapter is not null)
		{
			state.Subscribe("manager-enabled", () => control.EnabledChanged += _Control_EnabledChanged, () => control.EnabledChanged -= _Control_EnabledChanged);
			adapter.Apply(control, theme, state);
		}

		if((control is Window window) && (window.Menu is MenuBar menu)) { _ApplyMenu(menu, theme, state); }
		if(control.ContextMenu is ContextMenu context) { _ApplyMenu(context, theme, state); }
	}


	/// <summary>Applies a theme to a menu with its menu adapter.</summary>
	/// <param name="menu">Menu.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	private static void _ApplyMenu(Menu menu, Theme theme, ThemeAdapterState state)
	{
		_GetAdapters();

		for(Type? i = menu.GetType(); i is not null; i = i.BaseType)
		{
			if(_MenuAdapters.TryGetValue(i, out IThemeMenuAdapter? adapter))
			{
				adapter.Apply(menu, theme, state);
				return;
			}
		}
	}


	/// <summary>Restores a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	private static void _ResetTree(Control control)
	{
		if(_States.TryGetValue(control, out ThemeAdapterState? state))
		{
			state._Restore();
			state._Resolved = null;
			_States.Remove(control);
		}
		if(control is IThemedControl themed) { themed.ThemeColors._AmbientTheme = null; }

		foreach(Control i in _GetChildren(control)) { _ResetTree(i); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads the platform library for the current Eto platform.</summary>
	/// <returns>Returns the assembly, NULL if the platform has no platform library or it is not installed.</returns>
	/// <remarks>The platform library is named after this library and the platform, for example
	///          <c>Robbiblubber.Spellbook.Controls.Eto.Wpf</c>. Its theme adapters replace the adapters of this library for the same
	///          control types, so they can theme the native controls of the platform directly.</remarks>
	internal static Assembly? _LoadPlatformLibrary()
	{
		string? suffix = (Platform.Instance.IsWpf ? "Wpf" : (Platform.Instance.IsGtk ? "Gtk" : (Platform.Instance.IsMac ? "Mac" : (Platform.Instance.IsWinForms ? "WinForms" : null))));
		if(suffix is null) { return null; }

		try
		{
			return Assembly.Load(new AssemblyName(typeof(ThemeManager).Assembly.GetName().Name + "." + suffix));
		}
		catch(Exception) { return null; }
	}


	/// <summary>Raises the <see cref="ResolveImage"/> event.</summary>
	/// <param name="source">Object that shows the image.</param>
	/// <param name="original">Original image.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="image">Image for the theme.</param>
	/// <returns>Returns the image to show.</returns>
	internal static Image _OnResolveImage(object? source, Image original, Theme theme, Image image)
	{
		if(ResolveImage is null) { return image; }

		ThemeImageEventArgs e = new(source, original, theme, image);
		ResolveImage(null, e);
		return (e.Image ?? original);
	}


	/// <summary>Registers a color table for theme notifications.</summary>
	/// <param name="table">Color table.</param>
	internal static void _Register(ControlColorTable table)
	{
		_Tables._Add(table);
		_HookSystemEvents();
	}


	/// <summary>Notifies the application and the color tables that the colors of a theme have changed.</summary>
	/// <param name="theme">Theme.</param>
	internal static void _OnThemeChanged(Theme theme)
	{
		_Notify(theme);
	}


	/// <summary>Notifies the application that a theme has been renamed.</summary>
	/// <param name="theme">Theme.</param>
	internal static void _OnThemeRenamed(Theme theme)
	{
		if(_CustomThemes.Contains(theme)) { ThemesChanged?.Invoke(null, EventArgs.Empty); }
	}


	/// <summary>Processes a change of the operating system settings.</summary>
	internal static void _OnSystemSettingsChanged()
	{
		bool autoChanged = Theme._RefreshAuto();
		Theme.SYSTEM._OnChanged();
		if(autoChanged) { Theme.AUTO._OnChanged(); }
	}


	/// <summary>Gets the number of registered color tables, including collected ones.</summary>
	/// <returns>Returns the number of color tables.</returns>
	internal static int _GetTableCountForTest()
	{
		return _Tables._Count;
	}


	/// <summary>Removes all custom themes and selects the default theme.</summary>
	internal static void _ResetForTest()
	{
		_SetsColorMode = true;
		_Adapters = null;
		_PlatformDiscovered = false;
		_UserAdapters.Clear();
		_AdapterCache.Clear();
		_CustomThemes.Clear();
		Store = null;
		Theme = Theme.AUTO;
	}


	/// <summary>Gets the state of a themed control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the state, NULL if the control has not been themed.</returns>
	internal static ThemeAdapterState? _GetState(Control control)
	{
		return (_States.TryGetValue(control, out ThemeAdapterState? rval) ? rval : null);
	}


	/// <summary>Returns if a control belongs to a control tree that the theme manager themes.</summary>
	/// <param name="control">Control.</param>
	/// <param name="theme">Returns the theme that has been set explicitly for the tree, NULL if it uses the application theme.</param>
	/// <returns>Returns TRUE if the control belongs to a themed control tree, otherwise returns FALSE.</returns>
	internal static bool _IsThemed(Control control, out Theme? theme)
	{
		for(Control? i = control; i is not null; i = i.Parent)
		{
			if(_RootThemes.TryGetValue(i, out StrongBox<Theme?>? root))
			{
				theme = root.Value;
				return true;
			}
		}

		theme = null;
		return false;
	}


	/// <summary>Applies the theme to a control that has been added to a themed control tree.</summary>
	/// <param name="control">Control.</param>
	/// <remarks>Nothing happens if the control does not belong to a themed control tree.</remarks>
	internal static void _Adopt(Control control)
	{
		if(_IsThemed(control, out _)) { _ApplyTree(control, GetTheme(control)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the theme of the application has been replaced or its colors have changed.</summary>
	public static event EventHandler? ThemeChanged;

	/// <summary>Occurs when a custom theme has been added, removed or renamed.</summary>
	public static event EventHandler? ThemesChanged;

	/// <summary>Occurs when an image is resolved for a theme.</summary>
	/// <remarks>The event can replace the image that <see cref="ThemeImages.Resolve(Image, Theme?, object?)"/> has chosen, for example
	///          with an image that depends on the object that shows it.</remarks>
	public static event EventHandler<ThemeImageEventArgs>? ResolveImage;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the theme of the application.</summary>
	/// <remarks>The default is <see cref="Theme.AUTO"/>, which follows the light or dark mode of the operating system.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the theme is NULL.</exception>
	public static Theme Theme
	{
		get { return _Theme; }
		set
		{
			ArgumentNullException.ThrowIfNull(value);
			if(value == _Theme) { return; }

			_Theme = value;
			_HookSystemEvents();
			_Notify(null);
		}
	}


	/// <summary>Gets the built-in themes.</summary>
	public static IReadOnlyList<Theme> BuiltInThemes
	{
		get { return _BuiltInThemes; }
	}


	/// <summary>Gets the registered custom themes.</summary>
	public static IReadOnlyList<Theme> CustomThemes
	{
		get { return _CustomThemes.ToArray(); }
	}


	/// <summary>Gets all themes: the built-in themes followed by the custom themes.</summary>
	public static IReadOnlyList<Theme> Themes
	{
		get { return _BuiltInThemes.Concat(_CustomThemes).ToArray(); }
	}


	/// <summary>Gets or sets if the theme manager sets the native theme of the application.</summary>
	/// <remarks><para>The theme manager then sets <see cref="Application.Theme"/>: dark themes use the dark native theme, light themes
	///          the light native theme and the system theme the setting of the operating system. The native theme affects the controls
	///          that the platform draws, like scroll bars, menus and the standard buttons, and the system colors.</para>
	///          <para>Unlike Windows Forms, Eto supports changing the native theme while windows are open. The default is
	///          <c>true</c>.</para></remarks>
	public static bool SetsColorMode
	{
		get { return _SetsColorMode; }
		set
		{
			if(value == _SetsColorMode) { return; }

			_SetsColorMode = value;
			_UpdateColorMode();
		}
	}


	/// <summary>Gets or sets the icon of windows that have no icon of their own.</summary>
	/// <remarks><para>The icon is given to the windows that the theme is applied to with <see cref="Apply(Control, Theme?)"/>, including
	///          dialogs and the floating windows of dock panels, so the application only sets its icon once:</para>
	///          <code>ThemeManager.WindowIcon = ThemeImages.LoadIcon(typeof(MainWindow).Assembly, "DocWelder.Icons.app.ico");
	///ThemeManager.Apply(mainWindow);</code>
	///          <para>Like all window icons, it is resolved for the theme of the window, so a dark variant (see
	///          <see cref="ThemeImages.SetDarkVariant(Image, Image?)"/>) is shown in dark themes. Changing the icon updates the windows
	///          that show the previous one; windows that have an icon of their own keep it. Setting NULL does not remove icons that
	///          windows already show.</para></remarks>
	public static Icon? WindowIcon
	{
		get { return _WindowIcon; }
		set
		{
			if(value == _WindowIcon) { return; }

			_WindowIcon = value;
			foreach(Control i in _Roots._ToList())
			{
				if(i.IsDisposed) { _Roots._Remove(i); continue; }
				_ApplyTree(i, GetTheme(i));
			}
		}
	}


	/// <summary>Gets or sets the store that <see cref="Save(IThemeStore?)"/> uses when no store is passed.</summary>
	/// <remarks><see cref="Load(IThemeStore?)"/> sets the store it has used.</remarks>
	public static IThemeStore? Store
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Finds a theme by its identifier.</summary>
	/// <param name="id">Identifier.</param>
	/// <returns>Returns the built-in or registered custom theme, NULL if there is no theme with this identifier.</returns>
	public static Theme? Find(string id)
	{
		return (Theme._GetBuiltIn(id) ?? _CustomThemes.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase)));
	}


	/// <summary>Registers a custom theme.</summary>
	/// <param name="theme">Theme.</param>
	/// <exception cref="ArgumentNullException">Thrown when the theme is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the theme is a built-in theme, when another theme has the same identifier or
	///                                      when its base theme is not registered.</exception>
	public static void Add(Theme theme)
	{
		ArgumentNullException.ThrowIfNull(theme);
		if(theme.IsBuiltIn) { throw new ArgumentException("Built-in themes cannot be added.", nameof(theme)); }
		if(_CustomThemes.Contains(theme)) { return; }
		if(Find(theme.Id) is not null) { throw new ArgumentException("A theme with this identifier is already registered.", nameof(theme)); }
		if(Find(theme.Base!.Id) != theme.Base) { throw new ArgumentException("The base theme must be registered.", nameof(theme)); }

		_CustomThemes.Add(theme);
		ThemesChanged?.Invoke(null, EventArgs.Empty);
	}


	/// <summary>Removes a custom theme.</summary>
	/// <param name="theme">Theme.</param>
	/// <returns>Returns <c>true</c> if the theme has been removed, <c>false</c> if it was not registered.</returns>
	/// <remarks>Themes based on the removed theme are based on its base theme afterwards. If the removed theme is the theme of the
	///          application, its base theme becomes the theme of the application.</remarks>
	public static bool Remove(Theme theme)
	{
		ArgumentNullException.ThrowIfNull(theme);
		if(!_CustomThemes.Remove(theme)) { return false; }

		foreach(Theme i in _CustomThemes)
		{
			if(i.Base == theme) { i.Base = theme.Base; }
		}

		if(_Theme.DependsOn(theme))
		{
			Theme next = theme.Base!;
			while(!next.IsBuiltIn && !_CustomThemes.Contains(next)) { next = next.Base!; }
			Theme = ((_Theme == theme) ? next : _Theme);
		}

		ThemesChanged?.Invoke(null, EventArgs.Empty);
		return true;
	}


	/// <summary>Loads the custom themes and the selected theme.</summary>
	/// <param name="store">Store, NULL for a <see cref="DdnThemeStore"/> with the default configuration file.</param>
	/// <remarks>The loaded themes replace the registered custom themes. If the selected theme does not exist, the theme of the
	///          application stays, or, if it is a custom theme that has not been loaded, its next base theme that exists becomes the theme
	///          of the application.</remarks>
	public static void Load(IThemeStore? store = null)
	{
		store ??= new DdnThemeStore();
		ThemeSettings settings = store.Load();

		_CustomThemes.Clear();
		foreach(Theme i in settings.Themes)
		{
			if(!i.IsBuiltIn && (Find(i.Id) is null)) { _CustomThemes.Add(i); }
		}
		Store = store;
		ThemesChanged?.Invoke(null, EventArgs.Empty);

		Theme? selected = (string.IsNullOrWhiteSpace(settings.SelectedTheme) ? null : Find(settings.SelectedTheme));
		for(Theme? i = _Theme; (selected is null) && (i is not null); i = i.Base) { selected = Find(i.Id); }
		if(selected is not null) { Theme = selected; }
	}


	/// <summary>Takes over the changes that other applications have made to the stored themes.</summary>
	/// <remarks>Only stores that share their themes with other applications support this, like the <see cref="SharedThemeStore"/>;
	///          for other stores and without <see cref="Store"/>, nothing happens. Added themes are registered, changed themes are
	///          updated in place and removed themes are removed. Themes that have been changed or removed in this application as well keep
	///          the state of this application.</remarks>
	public static void Refresh()
	{
		if(Store is not SharedThemeStore store) { return; }

		store._Refresh(_CustomThemes, out List<Theme> changed, out List<Theme> removed);
		if((changed.Count == 0) && (removed.Count == 0)) { return; }

		List<Theme> updated = new();
		foreach(Theme i in changed)
		{
			Theme? existing = Find(i.Id);
			if(existing is null) { _CustomThemes.Add(i); }
			else if(existing._Assign(i)) { updated.Add(existing); }
		}

		foreach(Theme i in _CustomThemes)
		{
			if(i.Base!.IsBuiltIn || (Find(i.Base.Id) == i.Base)) { continue; }

			Theme baseTheme = Find(i.Base.Id) ?? Theme.AUTO;
			i.Base = (baseTheme.DependsOn(i) ? Theme.AUTO : baseTheme);
		}

		foreach(Theme i in removed) { Remove(i); }
		foreach(Theme i in updated) { i._OnChanged(); }
		ThemesChanged?.Invoke(null, EventArgs.Empty);
	}


	/// <summary>Saves the custom themes and the selected theme.</summary>
	/// <param name="store">Store, NULL for <see cref="Store"/> or, if it is not set, a <see cref="DdnThemeStore"/> with the default
	///                     configuration file.</param>
	public static void Save(IThemeStore? store = null)
	{
		store ??= (Store ??= new DdnThemeStore());
		store.Save(new ThemeSettings() { SelectedTheme = _Theme.Id, Themes = _CustomThemes.ToArray() });
	}


	/// <summary>Applies a theme to a control and its child controls.</summary>
	/// <param name="control">Control, usually a window.</param>
	/// <param name="theme">Theme, NULL for the theme of the parent control that the theme manager has themed or, if there is none,
	///                     the theme of the application.</param>
	/// <remarks><para>The control keeps its theme: it follows changes of the theme (and, without a theme of its own, the theme of the
	///          application). The control is referenced weakly. Controls that are added later are themed when this method is called
	///          again.</para>
	///          <para>Colors that the application changes after the control has been themed are kept. For themes that use the system
	///          colors (<see cref="Theme.IsSystem"/>), the controls are restored to their original state.</para></remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void Apply(Control control, Theme? theme = null)
	{
		ArgumentNullException.ThrowIfNull(control);
		_HookSystemEvents();

		if(_RootThemes.TryGetValue(control, out StrongBox<Theme?>? root))
		{
			root.Value = theme;
		}
		else
		{
			_RootThemes.Add(control, new StrongBox<Theme?>(theme));
			_Roots._Add(control);
		}
		_ApplyTree(control, GetTheme(control));
	}


	/// <summary>Applies the theme of a control to a menu that is shown for the control.</summary>
	/// <param name="menu">Menu, for example a context menu that is created before it is shown.</param>
	/// <param name="owner">Control that shows the menu.</param>
	/// <remarks>Menu bars of windows and context menus that are assigned to controls are themed by
	///          <see cref="Apply(Control, Theme?)"/>. The changes are undone when the owner is restored.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the menu or the owner is NULL.</exception>
	public static void Apply(Menu menu, Control owner)
	{
		ArgumentNullException.ThrowIfNull(menu);
		ArgumentNullException.ThrowIfNull(owner);

		Theme theme = GetTheme(owner);
		if(theme.IsSystem) { return; }

		ThemeAdapterState state = _States.GetValue(owner, m => new ThemeAdapterState(m));
		state.Theme ??= theme;
		if(menu is ISubmenu submenu) { ThemeImages._ApplyMenu(submenu.Items, theme, state); }
		_ApplyMenu(menu, theme, state);
	}


	/// <summary>Restores a control and its child controls to their original state.</summary>
	/// <param name="control">Control.</param>
	/// <remarks>The control does not follow theme changes any more.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static void Reset(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);

		if(_RootThemes.Remove(control)) { _Roots._Remove(control); }
		_ResetTree(control);
	}


	/// <summary>Gets the theme that applies to a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the theme of the nearest control (the control itself or a parent) that a theme has been applied to, otherwise
	///          the theme of the application.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public static Theme GetTheme(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);

		for(Control? i = control; i is not null; i = i.Parent)
		{
			if(_RootThemes.TryGetValue(i, out StrongBox<Theme?>? root) && (root.Value is Theme rval)) { return rval; }
		}
		return _Theme;
	}


	/// <summary>Registers a theme adapter for a control type.</summary>
	/// <param name="controlType">Control type.</param>
	/// <param name="adapter">Adapter, NULL to leave controls of this type alone.</param>
	/// <remarks>The adapter replaces a registered adapter for the same type, including a built-in adapter. Controls of derived types
	///          use the adapter unless their type has an adapter of its own.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control type is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the type is not derived from <see cref="Control"/>, or when the adapter is
	///                                      derived from <see cref="ThemeAdapter{T}"/> for a type that is not a base of the control
	///                                      type.</exception>
	public static void RegisterAdapter(Type controlType, IThemeAdapter? adapter)
	{
		ArgumentNullException.ThrowIfNull(controlType);
		if(!typeof(Control).IsAssignableFrom(controlType)) { throw new ArgumentException("The type must be derived from Control.", nameof(controlType)); }
		if(adapter is not null) { _CheckAdapter(controlType, adapter); }

		_GetAdapters()[controlType] = adapter;
		_UserAdapters.Add(controlType);
		_AdapterCache.Clear();
	}


	/// <summary>Registers all theme adapters of an assembly.</summary>
	/// <param name="assembly">Assembly.</param>
	/// <remarks>All classes with <see cref="ThemeAdapterAttribute"/> are registered; see <see cref="Discover(IEnumerable{Type})"/>.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the assembly is NULL.</exception>
	public static void Discover(Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(assembly);
		Discover(assembly.GetTypes());
	}


	/// <summary>Registers the theme adapters among a set of types.</summary>
	/// <param name="types">Types.</param>
	/// <remarks>Types that implement <see cref="IThemeAdapter"/>, are not abstract, have a public parameterless constructor and have a
	///          <see cref="ThemeAdapterAttribute"/> are registered for the control types of their attributes. Other types are
	///          ignored.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the types are NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when an adapter derived from <see cref="ThemeAdapter{T}"/> has an attribute for a
	///                                      control type that is not derived from its type argument.</exception>
	public static void Discover(IEnumerable<Type> types)
	{
		ArgumentNullException.ThrowIfNull(types);

		_GetAdapters();
		_Discover(types, true);
	}


	/// <summary>Gets the theme adapter for a control type.</summary>
	/// <param name="controlType">Control type.</param>
	/// <returns>Returns the adapter of the most derived registered type, NULL if there is none.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control type is NULL.</exception>
	public static IThemeAdapter? GetAdapter(Type controlType)
	{
		ArgumentNullException.ThrowIfNull(controlType);

		Dictionary<Type, IThemeAdapter?> adapters = _GetAdapters();
		if(_AdapterCache.TryGetValue(controlType, out IThemeAdapter? rval)) { return rval; }

		for(Type? i = controlType; i is not null; i = i.BaseType)
		{
			if(adapters.TryGetValue(i, out rval)) { break; }
		}
		_AdapterCache[controlType] = rval;
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the EnabledChanged event of a themed control.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The adapter is applied again, so it can set the disabled colors.</remarks>
	private static void _Control_EnabledChanged(object? sender, EventArgs e)
	{
		if((sender is not Control control) || !_States.TryGetValue(control, out ThemeAdapterState? state) || (state.Theme is not Theme theme)) { return; }
		GetAdapter(control.GetType())?.Apply(control, theme, state);
	}


	/// <summary>Handles the LoadComplete event of a themed container.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Eto layouts create their child controls when they are loaded, so the theme is applied to the container again.</remarks>
	private static void _Control_LoadComplete(object? sender, EventArgs e)
	{
		if((sender is not Control control) || !_States.TryGetValue(control, out ThemeAdapterState? state) || (state._Resolved is not Theme theme)) { return; }
		_ApplyTree(control, theme);
	}


	/// <summary>Handles the ThemeChanged event of the application.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The event occurs when the theme of the operating system changes and when the theme manager sets the native theme.</remarks>
	private static void _Application_ThemeChanged(object? sender, EventArgs e)
	{
		if(_UpdatingColorMode) { return; }
		_OnSystemSettingsChanged();
	}
}
