namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements a dialog that selects the theme of the application and edits custom themes.</summary>
/// <remarks><para>The dialog lists the built-in and the custom themes. Selecting a theme makes it the theme of the application at once,
///          so the whole application shows it while the user edits it; custom themes can be created, copied, removed, imported and
///          exported, renamed, based on another theme and given their own colors. The preview shows the themed controls.</para>
///          <para>OK keeps the changes and the selected theme and, if <see cref="SaveOnOk"/> is set, saves them with
///          <see cref="ThemeManager.Save(IThemeStore?)"/>. Cancel restores the themes and the theme of the application as they were
///          when the dialog was opened.</para>
///          <para>When it is opened, the dialog takes over the changes that other applications have made to shared themes with
///          <see cref="ThemeManager.Refresh"/>.</para>
///          <para><c>using ThemeEditorDialog dialog = new() { SaveOnOk = true };
///dialog.ShowDialog(this);</c></para>
///          <para>The texts come from <see cref="ThemeEditorTexts"/>.</para></remarks>
public class ThemeEditorDialog: Dialog<DialogResult>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _SavedTheme                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class holds the state of a custom theme when the dialog has been opened.</summary>
	private sealed class _SavedTheme
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="theme">Theme.</param>
		public _SavedTheme(Theme theme)
		{
			Theme = theme;
			Name = theme.Name;
			Copy = theme.Copy(theme.Name);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the theme.</summary>
		public Theme Theme
		{
			get;
		}


		/// <summary>Gets the name.</summary>
		public string Name
		{
			get;
		}


		/// <summary>Gets a copy with the base theme and the colors.</summary>
		public Theme Copy
		{
			get;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Margin.</summary>
	private const int _MARGIN = 12;

	/// <summary>Gap between controls.</summary>
	private const int _GAP = 6;

	/// <summary>Width of the theme list.</summary>
	private const int _LIST_WIDTH = 200;

	/// <summary>Width of the preview.</summary>
	private const int _PREVIEW_WIDTH = 252;

	/// <summary>Size of the color squares.</summary>
	private const int _SWATCH_SIZE = 16;

	/// <summary>Width of a dialog button.</summary>
	private const int _BUTTON_WIDTH = 88;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Color groups: text and roles.</summary>
	private static readonly (Func<string> Text, ThemeColor[] Roles)[] _Groups = new (Func<string>, ThemeColor[])[]
	{
		(() => ThemeEditorTexts.GroupGeneral, new[] { ThemeColor.BACK, ThemeColor.TEXT, ThemeColor.GRAY_TEXT, ThemeColor.GLYPH, ThemeColor.SEPARATOR, ThemeColor.LINK, ThemeColor.HOT_BACK }),
		(() => ThemeEditorTexts.GroupFields, new[] { ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT, ThemeColor.FIELD_BORDER, ThemeColor.FIELD_BORDER_HOT, ThemeColor.FIELD_BORDER_FOCUSED, ThemeColor.READ_ONLY_BACK, ThemeColor.READ_ONLY_TEXT }),
		(() => ThemeEditorTexts.GroupButtons, new[] { ThemeColor.BUTTON_BACK, ThemeColor.BUTTON_TEXT, ThemeColor.BUTTON_BORDER, ThemeColor.BUTTON_BACK_HOT, ThemeColor.BUTTON_BACK_PRESSED }),
		(() => ThemeEditorTexts.GroupAccent, new[] { ThemeColor.ACCENT, ThemeColor.ACCENT_TEXT, ThemeColor.ACCENT_HOT, ThemeColor.ACCENT_PRESSED }),
		(() => ThemeEditorTexts.GroupSelection, new[] { ThemeColor.SELECTION_BACK, ThemeColor.SELECTION_TEXT, ThemeColor.INACTIVE_SELECTION_BACK, ThemeColor.INACTIVE_SELECTION_TEXT }),
		(() => ThemeEditorTexts.GroupDisabled, new[] { ThemeColor.DISABLED_BACK, ThemeColor.DISABLED_TEXT, ThemeColor.DISABLED_BORDER }),
		(() => ThemeEditorTexts.GroupLists, new[] { ThemeColor.HEADER_BACK, ThemeColor.HEADER_TEXT, ThemeColor.GRID_LINE, ThemeColor.TRACK_BACK, ThemeColor.TRACK_BORDER }),
		(() => ThemeEditorTexts.GroupMenus, new[] { ThemeColor.POPUP_BACK, ThemeColor.POPUP_TEXT, ThemeColor.POPUP_BORDER, ThemeColor.MENU_BAR_BACK, ThemeColor.MENU_BACK, ThemeColor.MENU_TEXT, ThemeColor.MENU_HIGHLIGHT_BACK, ThemeColor.MENU_HIGHLIGHT_TEXT, ThemeColor.MENU_BORDER }),
		(() => ThemeEditorTexts.GroupStatus, new[] { ThemeColor.STATUS_BACK, ThemeColor.STATUS_TEXT, ThemeColor.ERROR, ThemeColor.WARNING, ThemeColor.SUCCESS })
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme of the application when the dialog has been opened.</summary>
	private readonly Theme _OriginalTheme;

	/// <summary>Custom themes when the dialog has been opened.</summary>
	private readonly List<_SavedTheme> _OriginalThemes;

	/// <summary>Themes in the order of the theme list.</summary>
	private readonly List<Theme> _ThemeList = new();

	/// <summary>Themes in the order of the base theme list.</summary>
	private readonly List<Theme> _BaseList = new();

	/// <summary>Items of the color list.</summary>
	private readonly List<TreeGridItem> _ColorItems = new();

	/// <summary>Color squares of the color list by role.</summary>
	private readonly Dictionary<ThemeColor, Image> _Swatches = new();

	/// <summary>Color dialog, which keeps its custom colors while the editor is open.</summary>
	private readonly ThemedColorDialog _ColorDialog = new();

	/// <summary>Determines if the controls are being filled.</summary>
	private bool _Filling = false;

	/// <summary>Determines if the changes have been kept.</summary>
	private bool _Kept = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal members                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Theme list.</summary>
	internal readonly ListBox _ListThemes;

	/// <summary>Button "New".</summary>
	internal readonly ThemedButton _ButtonNew;

	/// <summary>Button "Copy".</summary>
	internal readonly ThemedButton _ButtonCopy;

	/// <summary>Button "Remove".</summary>
	internal readonly ThemedButton _ButtonRemove;

	/// <summary>Button "Import".</summary>
	internal readonly ThemedButton _ButtonImport;

	/// <summary>Button "Export".</summary>
	internal readonly ThemedButton _ButtonExport;

	/// <summary>Name of the theme.</summary>
	internal readonly ThemedTextBox _TextName;

	/// <summary>Base theme.</summary>
	internal readonly DropDown _ComboBase;

	/// <summary>Color list.</summary>
	internal readonly TreeGridView _ListColors;

	/// <summary>Button "Change".</summary>
	internal readonly ThemedButton _ButtonChange;

	/// <summary>Button "Reset color".</summary>
	internal readonly ThemedButton _ButtonResetColor;

	/// <summary>Button "Reset all".</summary>
	internal readonly ThemedButton _ButtonResetAll;

	/// <summary>Note for built-in themes.</summary>
	internal readonly Label _LabelInfo;

	/// <summary>OK button.</summary>
	internal readonly ThemedButton _ButtonOk;

	/// <summary>Cancel button.</summary>
	internal readonly ThemedButton _ButtonCancel;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemeEditorDialog()
	{
		ThemeManager.Refresh();
		_OriginalTheme = ThemeManager.Theme;
		_OriginalThemes = ThemeManager.CustomThemes.Select(m => new _SavedTheme(m)).ToList();

		Title = ThemeEditorTexts.Title;
		Resizable = true;
		Minimizable = false;
		ClientSize = new Size(860, 600);
		MinimumSize = new Size(760, 520);
		Result = DialogResult.Cancel;

		Label label(string text, Control target)
		{
			Label rval = new() { Text = text, VerticalAlignment = VerticalAlignment.Center };
			Accessibility.SetLabeledBy(target, rval);
			return rval;
		}

		_ListThemes = new ListBox() { Width = _LIST_WIDTH };
		_ButtonNew = new ThemedButton(ThemeEditorTexts.New, _ButtonNew_Click);
		_ButtonCopy = new ThemedButton(ThemeEditorTexts.Copy, _ButtonCopy_Click);
		_ButtonRemove = new ThemedButton(ThemeEditorTexts.Remove, _ButtonRemove_Click);
		_ButtonImport = new ThemedButton(ThemeEditorTexts.Import, _ButtonImport_Click);
		_ButtonExport = new ThemedButton(ThemeEditorTexts.Export, _ButtonExport_Click);

		TableLayout themeButtons = new() { Spacing = new Size(_GAP, _GAP) };
		themeButtons.Rows.Add(new TableRow(new TableCell(_ButtonNew, true), new TableCell(_ButtonCopy, true)));
		themeButtons.Rows.Add(new TableRow(new TableCell(_ButtonRemove, true), new TableCell(_ButtonImport, true)));
		themeButtons.Rows.Add(new TableRow(new TableCell(_ButtonExport, true), new TableCell(null, true)));

		TableLayout left = new() { Spacing = new Size(0, _GAP) };
		left.Rows.Add(label(ThemeEditorTexts.Themes, _ListThemes));
		left.Rows.Add(new TableRow(_ListThemes) { ScaleHeight = true });
		left.Rows.Add(themeButtons);

		_TextName = new ThemedTextBox();
		_ComboBase = new DropDown();

		_ListColors = new TreeGridView() { ShowHeader = true, AllowMultipleSelection = false };
		_ListColors.Columns.Add(new GridColumn() { HeaderText = ThemeEditorTexts.ColumnRole, DataCell = new ImageTextCell(0, 1), Width = 190 });
		_ListColors.Columns.Add(new GridColumn() { HeaderText = ThemeEditorTexts.ColumnValue, DataCell = new TextBoxCell(2), Width = 100 });
		_ListColors.Columns.Add(new GridColumn() { HeaderText = ThemeEditorTexts.ColumnSet, DataCell = new TextBoxCell(3), Width = 50 });

		_ButtonChange = new ThemedButton(ThemeEditorTexts.ChangeColor, _ButtonChange_Click);
		_ButtonResetColor = new ThemedButton(ThemeEditorTexts.ResetColor, _ButtonResetColor_Click);
		_ButtonResetAll = new ThemedButton(ThemeEditorTexts.ResetAll, _ButtonResetAll_Click);
		_LabelInfo = new Label() { Text = ThemeEditorTexts.BuiltIn, Wrap = WrapMode.Word };

		TableLayout fields = new() { Spacing = new Size(_GAP * 2, _GAP) };
		fields.Rows.Add(new TableRow(label(ThemeEditorTexts.Name, _TextName.TextBox), new TableCell(_TextName, true)));
		fields.Rows.Add(new TableRow(label(ThemeEditorTexts.Base, _ComboBase), new TableCell(_ComboBase, true)));

		TableLayout middle = new() { Spacing = new Size(0, _GAP) };
		middle.Rows.Add(fields);
		middle.Rows.Add(label(ThemeEditorTexts.Colors, _ListColors));
		middle.Rows.Add(new TableRow(_ListColors) { ScaleHeight = true });
		middle.Rows.Add(new TableLayout(new TableRow(_ButtonChange, _ButtonResetColor, _ButtonResetAll, null)) { Spacing = new Size(_GAP, 0) });
		middle.Rows.Add(_LabelInfo);

		TableLayout body = new(new TableRow(left, new TableCell(middle, true), _CreatePreview())) { Padding = new Padding(_MARGIN, _MARGIN, _MARGIN, 0), Spacing = new Size(_MARGIN, 0) };

		_ButtonOk = new ThemedButton(ThemeEditorTexts.Ok, _ButtonOk_Click) { IsDefault = true };
		_ButtonCancel = new ThemedButton(ThemeEditorTexts.Cancel, (s, e) => Close(DialogResult.Cancel)) { IsCancel = true };
		_ButtonOk.Width = Math.Max(_BUTTON_WIDTH, _ButtonOk.MinimumSize.Width);
		_ButtonCancel.Width = Math.Max(_BUTTON_WIDTH, _ButtonCancel.MinimumSize.Width);
		TableLayout footer = new(new TableRow(new TableCell(null, true), _ButtonOk, _ButtonCancel)) { Padding = _MARGIN, Spacing = new Size(_GAP, 0) };

		Content = new TableLayout(new TableRow(body) { ScaleHeight = true }, footer);

		_FillColors();
		_FillThemes(ThemeManager.Theme);

		_ListThemes.SelectedIndexChanged += _ListThemes_SelectedIndexChanged;
		_TextName.TextChanged += _TextName_TextChanged;
		_ComboBase.SelectedIndexChanged += _ComboBase_SelectedIndexChanged;
		_ListColors.SelectedItemChanged += _ListColors_SelectedItemChanged;
		_ListColors.Activated += _ListColors_Activated;
		_ListColors.KeyDown += _ListColors_KeyDown;

		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a name for a new theme that is not used yet.</summary>
	/// <param name="format">Format with a placeholder for a number or a name.</param>
	/// <param name="argument">Name for the placeholder, NULL to insert a number.</param>
	/// <returns>Returns the name.</returns>
	private static string _GetUnusedName(string format, string? argument)
	{
		HashSet<string> used = new(ThemeManager.Themes.Select(m => m.Name), StringComparer.CurrentCultureIgnoreCase);

		if(argument is not null)
		{
			string rval = string.Format(format, argument);
			if(!used.Contains(rval)) { return rval; }
			format = (rval + " {0}");
		}

		for(int i = 1; ; i++)
		{
			string rval = string.Format(format, i);
			if(!used.Contains(rval)) { return rval; }
		}
	}


	/// <summary>Converts a color to a text.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the text, for example <c>#2B2B2B</c>, with alpha for transparent colors.</returns>
	private static string _ColorToText(Color color)
	{
		return ((color.Ab == 255) ? $"#{color.Rb:X2}{color.Gb:X2}{color.Bb:X2}" : $"#{color.Ab:X2}{color.Rb:X2}{color.Gb:X2}{color.Bb:X2}");
	}


	/// <summary>Converts a file filter in the format of Windows file dialogs to the filters of a file dialog.</summary>
	/// <param name="dialog">File dialog.</param>
	/// <param name="filter">Filter, for example <c>Theme files (*.theme)|*.theme|All files (*.*)|*.*</c>.</param>
	private static void _SetFilters(FileDialog dialog, string filter)
	{
		string[] parts = filter.Split('|');
		for(int i = 0; (i + 1) < parts.Length; i += 2)
		{
			string[] extensions = parts[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
											  .Select(m => (((m == "*.*") || (m == "*")) ? string.Empty : (m.StartsWith('*') ? m.Substring(1) : m)))
											  .ToArray();
			dialog.Filters.Add(new FileFilter(parts[i], extensions));
		}
	}


	/// <summary>Creates the preview.</summary>
	/// <returns>Returns the group box with the themed controls.</returns>
	private static Control _CreatePreview()
	{
		ThemedComboBox combo = new();
		combo.Items.Add(new ThemedListItem(ThemeEditorTexts.PreviewComboBox));
		combo.SelectedIndex = 0;

		ListBox list = new() { Height = 80 };
		for(int i = 1; i <= 4; i++) { list.Items.Add((i == 2) ? ThemeEditorTexts.PreviewSelectedItem : string.Format(ThemeEditorTexts.PreviewItem, i)); }
		list.SelectedIndex = 1;

		ThemedTabControl tabs = new() { Height = 120 };
		tabs.Pages.Add(new ThemedTabPage(ThemeEditorTexts.PreviewPage, new TableLayout(new ThemedTextBox(ThemeEditorTexts.PreviewDisabledText) { Enabled = false }, null) { Padding = 8 }));
		tabs.Pages.Add(new ThemedTabPage(ThemeEditorTexts.PreviewOtherPage));

		TableLayout content = new() { Padding = _MARGIN, Spacing = new Size(_GAP, _GAP + 2) };
		content.Rows.Add(new Label() { Text = ThemeEditorTexts.PreviewLabel });
		content.Rows.Add(new ThemedTextBox(ThemeEditorTexts.PreviewTextBox));
		content.Rows.Add(combo);
		content.Rows.Add(new TableLayout(new TableRow(new ThemedCheckBox(ThemeEditorTexts.PreviewCheckBox) { Checked = true }, new ThemedRadioButton(ThemeEditorTexts.PreviewOption) { Checked = true }, null)) { Spacing = new Size(_MARGIN * 2, 0) });
		content.Rows.Add(new TableLayout(new TableRow(new TableCell(new ThemedButton(ThemeEditorTexts.PreviewButton), true), new TableCell(new ThemedButton(ThemeEditorTexts.PreviewDisabled) { Enabled = false }, true))) { Spacing = new Size(_GAP, 0) });
		content.Rows.Add(new ProgressMeter() { Value = 60, Height = 20 });
		content.Rows.Add(list);
		content.Rows.Add(tabs);
		content.Rows.Add(new LinkButton() { Text = ThemeEditorTexts.PreviewLink });
		content.Rows.Add(null);

		return new ThemedGroupBox(ThemeEditorTexts.Preview, content) { Width = _PREVIEW_WIDTH };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Fills the theme list and makes the selected theme the theme of the application.</summary>
	/// <param name="selected">Theme to select.</param>
	private void _FillThemes(Theme selected)
	{
		_Filling = true;
		_ThemeList.Clear();
		_ThemeList.AddRange(ThemeManager.Themes);
		_ListThemes.Items.Clear();
		foreach(Theme i in _ThemeList) { _ListThemes.Items.Add(ThemeSelectorTexts.GetName(i)); }

		int index = _ThemeList.IndexOf(selected);
		_ListThemes.SelectedIndex = ((index >= 0) ? index : 0);
		_Filling = false;

		ThemeManager.Theme = _SelectedTheme;
		_ShowTheme();
	}


	/// <summary>Creates the items of the color list.</summary>
	private void _FillColors()
	{
		TreeGridItemCollection items = new();

		foreach((Func<string> text, ThemeColor[] roles) in _Groups)
		{
			TreeGridItem group = new() { Values = new object?[] { null, text(), string.Empty, string.Empty }, Expanded = true };
			foreach(ThemeColor i in roles)
			{
				TreeGridItem item = new() { Values = new object?[] { null, ThemeEditorTexts._GetRoleName(i), string.Empty, string.Empty }, Tag = i };
				group.Children.Add(item);
				_ColorItems.Add(item);
			}
			items.Add(group);
		}

		_ListColors.DataStore = items;
	}


	/// <summary>Shows the selected theme: name, base theme and colors.</summary>
	private void _ShowTheme()
	{
		Theme theme = _SelectedTheme;
		bool custom = !theme.IsBuiltIn;

		_Filling = true;
		_TextName.Text = (custom ? theme.Name : ThemeSelectorTexts.GetName(theme));
		_TextName.ReadOnly = !custom;

		_BaseList.Clear();
		_ComboBase.Items.Clear();
		if(custom)
		{
			_BaseList.AddRange(ThemeManager.Themes.Where(m => !m.DependsOn(theme)));
			foreach(Theme i in _BaseList) { _ComboBase.Items.Add(ThemeSelectorTexts.GetName(i)); }
			_ComboBase.SelectedIndex = ((theme.Base is null) ? -1 : _BaseList.IndexOf(theme.Base));
		}
		_ComboBase.Enabled = custom;
		_Filling = false;

		_ButtonRemove.Enabled = _ButtonExport.Enabled = _ButtonResetAll.Enabled = custom;
		_LabelInfo.Visible = !custom;

		_ShowColors();
	}


	/// <summary>Shows the colors of the selected theme.</summary>
	/// <remarks>The rows are reloaded one by one; reloading all data would scroll the list back to the top.</remarks>
	private void _ShowColors()
	{
		Theme theme = _SelectedTheme;
		ITreeGridItem? selected = _ListColors.SelectedItem;

		_Filling = true;
		foreach(TreeGridItem i in _ColorItems)
		{
			ThemeColor role = (ThemeColor) i.Tag;
			Color color = theme[role];

			i.Values[0] = _GetSwatch(role, color);
			i.Values[2] = _ColorToText(color);
			i.Values[3] = (theme.GetValue(role).HasValue ? ThemeEditorTexts.IsSet : string.Empty);
			_ListColors.ReloadItem(i, false);
		}
		if((selected is not null) && (_ListColors.SelectedItem != selected)) { _ListColors.SelectedItem = selected; }
		_Filling = false;

		_UpdateColorButtons();
	}


	/// <summary>Draws the color square of a role.</summary>
	/// <param name="role">Color role.</param>
	/// <param name="color">Color.</param>
	/// <returns>Returns the image.</returns>
	private Image _GetSwatch(ThemeColor role, Color color)
	{
		Bitmap rval = new(_SWATCH_SIZE, _SWATCH_SIZE, PixelFormat.Format32bppRgba);
		using(Graphics g = new(rval))
		{
			g.AntiAlias = false;
			g.FillRectangle(color, 1f, 1f, _SWATCH_SIZE - 2f, _SWATCH_SIZE - 2f);
			g.DrawRectangle(Colors.Gray, 1.5f, 1.5f, _SWATCH_SIZE - 3f, _SWATCH_SIZE - 3f);
		}

		if(_Swatches.TryGetValue(role, out Image? old)) { old.Dispose(); }
		_Swatches[role] = rval;

		return rval;
	}


	/// <summary>Enables the buttons for the selected color.</summary>
	private void _UpdateColorButtons()
	{
		bool custom = !_SelectedTheme.IsBuiltIn;
		ThemeColor? role = _SelectedRole;

		_ButtonChange.Enabled = (custom && role.HasValue);
		_ButtonResetColor.Enabled = (custom && (role is ThemeColor r) && _SelectedTheme.GetValue(r).HasValue);
	}


	/// <summary>Lets the user choose the color of the selected role.</summary>
	private void _ChangeColor()
	{
		if(_SelectedTheme.IsBuiltIn || (_SelectedRole is not ThemeColor role)) { return; }

		_ColorDialog.Color = _SelectedTheme[role];
		_ColorDialog.Title = ThemeEditorTexts._GetRoleName(role);
		if(_ColorDialog.ShowDialog(this) != DialogResult.Ok) { return; }

		_SelectedTheme.SetValue(role, _ColorDialog.Color);
		_ShowColors();
	}


	/// <summary>Resets the color of the selected role to the color of the base theme.</summary>
	private void _ResetColor()
	{
		if(_SelectedTheme.IsBuiltIn || (_SelectedRole is not ThemeColor role)) { return; }

		_SelectedTheme.SetValue(role, null);
		_ShowColors();
	}


	/// <summary>Adds a theme, makes it the selected theme and selects its name.</summary>
	/// <param name="theme">Theme.</param>
	private void _AddTheme(Theme theme)
	{
		ThemeManager.Add(theme);
		_FillThemes(theme);
		_TextName.TextBox.Focus();
		_TextName.TextBox.SelectAll();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Restores the custom themes and the theme of the application as they were when the dialog has been opened.</summary>
	internal void _Restore()
	{
		foreach(_SavedTheme i in _OriginalThemes)
		{
			Theme root = i.Theme.Base!;
			while(!root.IsBuiltIn) { root = root.Base!; }
			i.Theme.Base = root;
		}
		foreach(_SavedTheme i in _OriginalThemes)
		{
			if(!ThemeManager.CustomThemes.Contains(i.Theme)) { ThemeManager.Add(i.Theme); }
		}
		foreach(_SavedTheme i in _OriginalThemes)
		{
			i.Theme.CopyFrom(i.Copy);
			i.Theme.Name = i.Name;
		}
		foreach(Theme i in ThemeManager.CustomThemes.Except(_OriginalThemes.Select(m => m.Theme)).ToArray()) { ThemeManager.Remove(i); }

		ThemeManager.Theme = _OriginalTheme;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the selected theme.</summary>
	private Theme _SelectedTheme
	{
		get
		{
			int index = _ListThemes.SelectedIndex;
			return (((index >= 0) && (index < _ThemeList.Count)) ? _ThemeList[index] : ThemeManager.Theme);
		}
	}


	/// <summary>Gets the selected color role, NULL if none is selected.</summary>
	private ThemeColor? _SelectedRole
	{
		get { return (((_ListColors.SelectedItem as TreeGridItem)?.Tag is ThemeColor rval) ? rval : null); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if OK saves the themes and the selected theme.</summary>
	public bool SaveOnOk
	{
		get; set;
	} = false;


	/// <summary>Gets the selected theme, which is the theme of the application while the dialog is open.</summary>
	public Theme SelectedTheme
	{
		get { return _SelectedTheme; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows the dialog.</summary>
	/// <param name="parent">Control whose window owns the dialog, NULL for the active window.</param>
	/// <returns>Returns <see cref="DialogResult.Ok"/> if the dialog has been closed with OK, otherwise <see cref="DialogResult.Cancel"/>.</returns>
	public DialogResult ShowDialog(Control? parent = null)
	{
		Window? owner = ThemedMessageBox._GetOwner(parent);
		DialogResult rval = ((owner is null) ? ShowModal() : ShowModal(owner));

		return ((rval == DialogResult.Ok) ? rval : DialogResult.Cancel);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the SelectedIndexChanged event of the theme list: makes the theme the theme of the application.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ListThemes_SelectedIndexChanged(object? sender, EventArgs e)
	{
		if(_Filling || (_ListThemes.SelectedIndex < 0)) { return; }

		ThemeManager.Theme = _SelectedTheme;
		_ShowTheme();
	}


	/// <summary>Handles the TextChanged event of the name text box: renames the theme.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _TextName_TextChanged(object? sender, EventArgs e)
	{
		Theme theme = _SelectedTheme;
		if(_Filling || theme.IsBuiltIn || string.IsNullOrWhiteSpace(_TextName.Text)) { return; }

		theme.Name = _TextName.Text.Trim();

		int index = _ListThemes.SelectedIndex;
		_Filling = true;
		_ListThemes.Items[index] = new ListItem() { Text = theme.Name };
		_ListThemes.SelectedIndex = index;
		_Filling = false;
	}


	/// <summary>Handles the SelectedIndexChanged event of the base theme list.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ComboBase_SelectedIndexChanged(object? sender, EventArgs e)
	{
		Theme theme = _SelectedTheme;
		int index = _ComboBase.SelectedIndex;
		if(_Filling || theme.IsBuiltIn || (index < 0) || (index >= _BaseList.Count)) { return; }

		theme.Base = _BaseList[index];
		_ShowColors();
	}


	/// <summary>Handles the SelectedItemChanged event of the color list.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ListColors_SelectedItemChanged(object? sender, EventArgs e)
	{
		if(!_Filling) { _UpdateColorButtons(); }
	}


	/// <summary>Handles the Activated event of the color list (double click or Enter): changes the color.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ListColors_Activated(object? sender, TreeGridViewItemEventArgs e)
	{
		_ChangeColor();
	}


	/// <summary>Handles the KeyDown event of the color list: F2 and Space change the color, Delete resets it.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ListColors_KeyDown(object? sender, KeyEventArgs e)
	{
		if(e.KeyData == Keys.Delete)
		{
			_ResetColor();
			e.Handled = true;
		}
		else if((e.KeyData == Keys.F2) || (e.KeyData == Keys.Space))
		{
			_ChangeColor();
			e.Handled = true;
		}
	}


	/// <summary>Handles the Click event of the button "New": creates a theme based on the selected theme.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonNew_Click(object? sender, EventArgs e)
	{
		_AddTheme(new Theme(_GetUnusedName(ThemeEditorTexts.NewThemeName, null), _SelectedTheme));
	}


	/// <summary>Handles the Click event of the button "Copy": copies the selected theme.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonCopy_Click(object? sender, EventArgs e)
	{
		_AddTheme(_SelectedTheme.Copy(_GetUnusedName(ThemeEditorTexts.CopyName, ThemeSelectorTexts.GetName(_SelectedTheme))));
	}


	/// <summary>Handles the Click event of the button "Remove": removes the selected theme.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonRemove_Click(object? sender, EventArgs e)
	{
		Theme theme = _SelectedTheme;
		if(theme.IsBuiltIn) { return; }

		ThemeManager.Remove(theme);
		_FillThemes(ThemeManager.Theme);
	}


	/// <summary>Handles the Click event of the button "Import".</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonImport_Click(object? sender, EventArgs e)
	{
		using OpenFileDialog dialog = new();
		_SetFilters(dialog, ThemeEditorTexts.FileFilter);
		if(dialog.ShowDialog(this) != DialogResult.Ok) { return; }

		Theme theme;
		try
		{
			theme = Theme.Import(dialog.FileName);
		}
		catch(Exception ex)
		{
			ThemedMessageBox.Show(this, string.Format(ThemeEditorTexts.ImportFailed, ex.Message), Title, MessageBoxButtons.OK, MessageBoxType.Error);
			return;
		}

		_AddTheme(theme);
	}


	/// <summary>Handles the Click event of the button "Export".</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonExport_Click(object? sender, EventArgs e)
	{
		Theme theme = _SelectedTheme;
		if(theme.IsBuiltIn) { return; }

		using SaveFileDialog dialog = new() { FileName = (theme.Name + ".theme") };
		_SetFilters(dialog, ThemeEditorTexts.FileFilter);
		if(dialog.ShowDialog(this) != DialogResult.Ok) { return; }

		try
		{
			theme.Export(dialog.FileName);
		}
		catch(Exception ex) { ThemedMessageBox.Show(this, ex.Message, Title, MessageBoxButtons.OK, MessageBoxType.Error); }
	}


	/// <summary>Handles the Click event of the button "Change".</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonChange_Click(object? sender, EventArgs e)
	{
		_ChangeColor();
	}


	/// <summary>Handles the Click event of the button "Reset color".</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonResetColor_Click(object? sender, EventArgs e)
	{
		_ResetColor();
	}


	/// <summary>Handles the Click event of the button "Reset all": resets all colors of the theme.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonResetAll_Click(object? sender, EventArgs e)
	{
		if(_SelectedTheme.IsBuiltIn) { return; }

		_SelectedTheme.Reset();
		_ShowColors();
	}


	/// <summary>Handles the Click event of the OK button: keeps the changes and saves them if requested.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonOk_Click(object? sender, EventArgs e)
	{
		_Kept = true;
		if(SaveOnOk) { ThemeManager.Save(); }

		Close(DialogResult.Ok);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Dialog                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnClosed(EventArgs e)
	{
		if(!_Kept) { _Restore(); }
		_Kept = true;

		base.OnClosed(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			foreach(Image i in _Swatches.Values) { i.Dispose(); }
			_Swatches.Clear();
		}

		base.Dispose(disposing);
	}
}
