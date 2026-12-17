namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements a group box that draws its frame and caption with the colors of a theme.</summary>
/// <remarks><para>The group box is a container: set <see cref="Panel.Content"/> to its content. It draws a rounded frame in the
///          separator color and the caption in the text color of its color table (<see cref="ThemedControlBase{T}.Colors"/>).</para>
///          <para>The padding of the content leaves room for the frame and the caption; it is calculated from the font and
///          <see cref="ContentPadding"/>.</para></remarks>
public class ThemedGroupBox: ThemedControlBase<ThemedGroupBoxColors>, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Padding of the content inside the frame.</summary>
	private Padding _ContentPadding = new(8);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedGroupBox(): base(new ThemedGroupBoxColors())
	{
		CanFocus = false;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Caption.</param>
	/// <param name="content">Content, NULL for none.</param>
	public ThemedGroupBox(string text, Control? content = null): this()
	{
		Text = text;
		Content = content;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Updates the padding of the content.</summary>
	private void _UpdatePadding()
	{
		int caption = (int) Math.Ceiling(_ControlRenderer._MeasureText(Font, "Xg").Height);
		bool rightToLeft = TextDirection.IsRightToLeft(this);

		Padding = new Padding((rightToLeft ? _ContentPadding.Right : _ContentPadding.Left) + 1, caption + _ContentPadding.Top, (rightToLeft ? _ContentPadding.Left : _ContentPadding.Right) + 1, _ContentPadding.Bottom + 1);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the padding of the content inside the frame.</summary>
	public Padding ContentPadding
	{
		get { return _ContentPadding; }
		set
		{
			_ContentPadding = value;
			_UpdatePadding();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedControlBase                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	private protected override _AccessibleElement _CreateAccessibleElement()
	{
		_AccessibleElement rval = base._CreateAccessibleElement();
		rval._Role = _AccessibleRole.GROUP;
		rval._Focused = false;
		rval._Invoke = null;

		return rval;
	}



	/// <inheritdoc/>
	protected override Size _Measure()
	{
		_UpdatePadding();

		SizeF caption = _ControlRenderer._MeasureText(Font, _ControlRenderer._StripMnemonic(Text));
		return new Size((int) Math.Ceiling(caption.Width + (2f * _ControlRenderer._CAPTION_INDENT) + 6f), (int) Math.Ceiling(caption.Height + 8f));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		_ControlRenderer._PaintGroupBox(e.Graphics, Size, Font, _ControlRenderer._StripMnemonic(Text), Colors, _GetParentBack(), Enabled, TextDirection.IsRightToLeft(this));
		base.OnPaint(e);
	}
}
