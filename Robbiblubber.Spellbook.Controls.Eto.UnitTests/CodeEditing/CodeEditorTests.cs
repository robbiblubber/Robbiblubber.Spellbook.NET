namespace Robbiblubber.Spellbook.Controls.UnitTests.CodeEditing;

using Eto.Drawing;
using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the code editor.</summary>
[TestFixture][NonParallelizable]
public class CodeEditorTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs a test with an editor.</summary>
	/// <param name="text">Text.</param>
	/// <param name="test">Test.</param>
	private static void _Run(string text, Action<_TestEditor> test)
	{
		TestPlatform.Run(() =>
		{
			using _TestEditor editor = new() { Text = text };
			test(editor);
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Typed text replaces the selection; undo restores text and selection.</summary>
	[Test]
	public void TypesOverSelection()
	{
		_Run("one two", m =>
		{
			m.Select(4, 3);
			m._Type("2");
			Assert.That(m.Text, Is.EqualTo("one 2"));

			m.Execute(EditCommand.UNDO);
			Assert.That(m.Text, Is.EqualTo("one two"));
			Assert.That(m.SelectedText, Is.EqualTo("two"));
		});
	}


	/// <summary>The enter key keeps the indentation.</summary>
	[Test]
	public void KeepsIndentation()
	{
		_Run("\t  a", m =>
		{
			m.CaretPosition = 4;
			m._Press(Keys.Enter);
			m._Type("b");
			Assert.That(m.Text, Is.EqualTo("\t  a\n\t  b"));

			m.CaretPosition = 1;
			m._Press(Keys.Enter);
			Assert.That(m.Text, Is.EqualTo("\t\n\t  a\n\t  b"));
		});
	}


	/// <summary>Tab and shift+tab change the indentation of the selected lines in one undo step.</summary>
	[Test]
	public void IndentsLines()
	{
		_Run("a\nb\n\nc", m =>
		{
			m.Select(0, 4);
			m._Press(Keys.Tab);
			Assert.That(m.Text, Is.EqualTo("\ta\n\tb\n\nc"));
			Assert.That(m.SelectedText, Is.EqualTo("\ta\n\tb\n"));

			m._Press(Keys.Shift | Keys.Tab);
			Assert.That(m.Text, Is.EqualTo("a\nb\n\nc"));

			m.Execute(EditCommand.UNDO);
			m.Execute(EditCommand.UNDO);
			Assert.That(m.Text, Is.EqualTo("a\nb\n\nc"));
			Assert.That(m.CanUndo, Is.False);
			Assert.That(m.SelectionLength, Is.EqualTo(4));
		});
	}


	/// <summary>With spaces for tabs, a tab fills up to the next tab stop.</summary>
	[Test]
	public void InsertsSpaces()
	{
		_Run("ab", m =>
		{
			m.InsertSpaces = true;
			m.CaretPosition = 1;
			m._Press(Keys.Tab);
			Assert.That(m.Text, Is.EqualTo("a   b"));
		});
	}


	/// <summary>The cursor treats characters that consist of several code units as one.</summary>
	[Test]
	public void MovesByCharacters()
	{
		_Run("a\U0001F469\u200D\U0001F4BBe\u0301b", m =>
		{
			m._Press(Keys.Right, Keys.Right);
			Assert.That(m.CaretPosition, Is.EqualTo(6));
			m._Press(Keys.Right);
			Assert.That(m.CaretPosition, Is.EqualTo(8));
			m._Press(Keys.Backspace, Keys.Backspace);
			Assert.That(m.Text, Is.EqualTo("ab"));
		});
	}


	/// <summary>The home key toggles between the first character and the start of the line.</summary>
	[Test]
	public void MovesToIndentation()
	{
		_Run("  text", m =>
		{
			m.CaretPosition = 5;
			m._Press(Keys.Home);
			Assert.That(m.CaretPosition, Is.EqualTo(2));
			m._Press(Keys.Home);
			Assert.That(m.CaretPosition, Is.EqualTo(0));
			m._Press(Keys.End);
			Assert.That(m.CaretPosition, Is.EqualTo(6));
		});
	}


	/// <summary>The cursor keeps its horizontal position when it passes a short line.</summary>
	[Test]
	public void KeepsColumn()
	{
		_Run("abcdef\nx\nabcdef", m =>
		{
			m.CaretPosition = 5;
			m._Press(Keys.Down);
			Assert.That(m.CaretPosition, Is.EqualTo(8));
			m._Press(Keys.Down);
			Assert.That(m.CaretPosition, Is.EqualTo(14));
			m._Press(Keys.Shift | Keys.Up);
			Assert.That(m.SelectedText, Is.EqualTo("\nabcde"));
		});
	}


	/// <summary>Words are skipped with control and the arrow keys.</summary>
	[Test]
	[Platform(Exclude = "MacOsX")]
	public void MovesByWords()
	{
		_Run("select a.name", m =>
		{
			m._Press(Keys.Control | Keys.Right);
			Assert.That(m.CaretPosition, Is.EqualTo(7));
			m._Press(Keys.Control | Keys.Right, Keys.Control | Keys.Right, Keys.Control | Keys.Right);
			Assert.That(m.CaretPosition, Is.EqualTo(13));
			m._Press(Keys.Control | Keys.Backspace);
			Assert.That(m.Text, Is.EqualTo("select a."));
		});
	}


	/// <summary>A read-only editor does not change its text, but the text can be selected.</summary>
	[Test]
	public void ProtectsReadOnlyText()
	{
		_Run("text", m =>
		{
			m.ReadOnly = true;
			m._Type("x");
			m._Press(Keys.Delete, Keys.Enter, Keys.Tab);
			m.Execute(EditCommand.SELECT_ALL);
			m.Execute(EditCommand.CUT);
			Assert.That(m.Text, Is.EqualTo("text"));
			Assert.That(m.SelectedText, Is.EqualTo("text"));
			Assert.That(m.CanExecute(EditCommand.PASTE), Is.False);
		});
	}


	/// <summary>Composed text is not part of the text until it is committed.</summary>
	[Test]
	public void ComposesText()
	{
		_Run("ab", m =>
		{
			m.Size = new Size(300, 100);
			m.CaretPosition = 1;
			m._Compose("に", true);
			m._Compose("にほ", true);
			m._Paint(new Size(300, 100));
			Assert.That(m.Text, Is.EqualTo("ab"));

			m._Compose(string.Empty, false);
			m._Type("日本");
			Assert.That(m.Text, Is.EqualTo("a日本b"));
			Assert.That(m.CaretPosition, Is.EqualTo(3));
		});
	}


	/// <summary>After a change, the editor only tokenizes lines whose colors can be different.</summary>
	[Test]
	public void TokenizesChangedLines()
	{
		_Run(string.Join('\n', Enumerable.Repeat("text", 1000)), m =>
		{
			_TestTokenizer tokenizer = new();

			m.Tokenizer = tokenizer;
			m.CaretPosition = m.TextLength;
			m._Press(Keys.End);
			int all = tokenizer._Count;
			Assert.That(all, Is.InRange(1000, 1200));

			tokenizer._Count = 0;
			m.CaretPosition = 0;
			m._Type("x");
			m.CaretPosition = m.TextLength;
			m._Press(Keys.End);
			Assert.That(tokenizer._Count, Is.LessThan(100));

			tokenizer._Count = 0;
			m.CaretPosition = 0;
			m._Type("{");
			m.CaretPosition = m.TextLength;
			m._Press(Keys.End);
			Assert.That(tokenizer._Count, Is.GreaterThanOrEqualTo(1000));
		});
	}


	/// <summary>The keys change the zoom factor in steps and within its limits, but neither text nor font.</summary>
	[Test]
	public void Zooms()
	{
		_Run("text", m =>
		{
			Keys common = Application.Instance.CommonModifier;
			float size = m.Font.Size;
			int count = 0;

			m.ZoomChanged += (n, o) => count++;
			m._Press(common | Keys.Equal, common | Keys.Shift | Keys.Equal, common | Keys.Add);
			Assert.That(m.Zoom, Is.EqualTo(1.5f));
			m._Press(common | Keys.Minus, common | Keys.Subtract);
			Assert.That(m.Zoom, Is.EqualTo(1.1f));
			m._Press(common | Keys.D0);
			Assert.That(m.Zoom, Is.EqualTo(1f));
			Assert.That(count, Is.EqualTo(6));

			m.Zoom = 100f;
			m.ZoomIn();
			Assert.That(m.Zoom, Is.EqualTo(4f));
			m.Zoom = 1.3f;
			m.ZoomOut();
			Assert.That(m.Zoom, Is.EqualTo(1.25f));

			m.AllowZoom = false;
			m._Press(common | Keys.Equal);
			Assert.That(m.Zoom, Is.EqualTo(1.25f));
			Assert.That(m.Font.Size, Is.EqualTo(size));
			Assert.That(m.Text, Is.EqualTo("text"));
		});
	}


	/// <summary>The rows of a wrapped line cover the whole text, and positions are found again.</summary>
	/// <param name="native">Determines if the text engine of the platform is used, otherwise the implementation with Eto.Forms.</param>
	[Test]
	public void WrapsLines([Values(true, false)] bool native)
	{
		_Run(string.Empty, m =>
		{
			string text = "\tSELECT größe, 'x' FROM some_table_with_a_very_long_name_that_does_not_fit WHERE 東京 = 1";
			_LineFormat format = new(m.Font, Colors.Black, 40f, 150f, 12f);
			using Font large = new(m.Font.Family, m.Font.Size * 1.5f, FontStyle.Bold);
			_TextRun[] runs = new _TextRun[] { new(1, 6, Colors.Blue), new(15, 3, Colors.Red, true, large, true) };
			using _LineLayout layout = (native ? _PlatformServices._Current._CreateLineLayout(m, text, format, runs) : new _EtoLineLayout(text, format, runs));

			Assert.That(layout._RowCount, Is.GreaterThan(3));
			Assert.That(layout._GetRowStart(0), Is.EqualTo(0));

			for(int i = 0; i < layout._RowCount; i++)
			{
				int end = ((i < (layout._RowCount - 1)) ? layout._GetRowStart(i + 1) : text.Length);

				Assert.That(end, Is.GreaterThan(layout._GetRowStart(i)));
				for(int j = layout._GetRowStart(i); j < end; j++)
				{
					Assert.That(layout._GetRowAt(j), Is.EqualTo(i));
					Assert.That(layout._GetIndex(i, layout._GetX(i, j) + 0.5f), Is.EqualTo(j), $"row {i}, index {j}");
				}
			}
		});
	}


	/// <summary>The search selects matches in both directions and continues at the other end of the text.</summary>
	[Test]
	public void FindsText()
	{
		_Run("one Two\ntwo twofold", m =>
		{
			CodeSearch search = new("two");

			Assert.That(m.Find(search), Is.EqualTo(CodeSearchResult.FOUND));
			Assert.That((m.SelectionStart, m.SelectionLength), Is.EqualTo((4, 3)));
			Assert.That(m.Find(search), Is.EqualTo(CodeSearchResult.FOUND));
			Assert.That(m.Find(search), Is.EqualTo(CodeSearchResult.FOUND));
			Assert.That(m.SelectionStart, Is.EqualTo(12));
			Assert.That(m.Find(search), Is.EqualTo(CodeSearchResult.WRAPPED));
			Assert.That(m.SelectionStart, Is.EqualTo(4));
			Assert.That(m.Find(search, true), Is.EqualTo(CodeSearchResult.WRAPPED));
			Assert.That(m.SelectionStart, Is.EqualTo(12));
			Assert.That(m.Find(search, true), Is.EqualTo(CodeSearchResult.FOUND));
			Assert.That(m.SelectionStart, Is.EqualTo(8));

			Assert.That(m.Find(new CodeSearch("TWO", true)), Is.EqualTo(CodeSearchResult.NOT_FOUND));
			Assert.That(m.SelectionStart, Is.EqualTo(8));
			Assert.That(m.Find(new CodeSearch("two", true, true)), Is.EqualTo(CodeSearchResult.WRAPPED));
			Assert.That(m.SelectionStart, Is.EqualTo(8));
			Assert.That(m.Find(new CodeSearch("^t", false, false, true), true), Is.EqualTo(CodeSearchResult.WRAPPED));
			Assert.That(m.SelectionStart, Is.EqualTo(8));
		});
	}


	/// <summary>Only a selected match is replaced; groups are available for regular expressions only.</summary>
	[Test]
	public void ReplacesMatches()
	{
		_Run("a1 b2 c3", m =>
		{
			CodeSearch search = new(@"([a-z])(\d)", isRegularExpression: true);

			Assert.That(m.ReplaceSelection(search, "$2$1"), Is.False);
			m.Find(search);
			Assert.That(m.ReplaceSelection(search, "$2$1"), Is.True);
			Assert.That(m.Text, Is.EqualTo("1a b2 c3"));

			m.Select(0, 5);
			Assert.That(m.ReplaceAll(search, "$2$1", true), Is.EqualTo(1));
			Assert.That(m.Text, Is.EqualTo("1a 2b c3"));
			Assert.That(m.ReplaceAll(new CodeSearch(" "), "$1"), Is.EqualTo(2));
			Assert.That(m.Text, Is.EqualTo("1a$12b$1c3"));

			m.Execute(EditCommand.UNDO);
			Assert.That(m.Text, Is.EqualTo("1a 2b c3"));
			Assert.That(m.ReplaceAll(new CodeSearch("x"), "y"), Is.Zero);
		});
	}


	/// <summary>Empty matches are ignored and invalid regular expressions are rejected.</summary>
	[Test]
	public void IgnoresEmptyMatches()
	{
		_Run("ab", m =>
		{
			Assert.That(m.Find(new CodeSearch("x*", isRegularExpression: true)), Is.EqualTo(CodeSearchResult.NOT_FOUND));
			Assert.Catch<ArgumentException>(() => _ = new CodeSearch("(", isRegularExpression: true));
			Assert.Catch<ArgumentException>(() => _ = new CodeSearch(string.Empty));
		});
	}
}
