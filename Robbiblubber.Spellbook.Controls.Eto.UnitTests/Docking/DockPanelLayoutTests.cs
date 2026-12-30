namespace Robbiblubber.Spellbook.Controls.UnitTests.Docking;

using Eto.Drawing;
using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook;
using Robbiblubber.Spellbook.Controls.Docking;
using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class tests saving and loading the layouts of a <see cref="DockPanel"/>.</summary>
[TestFixture][NonParallelizable]
public class DockPanelLayoutTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Explorer                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a tool pane at the left edge.</summary>
	[Dockable(DockArea.LEFT, Size = 200, Id = "explorer")]
	private sealed class _Explorer: Form
	{
		/// <summary>Creates a new instance of this class.</summary>
		public _Explorer()
		{
			Title = "Explorer";
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Output                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a tool pane at the bottom edge that starts hidden.</summary>
	[Dockable(DockArea.BOTTOM, Size = 120, Id = "output", AutoHide = true)]
	private sealed class _Output: Form
	{
		/// <summary>Creates a new instance of this class.</summary>
		public _Output()
		{
			Title = "Output";
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Document                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a document.</summary>
	[Dockable(DockArea.DOCUMENT, Id = "document")]
	private sealed class _Document: Form
	{
		/// <summary>Creates a new instance of this class.</summary>
		public _Document()
		{
			Title = "Document";
		}
	}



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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>A layout that is loaded into another dock panel is saved the same way.</summary>
	[Test]
	public void RoundTripsLayouts()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			_Explorer explorer = new();
			_Output output = new();

			dock.Show(explorer);
			dock.Show(output);
			dock.Show(new _Document());
			Assert.That(dock.IsAutoHidden(output), Is.True);
			Assert.That(dock.IsAutoHidden(explorer), Is.False);

			string saved = dock.SaveLayout().ToString();
			Assert.That(saved, Does.Contain("explorer"));
			Assert.That(saved, Does.Contain("output"));
			Assert.That(saved, Does.Contain("document"));

			using DockPanel other = new();
			_Output loadedOutput = new();
			other.LoadLayout(Ddn.Create(saved), m => m switch
			{
				"explorer" => new _Explorer(),
				"output" => loadedOutput,
				"document" => new _Document(),
				_ => null
			});

			Assert.That(other.IsAutoHidden(loadedOutput), Is.True);
			Assert.That(other.SaveLayout().ToString(), Is.EqualTo(saved));
		});
	}


	/// <summary>The auto-hide state of a pane is part of the layout.</summary>
	[Test]
	public void KeepsAutoHideState()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			_Explorer explorer = new();

			dock.Show(explorer);
			dock.SetAutoHide(explorer, true);
			string saved = dock.SaveLayout().ToString();

			using DockPanel other = new();
			_Explorer loaded = new();
			other.LoadLayout(Ddn.Create(saved), m => ((m == "explorer") ? loaded : null));

			Assert.That(other.IsAutoHidden(loaded), Is.True);

			other.SetAutoHide(loaded, false);
			Assert.That(other.IsAutoHidden(loaded), Is.False);
		});
	}


	/// <summary>Identifiers that the application does not resolve are left out; forms that are not in the layout stay.</summary>
	[Test]
	public void SkipsUnknownForms()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			dock.Show(new _Explorer());
			dock.Show(new _Document());
			string saved = dock.SaveLayout().ToString();

			using DockPanel other = new();
			_Output output = new();
			other.Show(output);
			other.LoadLayout(Ddn.Create(saved), m => ((m == "document") ? new _Document() : null));

			string loaded = other.SaveLayout().ToString();
			Assert.That(loaded, Does.Contain("document"));
			Assert.That(loaded, Does.Not.Contain("explorer"));
			Assert.That(loaded, Does.Contain("output"));
		});
	}


	/// <summary>A disposed dock panel no longer follows theme changes.</summary>
	[Test]
	public void IgnoresThemeChangesAfterDispose()
	{
		TestPlatform.Run(() =>
		{
			Theme theme = new("Test", Theme.DARK);
			DockPanel dock = new();

			dock.Colors.Theme = theme;
			dock.Dispose();

			Assert.DoesNotThrow(() => theme.SetValue(ThemeColor.ACCENT, Colors.Orange));
		});
	}


	/// <summary>Panes that are shown one after the other in a loaded window keep the sizes they ask for.</summary>
	[Test]
	public void KeepsSizesInLoadedWindow()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			using Form window = new() { Content = dock, ClientSize = new Size(800, 600), ShowActivated = false };
			_Output output = new();

			window.Show();
			dock.Show(new _Explorer());
			string saved = dock.SaveLayout().ToString();
			dock.Show(output);
			dock.SetAutoHide(output, false);

			Assert.That(saved, Does.Contain("position = 200;"));
			Assert.That(dock.SaveLayout().ToString(), Does.Contain("position = 200;").And.Contain("position = 120;"));
			window.Content = null;
		});
	}


	/// <summary>NULL arguments are rejected.</summary>
	[Test]
	public void RejectsNull()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();

			Assert.Throws<ArgumentNullException>(() => dock.SaveLayout(null!));
			Assert.Throws<ArgumentNullException>(() => dock.LoadLayout(null!, m => null));
			Assert.Throws<ArgumentNullException>(() => dock.LoadLayout(Ddn.Create(), null!));
		});
	}


	/// <summary>An application can give each form an identifier of its own and leave forms out.</summary>
	[Test]
	public void SavesIdentifiersOfTheApplication()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			using DockPanel other = new();
			List<_Document> documents = Enumerable.Range(0, 4).Select(m => new _Document() { Title = "file" + m }).ToList();
			DdnElement saved = Ddn.Create();
			List<string> ids = new();

			dock.Show(new _Explorer());
			foreach(_Document i in documents) { dock.Show(i); }
			dock.Activate(documents[2]);
			dock.SaveLayout(saved, m => ((m is not _Document) ? null : ((m == documents[1]) ? null : ("doc:" + m.Title))));

			other.LoadLayout(Ddn.Create(saved.ToString()), m =>
			{
				ids.Add(m);
				return new _Document() { Title = m };
			});

			Assert.That(ids, Is.EqualTo(new string[] { "doc:file0", "doc:file2", "doc:file3" }));
			Assert.That(other.Documents.Select(m => m.Title), Is.EqualTo(ids));
			DdnElement again = Ddn.Create();
			other.SaveLayout(again, m => m.Title);
			Assert.That((int) again["root/selected"], Is.EqualTo(1));
		});
	}


	/// <summary>A layout contains the current positions of the splitters, also if nothing else has changed.</summary>
	[Test]
	public void SavesSplitterPositions()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			using Form window = new() { Content = dock, ClientSize = new Size(800, 600), ShowActivated = false };
			Splitter splitter;
			string saved;

			dock.Show(new _Explorer());
			window.Show();
			for(int i = 0; i < 20; i++)
			{
				Application.Instance.RunIteration();
				Thread.Sleep(20);
			}

			splitter = _GetControls(dock).OfType<Splitter>().First();
			splitter.Position = 333;
			for(int i = 0; i < 5; i++)												// WPF reports the new position after the layout
			{
				Application.Instance.RunIteration();
				Thread.Sleep(20);
			}
			saved = dock.SaveLayout().ToString();
			window.Content = null;

			Assert.That(saved, Does.Contain("position = 333;"));
		});
	}


	/// <summary>A floating window is moved onto a screen if its saved position is not visible.</summary>
	[Test]
	public void MovesFloatingWindowsOntoScreen()
	{
		TestPlatform.Run(() =>
		{
			using DockPanel dock = new();
			_Explorer explorer = new();
			DdnElement layout = Ddn.Create("root { type = group; area = 0; selected = -1; items { length = 0; } } floating { length = 1; [0] { x = 20000; y = 20000; width = 300; height = 200; " +
										   "group { type = group; area = 5; selected = 0; items { length = 1; [0] = explorer; } } } }");

			dock.LoadLayout(layout, m => explorer);
			Assert.That((int) dock.SaveLayout()["floating/[0]/x"], Is.LessThan(20000));
			Assert.That((int) dock.SaveLayout()["floating/[0]/width"], Is.EqualTo(300));
			dock.Close(explorer);
		});
	}
}
