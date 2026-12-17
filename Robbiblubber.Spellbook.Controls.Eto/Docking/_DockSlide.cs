namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the window in which a hidden pane slides out over the edge of a dock panel.</summary>
/// <remarks>A window is used instead of a control in the layout of the dock panel, so the pane can cover native controls on every
///          platform. The inner edge has a grip that resizes the pane.</remarks>
internal sealed class _DockSlide: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Grip                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the grip that resizes the pane.</summary>
	private sealed class _Grip: Drawable
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Position of the mouse in screen coordinates when resizing has started, NULL if the user is not resizing.</summary>
		private PointF? _Start = null;

		/// <summary>Size of the pane when resizing has started.</summary>
		private int _StartSize = 0;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="slide">Window.</param>
		public _Grip(_DockSlide slide)
		{
			Slide = slide;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the window.</summary>
		public _DockSlide Slide
		{
			get;
		}


		/// <summary>Gets if the user is resizing the pane.</summary>
		public bool Resizing
		{
			get { return (_Start is not null); }
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [override] Drawable                                                                                          //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.Clear(Slide._Dock.Colors._Get(DockPanelColors._Slot.BORDER_COLOR));
		}


		/// <inheritdoc/>
		protected override void OnMouseEnter(MouseEventArgs e)
		{
			base.OnMouseEnter(e);
			Cursor = (Slide._Vertical ? Cursors.VerticalSplit : Cursors.HorizontalSplit);
		}


		/// <inheritdoc/>
		protected override void OnMouseDown(MouseEventArgs e)
		{
			base.OnMouseDown(e);
			if((e.Buttons != MouseButtons.Primary) || (Slide._Group is not _DockGroup group)) { return; }

			_Start = Mouse.Position;
			_StartSize = (Slide._Vertical ? Slide.Width : Slide.Height);
			group._HiddenSize = _StartSize;
			CaptureMouse();
			e.Handled = true;
		}


		/// <inheritdoc/>
		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			if((_Start is not PointF start) || (Slide._Group is not _DockGroup group)) { return; }

			PointF delta = Mouse.Position - start;
			float change = Slide._Edge switch
			{
				DockArea.LEFT => delta.X,
				DockArea.RIGHT => -delta.X,
				DockArea.TOP => delta.Y,
				_ => -delta.Y
			};

			group._HiddenSize = (int) Math.Round(_StartSize + change);
			Slide._Dock._PlaceSlide();
		}


		/// <inheritdoc/>
		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			if(_Start is null) { return; }

			_Start = null;
			ReleaseMouseCapture();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Thickness of the grip.</summary>
	private const int _GRIP_SIZE = 5;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Grip.</summary>
	private readonly _Grip _GripControl;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="dock">Dock panel.</param>
	internal _DockSlide(DockPanel dock)
	{
		_Dock = dock;
		_GripControl = new _Grip(this);

		WindowStyle = WindowStyle.None;
		Resizable = false;
		Minimizable = false;
		Maximizable = false;
		ShowInTaskbar = false;
		Padding = new Padding(1);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dock panel.</summary>
	internal DockPanel _Dock
	{
		get;
	}


	/// <summary>Gets the group that the window shows, NULL if there is none.</summary>
	internal _DockGroup? _Group
	{
		get; private set;
	} = null;


	/// <summary>Gets the edge that the window slides out from.</summary>
	internal DockArea _Edge
	{
		get { return (_Group?._Area ?? DockArea.LEFT); }
	}


	/// <summary>Gets if the window slides out from the left or the right edge.</summary>
	internal bool _Vertical
	{
		get { return ((_Edge == DockArea.LEFT) || (_Edge == DockArea.RIGHT)); }
	}


	/// <summary>Gets if the user is resizing the pane.</summary>
	internal bool _Resizing
	{
		get { return _GripControl.Resizing; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the group that the window shows.</summary>
	/// <param name="group">Group.</param>
	/// <param name="view">View of the group.</param>
	internal void _SetGroup(_DockGroup group, _DockGroupView view)
	{
		_Group = group;
		if(view.Parent is not null) { view.Detach(); }
		if(_GripControl.Parent is not null) { _GripControl.Detach(); }

		_GripControl.Size = (_Vertical ? new Size(_GRIP_SIZE, -1) : new Size(-1, _GRIP_SIZE));

		TableLayout layout = new() { Spacing = new Size(0, 0), Padding = new Padding(0) };
		switch(group._Area)
		{
			case DockArea.LEFT: layout.Rows.Add(new TableRow(new TableCell(view, true), _GripControl)); break;
			case DockArea.RIGHT: layout.Rows.Add(new TableRow(_GripControl, new TableCell(view, true))); break;
			case DockArea.TOP:
				layout.Rows.Add(new TableRow(view) { ScaleHeight = true });
				layout.Rows.Add(new TableRow(_GripControl));
				break;
			default:
				layout.Rows.Add(new TableRow(_GripControl));
				layout.Rows.Add(new TableRow(view) { ScaleHeight = true });
				break;
		}
		Content = layout;
		_UpdateColors();
	}


	/// <summary>Updates the colors of the window.</summary>
	internal void _UpdateColors()
	{
		BackgroundColor = _Dock.Colors._Get(DockPanelColors._Slot.BORDER_COLOR);
		_GripControl.Invalidate();
	}
}
