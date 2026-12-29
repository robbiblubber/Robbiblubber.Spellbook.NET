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
}
