namespace Robbiblubber.Spellbook.Controls.UnitTests.Docking;

using System.Reflection;

using Eto.Drawing;
using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class tests closing the panes of a <see cref="DockPanel"/>.</summary>
[TestFixture][NonParallelizable]
public class DockPanelCloseTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Pinned                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a document that the user cannot close.</summary>
	[Dockable(DockArea.DOCUMENT, Closeable = false)]
	private sealed class _Pinned: Form
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Tool                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a tool pane that is shown again where it has been closed.</summary>
	[Dockable(DockArea.LEFT, Size = 200, Id = "tool", KeepPlace = true)]
	private sealed class _Tool: Form
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a control and all controls in it, including the internal ones.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the controls.</returns>
	private static IEnumerable<Control> _GetControls(Control control)
	{
		return ((control is Container container) ? container.VisualControls.SelectMany(m => _GetControls(m)).Prepend(control) : new Control[] { control });
	}


	/// <summary>Draws a control as the platform does.</summary>
	/// <param name="control">Control.</param>
	private static void _Paint(Drawable control)
	{
		using Bitmap image = new(100, 40, PixelFormat.Format32bppRgba);
		using Graphics graphics = new(image);

		typeof(Drawable).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, new object[] { new PaintEventArgs(graphics, new RectangleF(0f, 0f, 100f, 40f)) });
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The controls of a pane can still be drawn after the pane has been closed.</summary>
	/// <remarks>WPF draws a control that has been invalidated before with the next layout, even if its form has been disposed meanwhile.</remarks>
	[Test]
	public void PaintsControlsOfClosedPanes()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			Form pane = new() { Content = new TableLayout() { Rows = { new ThemedButton("Button"), new ThemedCheckBox("Check"), new ThemedRadioButton() { Text = "Radio" }, new ThemedTextBox(), new ThemedTabControl() { Pages = { new ThemedTabPage("Page") } } } } };
			List<Drawable> controls = _GetControls(pane.Content).OfType<Drawable>().ToList();

			dock.Show(pane);
			dock.Close(pane);

			Assert.That(pane.IsDisposed, Is.True);
			Assert.That(controls, Has.Count.GreaterThanOrEqualTo(5));
			foreach(Drawable i in controls) { Assert.That(() => _Paint(i), Throws.Nothing, i.GetType().Name); }
		});
	}


	/// <summary>The tabs of a group can be closed together, all of them or relative to one tab.</summary>
	[Test]
	public void ClosesGroups()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			List<Form> forms = Enumerable.Range(0, 6).Select(m => new Form() { Title = m.ToString() }).ToList();
			_Pinned pinned = new();
			_Tool tool = new();
			List<string> closed = new();

			dock.ContentClosed += (m, n) => closed.Add(n.Content!.Title);
			dock.Show(tool);
			foreach(Form i in forms) { dock.Show(i); }
			dock.Show(pinned);

			Assert.That(dock.CloseRight(forms[3]), Is.True);
			Assert.That(closed, Is.EqualTo(new string[] { "4", "5" }));
			Assert.That(dock.ActiveContent, Is.SameAs(pinned), "a tab that stays open keeps the selection");

			dock.Activate(forms[2]);
			Assert.That(dock.CloseOthers(forms[1]), Is.True);
			Assert.That(closed.Skip(2), Is.EqualTo(new string[] { "0", "3", "2" }));
			Assert.That(dock.ActiveContent, Is.SameAs(forms[1]));

			Assert.That(dock.CloseAll(forms[1]), Is.True);
			Assert.That(dock.Contents, Is.EquivalentTo(new Form[] { tool, pinned }), "other groups and panes that the user cannot close stay");
			Assert.That(dock.CloseAll(forms[1]), Is.True, "the form is not shown any more");
		});
	}


	/// <summary>If the application cancels closing one tab, the remaining tabs stay open.</summary>
	[Test]
	public void StopsWhenCanceled()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			List<Form> forms = Enumerable.Range(0, 4).Select(m => new Form() { Title = m.ToString() }).ToList();

			dock.ContentClosing += (m, n) => n.Cancel = (n.Content == forms[1]);
			foreach(Form i in forms) { dock.Show(i); }

			Assert.That(dock.CloseAll(forms[0]), Is.False);
			Assert.That(dock.Contents, Is.EqualTo(new Form[] { forms[1], forms[2], forms[3] }));
		});
	}


	/// <summary>A pane that keeps its place is shown again where it has been closed, also after its layout has been loaded.</summary>
	[Test]
	public void KeepsPlaces()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			using DockPanel other = new();
			_Tool tool = new();
			_Tool loaded = new();
			Form document = new();
			string saved;

			dock.Show(document);
			dock.Show(tool, DockArea.RIGHT);
			saved = dock.SaveLayout().ToString();
			dock.Close(tool);
			Assert.That(dock.SaveLayout().ToString(), Does.Contain("places").And.Contain("tool"));

			other.LoadLayout(Ddn.Create(dock.SaveLayout().ToString()), m => document);
			other.Show(loaded);
			Assert.That(other.SaveLayout().ToString(), Is.EqualTo(saved));

			other.SetAutoHide(loaded, true);
			other.Close(loaded);
			other.Show(loaded = new _Tool());
			Assert.That(other.IsAutoHidden(loaded), Is.True);
		});
	}
}
