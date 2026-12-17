namespace Robbiblubber.Spellbook.Controls.Samples.EditCommands;



/// <summary>This class represents an order in the grid of the sample.</summary>
public sealed class SampleOrder
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the product.</summary>
	public string Product
	{
		get; set;
	} = string.Empty;


	/// <summary>Gets or sets the quantity.</summary>
	public int Quantity
	{
		get; set;
	}


	/// <summary>Gets or sets the category.</summary>
	public string Category
	{
		get; set;
	} = string.Empty;


	/// <summary>Gets or sets the creation time.</summary>
	public DateTime Created
	{
		get; set;
	}
}
