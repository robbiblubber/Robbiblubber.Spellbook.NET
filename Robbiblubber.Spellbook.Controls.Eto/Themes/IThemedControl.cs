namespace Robbiblubber.Spellbook.Controls.Themes;



/// <summary>Self-drawn controls that take their colors from a <see cref="ControlColorTable"/> implement this interface.</summary>
/// <remarks><para>When a theme is applied to a parent control (<see cref="ThemeManager.Apply(Eto.Forms.Control, Theme?)"/>), the theme
///          manager passes it to the color table, which uses it for the colors as long as its <see cref="ControlColorTable.Theme"/> is
///          not set; <see cref="ControlColorTable.EffectiveTheme"/> returns it. The table raises <see cref="ControlColorTable.Changed"/>,
///          so the control repaints. If <see cref="ThemesChildren"/> is <c>false</c>, the theme manager leaves the child controls to
///          the control.</para></remarks>
public interface IThemedControl
{
	/// <summary>Gets the color table.</summary>
	public ControlColorTable ThemeColors { get; }

	/// <summary>Gets if the theme manager applies the theme to the child controls.</summary>
	public bool ThemesChildren { get; }
}
