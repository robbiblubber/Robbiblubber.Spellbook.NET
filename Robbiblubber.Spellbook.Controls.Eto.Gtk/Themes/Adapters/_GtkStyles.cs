namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using Eto.Drawing;



/// <summary>This class themes native GTK widgets with a CSS style sheet that is generated from the themes.</summary>
/// <remarks><para>GTK draws its widgets from CSS, so a single background color, as Eto.Forms sets it, does not reach the parts of
///          complex widgets like the button of a drop-down or the column headers of a tree view. Every theme gets a style class of its
///          own; the style sheet contains a section with the rules for each class, and a themed widget is given the class of its
///          theme.</para>
///          <para>The rules match the widget that carries the class as well as its descendants, so the class can be set on the outer
///          widget of an Eto.Forms control (for example the scrolled window around a tree view).</para></remarks>
internal static class _GtkStyles
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Prefix of the style classes.</summary>
	private const string _CLASS_PREFIX = "spellbook-theme-";

	/// <summary>Rules that apply regardless of the theme.</summary>
	/// <remarks>A text box without a frame (the editor inside a themed text box or combo box) draws no focus outline; the themed control
	///          around it shows the focus with its border.</remarks>
	private const string _BASE_CSS = "entry.flat, entry.flat:focus { outline: none; box-shadow: none; }\n";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Style classes by theme.</summary>
	private static readonly ConditionalWeakTable<Theme, string> _Classes = new();

	/// <summary>Style sheet sections by style class.</summary>
	private static readonly Dictionary<string, string> _Sections = new();

	/// <summary>Number of style classes that have been created.</summary>
	private static int _Count = 0;

	/// <summary>Style provider.</summary>
	private static Gtk.CssProvider? _Provider = null;

	/// <summary>Current style sheet.</summary>
	private static string _Css = "";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the CSS notation of a color.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the CSS color.</returns>
	private static string _Color(Color color)
	{
		return "rgba(" + color.Rb + "," + color.Gb + "," + color.Bb + "," + color.A.ToString("0.###", CultureInfo.InvariantCulture) + ")";
	}


	/// <summary>Returns a selector that matches a widget with the style class as well as the widgets below a widget with the class.</summary>
	/// <param name="cls">Style class.</param>
	/// <param name="selectors">Selectors of the widget, for example <c>button:hover</c>.</param>
	/// <returns>Returns the selector.</returns>
	private static string _Select(string cls, params string[] selectors)
	{
		StringBuilder rval = new();

		foreach(string i in selectors)
		{
			int k = i.IndexOfAny(new char[] { ':', ' ' });
			string head = ((k < 0) ? i : i[..k]);
			string tail = ((k < 0) ? "" : i[k..]);

			if(rval.Length > 0) { rval.Append(", "); }
			rval.Append(head).Append('.').Append(cls).Append(tail).Append(", .").Append(cls).Append(' ').Append(i);
		}
		return rval.ToString();
	}


	/// <summary>Appends a rule to a style sheet.</summary>
	/// <param name="css">Style sheet.</param>
	/// <param name="selector">Selector.</param>
	/// <param name="declarations">Declarations.</param>
	private static void _Rule(StringBuilder css, string selector, string declarations)
	{
		css.Append(selector).Append(" { ").Append(declarations).Append(" }\n");
	}


	/// <summary>Creates the style sheet section of a theme.</summary>
	/// <param name="cls">Style class.</param>
	/// <param name="theme">Theme.</param>
	/// <returns>Returns the style sheet section.</returns>
	private static string _CreateSection(string cls, Theme theme)
	{
		StringBuilder rval = new();
		string flat = "background-image: none; box-shadow: none; text-shadow: none; -gtk-icon-shadow: none; ";

		_Rule(rval, _Select(cls, "button"), flat + "background-color: " + _Color(theme[ThemeColor.BUTTON_BACK]) + "; color: " + _Color(theme[ThemeColor.BUTTON_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.BUTTON_BORDER]) + ";");
		_Rule(rval, _Select(cls, "button:hover"), "background-color: " + _Color(theme[ThemeColor.BUTTON_BACK_HOT]) + ";");
		_Rule(rval, _Select(cls, "button:active", "button:checked"), "background-color: " + _Color(theme[ThemeColor.BUTTON_BACK_PRESSED]) + ";");
		_Rule(rval, _Select(cls, "button:disabled"), "background-color: " + _Color(theme[ThemeColor.DISABLED_BACK]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.DISABLED_BORDER]) + ";");
		_Rule(rval, _Select(cls, "button:disabled label"), "color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");

		_Rule(rval, _Select(cls, "combobox button"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; color: " + _Color(theme[ThemeColor.FIELD_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BORDER]) + ";");
		_Rule(rval, _Select(cls, "combobox button:hover"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BORDER_HOT]) + ";");
		_Rule(rval, _Select(cls, "combobox button:checked"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BORDER_FOCUSED]) + ";");
		_Rule(rval, _Select(cls, "combobox button:disabled"), "background-color: " + _Color(theme[ThemeColor.DISABLED_BACK]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.DISABLED_BORDER]) + ";");
		_Rule(rval, _Select(cls, "combobox arrow"), "color: " + _Color(theme[ThemeColor.GLYPH]) + ";");
		_Rule(rval, _Select(cls, "combobox arrow:disabled"), "color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");

		_Rule(rval, _Select(cls, "scrolledwindow"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BORDER]) + ";");
		_Rule(rval, _Select(cls, "scrolledwindow:disabled"), "border-color: " + _Color(theme[ThemeColor.DISABLED_BORDER]) + ";");
		_Rule(rval, _Select(cls, "scrollbar", "scrollbar trough"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + ";");
		_Rule(rval, _Select(cls, "scrollbar slider"), "background-color: " + _Color(theme[ThemeColor.TRACK_BORDER]) + "; border-color: transparent;");
		_Rule(rval, _Select(cls, "scrollbar slider:hover"), "background-color: " + _Color(theme[ThemeColor.GRAY_TEXT]) + ";");

		_Rule(rval, _Select(cls, "paned > separator"), "background-image: none; background-color: " + _Color(theme[ThemeColor.SEPARATOR]) + "; min-width: 1px; min-height: 1px;");

		_Rule(rval, _Select(cls, "treeview.view"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; color: " + _Color(theme[ThemeColor.FIELD_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.GRID_LINE]) + ";");
		_Rule(rval, _Select(cls, "treeview.view:hover"), "background-color: " + _Color(theme[ThemeColor.HOT_BACK]) + ";");
		_Rule(rval, _Select(cls, "treeview.view:selected", "treeview.view:selected:focus"), "background-color: " + _Color(theme[ThemeColor.SELECTION_BACK]) + "; color: " + _Color(theme[ThemeColor.SELECTION_TEXT]) + ";");
		_Rule(rval, _Select(cls, "treeview.view:disabled"), "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");
		_Rule(rval, _Select(cls, "treeview.view:selected:disabled"), "background-color: " + _Color(theme[ThemeColor.INACTIVE_SELECTION_BACK]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");
		_Rule(rval, _Select(cls, "treeview.view header button"), flat + "background-color: " + _Color(theme[ThemeColor.HEADER_BACK]) + "; color: " + _Color(theme[ThemeColor.HEADER_TEXT]) + "; border-color: " + _Color(theme[ThemeColor.GRID_LINE]) + ";");
		_Rule(rval, _Select(cls, "treeview.view header button:hover"), "background-color: " + _Color(theme[ThemeColor.HOT_BACK]) + ";");
		_Rule(rval, _Select(cls, "treeview.view header button:disabled", "treeview.view header button:disabled label"), "background-color: " + _Color(theme[ThemeColor.HEADER_BACK]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");

		_Rule(rval, _Select(cls, "menubar"), flat + "background-color: " + _Color(theme[ThemeColor.MENU_BAR_BACK]) + "; color: " + _Color(theme[ThemeColor.TEXT]) + "; border-color: " + _Color(theme[ThemeColor.SEPARATOR]) + ";");
		_Rule(rval, _Select(cls, "menubar > menuitem", "menubar > menuitem label"), "color: " + _Color(theme[ThemeColor.TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu", ".menu", ".context-menu"), flat + "background-color: " + _Color(theme[ThemeColor.MENU_BACK]) + "; color: " + _Color(theme[ThemeColor.MENU_TEXT]) + "; border: 1px solid " + _Color(theme[ThemeColor.MENU_BORDER]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem", "menu menuitem label"), "background-color: transparent; color: " + _Color(theme[ThemeColor.MENU_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menuitem:hover", "menubar > menuitem:hover", "menu menuitem:hover"), "background-color: " + _Color(theme[ThemeColor.MENU_HIGHLIGHT_BACK]) + "; box-shadow: none;");
		_Rule(rval, _Select(cls, "menuitem:hover label", "menuitem:hover accelerator", "menuitem:hover arrow", "menuitem:hover check", "menuitem:hover radio"), "color: " + _Color(theme[ThemeColor.MENU_HIGHLIGHT_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem accelerator"), "color: " + _Color(theme[ThemeColor.GRAY_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem arrow"), "color: " + _Color(theme[ThemeColor.GLYPH]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem check", "menu menuitem radio"), flat + "background-color: " + _Color(theme[ThemeColor.FIELD_BACK]) + "; border-color: " + _Color(theme[ThemeColor.FIELD_BORDER]) + "; color: " + _Color(theme[ThemeColor.FIELD_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem check:checked", "menu menuitem radio:checked"), "background-color: " + _Color(theme[ThemeColor.ACCENT]) + "; border-color: " + _Color(theme[ThemeColor.ACCENT]) + "; color: " + _Color(theme[ThemeColor.ACCENT_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu menuitem check:disabled", "menu menuitem radio:disabled"), "background-color: " + _Color(theme[ThemeColor.DISABLED_BACK]) + "; border-color: " + _Color(theme[ThemeColor.DISABLED_BORDER]) + "; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menuitem:disabled", "menuitem:disabled label", "menuitem:disabled accelerator", "menu menuitem:disabled label"), "color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");
		_Rule(rval, _Select(cls, "menu separator", "menu menuitem separator"), "background-color: " + _Color(theme[ThemeColor.SEPARATOR]) + "; min-height: 1px; margin: 3px 0;");


		_Rule(rval, _Select(cls, "toolbar"), flat + "background-color: " + _Color(theme[ThemeColor.MENU_BAR_BACK]) + "; color: " + _Color(theme[ThemeColor.TEXT]) + "; border-color: " + _Color(theme[ThemeColor.SEPARATOR]) + ";");
		_Rule(rval, _Select(cls, "toolbar button"), flat + "background-color: transparent; color: " + _Color(theme[ThemeColor.TEXT]) + "; border-color: transparent;");
		_Rule(rval, _Select(cls, "toolbar button label"), "color: " + _Color(theme[ThemeColor.TEXT]) + ";");
		_Rule(rval, _Select(cls, "toolbar button:hover"), "background-color: " + _Color(theme[ThemeColor.HOT_BACK]) + "; border-color: " + _Color(theme[ThemeColor.BUTTON_BORDER]) + ";");
		_Rule(rval, _Select(cls, "toolbar button:active", "toolbar button:checked"), "background-color: " + _Color(theme[ThemeColor.BUTTON_BACK_PRESSED]) + ";");
		_Rule(rval, _Select(cls, "toolbar button:disabled", "toolbar button:disabled label"), "background-color: transparent; color: " + _Color(theme[ThemeColor.DISABLED_TEXT]) + ";");
		_Rule(rval, _Select(cls, "toolbar separator"), "background-color: " + _Color(theme[ThemeColor.SEPARATOR]) + "; min-width: 1px;");

		return rval.ToString();
	}


	/// <summary>Loads the style sheet into the style provider.</summary>
	private static void _Load()
	{
		StringBuilder css = new(_BASE_CSS);
		foreach(string i in _Sections.Values) { css.Append(i); }
		if(css.ToString() == _Css) { return; }

		_Css = css.ToString();
		if(_Provider is null)
		{
			_Provider = new Gtk.CssProvider();
			Gtk.StyleContext.AddProviderForScreen(Gdk.Screen.Default, _Provider, (uint) Gtk.StyleProviderPriority.Application);
		}
		_Provider.LoadFromData(_Css);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads the rules that apply regardless of the theme, unless the style sheet has been loaded.</summary>
	internal static void _LoadBase()
	{
		if(_Provider is null) { _Load(); }
	}


	/// <summary>Returns the style class of a theme and updates its section of the style sheet.</summary>
	/// <param name="theme">Theme.</param>
	/// <returns>Returns the style class.</returns>
	internal static string _GetClass(Theme theme)
	{
		if(!_Classes.TryGetValue(theme, out string? rval))
		{
			rval = _CLASS_PREFIX + (++_Count).ToString(CultureInfo.InvariantCulture);
			_Classes.Add(theme, rval);
		}

		_Sections[rval] = _CreateSection(rval, theme);
		_Load();

		return rval;
	}


	/// <summary>Applies a theme to a widget.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="widget">Widget.</param>
	/// <param name="theme">Theme.</param>
	/// <remarks>The widget is given the style class of the theme; style classes of other themes are removed. The class is removed when
	///          the theme manager restores the control.</remarks>
	internal static void _Apply(ThemeAdapterState state, Gtk.Widget widget, Theme theme)
	{
		string cls = _GetClass(theme);
		Gtk.StyleContext context = widget.StyleContext;

		foreach(string i in context.ListClasses())
		{
			if(i.StartsWith(_CLASS_PREFIX, StringComparison.Ordinal) && (i != cls)) { context.RemoveClass(i); }
		}
		context.AddClass(cls);

		state.OnRestore("gtk-css-" + RuntimeHelpers.GetHashCode(widget).ToString(CultureInfo.InvariantCulture), () => { widget.StyleContext.RemoveClass(cls); });
	}
}
