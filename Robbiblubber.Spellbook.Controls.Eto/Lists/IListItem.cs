namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>Classes that represent items of item lists (rich combo box, auto completion) implement this interface.</summary>
public interface IListItem
{
	/// <summary>Gets the text displayed in the list.</summary>
	public string Text { get; }

	/// <summary>Gets the text the typed text is matched against.</summary>
	public string? FilterText { get; }

	/// <summary>Gets the text that determines the item order.</summary>
	public string? SortText { get; }

	/// <summary>Gets an additional text displayed right-aligned and grayed next to the item text.</summary>
	public string? Detail { get; }

	/// <summary>Gets a description for the item.</summary>
	public string? Description { get; }

	/// <summary>Gets the item category.</summary>
	public string? Category { get; }

	/// <summary>Gets the item image.</summary>
	/// <remarks>The image is resolved for the theme of the control that shows it (see <see cref="Themes.ThemeImages"/>).</remarks>
	public Image? Image { get; }

	/// <summary>Gets the key of the item image in the images of the control that shows the list.</summary>
	public string? ImageKey { get; }

	/// <summary>Gets the item font style.</summary>
	public FontStyle FontStyle { get; }

	/// <summary>Gets the item text color, NULL for the text color of the list.</summary>
	public Color? ForeColor { get; }

	/// <summary>Gets a user-defined object associated with the item.</summary>
	public object? Tag { get; }
}
