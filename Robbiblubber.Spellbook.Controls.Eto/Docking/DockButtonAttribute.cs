namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class adds a button to the handle of a pane.</summary>
/// <remarks><para>The attribute is placed on a method of the form. The method is called when the user clicks the button; it takes no
///          parameters or one <see cref="DockButton"/> parameter. The buttons appear on the right of the tab strip while the form is
///          the selected tab of its group.</para>
///          <code>[Dockable(DockArea.LEFT)]
///public class ExplorerPane: Form
///{
///    [DockButton(DockGlyph.REFRESH, ToolTip = "Refresh")]
///    private void _Refresh()
///    { ... }
///
///    [DockButton(DockGlyph.PIN, ToolTip = "Pin", Checkable = true)]
///    private void _Pin(DockButton button)
///    { ... button.Checked ... }
///}</code>
///          <para>At run time, <see cref="DockPanel.GetButton(Eto.Forms.Form, string)"/> returns the button, for example to disable
///          it.</para></remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class DockButtonAttribute: Attribute
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="glyph">Symbol.</param>
	public DockButtonAttribute(DockGlyph glyph)
	{
		Glyph = glyph;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the symbol.</summary>
	public DockGlyph Glyph
	{
		get;
	}


	/// <summary>Gets or sets the identifier of the button, NULL to use the name of the method.</summary>
	public string? Id
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the tool tip.</summary>
	public string? ToolTip
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the position of the button; buttons with lower values are shown first.</summary>
	public int Order
	{
		get; set;
	} = 0;


	/// <summary>Gets or sets if the button toggles its <see cref="DockButton.Checked"/> state when it is clicked.</summary>
	public bool Checkable
	{
		get; set;
	} = false;


	/// <summary>Gets or sets the initial state of a checkable button.</summary>
	public bool Checked
	{
		get; set;
	} = false;
}
