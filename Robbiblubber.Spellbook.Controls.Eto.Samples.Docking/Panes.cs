namespace Robbiblubber.Spellbook.Controls.Samples.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class implements the explorer pane of the docking sample.</summary>
[Dockable(DockArea.LEFT, Size = 220, Id = "explorer", HideOnClose = true)]
public sealed class ExplorerPane: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tree view.</summary>
	private readonly ThemedTreeView _Tree;

	/// <summary>Node whose children are loaded asynchronously.</summary>
	private readonly ThemedTreeNode _Templates;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ExplorerPane()
	{
		Title = "Explorer";
		Icon = SampleIcons.FOLDER;

		_Tree = new ThemedTreeView() { ShowBorder = false, MultiSelect = true, LabelEdit = true, AllowNodeDrag = true, AllowDrop = true, NodeLoader = _LoadTemplatesAsync };
		_Tree.Images.Add("document", SampleIcons.DOCUMENT);
		_Tree.Images.Add("folder", SampleIcons.FOLDER);

		ThemedTreeNode project = new("DocWelder", SampleIcons.DATABASE) { FontStyle = FontStyle.Bold, ToolTip = "Project DocWelder" };
		ThemedTreeNode docs = new("Documents", "folder") { Detail = "2" };
		docs.Nodes.Add(new ThemedTreeNode("readme.md", "document"));
		docs.Nodes.Add(new ThemedTreeNode("manual.md", "document") { Detail = "modified", ForeColor = Color.FromRgb(0x2563EB) });
		project.Nodes.Add(docs);

		ThemedTreeNode archive = new("Archive", "folder") { Detail = "250" };
		for(int i = 1; i <= 250; i++) { archive.Nodes.Add(new ThemedTreeNode("release-notes-" + i.ToString("000") + ".md", "document")); }
		archive.Nodes.Add(new ThemedTreeNode("a-document-with-a-very-long-name-that-needs-horizontal-scrolling.md", "document") { Detail = "old" });
		project.Nodes.Add(archive);

		project.Nodes.Add(new ThemedTreeNode("Images", "folder") { LoadOnDemand = true });
		_Templates = new ThemedTreeNode("Templates", "folder") { LoadOnDemand = true, Detail = "slow" };
		project.Nodes.Add(_Templates);
		_Tree.Nodes.Add(project);
		project.Expand();
		docs.Expand();

		_Tree.BeforeExpand += _Tree_BeforeExpand;
		ThemedTreeView tree = _Tree;

		RadioMenuItem byName = new() { Text = "By name", Checked = true };
		tree.ContextMenu = new ContextMenu(new ButtonMenuItem() { Text = "Open", Image = SampleIcons.DOCUMENT },
										  new ButtonMenuItem() { Text = "New folder", Image = SampleIcons.FOLDER },
										  new SeparatorMenuItem(),
										  new CheckMenuItem() { Text = "Show hidden files" },
										  new SubMenuItem() { Text = "Sort", Items = { byName, new RadioMenuItem(byName) { Text = "By date" } } },
										  new SeparatorMenuItem(),
										  new ButtonMenuItem() { Text = "Delete", Enabled = false });
		Content = tree;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads the children of a node, slowly like a file system on a network drive.</summary>
	/// <param name="node">Node.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Returns the children.</returns>
	private static async Task<IEnumerable<ThemedTreeNode>> _LoadTemplatesAsync(ThemedTreeNode node, CancellationToken cancellationToken)
	{
		await Task.Delay(1500, cancellationToken);
		return new[] { "article.dwt", "manual.dwt", "release-notes.dwt" }.Select(m => new ThemedTreeNode(m, "document"));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Refreshes the explorer.</summary>
	/// <remarks>The templates are loaded again when the node is expanded.</remarks>
	[DockButton(DockGlyph.REFRESH, ToolTip = "Refresh", Order = 0)]
	private void _Refresh()
	{
		_Templates.Collapse();
		_Templates.Nodes.Clear();
		_Templates.LoadOnDemand = true;
	}


	/// <summary>Adds a document.</summary>
	[DockButton(DockGlyph.ADD, ToolTip = "Add document", Order = 1)]
	private void _Add()
	{}


	/// <summary>Handles the BeforeExpand event of the tree view.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The images are added synchronously; the templates are loaded by the node loader.</remarks>
	private void _Tree_BeforeExpand(object? sender, ThemedTreeNodeCancelEventArgs e)
	{
		if((e.Node.Text != "Images") || (e.Node.Nodes.Count > 0)) { return; }

		e.Node.Nodes.Add(new ThemedTreeNode("logo.png", "document"));
		e.Node.Nodes.Add(new ThemedTreeNode("screenshot.png", "document"));
	}
}



/// <summary>This class implements the properties pane of the docking sample.</summary>
[Dockable(DockArea.RIGHT, Size = 240, Id = "properties", AllowedAreas = DockAreas.EDGES | DockAreas.FLOAT)]
public sealed class PropertiesPane: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public PropertiesPane()
	{
		Title = "Properties";

		GridView grid = new() { DataStore = new[] { new[] { "Title", "Readme" }, new[] { "Author", "Alex" }, new[] { "Format", "Markdown" }, new[] { "Words", "1,284" } }, Border = BorderType.None };
		grid.Columns.Add(new GridColumn() { HeaderText = "Property", DataCell = new TextBoxCell(0), Width = 90 });
		grid.Columns.Add(new GridColumn() { HeaderText = "Value", DataCell = new TextBoxCell(1), Expand = true });
		Content = grid;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Searches the properties.</summary>
	[DockButton(DockGlyph.SEARCH, ToolTip = "Search")]
	private void _Search()
	{}


	/// <summary>Filters the properties.</summary>
	[DockButton(DockGlyph.FILTER, ToolTip = "Filter", Checkable = true)]
	private void _Filter()
	{}


	/// <summary>Shows the settings.</summary>
	[DockButton(DockGlyph.SETTINGS, ToolTip = "Settings")]
	private void _Settings()
	{}
}



/// <summary>This class implements the output pane of the docking sample.</summary>
[Dockable(DockArea.BOTTOM, Size = 140, Id = "output", HideOnClose = true)]
public sealed class OutputPane: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public OutputPane()
	{
		Title = "Output";
		Icon = SampleIcons.OUTPUT;
		Content = new TextArea() { ReadOnly = true, Text = "Build started.\nreadme.md: 1,284 words.\nBuild succeeded.", Border = BorderType.None };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Clears the output.</summary>
	[DockButton(DockGlyph.MENU, ToolTip = "Options")]
	private void _Options()
	{}


	/// <summary>Shows more actions.</summary>
	[DockButton(DockGlyph.MORE, ToolTip = "More")]
	private void _More()
	{}
}



/// <summary>This class implements a document of the docking sample.</summary>
/// <remarks>Documents need no attribute; forms without one are shown in the document area.</remarks>
public sealed class DocumentForm: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text area.</summary>
	private readonly TextArea _Text;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="name">Name of the document.</param>
	/// <param name="text">Text.</param>
	public DocumentForm(string name, string text)
	{
		Title = name;
		Icon = SampleIcons.DOCUMENT;
		_Text = new TextArea() { Text = text, Border = BorderType.None, Font = Fonts.Monospace(10f), ReadOnly = true };
		Content = _Text;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Switches the document between reading and editing.</summary>
	/// <param name="button">Button.</param>
	[DockButton(DockGlyph.EDIT, ToolTip = "Edit", Checkable = true)]
	private void _Edit(DockButton button)
	{
		_Text.ReadOnly = !button.Checked;
	}
}
