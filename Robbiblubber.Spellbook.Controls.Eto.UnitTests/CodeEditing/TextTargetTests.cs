namespace Robbiblubber.Spellbook.Controls.UnitTests.CodeEditing;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests how auto completion and signature help work with a <see cref="CodeEditor"/>.</summary>
[TestFixture]
public class TextTargetTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The providers accept text controls and editors only.</summary>
	[Test]
	public void AcceptsTextControlsAndEditors()
	{
		TestPlatform.Run(() =>
		{
			using AutoCompletionProvider completion = new();
			using SignatureHelpProvider signatures = new();
			using CodeEditor editor = new();
			using TextArea area = new();
			using Panel panel = new();

			completion.SetAutoCompletionEnabled(editor, true);
			completion.SetAutoCompletionEnabled(area, true);
			signatures.SetSignatureHelpEnabled(editor, true);

			Assert.That(completion.GetAutoCompletionEnabled(editor), Is.True);
			Assert.That(signatures.GetSignatureHelpEnabled(editor), Is.True);
			Assert.Throws<ArgumentException>(() => completion.SetAutoCompletionEnabled(panel, true));
			Assert.Throws<ArgumentException>(() => signatures.SetSignatureHelpEnabled(panel, true));
		});
	}


	/// <summary>An accepted item is undone in one step and separately from the typed text.</summary>
	[Test]
	public void ReplacesInOneStep()
	{
		TestPlatform.Run(() =>
		{
			using _TestEditor editor = new();
			_TextTarget target = new(editor);

			editor._Type("rou");
			target._Replace(0, 3, "ROUND()", 6);
			Assert.That(editor.Text, Is.EqualTo("ROUND()"));
			Assert.That(editor.CaretPosition, Is.EqualTo(6));

			editor._Type("1");
			Assert.That(editor.Text, Is.EqualTo("ROUND(1)"));

			editor.Execute(EditCommand.UNDO);
			Assert.That(editor.Text, Is.EqualTo("ROUND()"));

			editor.Execute(EditCommand.UNDO);
			Assert.That(editor.Text, Is.EqualTo("rou"));
			Assert.That(editor.CaretPosition, Is.EqualTo(3));
			Assert.That(editor.SelectionLength, Is.Zero);
		});
	}


	/// <summary>Line breaks with two characters do not move the cursor.</summary>
	[Test]
	public void SetsCaretAfterLineBreaks()
	{
		TestPlatform.Run(() =>
		{
			using _TestEditor editor = new();

			new _TextTarget(editor)._Replace(0, 0, "BEGIN\r\n\t\r\nEND", 8);
			Assert.That(editor.Text, Is.EqualTo("BEGIN\n\t\nEND"));
			Assert.That(editor.CaretPosition, Is.EqualTo(7));
		});
	}


	/// <summary>Event handlers can be removed again, also from another instance.</summary>
	[Test]
	public void RemovesEventHandlers()
	{
		TestPlatform.Run(() =>
		{
			using _TestEditor editor = new();
			int changes = 0, inputs = 0;
			EventHandler<EventArgs> changed = (m, n) => changes++;
			EventHandler<TextInputEventArgs> input = (m, n) => inputs++;

			new _TextTarget(editor)._TextChanged += changed;
			new _TextTarget(editor)._TextInput += input;
			editor._Type("a");
			Assert.That((changes, inputs), Is.EqualTo((1, 1)));

			new _TextTarget(editor)._TextChanged -= changed;
			new _TextTarget(editor)._TextInput -= input;
			editor._Type("b");
			Assert.That((changes, inputs), Is.EqualTo((1, 1)));
			Assert.That(editor.Text, Is.EqualTo("ab"));
		});
	}


	/// <summary>The text is put together again after each change.</summary>
	[Test]
	public void UpdatesText()
	{
		TestPlatform.Run(() =>
		{
			using _TestEditor editor = new();
			_TextTarget target = new(editor);

			editor.Text = "a\nb";
			Assert.That(target._Text, Is.EqualTo("a\nb"));

			editor.CaretPosition = 1;
			editor._Type("c");
			Assert.That(target._Text, Is.EqualTo("ac\nb"));

			editor.Execute(EditCommand.UNDO);
			Assert.That(target._Text, Is.EqualTo("a\nb"));
		});
	}
}
