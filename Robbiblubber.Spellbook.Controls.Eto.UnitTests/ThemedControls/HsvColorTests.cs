namespace Robbiblubber.Spellbook.Controls.UnitTests.ThemedControls;

using Eto.Drawing;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the color model of the <see cref="ThemedColorDialog"/>.</summary>
[TestFixture]
public class HsvColorTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Primary colors have the expected hue, saturation and value.</summary>
	[Test]
	public void ConvertsPrimaryColors()
	{
		_HsvColor red = _HsvColor.FromColor(Color.FromArgb(255, 0, 0));
		_HsvColor green = _HsvColor.FromColor(Color.FromArgb(0, 255, 0));
		_HsvColor blue = _HsvColor.FromColor(Color.FromArgb(0, 0, 255, 128));

		Assert.That(red.Hue, Is.EqualTo(0d).Within(0.01d));
		Assert.That(green.Hue, Is.EqualTo(120d).Within(0.01d));
		Assert.That(blue.Hue, Is.EqualTo(240d).Within(0.01d));
		Assert.That(red.Saturation, Is.EqualTo(1d).Within(0.001d));
		Assert.That(red.Value, Is.EqualTo(1d).Within(0.001d));
		Assert.That(blue.Alpha, Is.EqualTo(128));
	}


	/// <summary>Colors survive the conversion and back.</summary>
	[Test]
	public void RoundTrips()
	{
		foreach(Color i in new Color[] { Colors.Teal, Colors.Orange, Colors.Gray, Color.FromArgb(0x12, 0x34, 0x56, 0x78) })
		{
			Assert.That(_HsvColor.FromColor(i).ToColor().ToArgb(), Is.EqualTo(i.ToArgb()), i.ToString());
		}
	}


	/// <summary>Grays keep the hue and black keeps the saturation of the reference color.</summary>
	[Test]
	public void KeepsHueAndSaturationOfReference()
	{
		_HsvColor reference = new(200d, 0.7d, 0.5d);

		Assert.That(_HsvColor.FromColor(Colors.Gray, reference).Hue, Is.EqualTo(200d));
		Assert.That(_HsvColor.FromColor(Colors.Black, reference).Saturation, Is.EqualTo(0.7d));
	}


	/// <summary>Values out of range are clamped.</summary>
	[Test]
	public void ClampsValues()
	{
		_HsvColor color = new(400d, 2d, -1d, 300);

		Assert.That(color.Hue, Is.EqualTo(360d));
		Assert.That(color.Saturation, Is.EqualTo(1d));
		Assert.That(color.Value, Is.Zero);
		Assert.That(color.Alpha, Is.EqualTo(255));
	}
}
