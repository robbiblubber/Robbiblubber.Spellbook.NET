namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class defines how a dock panel shows a form.</summary>
/// <remarks><para>Any <see cref="Eto.Forms.Form"/> can be shown in a <see cref="DockPanel"/>; the dock panel shows the content of the
///          form in a tab and uses the title and the icon of the form for the tab. The attribute is optional. Without it, a form is
///          shown in the document area.</para>
///          <code>[Dockable(DockArea.LEFT, Size = 260, Id = "explorer")]
///public class ExplorerPane: Form
///{
///    public ExplorerPane()
///    {
///        Title = "Explorer";
///        Content = new TreeGridView();
///    }
///}</code></remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class DockableAttribute: Attribute
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="area">Area where the form is shown by default.</param>
	public DockableAttribute(DockArea area = DockArea.DOCUMENT)
	{
		Area = area;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area where the form is shown by default.</summary>
	public DockArea Area
	{
		get;
	}


	/// <summary>Gets or sets the default width or height of the pane in pixels, 0 for the default size.</summary>
	/// <remarks>The size is used when the pane is docked at an edge of the dock panel.</remarks>
	public int Size
	{
		get; set;
	} = 0;


	/// <summary>Gets or sets the identifier of the form in saved layouts, NULL to use the full name of the form type.</summary>
	public string? Id
	{
		get; set;
	} = null;


	/// <summary>Gets or sets if the user can close the form.</summary>
	public bool Closeable
	{
		get; set;
	} = true;


	/// <summary>Gets or sets the areas where the user can drop the form.</summary>
	/// <remarks>The application can still show the form in any area with <see cref="DockPanel.Show(Eto.Forms.Form, DockArea)"/>.</remarks>
	public DockAreas AllowedAreas
	{
		get; set;
	} = DockAreas.ALL;


	/// <summary>Gets or sets if the user can show the form in a floating window.</summary>
	public bool Floatable
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the form is only hidden when the user closes it.</summary>
	/// <remarks>A hidden form keeps its state and can be shown again with <see cref="DockPanel.Show(Eto.Forms.Form)"/>. Forms that are
	///          not hidden are disposed when they are closed.</remarks>
	public bool HideOnClose
	{
		get; set;
	} = false;


	/// <summary>Gets or sets if the pane is shown again where it has been closed.</summary>
	/// <remarks>The dock panel remembers the area, the size and the floating window of the pane when it is closed, also in saved
	///          layouts. <see cref="DockPanel.Show(Eto.Forms.Form)"/> then shows the next pane with the same <see cref="Id"/> there
	///          instead of in its default <see cref="Area"/>. This is meant for panes that exist only once, such as tool panes, not for
	///          documents. The default is <c>false</c>.</remarks>
	public bool KeepPlace
	{
		get; set;
	} = false;


	/// <summary>Gets or sets if the user can hide the pane at its edge, so that it slides out on demand.</summary>
	/// <remarks>The default is <c>true</c>. Documents and floating panes are never hidden at an edge.</remarks>
	public bool AutoHidable
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the pane is hidden at its edge when it is shown.</summary>
	/// <remarks>The pane then appears as a tab at the edge of its <see cref="Area"/> and slides out when the user points at or clicks
	///          the tab. This only applies to the edges; the default is <c>false</c>.</remarks>
	public bool AutoHide
	{
		get; set;
	} = false;
}
