namespace Robbiblubber.Spellbook.Controls;

using System.Collections.ObjectModel;



/// <summary>This class implements the collection of the pages of a <see cref="ThemedTabControl"/>.</summary>
/// <remarks>A page can only be on one tab control at a time.</remarks>
public sealed class ThemedTabPageCollection: Collection<ThemedTabPage>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Owner.</summary>
	private readonly ThemedTabControl _Owner;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="owner">Owner.</param>
	internal ThemedTabPageCollection(ThemedTabControl owner)
	{
		_Owner = owner;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Takes a page into the collection.</summary>
	/// <param name="page">Page.</param>
	/// <exception cref="ArgumentNullException">Thrown when the page is NULL.</exception>
	/// <exception cref="InvalidOperationException">Thrown when the page is already on a tab control.</exception>
	private void _Take(ThemedTabPage page)
	{
		ArgumentNullException.ThrowIfNull(page);
		if(page._Owner is not null) { throw new InvalidOperationException("The page is already on a tab control."); }

		page._Owner = _Owner;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds pages.</summary>
	/// <param name="pages">Pages.</param>
	public void AddRange(IEnumerable<ThemedTabPage> pages)
	{
		foreach(ThemedTabPage i in pages) { Add(i); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Collection                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void InsertItem(int index, ThemedTabPage item)
	{
		_Take(item);
		base.InsertItem(index, item);
		_Owner._OnPageInserted(index);
	}


	/// <inheritdoc/>
	protected override void SetItem(int index, ThemedTabPage item)
	{
		if(ReferenceEquals(this[index], item)) { return; }

		_Take(item);
		ThemedTabPage old = this[index];
		old._Owner = null;
		base.SetItem(index, item);
		_Owner._OnPageReplaced(index, old);
	}


	/// <inheritdoc/>
	protected override void RemoveItem(int index)
	{
		ThemedTabPage old = this[index];
		old._Owner = null;
		base.RemoveItem(index);
		_Owner._OnPageRemoved(index, old);
	}


	/// <inheritdoc/>
	protected override void ClearItems()
	{
		foreach(ThemedTabPage i in this) { i._Owner = null; }
		base.ClearItems();
		_Owner._OnPagesCleared();
	}
}
