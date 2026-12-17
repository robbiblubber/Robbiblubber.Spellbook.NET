namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTreeViewColors._Slot;



public partial class ThemedTreeView
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Delay of the second click that starts editing a selected node.</summary>
	private const double _EDIT_DELAY = 0.5;

	/// <summary>Space right of the text in the text box.</summary>
	private const float _EDIT_SPACE = 24f;

	/// <summary>Minimum width of the text box.</summary>
	private const float _EDIT_MINIMUM_WIDTH = 80f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the user can edit the texts of nodes.</summary>
	private bool _LabelEdit = false;

	/// <summary>Text box, NULL if no node is being edited.</summary>
	private TextBox? _Editor = null;

	/// <summary>Layout that positions the text box, NULL if no node is being edited.</summary>
	private PixelLayout? _EditLayout = null;

	/// <summary>Node that is being edited, NULL if no node is being edited.</summary>
	private ThemedTreeNode? _EditNode = null;

	/// <summary>Node that is edited when the edit timer elapses, NULL for none.</summary>
	private ThemedTreeNode? _EditCandidate = null;

	/// <summary>Timer that starts editing after a click on the selected node, NULL if it has not been created yet.</summary>
	private UITimer? _EditTimer = null;

	/// <summary>Determines if the edit is being ended.</summary>
	private bool _EndingEdit = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the left position of the text of a row.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <param name="row">Row.</param>
	/// <returns>Returns the position.</returns>
	private float _TextLeft(RectangleF view, _Row row)
	{
		float rval = _RowLeft(view, row.Level) + _EXPANDER_WIDTH;

		if(row.Loading) { return rval; }
		if(_HasCheckBox(row.Node)) { rval += _CHECK_SIZE + _CHECK_SPACING; }
		if(_GetImage(row.Node) is not null) { rval += _IMAGE_SIZE + _IMAGE_SPACING; }

		return rval;
	}


	/// <summary>Positions the text box over the edited node.</summary>
	/// <returns>Returns TRUE if the node is visible, otherwise returns FALSE.</returns>
	private bool _PositionEditor()
	{
		if((_Editor is null) || (_EditLayout is null) || (_EditNode is null)) { return false; }

		int index = _IndexOf(_EditNode);
		if(index < 0) { return false; }

		_Layout(out RectangleF view, out _, out _);
		float height = _RowHeight;
		float y = view.Y + ((index - _TopRow) * height);
		if((y < view.Y) || ((y + height) > view.Bottom + 1f)) { return false; }

		float x = Math.Max(view.X, _TextLeft(view, _GetRows()[index]) - 3f);
		float width = Math.Max(_EDIT_MINIMUM_WIDTH, _TextMetrics._Measure(_GetFont(_EditNode.FontStyle), _Editor.Text).Width + _EDIT_SPACE);
		width = Math.Max(20f, Math.Min(width, view.Right - x));

		if(TextDirection.IsRightToLeft(this)) { x = Width - x - width; }

		_EditLayout.Move(_Editor, (int) x, (int) y);
		_Editor.Size = new Size((int) width, (int) height);
		return true;
	}


	/// <summary>Moves the text box with the edited node, or applies the edit if the node is no longer visible.</summary>
	private void _UpdateEditor()
	{
		if((_EditNode is not null) && !_PositionEditor()) { EndEdit(false); }
	}


	/// <summary>Starts the edit timer for a click on the selected node.</summary>
	/// <param name="node">Node.</param>
	private void _ScheduleEdit(ThemedTreeNode node)
	{
		if(_EditTimer is null)
		{
			_EditTimer = new UITimer() { Interval = _EDIT_DELAY };
			_EditTimer.Elapsed += _EditTimer_Elapsed;
		}

		_EditCandidate = node;
		_EditTimer.Stop();
		_EditTimer.Start();
	}


	/// <summary>Cancels a pending edit.</summary>
	private void _CancelScheduledEdit()
	{
		_EditCandidate = null;
		_EditTimer?.Stop();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="BeforeLabelEdit"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnBeforeLabelEdit(ThemedTreeNodeLabelEditEventArgs e)
	{
		BeforeLabelEdit?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="AfterLabelEdit"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAfterLabelEdit(ThemedTreeNodeLabelEditEventArgs e)
	{
		AfterLabelEdit?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs before the user edits the text of a node; the event handler can cancel it.</summary>
	public event EventHandler<ThemedTreeNodeLabelEditEventArgs>? BeforeLabelEdit;

	/// <summary>Occurs when the user has edited the text of a node; the event handler can reject the new text.</summary>
	/// <remarks><see cref="ThemedTreeNodeLabelEditEventArgs.Label"/> is NULL if the user has canceled the edit. If the event is not
	///          canceled, the node gets the new text.</remarks>
	public event EventHandler<ThemedTreeNodeLabelEditEventArgs>? AfterLabelEdit;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if the user can edit the texts of nodes.</summary>
	/// <remarks>The edit starts with F2 or a second click on the selected node. Enter applies the text, Escape cancels the edit. The
	///          default is FALSE.</remarks>
	public bool LabelEdit
	{
		get { return _LabelEdit; }
		set
		{
			_LabelEdit = value;
			if(!value)
			{
				_CancelScheduledEdit();
				EndEdit(true);
			}
		}
	}


	/// <summary>Gets if the text of a node is being edited.</summary>
	public bool IsEditing
	{
		get { return (_EditNode is not null); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Starts editing the text of a node.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns TRUE if the edit has started, otherwise returns FALSE.</returns>
	/// <remarks>The edit does not start if <see cref="LabelEdit"/> is not set, the node is not in this tree view or
	///          <see cref="BeforeLabelEdit"/> cancels it.</remarks>
	public bool BeginEdit(ThemedTreeNode node)
	{
		if(!_LabelEdit || !Enabled || (node.TreeView != this)) { return false; }

		EndEdit(false);
		_CancelScheduledEdit();

		ThemedTreeNodeLabelEditEventArgs e = new(node, null);
		_OnBeforeLabelEdit(e);
		if(e.Cancel) { return false; }

		_Select(node, true);

		_Editor = new TextBox() { Text = node.Text, Font = _GetFont(node.FontStyle), BackgroundColor = Colors._Get(Slot.BACK_COLOR), TextColor = Colors._Get(Slot.FORE_COLOR) };
		_Editor.KeyDown += _Editor_KeyDown;
		_Editor.LostFocus += _Editor_LostFocus;
		_Editor.TextChanged += _Editor_TextChanged;
		_EditLayout = new PixelLayout();
		_EditLayout.Add(_Editor, 0, 0);
		_EditNode = node;
		Content = _EditLayout;

		if(!_PositionEditor())
		{
			EndEdit(true);
			return false;
		}

		_Editor.Focus();
		_Editor.SelectAll();
		return true;
	}


	/// <summary>Ends editing the text of a node.</summary>
	/// <param name="cancel">Determines if the edit is canceled; otherwise the new text is applied.</param>
	public void EndEdit(bool cancel)
	{
		if((_EditNode is null) || (_Editor is null) || _EndingEdit) { return; }

		_EndingEdit = true;
		try
		{
			ThemedTreeNode node = _EditNode;
			TextBox editor = _Editor;
			bool focused = editor.HasFocus;
			string label = editor.Text;

			_EditNode = null;
			_Editor = null;
			editor.KeyDown -= _Editor_KeyDown;
			editor.LostFocus -= _Editor_LostFocus;
			editor.TextChanged -= _Editor_TextChanged;
			Content = null;
			_EditLayout = null;
			editor.Dispose();
			if(focused) { Focus(); }

			ThemedTreeNodeLabelEditEventArgs e = new(node, (cancel ? null : label));
			_OnAfterLabelEdit(e);
			if(!cancel && !e.Cancel && (node.TreeView == this)) { node.Text = label; }
			Invalidate();
		}
		finally { _EndingEdit = false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the KeyDown event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_KeyDown(object? sender, KeyEventArgs e)
	{
		if(e.KeyData == Keys.Enter)
		{
			EndEdit(false);
			e.Handled = true;
		}
		else if(e.KeyData == Keys.Escape)
		{
			EndEdit(true);
			e.Handled = true;
		}
	}


	/// <summary>Handles the LostFocus event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The text is applied when the focus leaves the text box.</remarks>
	private void _Editor_LostFocus(object? sender, EventArgs e)
	{
		TextBox? editor = (sender as TextBox);
		Application.Instance.AsyncInvoke(() =>
		{
			if((_Editor is not null) && (_Editor == editor) && !_Editor.HasFocus) { EndEdit(false); }
		});
	}


	/// <summary>Handles the TextChanged event of the text box.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Editor_TextChanged(object? sender, EventArgs e)
	{
		_PositionEditor();
	}


	/// <summary>Handles the Elapsed event of the edit timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _EditTimer_Elapsed(object? sender, EventArgs e)
	{
		_EditTimer?.Stop();

		ThemedTreeNode? node = _EditCandidate;
		_EditCandidate = null;
		if((node is not null) && (node == _Selected) && (_SelectedNodes.Count == 1)) { BeginEdit(node); }
	}
}
