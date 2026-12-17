namespace Robbiblubber.Spellbook.Controls.UnitTests.Accessibility;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the <see cref="TextDirection"/> class.</summary>
[TestFixture][NonParallelizable]
public class TextDirectionTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Cleans up after a test.</summary>
	[TearDown]
	public void TearDown()
	{
		TestPlatform.Run(() => { TextDirection.Default = TextFlow.LEFT_TO_RIGHT; });
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The default direction is left to right; INHERIT is the same as left to right.</summary>
	[Test]
	public void SetsDefaultDirection()
	{
		TestPlatform.Run(() =>
		{
			int count = 0;
			EventHandler handler = (sender, e) => { if(sender is null) { count++; } };

			TextDirection.Changed += handler;
			try
			{
				Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.LEFT_TO_RIGHT));

				TextDirection.Default = TextFlow.RIGHT_TO_LEFT;
				TextDirection.Default = TextFlow.RIGHT_TO_LEFT;
				Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.RIGHT_TO_LEFT));
				Assert.That(count, Is.EqualTo(1));

				TextDirection.Default = TextFlow.INHERIT;
				Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.LEFT_TO_RIGHT));
				Assert.That(count, Is.EqualTo(2));
			}
			finally { TextDirection.Changed -= handler; }
		});
	}


	/// <summary>Controls inherit the direction of their parent, the closest direction set wins.</summary>
	[Test]
	public void InheritsDirection()
	{
		TestPlatform.Run(() =>
		{
			Label label = new() { Text = "Label" };
			Panel inner = new() { Content = label };
			Panel outer = new() { Content = inner };

			Assert.That(TextDirection.Get(label), Is.EqualTo(TextFlow.INHERIT));
			Assert.That(TextDirection.GetEffective(label), Is.EqualTo(TextFlow.LEFT_TO_RIGHT));

			TextDirection.Set(outer, TextFlow.RIGHT_TO_LEFT);
			Assert.That(TextDirection.Get(outer), Is.EqualTo(TextFlow.RIGHT_TO_LEFT));
			Assert.That(TextDirection.Get(label), Is.EqualTo(TextFlow.INHERIT));
			Assert.That(TextDirection.IsRightToLeft(label), Is.True);

			TextDirection.Set(inner, TextFlow.LEFT_TO_RIGHT);
			Assert.That(TextDirection.IsRightToLeft(label), Is.False);
			Assert.That(TextDirection.IsRightToLeft(outer), Is.True);

			TextDirection.Set(inner, TextFlow.INHERIT);
			Assert.That(TextDirection.IsRightToLeft(label), Is.True);

			TextDirection.Set(outer, TextFlow.INHERIT);
			TextDirection.Default = TextFlow.RIGHT_TO_LEFT;
			Assert.That(TextDirection.IsRightToLeft(label), Is.True);
		});
	}


	/// <summary>Rectangles are mirrored only in right-to-left controls.</summary>
	[Test]
	public void MirrorsRectangles()
	{
		TestPlatform.Run(() =>
		{
			Panel panel = new();

			Assert.That(TextDirection.Mirror(panel, 10, 20, 100), Is.EqualTo(10));

			TextDirection.Set(panel, TextFlow.RIGHT_TO_LEFT);
			Assert.That(TextDirection.Mirror(panel, 10, 20, 100), Is.EqualTo(70));
			Assert.That(TextDirection.Mirror(panel, 0, 100, 100), Is.EqualTo(0));
		});
	}


	/// <summary>NULL controls are rejected.</summary>
	[Test]
	public void RejectsNull()
	{
		Assert.Throws<ArgumentNullException>(() => TextDirection.Set(null!, TextFlow.RIGHT_TO_LEFT));
		Assert.Throws<ArgumentNullException>(() => TextDirection.Get(null!));
		Assert.Throws<ArgumentNullException>(() => TextDirection.GetEffective(null!));
	}
}
