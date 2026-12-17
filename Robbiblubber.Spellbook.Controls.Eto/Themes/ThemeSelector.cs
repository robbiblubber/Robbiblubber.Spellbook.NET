namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This control lets the user select a theme.</summary>
/// <remarks><para>The selector is a drop-down list of the built-in and the custom themes, each with a small color sample, and an optional
///          link that opens the <see cref="ThemeEditorDialog"/>. It follows <see cref="ThemeManager.ThemesChanged"/>, so new, renamed
///          and removed themes appear at once. With <see cref="AutoApply"/> (the default), the selected theme is the theme of the
///          application: selecting a theme sets <see cref="ThemeManager.Theme"/>, and the selector follows when the theme of the
///          application changes elsewhere. Without <see cref="AutoApply"/>, the application reads <see cref="SelectedTheme"/>, for
///          example when a settings dialog is closed with OK.</para>
///          <para>The names of the built-in themes and the link text come from <see cref="ThemeSelectorTexts"/>.</para></remarks>
public class ThemeSelector: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Size of the color samples.</summary>
	private const int _SAMPLE_SIZE = 16;

	/// <summary>Gap between the list and the link.</summary>
	private const int _LINK_GAP = 8;

	/// <summary>Default width.</summary>
	private const int _DEFAULT_WIDTH = 260;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Drop-down list.</summary>
	private readonly ThemedComboBox _Combo;

	/// <summary>Link that opens the theme editor.</summary>
	private readonly LinkButton _Link;

	/// <summary>Cell of the link.</summary>
	private readonly TableCell _LinkCell;

	/// <summary>Color samples owned by the control.</summary>
	private readonly List<Image> _Samples = new();

	/// <summary>Selected theme, NULL for the theme of the application.</summary>
	private Theme? _SelectedTheme = null;

	/// <summary>Theme that has been reported as selected theme last.</summary>
	private Theme? _Shown = null;

	/// <summary>Link text, NULL for the text from <see cref="ThemeSelectorTexts.Customize"/>.</summary>
	private string? _EditorLinkText = null;

	/// <summary>Determines if the list is being filled.</summary>
	private bool _Filling = false;

	/// <summary>Determines if the selector sets the theme of the application.</summary>
	private bool _Applying = false;

	/// <summary>Determines if the control listens to the theme manager.</summary>
	private bool _Subscribed = false;

	/// <summary>Determines if the link that opens the theme editor is shown.</summary>
	private bool _ShowEditorLink = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemeSelector()
	{
		_Combo = new ThemedComboBox();
		_Combo.SelectionChangeCommitted += _Combo_SelectionChangeCommitted;

		_Link = new LinkButton() { Text = ThemeSelectorTexts.Customize };
		_Link.Click += _Link_Click;

		_LinkCell = new TableCell(new TableLayout(new TableRow() { ScaleHeight = true }, _Link, new TableRow() { ScaleHeight = true }) { Padding = new Padding(_LINK_GAP, 0, 0, 0) });
		Content = new TableLayout(new TableRow(new TableCell(_Combo, true), _LinkCell));
		Width = _DEFAULT_WIDTH;

		_Fill();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the color sample of a theme.</summary>
	/// <param name="theme">Theme.</param>
	/// <returns>Returns the image.</returns>
	/// <remarks>The sample shows the window background with a field, framed in the field border color, and a bar in the accent
	///          color.</remarks>
	private static Image _CreateSample(Theme theme)
	{
		const int SIZE = _SAMPLE_SIZE;
		Bitmap rval = new(SIZE, SIZE, PixelFormat.Format32bppRgba);

		using(Graphics g = new(rval))
		{
			g.AntiAlias = false;
			g.FillRectangle(theme[ThemeColor.BACK], 0f, 0f, SIZE, SIZE);

			const int INSET = 3;
			g.FillRectangle(theme[ThemeColor.FIELD_BACK], INSET, INSET, SIZE - (2 * INSET), (SIZE / 2) - INSET);
			g.FillRectangle(theme[ThemeColor.ACCENT], INSET, (SIZE / 2) + 1, SIZE - (2 * INSET), Math.Max(2, (SIZE / 2) - INSET - 1));
			g.DrawRectangle(theme[ThemeColor.FIELD_BORDER], 0.5f, 0.5f, SIZE - 1f, SIZE - 1f);
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the theme that the selector shows.</summary>
	/// <returns>Returns the selected theme, or the theme of the application if no theme has been selected.</returns>
	private Theme _GetShownTheme()
	{
		if((_SelectedTheme is not null) && ThemeManager.Themes.Contains(_SelectedTheme)) { return _SelectedTheme; }

		return ThemeManager.Theme;
	}


	/// <summary>Fills the list with the themes and selects the shown theme.</summary>
	private void _Fill()
	{
		_Filling = true;
		try
		{
			Theme shown = _GetShownTheme();
			_Combo.Items.Clear();
			foreach(Image i in _Samples) { i.Dispose(); }
			_Samples.Clear();

			foreach(Theme i in ThemeManager.Themes)
			{
				Image sample = _CreateSample(i);
				_Samples.Add(sample);
				_Combo.Items.Add(new ThemedListItem(ThemeSelectorTexts.GetName(i), sample) { Tag = i });
			}
			_Select(shown);
		}
		finally
		{
			_Filling = false;
		}
	}


	/// <summary>Selects the item of a theme in the list.</summary>
	/// <param name="theme">Theme.</param>
	private void _Select(Theme theme)
	{
		for(int i = 0; i < _Combo.Items.Count; i++)
		{
			if((_Combo.Items[i] as ThemedListItem)?.Tag == theme)
			{
				if(_Combo.SelectedIndex != i) { _Combo.SelectedIndex = i; }
				return;
			}
		}
		_Combo.SelectedIndex = -1;
	}


	/// <summary>Sets the selected theme.</summary>
	/// <param name="theme">Theme.</param>
	/// <param name="apply">Determines if the theme is applied with <see cref="AutoApply"/>.</param>
	private void _SetSelectedTheme(Theme theme, bool apply)
	{
		_SelectedTheme = theme;
		if(apply && AutoApply)
		{
			_Applying = true;
			try
			{
				ThemeManager.Theme = theme;
			}
			finally
			{
				_Applying = false;
			}
		}
		if(!_Filling) { _Select(theme); }

		_ReportChange();
	}


	/// <summary>Raises <see cref="SelectedThemeChanged"/> if the shown theme is not the theme that has been reported last.</summary>
	private void _ReportChange()
	{
		Theme shown = _GetShownTheme();
		if(shown == _Shown) { return; }

		bool first = (_Shown is null);
		_Shown = shown;
		if(!first) { OnSelectedThemeChanged(EventArgs.Empty); }
	}


	/// <summary>Starts to listen to the theme manager.</summary>
	private void _Subscribe()
	{
		if(_Subscribed) { return; }

		ThemeManager.ThemesChanged += _ThemeManager_ThemesChanged;
		ThemeManager.ThemeChanged += _ThemeManager_ThemeChanged;
		_Subscribed = true;
	}


	/// <summary>Stops listening to the theme manager.</summary>
	private void _Unsubscribe()
	{
		if(!_Subscribed) { return; }

		ThemeManager.ThemesChanged -= _ThemeManager_ThemesChanged;
		ThemeManager.ThemeChanged -= _ThemeManager_ThemeChanged;
		_Subscribed = false;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="SelectedThemeChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnSelectedThemeChanged(EventArgs e)
	{
		SelectedThemeChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selected theme has changed.</summary>
	public event EventHandler? SelectedThemeChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if the selected theme is the theme of the application.</summary>
	/// <remarks>If this property is set, selecting a theme sets <see cref="ThemeManager.Theme"/>, and the selector follows when the
	///          theme of the application changes. The default is <c>true</c>.</remarks>
	public bool AutoApply
	{
		get; set;
	} = true;


	/// <summary>Gets or sets the selected theme.</summary>
	/// <remarks>As long as no theme has been selected, this is the theme of the application. A theme that is removed from the theme
	///          manager is replaced by the theme of the application. With <see cref="AutoApply"/>, setting this property sets
	///          <see cref="ThemeManager.Theme"/>.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the theme is NULL.</exception>
	public Theme SelectedTheme
	{
		get { return _GetShownTheme(); }
		set
		{
			ArgumentNullException.ThrowIfNull(value);
			_SetSelectedTheme(value, true);
		}
	}


	/// <summary>Gets or sets if the link that opens the theme editor is shown.</summary>
	public bool ShowEditorLink
	{
		get { return _ShowEditorLink; }
		set
		{
			if(value == _ShowEditorLink) { return; }

			_ShowEditorLink = _Link.Visible = value;
			_LinkCell.Control.Visible = value;
		}
	}


	/// <summary>Gets or sets the text of the link that opens the theme editor, NULL or empty for the text from
	///          <see cref="ThemeSelectorTexts.Customize"/>.</summary>
	public string? EditorLinkText
	{
		get { return _EditorLinkText; }
		set
		{
			_EditorLinkText = (string.IsNullOrEmpty(value) ? null : value);
			_Link.Text = (_EditorLinkText ?? ThemeSelectorTexts.Customize);
		}
	}


	/// <summary>Gets or sets if the theme editor saves the themes when it is closed with OK.</summary>
	/// <remarks>See <see cref="ThemeEditorDialog.SaveOnOk"/>. The default is <c>false</c>.</remarks>
	public bool SaveOnEditorOk
	{
		get; set;
	} = false;


	/// <summary>Gets the drop-down list.</summary>
	public ThemedComboBox ComboBox
	{
		get { return _Combo; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reads the names of the built-in themes and the link text again from <see cref="ThemeSelectorTexts"/>, for example
	///          after the language of the user interface has changed.</summary>
	public void RefreshTexts()
	{
		_Link.Text = (_EditorLinkText ?? ThemeSelectorTexts.Customize);
		_Fill();
	}


	/// <summary>Opens the theme editor and selects the theme chosen in it.</summary>
	/// <returns>Returns <see cref="DialogResult.Ok"/> if the editor has been closed with OK, otherwise <see cref="DialogResult.Cancel"/>.</returns>
	/// <remarks>The editor makes the theme selected in it the theme of the application while it is open, and restores the previous
	///          theme on Cancel. On OK, the selector selects the theme chosen in the editor; without <see cref="AutoApply"/>, the theme
	///          of the application is set back to the theme it had before.</remarks>
	public DialogResult ShowEditor()
	{
		Theme previous = ThemeManager.Theme;

		if(!AutoApply) { ThemeManager.Theme = SelectedTheme; }
		using ThemeEditorDialog dialog = new() { SaveOnOk = SaveOnEditorOk };

		DialogResult rval = dialog.ShowDialog(this);
		if(rval == DialogResult.Ok) { _SetSelectedTheme(dialog.SelectedTheme, false); } else { rval = DialogResult.Cancel; }
		if(!AutoApply) { ThemeManager.Theme = (ThemeManager.Themes.Contains(previous) ? previous : Theme.AUTO); }

		_Fill();
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);

		_Subscribe();
		RefreshTexts();
		_ReportChange();
	}


	/// <inheritdoc/>
	protected override void OnUnLoad(EventArgs e)
	{
		_Unsubscribe();
		base.OnUnLoad(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			_Unsubscribe();
			_Combo.Items.Clear();
			foreach(Image i in _Samples) { i.Dispose(); }
			_Samples.Clear();
		}
		base.Dispose(disposing);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the SelectionChangeCommitted event of the drop-down list.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Combo_SelectionChangeCommitted(object? sender, EventArgs e)
	{
		if(_Filling || ((_Combo.SelectedItem as ThemedListItem)?.Tag is not Theme theme)) { return; }

		_SetSelectedTheme(theme, true);
	}


	/// <summary>Handles the Click event of the link.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Link_Click(object? sender, EventArgs e)
	{
		ShowEditor();
	}


	/// <summary>Handles the ThemesChanged event of the theme manager: lists new, renamed and removed themes.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ThemeManager_ThemesChanged(object? sender, EventArgs e)
	{
		if((_SelectedTheme is not null) && !ThemeManager.Themes.Contains(_SelectedTheme)) { _SelectedTheme = null; }
		_Fill();
		_ReportChange();
	}


	/// <summary>Handles the ThemeChanged event of the theme manager: follows the theme of the application with
	///          <see cref="AutoApply"/>, and shows changed colors in the samples.</summary>
	/// <remarks>When the selector sets the theme itself, the list is not filled again, so the items stay while the drop-down list
	///          closes.</remarks>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ThemeManager_ThemeChanged(object? sender, EventArgs e)
	{
		if(AutoApply) { _SelectedTheme = null; }
		if(!_Applying) { _Fill(); }
		_ReportChange();
	}
}
