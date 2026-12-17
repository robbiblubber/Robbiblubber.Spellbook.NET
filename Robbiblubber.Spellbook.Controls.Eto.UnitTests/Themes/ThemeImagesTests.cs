namespace Robbiblubber.Spellbook.Controls.UnitTests.Themes;

using Eto.Drawing;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class tests the <see cref="ThemeImages"/> class.</summary>
[TestFixture][NonParallelizable]
public class ThemeImagesTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a bitmap filled with a color.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the bitmap.</returns>
	private static Bitmap _CreateBitmap(Color color)
	{
		Bitmap rval = new(8, 8, PixelFormat.Format32bppRgba);

		using(BitmapData data = rval.Lock())
		{
			for(int y = 0; y < 8; y++)
			{
				for(int x = 0; x < 8; x++) { data.SetPixel(x, y, ((x == 0) ? Colors.Transparent : color)); }
			}
		}

		return rval;
	}


	/// <summary>Gets the color of the center pixel of an image.</summary>
	/// <param name="image">Image.</param>
	/// <returns>Returns the color.</returns>
	private static Color _GetCenter(Image image)
	{
		return ((Bitmap) image).GetPixel(4, 4);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Cleans up after a test.</summary>
	[TearDown]
	public void TearDown()
	{
		ThemeImages.AutoLighten = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Light themes show the original image.</summary>
	[Test]
	public void KeepsImagesInLightThemes()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Colors.Black);
			Assert.That(ThemeImages.Resolve(image, Theme.LIGHT), Is.SameAs(image));
		});
	}


	/// <summary>Dark themes show the registered dark variant.</summary>
	[Test]
	public void UsesDarkVariants()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Colors.Black);
			using Bitmap dark = _CreateBitmap(Colors.White);

			ThemeImages.SetDarkVariant(image, dark);
			Assert.That(ThemeImages.GetDarkVariant(image), Is.SameAs(dark));
			Assert.That(ThemeImages.Resolve(image, Theme.DARK), Is.SameAs(dark));
			Assert.That(ThemeImages.GetOriginal(dark), Is.SameAs(image));
			Assert.That(ThemeImages.Resolve(dark, Theme.LIGHT), Is.SameAs(image));

			ThemeImages.SetDarkVariant(image, null);
			Assert.That(ThemeImages.GetDarkVariant(image), Is.Null);
		});
	}


	/// <summary>Single-colored dark images are inverted in dark themes, unless automatic lightening is off.</summary>
	[Test]
	public void LightensDarkImages()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Color.FromArgb(0x20, 0x20, 0x20));

			Image light = ThemeImages.Resolve(image, Theme.DARK);
			Assert.That(light, Is.Not.SameAs(image));
			Assert.That(_GetCenter(light).ToHSL().L, Is.GreaterThan(0.8f));
			Assert.That(((Bitmap) light).GetPixel(0, 4).A, Is.Zero);
			Assert.That(ThemeImages.Resolve(image, Theme.DARK), Is.SameAs(light));

			ThemeImages.AutoLighten = false;
			using Bitmap other = _CreateBitmap(Color.FromArgb(0x20, 0x20, 0x20));
			Assert.That(ThemeImages.Resolve(other, Theme.DARK), Is.SameAs(other));
		});
	}


	/// <summary>Colored images without dark outlines are kept in dark themes.</summary>
	[Test]
	public void KeepsColoredImages()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Colors.Orange);
			Assert.That(ThemeImages.Resolve(image, Theme.DARK), Is.SameAs(image));
		});
	}


	/// <summary>The ResolveImage event can replace the result.</summary>
	[Test]
	public void RaisesResolveImage()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Colors.Black);
			using Bitmap replacement = _CreateBitmap(Colors.Red);
			EventHandler<ThemeImageEventArgs> handler = (sender, e) =>
			{
				Assert.That(e.Original, Is.SameAs(image));
				Assert.That(e.Theme, Is.SameAs(Theme.LIGHT));
				Assert.That(e.Source, Is.EqualTo("source"));
				e.Image = replacement;
			};

			ThemeManager.ResolveImage += handler;
			try
			{
				Assert.That(ThemeImages.Resolve(image, Theme.LIGHT, "source"), Is.SameAs(replacement));
				Assert.That(ThemeImages.GetOriginal(replacement), Is.SameAs(image));
			}
			finally { ThemeManager.ResolveImage -= handler; }
		});
	}


	/// <summary>Composed images keep their size.</summary>
	[Test]
	public void ComposesImages()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap image = _CreateBitmap(Colors.Black);
			using Bitmap overlay = _CreateBitmap(Colors.Red);

			Image composed = ThemeImages.Compose(image, overlay);
			Assert.That(composed.Size, Is.EqualTo(image.Size));
			Assert.That(ThemeImages.Resolve(composed, Theme.LIGHT), Is.Not.Null);
			Assert.Throws<ArgumentNullException>(() => ThemeImages.Compose(image, null!));
		});
	}
}
