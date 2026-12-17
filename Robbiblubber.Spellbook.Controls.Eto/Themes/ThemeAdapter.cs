namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class provides a base for theme adapters of a control type.</summary>
/// <typeparam name="T">Control type.</typeparam>
/// <remarks>A derived class implements <see cref="_Apply(T, Theme, ThemeAdapterState)"/> and is registered with
///          <see cref="ThemeAdapterAttribute"/>:
///          <code>[ThemeAdapter(typeof(MyControl))]
///public class MyControlAdapter: ThemeAdapter&lt;MyControl&gt;
///{
///    protected override void _Apply(MyControl control, Theme theme, ThemeAdapterState state)
///    {
///        _ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
///        state.ApplyColor(control, nameof(MyControl.MarkerColor), ThemeColor.ACCENT);
///    }
///}</code></remarks>
public abstract class ThemeAdapter<T>: IThemeAdapter where T: Control
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected static methods                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the theme to the background color and, if the control has one, to the text color of a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="state">State.</param>
	/// <param name="back">Role of the background color, NULL to keep the original background color.</param>
	/// <param name="text">Role of the text color, NULL to keep the original text color.</param>
	/// <remarks>The text color is set if the control has a writable <c>TextColor</c> property, like <see cref="TextControl"/>,
	///          <see cref="Label"/>, <see cref="TextBox"/> and <see cref="TextArea"/>; see
	///          <see cref="_ApplyTextColor(Control, ThemeAdapterState, ThemeColor?)"/>.</remarks>
	protected static void _ApplyColors(Control control, ThemeAdapterState state, ThemeColor? back, ThemeColor? text)
	{
		state.ApplyColor(control, nameof(Control.BackgroundColor), back);
		_ApplyTextColor(control, state, text);
	}


	/// <summary>Applies the theme to the text color of a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="state">State.</param>
	/// <param name="text">Role of the text color, NULL to keep the original text color.</param>
	/// <remarks><para>The text color is set if the control has a writable <c>TextColor</c> property. A disabled control gets
	///          <see cref="ThemeColor.DISABLED_TEXT"/>; the theme manager applies the theme again when the control is enabled or
	///          disabled.</para>
	///          <para>A text color that has been set explicitly replaces the disabled text color of the platform, so the adapters have to
	///          set the disabled color themselves.</para></remarks>
	protected static void _ApplyTextColor(Control control, ThemeAdapterState state, ThemeColor? text)
	{
		if(!(control.GetType().GetProperty("TextColor")?.CanWrite ?? false)) { return; }
		state.ApplyColor(control, "TextColor", (((text is not null) && !control.Enabled) ? ThemeColor.DISABLED_TEXT : text));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies a theme to a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the control that remembers the original values.</param>
	/// <remarks>The method is called again when the theme or its colors change, so it has to set all values every time.</remarks>
	protected abstract void _Apply(T control, Theme theme, ThemeAdapterState state);


	/// <summary>Returns if the theme manager applies the theme to the child controls of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the child controls are themed, <c>false</c> if the adapter takes care of them.</returns>
	protected virtual bool _IncludesChildren(T control)
	{
		return true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemeAdapter                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Apply(Control control, Theme theme, ThemeAdapterState state)
	{
		_Apply((T) control, theme, state);
	}


	/// <inheritdoc/>
	public bool IncludesChildren(Control control)
	{
		return _IncludesChildren((T) control);
	}
}
