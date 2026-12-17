namespace Robbiblubber.Spellbook.Controls.UnitTests.ThemedControls;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the texts of the controls and their localization through <see cref="ControlTexts"/>.</summary>
[TestFixture][NonParallelizable]
public class ControlTextsTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Cleans up after a test.</summary>
	[TearDown]
	public void TearDown()
	{
		ControlTexts.LookUp = null;
		ThemedMessageBoxTexts.Yes = null;
		ThemedMessageBoxTexts.Cancel = null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Without a localization, the English default texts are used.</summary>
	[Test]
	public void UsesDefaultTexts()
	{
		Assert.That(ThemedMessageBoxTexts.Ok, Is.EqualTo("OK"));
		Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("&Yes"));
		Assert.That(ThemedMessageBoxTexts._Get(DialogResult.No), Is.EqualTo("&No"));
		Assert.That(ThemedMessageBoxTexts._Get(DialogResult.Abort), Is.EqualTo("OK"));
	}


	/// <summary>The localization gets the symbol and the default text.</summary>
	[Test]
	public void LooksUpSymbols()
	{
		List<string> symbols = new();

		ControlTexts.LookUp = (symbol, defaultText) => { symbols.Add(symbol); return ((symbol == "spellbook:msgbox.yes") ? "&Ja" : defaultText); };

		Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("&Ja"));
		Assert.That(ThemedMessageBoxTexts.Cancel, Is.EqualTo("Cancel"));
		Assert.That(symbols, Is.EqualTo(new string[] { "spellbook:msgbox.yes", "spellbook:msgbox.cancel" }));
	}


	/// <summary>Explicitly set texts win over the localization; NULL uses the localization again.</summary>
	[Test]
	public void PrefersExplicitTexts()
	{
		ControlTexts.LookUp = (symbol, defaultText) => "localized";

		ThemedMessageBoxTexts.Yes = "&Sure";
		Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("&Sure"));

		ThemedMessageBoxTexts.Yes = null;
		Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("localized"));
	}


	/// <summary>Failing or empty localizations fall back to the default text.</summary>
	[Test]
	public void FallsBackToDefaultTexts()
	{
		ControlTexts.LookUp = (symbol, defaultText) => throw new InvalidOperationException();
		Assert.That(ThemedMessageBoxTexts.Cancel, Is.EqualTo("Cancel"));

		ControlTexts.LookUp = (symbol, defaultText) => string.Empty;
		Assert.That(ThemedMessageBoxTexts.Cancel, Is.EqualTo("Cancel"));
	}
}
