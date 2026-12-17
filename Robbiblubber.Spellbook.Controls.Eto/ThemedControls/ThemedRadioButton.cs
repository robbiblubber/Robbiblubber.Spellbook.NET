namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements a radio button that draws itself with the colors of a theme.</summary>
/// <remarks><para>The radio button is drawn in the colors of its color table (<see cref="ThemedControlBase{T}.Colors"/>), which it
///          shares with <see cref="ThemedCheckBox"/>.</para>
///          <para>Radio buttons in the same container form a group: checking one unchecks the others. With <see cref="GroupName"/>,
///          the group consists of all radio buttons of the window with the same group name instead.</para></remarks>
public class ThemedRadioButton: ThemedControlBase<ThemedToggleColors>, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Check state.</summary>
	private bool _Checked = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedRadioButton(): base(new ThemedToggleColors())
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	/// <param name="groupName">Group name, NULL for the group of the container.</param>
	public ThemedRadioButton(string text, string? groupName = null): this()
	{
		Text = text;
		GroupName = groupName;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets all radio buttons in a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the radio buttons.</returns>
	private static IEnumerable<ThemedRadioButton> _Find(Control control)
	{
		if(control is ThemedRadioButton radio) { yield return radio; }
		if(control is not Container container) { yield break; }

		foreach(Control i in container.VisualControls)
		{
			foreach(ThemedRadioButton j in _Find(i)) { yield return j; }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the other radio buttons of the group.</summary>
	/// <returns>Returns the radio buttons.</returns>
	private IEnumerable<ThemedRadioButton> _GetGroup()
	{
		if(GroupName is not null)
		{
			Control? root = ParentWindow;
			if(root is null) { return Array.Empty<ThemedRadioButton>(); }
			return _Find(root).Where(m => (m != this) && (m.GroupName == GroupName));
		}

		if(Parent is not Container parent) { return Array.Empty<ThemedRadioButton>(); }
		return parent.VisualControls.OfType<ThemedRadioButton>().Where(m => (m != this) && (m.GroupName is null));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="CheckedChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnCheckedChanged(EventArgs e)
	{
		CheckedChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the check state has changed.</summary>
	public event EventHandler<EventArgs>? CheckedChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if the radio button is checked.</summary>
	/// <remarks>Checking the radio button unchecks the other radio buttons of its group.</remarks>
	public bool Checked
	{
		get { return _Checked; }
		set
		{
			if(value == _Checked) { return; }

			_Checked = value;
			if(value)
			{
				foreach(ThemedRadioButton i in _GetGroup().ToArray()) { i.Checked = false; }
			}
			Invalidate();
			OnCheckedChanged(EventArgs.Empty);
		}
	}


	/// <summary>Gets or sets the group name.</summary>
	/// <remarks>NULL groups the radio button with the other radio buttons without group name in the same container.</remarks>
	public string? GroupName
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = _AccessibleRole.RADIO_BUTTON;
		rval._Checkable = true;
		rval._Checked = _Checked;
		rval._Selectable = true;
		rval._Selected = _Checked;
		rval._Select = _OnActivate;
		rval._Invoke = null;

		return rval;
	}



	/// <inheritdoc/>
	protected override Size _Measure()
	{
		string text = _ControlRenderer._StripMnemonic(Text);
		SizeF textSize = _ControlRenderer._MeasureText(Font, text);
		float width = (_ControlRenderer._GLYPH_SIZE + 2f + ((text.Length == 0) ? 0f : (_ControlRenderer._GLYPH_GAP + textSize.Width + 2f)));

		return new Size((int) Math.Ceiling(width), (int) Math.Ceiling(Math.Max(_ControlRenderer._GLYPH_SIZE + 2f, textSize.Height + 2f)));
	}


	/// <inheritdoc/>
	protected override void _OnActivate()
	{
		Checked = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		_ControlRenderer._PaintToggle(e.Graphics, Size, Font, _ControlRenderer._StripMnemonic(Text), Colors, _GetParentBack(), _Checked, true, Enabled, _States, null, TextDirection.IsRightToLeft(this));
		base.OnPaint(e);
	}
}
