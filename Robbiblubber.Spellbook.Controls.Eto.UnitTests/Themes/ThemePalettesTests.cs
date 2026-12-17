namespace Robbiblubber.Spellbook.Controls.UnitTests.Themes;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class tests the palettes of the built-in themes.</summary>
[TestFixture]
public class ThemePalettesTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The system theme has opaque background colors on every platform.</summary>
	/// <remarks>Eto reports a transparent control color on GTK; the system theme must not take it over.</remarks>
	[Test]
	public void SystemBackgroundsAreOpaque()
	{
		TestPlatform.Run(() =>
		{
			foreach(ThemeColor i in new ThemeColor[] { ThemeColor.BACK, ThemeColor.BUTTON_BACK, ThemeColor.READ_ONLY_BACK, ThemeColor.HEADER_BACK, ThemeColor.MENU_BAR_BACK, ThemeColor.STATUS_BACK })
			{
				Assert.That(Theme.SYSTEM[i].A, Is.EqualTo(1f), i.ToString());
			}
		});
	}


	/// <summary>Colors that are mixed from text and background differ from the text color.</summary>
	[Test]
	public void SystemMixedColorsDifferFromText()
	{
		TestPlatform.Run(() =>
		{
			Assert.That(Theme.SYSTEM[ThemeColor.BUTTON_BACK_HOT].ToArgb(), Is.Not.EqualTo(Theme.SYSTEM[ThemeColor.TEXT].ToArgb()));
			Assert.That(Theme.SYSTEM[ThemeColor.FIELD_BORDER].ToArgb(), Is.Not.EqualTo(Theme.SYSTEM[ThemeColor.TEXT].ToArgb()));
		});
	}


	/// <summary>The fixed palettes do not depend on the platform.</summary>
	[Test]
	public void FixedPalettesAreOpaque()
	{
		TestPlatform.Run(() =>
		{
			foreach(Theme i in new Theme[] { Theme.LIGHT, Theme.DARK })
			{
				Assert.That(i[ThemeColor.BACK].A, Is.EqualTo(1f), i.ToString());
				Assert.That(i[ThemeColor.FIELD_BACK].A, Is.EqualTo(1f), i.ToString());
			}
		});
	}
}
