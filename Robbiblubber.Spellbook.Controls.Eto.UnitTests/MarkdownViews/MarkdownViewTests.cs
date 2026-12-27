namespace Robbiblubber.Spellbook.Controls.UnitTests.MarkdownViews;

using Eto.Drawing;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;

using System.IO;



/// <summary>This class tests the Markdown view.</summary>
[TestFixture][NonParallelizable]
public class MarkdownViewTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Markdown text with all kinds of blocks.</summary>
	private const string _TEXT = "# Head *line*\n\nSome **bold text** and `code`, a [link](https://example.org) &amp; more\nin two lines.\\\nThird line.\n\n- one\n- two\n  - nested\n\n1. first\n\n   ```sql\n   SELECT 1\n     FROM t\n   ```\n\n2. second\n\n> quote\n> > inner\n\n> [!TIP]\n> tip\n\n"
								 + "| a | b |\n|---|--:|\n| 1 | **2** |\n| 3 | |\n\n---\n\n- [x] done\n\n<div>html</div>\n\n<!-- hidden -->\n\nEnd";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs a test with a view.</summary>
	/// <param name="markdown">Markdown text.</param>
	/// <param name="test">Test.</param>
	private static void _Run(string markdown, Action<_TestMarkdownView> test)
	{
		TestPlatform.Run(() =>
		{
			using _TestMarkdownView view = new() { Markdown = markdown };
			test(view);
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The text contains everything that is shown, without formatting.</summary>
	[Test]
	public void ShowsText()
	{
		_Run(_TEXT, m =>
		{
			Assert.That(m.Text, Is.EqualTo("Head line\n\nSome bold text and code, a link & more in two lines.\nThird line.\n\none\ntwo\nnested\n\nfirst\n\nSELECT 1\n  FROM t\n\nsecond\n\nquote\n\ninner\n\nTip\ntip\n\na\tb\n1\t2\n3\t\n\ndone\n\n<div>html</div>\n\nEnd"));
		});
	}


	/// <summary>The selection can be copied as text with list markers.</summary>
	[Test]
	public void CopiesText()
	{
		_Run(_TEXT, m =>
		{
			m._Select("line.", "nested");
			Assert.That(m.SelectedText, Is.EqualTo("line.\n\n\u2022 one\n\u2022 two\n  \u25E6 nested"));
			m._Select("wo", "wo");
			Assert.That(m.SelectedText, Is.EqualTo("wo"));
		});
	}


	/// <summary>The whole document is copied as the original Markdown.</summary>
	[Test]
	public void CopiesWholeMarkdown()
	{
		_Run(_TEXT, m =>
		{
			m.SelectAll();
			Assert.That(m.SelectedMarkdown, Is.EqualTo(_TEXT));
		});
	}


	/// <summary>Partially selected formatting is copied as a whole, plain text exactly as it is selected.</summary>
	/// <param name="from">First selected text.</param>
	/// <param name="to">Last selected text.</param>
	/// <param name="expected">Expected Markdown.</param>
	[TestCase("ome", "bo", "ome **bold text**")]
	[TestCase("text", "nd", "**bold text** and")]
	[TestCase("ink", "mor", "[link](https://example.org) &amp; mor")]
	[TestCase("k & more", "k & more", "[link](https://example.org) &amp; more")]
	[TestCase("Third line.", "one", "Third line.\n\n- one")]
	[TestCase("LECT", "FRO", "LECT 1\n  FRO")]
	[TestCase("first", "FRO", "1. first\n\n   ```sql\n   SELECT 1\n     FROM t\n   ```")]
	[TestCase("2\n3", "3", "| a | b |\n|---|--:|\n| 1 | **2** |\n| 3 | |")]
	[TestCase("tip", "a", "> [!TIP]\n> tip\n\n| a | b |\n|---|--:|\n| 1 | **2** |\n| 3 | |")]
	[TestCase("quote", "quote", "> quote")]
	public void CopiesMarkdown(string from, string to, string expected)
	{
		_Run(_TEXT, m =>
		{
			m._Select(from, to);
			Assert.That(m.SelectedMarkdown, Is.EqualTo(expected));
		});
	}


	/// <summary>A selection over several sections contains the titles.</summary>
	[Test]
	public void CopiesSections()
	{
		_Run(string.Empty, m =>
		{
			m.Clear();
			m.AddSection("Question?", "You", true);
			m.AddSection("An *answer*.", "Joey");
			m.SelectAll();
			Assert.That(m.Text, Is.EqualTo("You\nQuestion?\n\nJoey\nAn answer."));
			Assert.That(m.SelectedMarkdown, Is.EqualTo("**You:**\n\nQuestion?\n\n---\n\n**Joey:**\n\nAn *answer*."));
		});
	}


	/// <summary>A text that is appended in small parts gives the same document as the whole text.</summary>
	/// <param name="length">Length of the parts.</param>
	[TestCase(1)]
	[TestCase(3)]
	[TestCase(20)]
	public void AppendsText(int length)
	{
		string text = (_TEXT + "\n\n[late]\n\n[late]: https://example.org\n\nSetext\n===\n\n* a\n\n  b\n* c").Replace("\n", "\r\n");

		_Run(text, m =>
		{
			using _TestMarkdownView view = new();

			for(int i = 0; i < text.Length; i += length)
			{
				view.Append(text.Substring(i, Math.Min(length, text.Length - i)));
				if((i % 50) == 0) { view._Paint(new Size(300, 200)); }
			}
			Assert.That(view.Markdown, Is.EqualTo(m.Markdown));
			Assert.That(view.Text, Is.EqualTo(m.Text));

			view.SelectAll();
			m.SelectAll();
			Assert.That(view.SelectedMarkdown, Is.EqualTo(m.SelectedMarkdown));
			Assert.That(view.SelectedText, Is.EqualTo(m.SelectedText));
		});
	}


	/// <summary>Unusual documents are shown without errors in any size.</summary>
	/// <param name="markdown">Markdown text.</param>
	[TestCase("")]
	[TestCase("\n\n")]
	[TestCase("---")]
	[TestCase("---\n\n---")]
	[TestCase("- \n-\n  - x\n- # head\n- ---\n- > q\n- - - deep")]
	[TestCase("```\n```")]
	[TestCase("```sql\nopen")]
	[TestCase("#\n\n![image](a.png)\n\n[](x)")]
	[TestCase("| |\n|-|\n| |")]
	[TestCase("> [!UNKNOWN]\n> text")]
	[TestCase("\u0001\u2028x\uD83D")]
	public void ShowsUnusualText(string markdown)
	{
		_Run(markdown, m =>
		{
			foreach(Size i in new Size[] { new(400, 300), new(30, 20), new(1, 1) })
			{
				m.Size = i;
				m._Paint(i);
				m.SelectAll();
				m._Paint(i);
				Assert.That(m.SelectedMarkdown, Is.Not.Null);
				Assert.That(m.SelectedText, Is.Not.Null);
			}
		});
	}


	/// <summary>Images are loaded once by the loader or from the text; their alternative text and Markdown are copied.</summary>
	[Test]
	public void ShowsImages()
	{
		TestPlatform.Run(() =>
		{
			using Bitmap bitmap = new(500, 40, PixelFormat.Format32bppRgba);
			string data = "data:image/png;base64," + Convert.ToBase64String(bitmap.ToByteArray(ImageFormat.Png));
			string text = $"Before ![one](a.png) [![two](b.png)](x)\n![]({data}) after";
			List<string> urls = new();
			using _TestMarkdownView view = new()
			{
				Size = new Size(300, 200),
				ImageLoader = m => { urls.Add(m); return Task.FromResult<Image?>((m == "a.png") ? bitmap : null); },
				Markdown = text
			};

			view._Paint(view.Size);
			view.Append(" more");
			view.Zoom = 2f;
			view._Paint(view.Size);
			Assert.That(urls, Is.EqualTo(new string[] { "a.png", "b.png", data }));
			Assert.That(view.Text, Is.EqualTo("Before \none\ntwo\n\uFFFC\nafter more"));

			view.SelectAll();
			Assert.That(view.SelectedMarkdown, Is.EqualTo(text + " more"));
			view._Select("one", "tw");
			Assert.That(view.SelectedMarkdown, Is.EqualTo("![one](a.png) [![two](b.png)](x)"));
			Assert.That(bitmap.IsDisposed, Is.False);
		});
	}


	/// <summary>An image alone in a paragraph or table cell does not leave empty lines.</summary>
	[Test]
	public void ShowsSingleImage()
	{
		_Run("![one](a.png)\n\n| ![two](b.png) | x |\n|---|---|\n\n- [x] ![three](c.png)", m =>
		{
			Assert.That(m.Text, Is.EqualTo("one\n\ntwo\tx\n\nthree"));
		});
	}


	/// <summary>Only files that belong to the document are read.</summary>
	/// <param name="url">Address.</param>
	/// <param name="expected">Determines if the address is allowed.</param>
	[TestCase("a.png", true)]
	[TestCase("sub/a%20b.png?x=1", true)]
	[TestCase("../a.png", true)]
	[TestCase("/etc/a.png", false)]
	[TestCase("C:/a.png", false)]
	[TestCase("file:///a.png", false)]
	[TestCase("https://example.org/a.png", false)]
	[TestCase("//server/share/a.png", false)]
	[TestCase("\\\\server\\share\\a.png", false)]
	[TestCase("%5C%5Cserver/share/a.png", false)]
	public void RestrictsFiles(string url, bool expected)
	{
		using _MarkdownImages images = new() { _BaseDirectory = Path.GetTempPath() };
		Assert.That(images._GetPath(url), (expected ? Is.Not.Null : Is.Null));
	}


	/// <summary>Headings are found by their link.</summary>
	[Test]
	public void FindsHeadings()
	{
		_Run("# First\n\n## Sizes & prices (new)\n\ntext", m =>
		{
			m.Size = new Size(300, 200);
			Assert.That(m.ScrollToHeading("first"), Is.True);
			Assert.That(m.ScrollToHeading("sizes--prices-new"), Is.True);
			Assert.That(m.ScrollToHeading("other"), Is.False);
		});
	}
}
