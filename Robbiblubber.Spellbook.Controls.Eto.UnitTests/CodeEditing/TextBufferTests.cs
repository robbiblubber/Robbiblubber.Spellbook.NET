namespace Robbiblubber.Spellbook.Controls.UnitTests.CodeEditing;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the text buffer of the code editor.</summary>
[TestFixture][NonParallelizable]
public class TextBufferTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Types a text.</summary>
	/// <param name="buffer">Text buffer.</param>
	/// <param name="position">Position.</param>
	/// <param name="text">Text.</param>
	private static void _Type(_TextBuffer buffer, int position, string text)
	{
		foreach(char i in text)
		{
			buffer._Replace(position, 0, i.ToString(), ((i == ' ') ? _EditKind.SPACE : _EditKind.WORD), (position, position));
			position++;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>All line breaks become <c>\n</c>, and positions count a line break as one character.</summary>
	[Test]
	public void NormalizesLineBreaks()
	{
		_TextBuffer buffer = new();

		buffer._SetText("one\r\ntwo\rthree\n");
		Assert.That(buffer._Text, Is.EqualTo("one\ntwo\nthree\n"));
		Assert.That(buffer._LineCount, Is.EqualTo(4));
		Assert.That(buffer._GetLineStart(2), Is.EqualTo(8));
		Assert.That(buffer._GetLineAt(7), Is.EqualTo(1));
		Assert.That(buffer._GetLineAt(8), Is.EqualTo(2));
		Assert.That(buffer._Length, Is.EqualTo(14));
		Assert.That(buffer._GetText(2, 4), Is.EqualTo("e\ntw"));
	}


	/// <summary>Random edits give the same text as edits of a string, and undoing and redoing all of them restores it.</summary>
	[Test]
	public void EditsLikeString()
	{
		Random random = new(4711);
		string[] texts = new string[] { "a", "\n", "word", "x\ny\nz", "\r\n", "", "\t \n" };
		_TextBuffer buffer = new();
		string expected = "first\nsecond\nthird";

		buffer._SetText(expected);
		for(int i = 0; i < 2000; i++)
		{
			int position = random.Next(expected.Length + 1);
			int length = random.Next(Math.Min(6, expected.Length - position) + 1);
			string text = texts[random.Next(texts.Length)];

			buffer._Replace(position, length, text, _EditKind.SINGLE, (position, position));
			expected = expected.Remove(position, length).Insert(position, text.Replace("\r\n", "\n"));

			int line = random.Next(buffer._LineCount);
			string[] lines = expected.Split('\n');
			Assert.That(buffer._LineCount, Is.EqualTo(lines.Length));
			Assert.That(buffer._GetLine(line), Is.EqualTo(lines[line]));
			Assert.That(buffer._GetLineStart(line), Is.EqualTo(lines.Take(line).Sum(m => m.Length + 1)));
		}
		Assert.That(buffer._Text, Is.EqualTo(expected));

		while(buffer._CanUndo) { buffer._Undo(); }
		Assert.That(buffer._Text, Is.EqualTo("first\nsecond\nthird"));

		while(buffer._CanRedo) { buffer._Redo(); }
		Assert.That(buffer._Text, Is.EqualTo(expected));
	}


	/// <summary>Typing is undone word by word.</summary>
	[Test]
	public void UndoesWords()
	{
		_TextBuffer buffer = new();

		_Type(buffer, 0, "one two");
		Assert.That(buffer._Undo(), Is.EqualTo((4, 4)));
		Assert.That(buffer._Text, Is.EqualTo("one "));
		buffer._Undo();
		Assert.That(buffer._Text, Is.EqualTo(string.Empty));
		buffer._Redo();
		Assert.That(buffer._Redo(), Is.EqualTo((7, 7)));
		Assert.That(buffer._Text, Is.EqualTo("one two"));
	}


	/// <summary>A new edit discards the steps that could be redone.</summary>
	[Test]
	public void DiscardsRedo()
	{
		_TextBuffer buffer = new();

		_Type(buffer, 0, "one two");
		buffer._Undo();
		_Type(buffer, 4, "x");
		Assert.That(buffer._CanRedo, Is.False);
		Assert.That(buffer._Text, Is.EqualTo("one x"));
	}
}
