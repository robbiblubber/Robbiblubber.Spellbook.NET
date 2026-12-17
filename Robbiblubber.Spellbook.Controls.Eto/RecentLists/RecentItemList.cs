namespace Robbiblubber.Spellbook.Controls;

using System.Diagnostics.CodeAnalysis;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class manages a list of recently used items and shows it in a menu.</summary>
/// <remarks><para>The list is kept in a store (<see cref="DdnRecentListStore"/> by default), so it is shared between instances and
///          sessions of the application. Entries can be pinned; pinned entries are shown first and do not count towards
///          <see cref="MaxCount"/>.</para>
///          <para>The entries are shown in the submenu of <see cref="MenuItem"/>, or in its place if <see cref="MenuStyle"/> is
///          <see cref="RecentListMenuStyle.INLINE"/>. Selecting an entry raises <see cref="ItemSelected"/>. Where the platform supports
///          it (GTK, WPF), right-clicking an entry opens a context menu to open, pin, unpin or remove it, while the menu stays open.
///          The list follows the theme of the window the menu belongs to, or of <see cref="Owner"/>.</para>
///          <para>Assign <see cref="MenuItem"/> after the menu item has been added to its menu. The list does not need to be disposed
///          explicitly; disposing it removes the generated menu items.</para>
///          <code>RecentFileList recent = new() { MenuItem = recentMenuItem };
/// recent.ItemSelected += (s, e) => _Open(e.Item.Key);
/// ...
/// recent.Add(fileName);</code></remarks>
public class RecentItemList: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public constants                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default list name.</summary>
	public const string DEFAULT_LIST_NAME = "recent";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Pin image.</summary>
	private static Image? _PinImage = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Entries, NULL if they have not been loaded.</summary>
	private List<RecentItem>? _Items = null;

	/// <summary>Store, NULL for the default store.</summary>
	private IRecentListStore? _Store = null;

	/// <summary>Default store, NULL if it has not been created.</summary>
	private DdnRecentListStore? _DefaultStore = null;

	/// <summary>Configuration file of the default store.</summary>
	private string? _ConfigFile = null;

	/// <summary>List name.</summary>
	private string _ListName;

	/// <summary>Maximum number of entries that are not pinned.</summary>
	private int _MaxCount = 10;

	/// <summary>Menu item.</summary>
	private ButtonMenuItem? _MenuItem = null;

	/// <summary>Menu style.</summary>
	private RecentListMenuStyle _MenuStyle = RecentListMenuStyle.SUBMENU;

	/// <summary>Menu whose Opening event is hooked, NULL if none.</summary>
	private Menu? _HookedMenu = null;

	/// <summary>Generated menu items.</summary>
	private readonly List<MenuItem> _Generated = new();

	/// <summary>Generated images.</summary>
	private readonly List<Image> _GeneratedImages = new();

	/// <summary>Context menu, NULL if it has not been created.</summary>
	private ContextMenu? _Context = null;

	/// <summary>Context menu item that opens an entry.</summary>
	private ButtonMenuItem? _ContextOpen = null;

	/// <summary>Context menu item that pins or unpins an entry.</summary>
	private ButtonMenuItem? _ContextPin = null;

	/// <summary>Context menu item that removes an entry.</summary>
	private ButtonMenuItem? _ContextRemove = null;

	/// <summary>Entry the context menu has been opened for.</summary>
	private RecentItem? _ContextItem = null;

	/// <summary>Menu item the context menu has been opened for.</summary>
	private MenuItem? _ContextSource = null;

	/// <summary>Determines if images are shown.</summary>
	private bool _ShowImages = true;

	/// <summary>Determines if the menu item is disabled while the list is empty.</summary>
	private bool _DisableWhenEmpty = true;

	/// <summary>Determines if the entries are numbered.</summary>
	private bool _ShowNumbers = true;

	/// <summary>Determines if the clear item is shown.</summary>
	private bool _ShowClearItem = true;

	/// <summary>Determines if a menu click is being handled.</summary>
	private bool _InClick = false;

	/// <summary>Determines if the menu is rebuilt when the click has been handled.</summary>
	private bool _RebuildPending = false;

	/// <summary>Determines if the list has been disposed.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public RecentItemList()
	{
		_ListName = _DefaultListName;

		ClearCommand = new Command(_ClearCommand_Executed) { MenuText = ClearText, Enabled = false };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the index of an entry.</summary>
	/// <param name="items">Entries.</param>
	/// <param name="key">Key.</param>
	/// <param name="comparer">Key comparer.</param>
	/// <returns>Returns the index, -1 if the list does not contain the key.</returns>
	internal static int _IndexOf(List<RecentItem> items, string key, IEqualityComparer<string> comparer)
	{
		return items.FindIndex(m => comparer.Equals(m.Key, key));
	}


	/// <summary>Orders entries, pinned entries first.</summary>
	/// <param name="items">Entries.</param>
	/// <returns>Returns the ordered entries.</returns>
	internal static List<RecentItem> _Order(IEnumerable<RecentItem> items)
	{
		List<RecentItem> all = items.ToList();
		return all.Where(m => m.Pinned).Concat(all.Where(m => !m.Pinned)).ToList();
	}


	/// <summary>Removes the entries that are not pinned and exceed the maximum number.</summary>
	/// <param name="items">Ordered entries.</param>
	/// <param name="maxCount">Maximum number of entries that are not pinned.</param>
	/// <returns>Returns TRUE if entries have been removed.</returns>
	internal static bool _Trim(List<RecentItem> items, int maxCount)
	{
		int pinned = items.Count(m => m.Pinned);
		int excess = items.Count - pinned - maxCount;

		if(excess <= 0) { return false; }

		items.RemoveRange(items.Count - excess, excess);
		return true;
	}


	/// <summary>Adds an entry or moves it to the top.</summary>
	/// <param name="items">Ordered entries.</param>
	/// <param name="key">Key.</param>
	/// <param name="text">Display text, NULL to keep the text of an existing entry.</param>
	/// <param name="now">Time of use.</param>
	/// <param name="maxCount">Maximum number of entries that are not pinned.</param>
	/// <param name="comparer">Key comparer.</param>
	internal static void _Add(List<RecentItem> items, string key, string? text, DateTime now, int maxCount, IEqualityComparer<string> comparer)
	{
		int index = _IndexOf(items, key, comparer);
		RecentItem? existing = ((index < 0) ? null : items[index]);

		if((existing is not null) && existing.Pinned)
		{
			items[index] = new RecentItem(key, (text ?? existing.Text), true, now);
			return;
		}

		if(index >= 0) { items.RemoveAt(index); }
		items.Insert(items.Count(m => m.Pinned), new RecentItem(key, (text ?? existing?.Text), false, now));
		_Trim(items, maxCount);
	}


	/// <summary>Pins an entry.</summary>
	/// <param name="items">Ordered entries.</param>
	/// <param name="key">Key.</param>
	/// <param name="comparer">Key comparer.</param>
	/// <returns>Returns TRUE if the entry has been pinned.</returns>
	internal static bool _Pin(List<RecentItem> items, string key, IEqualityComparer<string> comparer)
	{
		int index = _IndexOf(items, key, comparer);
		RecentItem item;

		if((index < 0) || items[index].Pinned) { return false; }

		item = items[index];
		items.RemoveAt(index);
		items.Insert(items.Count(m => m.Pinned), new RecentItem(item.Key, item.Text, true, item.LastUsed));

		return true;
	}


	/// <summary>Unpins an entry.</summary>
	/// <param name="items">Ordered entries.</param>
	/// <param name="key">Key.</param>
	/// <param name="maxCount">Maximum number of entries that are not pinned.</param>
	/// <param name="comparer">Key comparer.</param>
	/// <returns>Returns TRUE if the entry has been unpinned.</returns>
	internal static bool _Unpin(List<RecentItem> items, string key, int maxCount, IEqualityComparer<string> comparer)
	{
		int index = _IndexOf(items, key, comparer);
		RecentItem item;

		if((index < 0) || (!items[index].Pinned)) { return false; }

		item = items[index];
		items.RemoveAt(index);
		items.Insert(items.Count(m => m.Pinned), new RecentItem(item.Key, item.Text, false, item.LastUsed));
		_Trim(items, maxCount);

		return true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the pin image.</summary>
	/// <returns>Returns the image.</returns>
	private static Image _GetPinImage()
	{
		return (_PinImage ??= ThemeImages.Load(typeof(RecentItemList).Assembly, "Resources.pin.png"));
	}


	/// <summary>Escapes mnemonic characters.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the escaped text.</returns>
	private static string _Escape(string text)
	{
		return text.Replace("&", "&&");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads the entries, changes them, saves them if they have changed and rebuilds the menu.</summary>
	/// <param name="change">Change; returns TRUE if the entries have changed.</param>
	private void _Modify(Func<List<RecentItem>, bool> change)
	{
		List<RecentItem> items = _Order(Store.Load(_ListName));
		bool changed = change(items);

		if(changed) { Store.Save(_ListName, items); }
		_Items = items;

		_RebuildMenu();
		if(changed) { _OnChanged(EventArgs.Empty); }
	}


	/// <summary>Hooks or unhooks the menu that shows the entries.</summary>
	/// <param name="hook">Determines if the menu is hooked.</param>
	private void _HookMenu(bool hook)
	{
		Menu? menu = null;

		if(hook && (_MenuItem is not null)) { menu = ((_MenuStyle == RecentListMenuStyle.SUBMENU) ? _MenuItem : (_MenuItem.Parent as Menu)); }
		if(menu == _HookedMenu) { return; }

		if(_HookedMenu is SubMenuItem oldItem) { oldItem.Opening -= _Menu_Opening; }
		if(_HookedMenu is ContextMenu oldContext) { oldContext.Opening -= _Menu_Opening; }

		_HookedMenu = menu;

		if(_HookedMenu is SubMenuItem newItem) { newItem.Opening += _Menu_Opening; }
		if(_HookedMenu is ContextMenu newContext) { newContext.Opening += _Menu_Opening; }
	}


	/// <summary>Restores the visibility and state of the menu item.</summary>
	private void _RestoreMenuItem()
	{
		if(_MenuItem is null) { return; }

		_MenuItem.Visible = true;
		_MenuItem.Enabled = true;
	}


	/// <summary>Removes the generated menu items.</summary>
	private void _ClearMenu()
	{
		foreach(MenuItem i in _Generated)
		{
			if(i.Parent is ISubmenu owner) { owner.Items.Remove(i); }
		}
		_Generated.Clear();

		foreach(Image i in _GeneratedImages) { i.Dispose(); }
		_GeneratedImages.Clear();
	}


	/// <summary>Gets the menu image for an entry.</summary>
	/// <param name="item">Entry.</param>
	/// <returns>Returns the image, NULL if the entry has none.</returns>
	private Image? _GetMenuImage(RecentItem item)
	{
		Image? image = (_ShowImages ? _GetImage(item) : null);
		Image rval;

		if(!item.Pinned) { return image; }
		if(image is null) { return _GetPinImage(); }

		rval = ThemeImages.Compose(image, _GetPinImage());
		_GeneratedImages.Add(rval);

		return rval;
	}


	/// <summary>Creates the menu items for the entries.</summary>
	/// <returns>Returns the menu items.</returns>
	private List<MenuItem> _CreateMenuItems()
	{
		List<MenuItem> rval = new();
		IReadOnlyList<RecentItem> items = Items;
		int number = 0;
		bool pinned = false;

		foreach(RecentItem i in items)
		{
			RecentItem item = i;
			string text = _Escape(_GetText(i));
			ButtonMenuItem menuItem;

			if(pinned && (!i.Pinned)) { rval.Add(new SeparatorMenuItem()); }
			pinned = i.Pinned;

			number++;
			if(_ShowNumbers && (number <= 10)) { text = ((number == 10) ? "1&0 " : ("&" + number.ToString() + " ")) + text; }

			menuItem = new ButtonMenuItem() { Text = text, ToolTip = _GetToolTip(i), Tag = i, Image = _GetMenuImage(i) };
			menuItem.Click += _Entry_Click;
			rval.Add(menuItem);
		}

		if(_ShowClearItem && items.Any(m => !m.Pinned))
		{
			rval.Add(new SeparatorMenuItem());
			rval.Add(new ButtonMenuItem() { Command = ClearCommand, Text = ClearText });
		}

		return rval;
	}


	/// <summary>Attaches the context menu to the generated entries.</summary>
	private void _AttachContextMenus()
	{
		foreach(MenuItem i in _Generated)
		{
			if(i.Tag is not RecentItem item) { continue; }

			MenuItem source = i;
			_PlatformServices._Current._AttachContextMenu(i, _GetContext(), () => _OnContextOpening(source, item));
		}
	}


	/// <summary>Rebuilds the menu.</summary>
	private void _RebuildMenu()
	{
		List<MenuItem> items;
		int index;

		if(_Disposed) { return; }
		ClearCommand.Enabled = Items.Any(m => !m.Pinned);

		if(_MenuItem is null) { return; }

		if(_InClick)
		{
			_RebuildPending = true;
			return;
		}
		_RebuildPending = false;

		_HookMenu(true);
		_ClearMenu();
		items = _CreateMenuItems();

		if(_MenuStyle == RecentListMenuStyle.SUBMENU)
		{
			_MenuItem.Visible = true;
			_MenuItem.Enabled = ((!_DisableWhenEmpty) || (items.Count > 0));
			if(items.Count == 0) { items.Add(new ButtonMenuItem() { Text = EmptyText, Enabled = false }); }

			_MenuItem.Items.AddRange(items);
		}
		else
		{
			_MenuItem.Visible = false;
			if(_MenuItem.Parent is not ISubmenu owner) { return; }

			index = owner.Items.IndexOf(_MenuItem);
			for(int i = 0; i < items.Count; i++) { owner.Items.Insert(index + 1 + i, items[i]); }
		}

		_Generated.AddRange(items);
		_AttachContextMenus();
		if(items.Count > 0) { _PlatformServices._Current._UpdateMenu(items[0]); }
		_ApplyTheme(_MenuItem.Parents.OfType<Menu>().LastOrDefault() ?? _MenuItem);
	}


	/// <summary>Applies the theme of the owner to a menu.</summary>
	/// <param name="menu">Menu.</param>
	private void _ApplyTheme(Menu menu)
	{
		Control? owner = (Owner ?? _MenuItem?.Parents.OfType<Control>().FirstOrDefault() ?? Application.Instance?.MainForm);

		if(owner is not null) { ThemeManager.Apply(menu, owner); }
	}


	/// <summary>Executes an action as handling of a menu click; the menu is rebuilt afterwards.</summary>
	/// <param name="action">Action.</param>
	private void _HandleClick(Action action)
	{
		bool outer = _InClick;

		_InClick = true;
		try
		{
			action();
		}
		finally
		{
			_InClick = outer;
			if((!outer) && _RebuildPending) { Application.Instance?.AsyncInvoke(_RebuildIfPending); }
		}
	}


	/// <summary>Rebuilds the menu if a rebuild is pending.</summary>
	private void _RebuildIfPending()
	{
		if(_RebuildPending && (!_InClick)) { _RebuildMenu(); }
	}


	/// <summary>Selects an entry.</summary>
	/// <param name="item">Entry.</param>
	private void _Select(RecentItem item)
	{
		RecentItemEventArgs e = new(item, _IsAvailable(item));

		_OnItemSelected(e);
		if(e.Remove) { Remove(item.Key); }
	}


	/// <summary>Gets the context menu for entries.</summary>
	/// <returns>Returns the context menu.</returns>
	private ContextMenu _GetContext()
	{
		if(_Context is not null) { return _Context; }

		_ContextOpen = new ButtonMenuItem(_ContextOpen_Click) { Text = OpenText };
		_ContextPin = new ButtonMenuItem(_ContextPin_Click) { Text = PinText };
		_ContextRemove = new ButtonMenuItem(_ContextRemove_Click) { Text = RemoveText };

		_Context = new ContextMenu();
		_Context.Items.Add(_ContextOpen);
		_Context.Items.Add(new SeparatorMenuItem());
		_Context.Items.Add(_ContextPin);
		_Context.Items.Add(_ContextRemove);

		return _Context;
	}


	/// <summary>Prepares the context menu before it opens.</summary>
	/// <param name="source">Menu item the context menu is opened for.</param>
	/// <param name="item">Entry the context menu is opened for.</param>
	private void _OnContextOpening(MenuItem source, RecentItem item)
	{
		_ContextSource = source;
		_ContextItem = item;

		_ContextOpen!.Text = OpenText;
		_ContextPin!.Text = (item.Pinned ? UnpinText : PinText);
		_ContextRemove!.Text = RemoveText;

		_ApplyTheme(_GetContext());
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected properties                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the default list name.</summary>
	protected virtual string _DefaultListName
	{
		get { return DEFAULT_LIST_NAME; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Normalizes a key.</summary>
	/// <param name="key">Key.</param>
	/// <returns>Returns the normalized key, NULL if the key is not valid.</returns>
	protected virtual string? _Normalize(string key)
	{
		key = key.Trim();
		return ((key.Length == 0) ? null : key);
	}


	/// <summary>Gets the menu text for an entry.</summary>
	/// <param name="item">Entry.</param>
	/// <returns>Returns the text.</returns>
	protected virtual string _GetText(RecentItem item)
	{
		return (item.Text ?? item.Key);
	}


	/// <summary>Gets the tool tip for an entry.</summary>
	/// <param name="item">Entry.</param>
	/// <returns>Returns the tool tip, NULL for none.</returns>
	protected virtual string? _GetToolTip(RecentItem item)
	{
		return ((item.Text is null) ? null : item.Key);
	}


	/// <summary>Gets the image for an entry.</summary>
	/// <param name="item">Entry.</param>
	/// <returns>Returns the image, NULL for none.</returns>
	protected virtual Image? _GetImage(RecentItem item)
	{
		return null;
	}


	/// <summary>Returns if an entry is available.</summary>
	/// <param name="item">Entry.</param>
	/// <returns>Returns TRUE if the entry is available, FALSE if it is not and NULL if this is unknown.</returns>
	protected virtual bool? _IsAvailable(RecentItem item)
	{
		return null;
	}


	/// <summary>Called when an entry has been added.</summary>
	/// <param name="item">Entry.</param>
	protected virtual void _OnAdded(RecentItem item)
	{}


	/// <summary>Raises the <see cref="ItemSelected"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnItemSelected(RecentItemEventArgs e)
	{
		ItemSelected?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Changed"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnChanged(EventArgs e)
	{
		Changed?.Invoke(this, e);
	}


	/// <summary>Releases the resources of the list.</summary>
	/// <param name="disposing">Determines if managed resources are released.</param>
	protected virtual void Dispose(bool disposing)
	{
		if(_Disposed) { return; }

		if(disposing)
		{
			_RebuildPending = false;
			_ClearMenu();
			_HookMenu(false);
			_RestoreMenuItem();

			_Context?.Dispose();
			_Context = null;
		}

		_Disposed = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an entry has been selected in the menu.</summary>
	public event EventHandler<RecentItemEventArgs>? ItemSelected;

	/// <summary>Occurs when the list has been changed.</summary>
	public event EventHandler? Changed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the comparer for keys.</summary>
	public virtual IEqualityComparer<string> KeyComparer
	{
		get { return StringComparer.Ordinal; }
	}


	/// <summary>Gets the entries, pinned entries first.</summary>
	public IReadOnlyList<RecentItem> Items
	{
		get
		{
			_Items ??= _Order(Store.Load(_ListName));
			return _Items.Where(m => m.Pinned).Concat(_Items.Where(m => !m.Pinned).Take(_MaxCount)).ToList();
		}
	}


	/// <summary>Gets the command that clears the list; pinned entries are kept.</summary>
	/// <remarks>The command is enabled while the list contains entries that are not pinned. It can be bound to further menu items or
	///          tool bar buttons.</remarks>
	public Command ClearCommand
	{
		get;
	}


	/// <summary>Gets or sets the name of the list in the store.</summary>
	[AllowNull]
	public string ListName
	{
		get { return _ListName; }
		set
		{
			_ListName = (string.IsNullOrWhiteSpace(value) ? _DefaultListName : value.Trim());
			_Items = null;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the configuration file of the default store.</summary>
	/// <remarks>If NULL or empty, <c>recent.lists</c> in the user configuration path is used.</remarks>
	public string? ConfigFile
	{
		get { return _ConfigFile; }
		set
		{
			_ConfigFile = value;
			_DefaultStore = null;
			_Items = null;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the store.</summary>
	/// <remarks>If set to NULL, a <see cref="DdnRecentListStore"/> with <see cref="ConfigFile"/> is used.</remarks>
	[AllowNull]
	public IRecentListStore Store
	{
		get { return (_Store ?? (_DefaultStore ??= new DdnRecentListStore(_ConfigFile))); }
		set
		{
			_Store = value;
			_Items = null;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the maximum number of entries that are not pinned.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than 1.</exception>
	public int MaxCount
	{
		get { return _MaxCount; }
		set
		{
			if(value < 1) { throw new ArgumentOutOfRangeException(nameof(value), "Value must be at least 1."); }

			_MaxCount = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the menu item that shows the entries, in its submenu or in its place (see <see cref="MenuStyle"/>).</summary>
	/// <remarks>For the submenu style, use a <see cref="SubMenuItem"/> to have the list reloaded when the submenu opens. For the inline
	///          style, the menu item must already be in its menu.</remarks>
	public ButtonMenuItem? MenuItem
	{
		get { return _MenuItem; }
		set
		{
			_ClearMenu();
			_HookMenu(false);
			_RestoreMenuItem();

			_MenuItem = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets if the entries are shown in the submenu of the menu item or in its place.</summary>
	public RecentListMenuStyle MenuStyle
	{
		get { return _MenuStyle; }
		set
		{
			_ClearMenu();
			_HookMenu(false);
			_RestoreMenuItem();

			_MenuStyle = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the control whose theme is applied to the generated menu items.</summary>
	/// <remarks>If NULL, the window of the menu is used, or the main form of the application.</remarks>
	public Control? Owner
	{
		get; set;
	}


	/// <summary>Gets or sets if the menu item is disabled while the list is empty (submenu style).</summary>
	public bool DisableWhenEmpty
	{
		get { return _DisableWhenEmpty; }
		set
		{
			_DisableWhenEmpty = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets if the menu shows images for the entries (for example file icons).</summary>
	public bool ShowImages
	{
		get { return _ShowImages; }
		set
		{
			_ShowImages = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets if the entries are numbered.</summary>
	public bool ShowNumbers
	{
		get { return _ShowNumbers; }
		set
		{
			_ShowNumbers = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets if the menu shows an item that clears the list (pinned entries are kept).</summary>
	public bool ShowClearItem
	{
		get { return _ShowClearItem; }
		set
		{
			_ShowClearItem = value;
			_RebuildMenu();
		}
	}


	/// <summary>Gets or sets the text of the menu item that clears the list.</summary>
	public string ClearText
	{
		get; set;
	} = "&Clear List";


	/// <summary>Gets or sets the text that is shown when the list is empty.</summary>
	public string EmptyText
	{
		get; set;
	} = "(Empty)";


	/// <summary>Gets or sets the text of the context menu item that opens an entry.</summary>
	public string OpenText
	{
		get; set;
	} = "&Open";


	/// <summary>Gets or sets the text of the context menu item that pins an entry.</summary>
	public string PinText
	{
		get; set;
	} = "&Pin to List";


	/// <summary>Gets or sets the text of the context menu item that unpins an entry.</summary>
	public string UnpinText
	{
		get; set;
	} = "&Unpin from List";


	/// <summary>Gets or sets the text of the context menu item that removes an entry.</summary>
	public string RemoveText
	{
		get; set;
	} = "&Remove from List";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds an entry or moves it to the top of the list.</summary>
	/// <param name="key">Key, for example a file name.</param>
	/// <param name="text">Display text, NULL to keep the text of an existing entry or to create it from the key.</param>
	/// <returns>Returns the entry, NULL if the key is not valid.</returns>
	public virtual RecentItem? Add(string key, string? text = null)
	{
		string? normalized = _Normalize(key ?? string.Empty);
		RecentItem? rval = null;

		if(normalized is null) { return null; }

		_Modify(m =>
		{
			_Add(m, normalized, text, DateTime.UtcNow, _MaxCount, KeyComparer);
			rval = m[_IndexOf(m, normalized, KeyComparer)];
			return true;
		});

		_OnAdded(rval!);
		return rval;
	}


	/// <summary>Removes an entry.</summary>
	/// <param name="key">Key.</param>
	/// <returns>Returns TRUE if the entry has been removed.</returns>
	public virtual bool Remove(string key)
	{
		string? normalized = _Normalize(key ?? string.Empty);
		bool rval = false;

		if(normalized is null) { return false; }

		_Modify(m =>
		{
			int index = _IndexOf(m, normalized, KeyComparer);
			if(index >= 0) { m.RemoveAt(index); }
			return (rval = (index >= 0));
		});

		return rval;
	}


	/// <summary>Pins an entry.</summary>
	/// <param name="key">Key.</param>
	/// <returns>Returns TRUE if the entry has been pinned.</returns>
	public virtual bool Pin(string key)
	{
		string? normalized = _Normalize(key ?? string.Empty);
		bool rval = false;

		if(normalized is null) { return false; }

		_Modify(m => (rval = _Pin(m, normalized, KeyComparer)));
		return rval;
	}


	/// <summary>Unpins an entry.</summary>
	/// <param name="key">Key.</param>
	/// <returns>Returns TRUE if the entry has been unpinned.</returns>
	public virtual bool Unpin(string key)
	{
		string? normalized = _Normalize(key ?? string.Empty);
		bool rval = false;

		if(normalized is null) { return false; }

		_Modify(m => (rval = _Unpin(m, normalized, _MaxCount, KeyComparer)));
		return rval;
	}


	/// <summary>Clears the list.</summary>
	/// <param name="includePinned">Determines if pinned entries are removed as well.</param>
	public virtual void Clear(bool includePinned = false)
	{
		_Modify(m => (m.RemoveAll(n => includePinned || (!n.Pinned)) > 0));
	}


	/// <summary>Returns if the list contains an entry.</summary>
	/// <param name="key">Key.</param>
	/// <returns>Returns TRUE if the list contains the entry.</returns>
	public virtual bool Contains(string key)
	{
		string? normalized = _Normalize(key ?? string.Empty);
		return ((normalized is not null) && Items.Any(m => KeyComparer.Equals(m.Key, normalized)));
	}


	/// <summary>Reloads the list from the store and rebuilds the menu.</summary>
	public virtual void Reload()
	{
		_Items = null;
		_RebuildMenu();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Opening event of the menu.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Menu_Opening(object? sender, EventArgs e)
	{
		Reload();
	}


	/// <summary>Handles the Click event of an entry.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Entry_Click(object? sender, EventArgs e)
	{
		if((sender as MenuItem)?.Tag is RecentItem item) { _HandleClick(() => _Select(item)); }
	}


	/// <summary>Handles the Executed event of the clear command.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ClearCommand_Executed(object? sender, EventArgs e)
	{
		_HandleClick(() => Clear(false));
	}


	/// <summary>Handles the Click event of the open item of the context menu.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ContextOpen_Click(object? sender, EventArgs e)
	{
		if(_ContextSource is not null) { _PlatformServices._Current._CloseMenus(_ContextSource); }
		if(_ContextItem is RecentItem item) { _HandleClick(() => _Select(item)); }
	}


	/// <summary>Handles the Click event of the pin item of the context menu.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ContextPin_Click(object? sender, EventArgs e)
	{
		if(_ContextItem is not RecentItem item) { return; }

		if(item.Pinned)
		{
			Unpin(item.Key);
		}
		else { Pin(item.Key); }
	}


	/// <summary>Handles the Click event of the remove item of the context menu.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ContextRemove_Click(object? sender, EventArgs e)
	{
		if(_ContextItem is RecentItem item) { Remove(item.Key); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Releases the resources of the list and removes the generated menu items.</summary>
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}
}
