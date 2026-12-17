namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements a check box that draws itself with the colors of a theme.</summary>
/// <remarks><para>The check box is drawn with a rounded box and a drawn check mark, or as a switch (<see cref="DisplayStyle"/>), in the colors
///          of its color table (<see cref="ThemedControlBase{T}.Colors"/>). A switch moves its knob with a short animation.</para>
///          <para>The check state is <see cref="Checked"/>: <c>true</c>, <c>false</c> or, with <see cref="ThreeState"/>, NULL for
///          indeterminate, like the Eto <see cref="CheckBox"/>.</para></remarks>
public class ThemedCheckBox: ThemedControlBase<ThemedToggleColors>, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Duration of the switch animation in seconds.</summary>
	private const double _ANIMATION_DURATION = 0.12;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Check state.</summary>
	private bool? _Checked = false;

	/// <summary>Style.</summary>
	private ThemedCheckBoxStyle _Style = ThemedCheckBoxStyle.BOX;

	/// <summary>Current position of the knob of the switch.</summary>
	private float _Position = 0f;

	/// <summary>Position of the knob at the start of the animation.</summary>
	private float _AnimationStart = 0f;

	/// <summary>Time when the animation started.</summary>
	private DateTime _AnimationTime = DateTime.MinValue;

	/// <summary>Timer of the switch animation, NULL if it has not been created.</summary>
	private UITimer? _Timer = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedCheckBox(): base(new ThemedToggleColors())
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	public ThemedCheckBox(string text): this()
	{
		Text = text;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the position of the knob for a check state.</summary>
	/// <param name="check">Check state.</param>
	/// <returns>Returns 0 for unchecked, 1 for checked and 0.5 for indeterminate.</returns>
	private static float _GetTarget(bool? check)
	{
		return check switch
		{
			true => 1f,
			false => 0f,
			_ => 0.5f
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Starts the animation of the switch to the current check state.</summary>
	private void _Animate()
	{
		if((_Style != ThemedCheckBoxStyle.SWITCH) || !Loaded)
		{
			_Position = _GetTarget(_Checked);
			return;
		}

		_AnimationStart = _Position;
		_AnimationTime = DateTime.UtcNow;
		if(_Timer is null)
		{
			_Timer = new UITimer() { Interval = 0.015 };
			_Timer.Elapsed += _Timer_Elapsed;
		}
		_Timer.Start();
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

	/// <summary>Gets or sets the check state.</summary>
	/// <remarks>NULL is the indeterminate state; it is only set by the user if <see cref="ThreeState"/> is <c>true</c>.</remarks>
	public bool? Checked
	{
		get { return _Checked; }
		set
		{
			if(value == _Checked) { return; }

			_Checked = value;
			_Animate();
			Invalidate();
			OnCheckedChanged(EventArgs.Empty);
		}
	}


	/// <summary>Gets or sets if the user can set the indeterminate state.</summary>
	public bool ThreeState
	{
		get; set;
	}


	/// <summary>Gets or sets how the check box shows its check state.</summary>
	/// <remarks>In Windows Forms, this property is called <c>Style</c>; Eto uses <c>Widget.Style</c> for styles.</remarks>
	public ThemedCheckBoxStyle DisplayStyle
	{
		get { return _Style; }
		set
		{
			if(value == _Style) { return; }

			_Style = value;
			_Position = _GetTarget(_Checked);
			_UpdateSize();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Elapsed event of the animation timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Timer_Elapsed(object? sender, EventArgs e)
	{
		float target = _GetTarget(_Checked);
		double progress = Math.Clamp((DateTime.UtcNow - _AnimationTime).TotalSeconds / _ANIMATION_DURATION, 0.0, 1.0);
		double eased = (1.0 - Math.Pow(1.0 - progress, 3.0));

		_Position = (float) (_AnimationStart + ((target - _AnimationStart) * eased));
		if(progress >= 1.0)
		{
			_Position = target;
			_Timer?.Stop();
		}
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = ((_Style == ThemedCheckBoxStyle.SWITCH) ? _AccessibleRole.SWITCH : _AccessibleRole.CHECK_BOX);
		rval._Checkable = true;
		rval._Checked = _Checked;
		rval._Toggle = _OnActivate;
		rval._Invoke = null;

		return rval;
	}



	/// <inheritdoc/>
	protected override Size _Measure()
	{
		string text = _ControlRenderer._StripMnemonic(Text);
		SizeF textSize = _ControlRenderer._MeasureText(Font, text);
		SizeF glyph = ((_Style == ThemedCheckBoxStyle.SWITCH) ? new SizeF(_ControlRenderer._SWITCH_WIDTH, _ControlRenderer._SWITCH_HEIGHT) : new SizeF(_ControlRenderer._GLYPH_SIZE, _ControlRenderer._GLYPH_SIZE));
		float width = (glyph.Width + 2f + ((text.Length == 0) ? 0f : (_ControlRenderer._GLYPH_GAP + textSize.Width + 2f)));

		return new Size((int) Math.Ceiling(width), (int) Math.Ceiling(Math.Max(glyph.Height + 2f, textSize.Height + 2f)));
	}


	/// <inheritdoc/>
	protected override void _OnActivate()
	{
		Checked = _Checked switch
		{
			false => true,
			true => (ThreeState ? null : false),
			_ => false
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		float? position = ((_Style == ThemedCheckBoxStyle.SWITCH) ? _Position : null);
		_ControlRenderer._PaintToggle(e.Graphics, Size, Font, _ControlRenderer._StripMnemonic(Text), Colors, _GetParentBack(), _Checked, false, Enabled, _States, position, TextDirection.IsRightToLeft(this));
		base.OnPaint(e);
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing && (_Timer is not null))
		{
			_Timer.Stop();
			_Timer.Elapsed -= _Timer_Elapsed;
			_Timer.Dispose();
			_Timer = null;
		}
		base.Dispose(disposing);
	}
}
