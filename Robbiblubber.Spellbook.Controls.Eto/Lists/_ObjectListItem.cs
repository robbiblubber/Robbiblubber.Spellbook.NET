namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class shows an object that does not implement <see cref="IListItem"/> as a list item.</summary>
internal sealed class _ObjectListItem: IListItem
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="value">Object.</param>
	/// <param name="text">Text of the object.</param>
	internal _ObjectListItem(object value, string text)
	{
		Tag = value;
		Text = text;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IListItem                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public string Text
	{
		get;
	}


	/// <inheritdoc/>
	public string? FilterText
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public string? SortText
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public string? Detail
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public string? Description
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public string? Category
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public Image? Image
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public string? ImageKey
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public FontStyle FontStyle
	{
		get { return FontStyle.None; }
	}


	/// <inheritdoc/>
	public Color? ForeColor
	{
		get { return null; }
	}


	/// <inheritdoc/>
	public object? Tag
	{
		get;
	}
}
