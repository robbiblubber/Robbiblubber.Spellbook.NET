namespace Robbiblubber.Spellbook.Controls.UnitTests.EditCommands;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the undo history of text controls that the library provides on GTK.</summary>
[TestFixture][NonParallelizable]
public class TextUndoHistoryTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The difference of two texts is the changed range.</summary>
	[Test]
	public void FindsDifferences()
	{
		Assert.That(_TextUndoHistory._Diff("hello", "hello world"), Is.EqualTo((5, string.Empty, " world")));
		Assert.That(_TextUndoHistory._Diff("hello world", "hello"), Is.EqualTo((5, " world", string.Empty)));
		Assert.That(_TextUndoHistory._Diff("hello", "jello"), Is.EqualTo((0, "h", "j")));
		Assert.That(_TextUndoHistory._Diff("aaa", "aaaa"), Is.EqualTo((3, string.Empty, "a")));
		Assert.That(_TextUndoHistory._Diff("same", "same"), Is.EqualTo((4, string.Empty, string.Empty)));
	}


	/// <summary>Typing and deleting single characters continue the previous step; line breaks and jumps start a new one.</summary>
	[Test]
	public void MergesTyping()
	{
		_TextUndoHistory._Step typed = new(0, string.Empty, "abc");
		_TextUndoHistory._Step deleted = new(5, "x", string.Empty);

		Assert.That(_TextUndoHistory._Continues(typed, 3, string.Empty, "d"), Is.True);
		Assert.That(_TextUndoHistory._Continues(typed, 3, string.Empty, "\n"), Is.False);
		Assert.That(_TextUndoHistory._Continues(typed, 7, string.Empty, "d"), Is.False);
		Assert.That(_TextUndoHistory._Continues(typed, 3, string.Empty, "de"), Is.False);

		Assert.That(_TextUndoHistory._Continues(deleted, 4, "y", string.Empty), Is.True);
		Assert.That(_TextUndoHistory._Continues(deleted, 5, "y", string.Empty), Is.True);
		Assert.That(_TextUndoHistory._Continues(deleted, 2, "y", string.Empty), Is.False);
		Assert.That(_TextUndoHistory._Continues(typed, 2, "c", string.Empty), Is.False);
	}


	/// <summary>Changes made by edit commands are undone and redone.</summary>
	[Test]
	public void UndoesAndRedoesChanges()
	{
		TestPlatform.Run(() =>
		{
			TextBox text = new() { Text = "one" };
			_TextUndoHistory history = _TextUndoHistory._Get(text);

			Assert.That(history._CanUndo, Is.False);

			_TextUndoHistory._Executing++;
			try
			{
				text.Text = "one two";
				text.Text = "two";
			}
			finally { _TextUndoHistory._Executing--; }

			Assert.That(history._CanUndo, Is.True);

			history._Undo();
			Assert.That(text.Text, Is.EqualTo("one two"));
			history._Undo();
			Assert.That(text.Text, Is.EqualTo("one"));
			Assert.That(history._CanUndo, Is.False);
			Assert.That(history._CanRedo, Is.True);

			history._Redo();
			Assert.That(text.Text, Is.EqualTo("one two"));
			Assert.That(_TextUndoHistory._Get(text), Is.SameAs(history));
		});
	}


	/// <summary>Changes made by the application while the control does not have the focus clear the history.</summary>
	[Test]
	public void ClearsOnProgrammaticChanges()
	{
		TestPlatform.Run(() =>
		{
			TextBox text = new() { Text = "one" };
			_TextUndoHistory history = _TextUndoHistory._Get(text);

			_TextUndoHistory._Executing++;
			try { text.Text = "one two"; }
			finally { _TextUndoHistory._Executing--; }
			Assert.That(history._CanUndo, Is.True);

			text.Text = "loaded";
			Assert.That(history._CanUndo, Is.False);
			Assert.That(history._CanRedo, Is.False);
		});
	}
}
