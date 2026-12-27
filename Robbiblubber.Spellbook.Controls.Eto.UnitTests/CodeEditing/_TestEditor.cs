namespace Robbiblubber.Spellbook.Controls.UnitTests.CodeEditing;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class passes keys and text to an editor like the platform does.</summary>
internal sealed class _TestEditor: CodeEditor
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Presses keys.</summary>
	/// <param name="keys">Keys with modifiers.</param>
	internal void _Press(params Keys[] keys)
	{
		foreach(Keys i in keys) { OnKeyDown(new KeyEventArgs(i, KeyEventType.KeyDown)); }
	}


	/// <summary>Types a text character by character.</summary>
	/// <param name="text">Text.</param>
	internal void _Type(string text)
	{
		foreach(char i in text) { OnTextInput(new TextInputEventArgs(i.ToString())); }
	}


	/// <summary>Sends an update of an input method.</summary>
	/// <param name="text">Composed text.</param>
	/// <param name="active">Determines if the composition is active.</param>
	internal void _Compose(string text, bool active)
	{
		OnTextComposition(new TextCompositionEventArgs(text, active));
	}


	/// <summary>Paints the editor into a bitmap.</summary>
	/// <param name="size">Size of the bitmap.</param>
	internal void _Paint(Size size)
	{
		using Bitmap bitmap = new(size, PixelFormat.Format32bppRgba);
		using Graphics g = new(bitmap);

		OnPaint(new PaintEventArgs(g, new RectangleF(size)));
	}
}
