namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>Classes that implement this interface apply themes to menus.</summary>
/// <remarks><para>Menus are not controls in Eto.Forms, so they have adapters of their own. A menu adapter is marked with
///          <see cref="ThemeAdapterAttribute"/> for a menu type, for example <see cref="MenuBar"/> or <see cref="ContextMenu"/>.</para>
///          <para><see cref="ThemeManager.Apply(Control, Theme?)"/> applies the theme to the menu bar of a window and to the context
///          menus of controls; <see cref="ThemeManager.Apply(Menu, Control)"/> applies it to a menu that is shown without being
///          assigned to a control. The changes are recorded in the state of the window or control the menu belongs to, so they are
///          undone together with it.</para></remarks>
public interface IThemeMenuAdapter
{
	/// <summary>Applies a theme to a menu.</summary>
	/// <param name="menu">Menu.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	public void Apply(Menu menu, Theme theme, ThemeAdapterState state);
}
