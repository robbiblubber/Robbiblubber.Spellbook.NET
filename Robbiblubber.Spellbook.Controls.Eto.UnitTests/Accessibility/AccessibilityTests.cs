namespace Robbiblubber.Spellbook.Controls.UnitTests.Accessibility;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the <see cref="Controls.Accessibility"/> class.</summary>
[TestFixture][NonParallelizable]
public class AccessibilityTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Names and descriptions are kept per control and can be removed.</summary>
	[Test]
	public void KeepsNamesAndDescriptions()
	{
		TestPlatform.Run(() =>
		{
			Button button = new() { Text = "..." };
			int count = 0;
			EventHandler handler = (sender, e) => { if(sender == button) { count++; } };

			Controls.Accessibility.Changed += handler;
			try
			{
				Assert.That(Controls.Accessibility.GetName(button), Is.Null);

				Controls.Accessibility.SetName(button, "Browse");
				Controls.Accessibility.SetDescription(button, "Selects a file.");
				Assert.That(Controls.Accessibility.GetName(button), Is.EqualTo("Browse"));
				Assert.That(Controls.Accessibility.GetDescription(button), Is.EqualTo("Selects a file."));
				Assert.That(count, Is.EqualTo(2));

				Controls.Accessibility.SetName(button, null);
				Assert.That(Controls.Accessibility.GetName(button), Is.Null);
				Assert.That(Controls.Accessibility.GetDescription(button), Is.EqualTo("Selects a file."));
			}
			finally { Controls.Accessibility.Changed -= handler; }
		});
	}


	/// <summary>A control can be named by a label.</summary>
	[Test]
	public void KeepsLabels()
	{
		TestPlatform.Run(() =>
		{
			Label label = new() { Text = "&Country:" };
			TextBox text = new();

			Assert.That(Controls.Accessibility.GetLabeledBy(text), Is.Null);

			Controls.Accessibility.SetLabeledBy(text, label);
			Assert.That(Controls.Accessibility.GetLabeledBy(text), Is.SameAs(label));

			Controls.Accessibility.SetLabeledBy(text, null);
			Assert.That(Controls.Accessibility.GetLabeledBy(text), Is.Null);
		});
	}
}
