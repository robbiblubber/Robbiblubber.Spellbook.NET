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
}
