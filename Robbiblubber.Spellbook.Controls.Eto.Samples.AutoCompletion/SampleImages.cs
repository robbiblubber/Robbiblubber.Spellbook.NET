namespace Robbiblubber.Spellbook.Controls.Samples.AutoCompletion;

using Eto.Drawing;



/// <summary>This class creates the item images of the sample.</summary>
public static class SampleImages
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a round badge with a letter.</summary>
	/// <param name="color">Badge color.</param>
	/// <param name="letter">Letter.</param>
	/// <returns>Returns the image.</returns>
	public static Bitmap CreateBadge(Color color, string letter)
	{
		Bitmap rval = new(16, 16, PixelFormat.Format32bppRgba);

		using(Graphics g = new(rval))
		using(Font font = new(FontFamilies.Sans, 7f, FontStyle.Bold))
		{
			g.AntiAlias = true;
			g.Clear(Colors.Transparent);
			g.FillEllipse(color, 1f, 1f, 14f, 14f);

			SizeF size = g.MeasureString(font, letter);
			g.DrawText(font, Colors.White, (16f - size.Width) / 2f, (16f - size.Height) / 2f, letter);
		}

		return rval;
	}


	/// <summary>Adds the item images of the sample.</summary>
	/// <param name="images">Images by key.</param>
	public static void Fill(IDictionary<string, Image> images)
	{
		images["keyword"] = CreateBadge(Colors.RoyalBlue, "K");
		images["function"] = CreateBadge(Colors.MediumPurple, "f");
		images["table"] = CreateBadge(Colors.DarkOrange, "T");
		images["column"] = CreateBadge(Colors.SeaGreen, "c");
		images["schema"] = CreateBadge(Colors.SlateGray, "S");
		images["class"] = CreateBadge(Colors.SteelBlue, "C");
		images["interface"] = CreateBadge(Colors.Teal, "I");
		images["struct"] = CreateBadge(Colors.IndianRed, "V");
		images["enum"] = CreateBadge(Colors.Goldenrod, "E");
		images["word"] = CreateBadge(Colors.Gray, "W");
	}
}
