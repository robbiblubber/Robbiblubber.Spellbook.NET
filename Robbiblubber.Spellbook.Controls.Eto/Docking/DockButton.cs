namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;



/// <summary>This class implements a button in the handle of a pane.</summary>
/// <remarks>Buttons are declared with <see cref="DockButtonAttribute"/> on methods of a form, or added at run time with
///          <see cref="DockPanel.AddButton(Eto.Forms.Form, DockButton)"/>. The dock panel shows the buttons of the selected tab on the right of
///          the tab strip.</remarks>
public sealed class DockButton
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Image.</summary>
	private Image? _Image = null;

	/// <summary>Tool tip.</summary>
	private string? _ToolTip = null;

	/// <summary>Checked state.</summary>
	private bool _Checked = false;

	/// <summary>Enabled state.</summary>
	private bool _Enabled = true;

	/// <summary>Visibility.</summary>
	private bool _Visible = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="id">Identifier.</param>
	/// <param name="glyph">Symbol.</param>
	/// <param name="toolTip">Tool tip.</param>
	/// <param name="click">Click handler.</param>
	/// <exception cref="ArgumentException">Thrown when the identifier is empty.</exception>
	public DockButton(string id, DockGlyph glyph, string? toolTip = null, EventHandler<EventArgs>? click = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(id);

		Id = id;
		Glyph = glyph;
		_ToolTip = toolTip;
		if(click is not null) { Click += click; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the Changed event.</summary>
	private void _OnChanged()
	{
		_Changed?.Invoke(this, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Performs a click: toggles a checkable button and raises the Click event.</summary>
	internal void _PerformClick()
	{
		if(!(_Enabled && _Visible)) { return; }

		if(Checkable) { Checked = !Checked; }
		Click?.Invoke(this, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the appearance of the button has changed.</summary>
	internal event EventHandler? _Changed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the identifier.</summary>
	public string Id
	{
		get;
	}


	/// <summary>Gets the symbol.</summary>
	public DockGlyph Glyph
	{
		get;
	}


	/// <summary>Gets or sets an image that is shown instead of the symbol, NULL to show the symbol.</summary>
	public Image? Image
	{
		get { return _Image; }
		set
		{
			if(value == _Image) { return; }

			_Image = value;
			_OnChanged();
		}
	}


	/// <summary>Gets or sets the tool tip.</summary>
	public string? ToolTip
	{
		get { return _ToolTip; }
		set
		{
			if(value == _ToolTip) { return; }

			_ToolTip = value;
			_OnChanged();
		}
	}


	/// <summary>Gets or sets the position of the button; buttons with lower values are shown first.</summary>
	public int Order
	{
		get; set;
	} = 0;


	/// <summary>Gets or sets if the button toggles its <see cref="Checked"/> state when it is clicked.</summary>
	public bool Checkable
	{
		get; set;
	} = false;


	/// <summary>Gets or sets if the button is checked.</summary>
	public bool Checked
	{
		get { return _Checked; }
		set
		{
			if(value == _Checked) { return; }

			_Checked = value;
			_OnChanged();
		}
	}


	/// <summary>Gets or sets if the button is enabled.</summary>
	public bool Enabled
	{
		get { return _Enabled; }
		set
		{
			if(value == _Enabled) { return; }

			_Enabled = value;
			_OnChanged();
		}
	}


	/// <summary>Gets or sets if the button is visible.</summary>
	public bool Visible
	{
		get { return _Visible; }
		set
		{
			if(value == _Visible) { return; }

			_Visible = value;
			_OnChanged();
		}
	}


	/// <summary>Gets or sets user-defined data.</summary>
	public object? Tag
	{
		get; set;
	} = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the button has been clicked.</summary>
	public event EventHandler<EventArgs>? Click;
}
