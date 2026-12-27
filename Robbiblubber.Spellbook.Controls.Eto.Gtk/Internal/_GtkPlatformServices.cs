namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;
using Eto.GtkSharp.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class provides the platform services for GTK.</summary>
/// <remarks><para>Exceptions in GTK signal handlers are caught in <c>GLib.ExceptionManager.UnhandledException</c>, where the application
///          can be kept running. GTK dialogs do not play sounds, so message boxes are silent.</para>
///          <para>A right click on a menu item closes the menus and opens the context menu at the same position, because GTK cannot
///          return the grab to an open menu; the right button does not activate the item. File icons
///          are taken from the icon theme by the content type guessed from the file name.</para></remarks>
internal sealed class _GtkPlatformServices: _PlatformServices
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handler for exceptions on the user interface thread, NULL if none is installed.</summary>
	private Func<Exception, bool>? _Handler = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the direction of a widget and its child widgets.</summary>
	/// <param name="widget">Widget, NULL to do nothing.</param>
	/// <param name="direction">Direction.</param>
	private static void _SetDirection(Gtk.Widget? widget, Gtk.TextDirection direction)
	{
		if(widget is null) { return; }

		widget.Direction = direction;
		if(widget is Gtk.Container container) { container.Forall(m => _SetDirection(m, direction)); }
	}


	/// <summary>Gets the top menu shell of the menus a widget belongs to.</summary>
	/// <param name="widget">Widget.</param>
	/// <returns>Returns the top menu shell, NULL if the widget is not in a menu.</returns>
	private static Gtk.MenuShell? _GetTopShell(Gtk.Widget? widget)
	{
		Gtk.MenuShell? rval = null;

		while(widget?.Parent is Gtk.MenuShell shell)
		{
			rval = shell;
			widget = ((shell is Gtk.Menu menu) ? menu.AttachWidget : null);
		}

		return rval;
	}


	/// <summary>Gets the window a menu item belongs to.</summary>
	/// <param name="widget">Menu item.</param>
	/// <returns>Returns the window, NULL if it cannot be determined.</returns>
	private static Gtk.Window? _GetWindow(Gtk.Widget widget)
	{
		Gtk.MenuShell? top = _GetTopShell(widget);

		if((top is not null) && (top is not Gtk.Menu) && (top.Toplevel is Gtk.Window window)) { return window; }
		if((top is Gtk.Menu menu) && (menu.AttachWidget?.Toplevel is Gtk.Window attached)) { return attached; }

		return Gtk.Window.ListToplevels().FirstOrDefault(m => m.IsActive);
	}


	/// <summary>Counts the Unicode code points of the beginning of a text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="length">Number of UTF-16 characters.</param>
	/// <returns>Returns the number of code points; GTK text buffers count offsets in code points.</returns>
	private static int _CountCodePoints(string text, int length)
	{
		int rval = 0;

		for(int i = 0; i < length; i++)
		{
			if(!(char.IsLowSurrogate(text[i]) && (i > 0) && char.IsHighSurrogate(text[i - 1]))) { rval++; }
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the UnhandledException event of the GLib exception manager.</summary>
	/// <param name="e">Event arguments.</param>
	private void _ExceptionManager_UnhandledException(GLib.UnhandledExceptionArgs e)
	{
		if((_Handler is null) || (e.ExceptionObject is not Exception exception)) { return; }

		if(_Handler(exception)) { e.ExitApplication = false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _PlatformServices                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override bool _HookExceptions(Func<Exception, bool> handler)
	{
		_UnhookExceptions();
		_Handler = handler;
		GLib.ExceptionManager.UnhandledException += _ExceptionManager_UnhandledException;

		return true;
	}


	/// <inheritdoc/>
	internal override void _UnhookExceptions()
	{
		GLib.ExceptionManager.UnhandledException -= _ExceptionManager_UnhandledException;
		_Handler = null;
	}


	/// <inheritdoc/>
	internal override bool _AttachContextMenu(MenuItem item, ContextMenu menu, Action opening)
	{
		if((item.ControlObject is not Gtk.MenuItem native) || (menu.ControlObject is not Gtk.Menu popup)) { return false; }

		native.ButtonPressEvent += (sender, e) =>
		{
			if(e.Event.Button != 3) { return; }

			e.RetVal = true;
			opening();

			Gtk.Window? window = _GetWindow(native);
			_CloseMenus(item);

			if(window?.Window is Gdk.Window target)
			{
				target.GetDevicePosition(e.Event.Device, out int x, out int y, out Gdk.ModifierType _);
				popup.PopupAtRect(target, new Gdk.Rectangle(x, y, 1, 1), Gdk.Gravity.NorthWest, Gdk.Gravity.NorthWest, e.Event);
			}
			else { popup.PopupAtPointer(e.Event); }
		};
		native.ButtonReleaseEvent += (sender, e) =>
		{
			if(e.Event.Button == 3) { e.RetVal = true; }
		};

		return true;
	}


	/// <inheritdoc/>
	internal override void _UpdateMenu(MenuItem item)
	{
		if(((item.ControlObject as Gtk.Widget)?.Parent is not Gtk.Menu menu) || (!menu.Visible)) { return; }

		menu.QueueResize();
		menu.Reposition();
	}


	/// <inheritdoc/>
	internal override void _CloseMenus(MenuItem item)
	{
		_GetTopShell(item.ControlObject as Gtk.Widget)?.Deactivate();
	}


	/// <inheritdoc/>
	internal override Image? _GetFileIcon(string path, bool folder)
	{
		string type = (folder ? "inode/directory" : GLib.ContentType.Guess(Path.GetFileName(path), null, out bool _));
		GLib.IIcon? icon = GLib.ContentType.GetIcon(type);
		Gtk.IconInfo? info = ((icon is null) ? null : Gtk.IconTheme.Default.LookupIcon(icon, 16, Gtk.IconLookupFlags.ForceSize));
		Gdk.Pixbuf? pixbuf = info?.LoadIcon();

		return ((pixbuf is null) ? null : new Bitmap(new Eto.GtkSharp.Drawing.BitmapHandler(pixbuf)));
	}


	/// <inheritdoc/>
	internal override void _AddToRecentDocuments(string path)
	{
		try
		{
			Gtk.RecentManager.Default.AddItem(new Uri(path).AbsoluteUri);
		}
		catch(Exception ex) when ((ex is UriFormatException) || (ex is GLib.GException)) {}
	}


	/// <inheritdoc/>
	internal override bool _InheritsDefaultDirection
	{
		get { return true; }
	}


	/// <inheritdoc/>
	internal override bool _ResizablePopups
	{
		get { return true; }
	}


	/// <inheritdoc/>
	internal override bool _SetDirection(Control control, bool rightToLeft)
	{
		Gtk.TextDirection direction = (rightToLeft ? Gtk.TextDirection.Rtl : Gtk.TextDirection.Ltr);

		_SetDirection((((control.Handler as IGtkControl)?.ContainerControl) ?? (control.ControlObject as Gtk.Widget)), direction);
		if((control.ControlObject is Gtk.Widget inner) && (inner.Direction != direction)) { _SetDirection(inner, direction); }

		return rightToLeft;
	}


	/// <inheritdoc/>
	internal override void _SetDefaultDirection(bool rightToLeft)
	{
		Gtk.Widget.DefaultDirection = (rightToLeft ? Gtk.TextDirection.Rtl : Gtk.TextDirection.Ltr);
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleName(Control control, string? name)
	{
		if((control.ControlObject as Gtk.Widget)?.Accessible is Atk.Object accessible) { accessible.Name = (name ?? string.Empty); }
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleDescription(Control control, string? description)
	{
		if((control.ControlObject as Gtk.Widget)?.Accessible is Atk.Object accessible) { accessible.Description = (description ?? string.Empty); }
	}


	/// <inheritdoc/>
	/// <remarks>A label with a mnemonic also moves the focus to the control.</remarks>
	internal override void _SetLabeledBy(Control control, Control? old, Control? label)
	{
		if(control.ControlObject is not Gtk.Widget widget) { return; }

		if((old?.ControlObject is Gtk.Label oldText) && (oldText.MnemonicWidget == widget)) { oldText.MnemonicWidget = null; }
		if(label?.ControlObject is Gtk.Label text) { text.MnemonicWidget = widget; }

		if(widget.Accessible is not Atk.Object accessible) { return; }

		if((old?.ControlObject as Gtk.Widget)?.Accessible is Atk.Object oldLabel)
		{
			accessible.RemoveRelationship(Atk.RelationType.LabelledBy, oldLabel);
			oldLabel.RemoveRelationship(Atk.RelationType.LabelFor, accessible);
		}

		if((label?.ControlObject as Gtk.Widget)?.Accessible is Atk.Object newLabel)
		{
			accessible.AddRelationship(Atk.RelationType.LabelledBy, newLabel);
			newLabel.AddRelationship(Atk.RelationType.LabelFor, accessible);
		}
	}


	/// <inheritdoc/>
	/// <remarks>The handler uses an event box that exposes the accessibility implementation of the control to ATK. The base rules of
	///          the style sheet are loaded with the first control, so the editors of themed controls draw no focus outline of their
	///          own.</remarks>
	internal override Drawable.IHandler _CreateDrawableHandler()
	{
		_GtkStyles._LoadBase();

		_GtkAccessibleDrawableHandler rval = new();
		rval.Create();
		rval._UseAccessibleBox();

		return rval;
	}


	/// <inheritdoc/>
	internal override void _UpdateAccessible(Control control)
	{
		if(control.ControlObject is _GtkAccessibleBox box) { box._Current?._Invalidate(); }
	}


	/// <inheritdoc/>
	internal override _TextField? _GetTextField(Control control)
	{
		return control switch
		{
			TextBox when (control.ControlObject is Gtk.Entry entry) => new _GtkEntryField(entry, (TextControl) control),
			TextArea area when (control.ControlObject is Gtk.TextView view) => new _GtkTextViewField(view, area),
			ComboBox when ((control.ControlObject is Gtk.ComboBox combo) && combo.HasEntry && (combo.Child is Gtk.Entry entry)) => new _GtkEntryField(entry, null),
			_ => null
		};
	}


	/// <inheritdoc/>
	/// <remarks>The focus widget of the toplevel window is kept while the window is inactive or a menu is open.</remarks>
	internal override bool _IsFocusWithin(Control control)
	{
		if(control.ControlObject is not Gtk.Widget widget) { return control.HasFocus; }
		if(widget.Toplevel is not Gtk.Window window) { return false; }

		for(Gtk.Widget? i = window.Focus; i is not null; i = i.Parent)
		{
			if(ReferenceEquals(i, widget)) { return true; }
		}

		return false;
	}


	/// <inheritdoc/>
	/// <remarks>GTK sends the keys to the focused widget first, and text views and notebooks use keys like Ctrl+Tab themselves; the
	///          hook handles the keys on the toplevel window before they are sent to the focused widget.</remarks>
	internal override Action? _HookPreviewKeys(Control control, Func<Keys, bool> handler)
	{
		if((control.ControlObject is not Gtk.Widget widget) || (widget.Toplevel is not Gtk.Window window)) { return null; }

		_GtkPreviewKeyHook hook = new(window, () => _IsFocusWithin(control), handler);
		return hook._Remove;
	}


	/// <inheritdoc/>
	/// <remarks>A GTK entry does not pass the enter key on to its window; it raises its activate signal instead.</remarks>
	internal override Action? _HookDefaultKey(Window window, Func<bool> handler)
	{
		if(window.ControlObject is not Gtk.Window native) { return null; }

		_GtkDefaultKeyHook hook = new(native, handler);
		return hook._Remove;
	}


	/// <inheritdoc/>
	/// <remarks>The spin button of GTK takes over typed text only when it loses the focus or the user presses Enter; its text changes
	///          at once.</remarks>
	internal override bool _HookNumberText(NumericStepper control, Action<string> handler)
	{
		if(control.ControlObject is not Gtk.SpinButton spin) { return false; }

		spin.Changed += (sender, e) => handler(spin.Text);
		return true;
	}


	/// <inheritdoc/>
	/// <remarks>GTK drops a new padding that is set while the control is being allocated, so the layout is requested again once the
	///          allocation is over.</remarks>
	internal override void _ApplyPadding(Control control)
	{
		Application.Instance.AsyncInvoke(() =>
		{
			if(!control.IsDisposed && (control.ControlObject is Gtk.Widget widget)) { widget.QueueResize(); }
		});
	}


	/// <inheritdoc/>
	/// <remarks>The GTK tree grid of Eto looks the position up below the column headers, unlike the grid view, so the height of the
	///          headers is subtracted.</remarks>
	internal override object? _GetTreeGridItemAt(TreeGridView control, PointF location)
	{
		if(control.ShowHeader && (control.ControlObject is Gtk.TreeView view))
		{
			int header = 0;
			foreach(Gtk.TreeViewColumn i in view.Columns)
			{
				if(i.Button?.Window is Gdk.Window window) { header = Math.Max(header, window.Height); }
			}
			location.Y -= header;
		}

		return control.GetCellAt(location)?.Item;
	}


	/// <inheritdoc/>
	internal override bool _IsMenuOpen(Window window)
	{
		if(window.Menu?.ControlObject is not Gtk.MenuShell shell) { return false; }
		return shell.Children.OfType<Gtk.MenuItem>().Any(m => (m.Submenu is Gtk.Widget menu) && menu.Visible);
	}


	/// <inheritdoc/>
	/// <remarks>Entries use the position of their Pango layout, text views the location of the text iterator; the widget coordinates
	///          are translated to the screen with the origin of the toplevel window.</remarks>
	internal override RectangleF? _GetCharacterBounds(Control control, int index)
	{
		RectangleF bounds;
		Gtk.Widget widget;

		switch(control.ControlObject)
		{
			case Gtk.Entry entry:
				{
					string text = (entry.Text ?? string.Empty);
					int bytes = System.Text.Encoding.UTF8.GetByteCount(text.AsSpan(0, Math.Clamp(index, 0, text.Length)));
					int layoutIndex = entry.TextIndexToLayoutIndex(bytes);

					entry.GetLayoutOffsets(out int x, out int y);
					Pango.Rectangle position = entry.Layout.IndexToPos(layoutIndex);
					bounds = new RectangleF(x + (position.X / (float) Pango.Scale.PangoScale), y + (position.Y / (float) Pango.Scale.PangoScale),
											Math.Max(1f, position.Width / (float) Pango.Scale.PangoScale), position.Height / (float) Pango.Scale.PangoScale);
					widget = entry;
				}
				break;
			case Gtk.TextView view:
				{
					string text = view.Buffer.Text ?? string.Empty;
					int offset = _CountCodePoints(text, Math.Clamp(index, 0, text.Length));
					Gtk.TextIter iter = view.Buffer.GetIterAtOffset(offset);
					Gdk.Rectangle location = view.GetIterLocation(iter);

					view.BufferToWindowCoords(Gtk.TextWindowType.Widget, location.X, location.Y, out int x, out int y);
					bounds = new RectangleF(x, y, Math.Max(1, location.Width), location.Height);
					widget = view;
				}
				break;
			default:
				return null;
		}

		if((widget.Toplevel is not Gtk.Window window) || (window.Window is null)) { return null; }
		if(!widget.TranslateCoordinates(window, (int) bounds.X, (int) bounds.Y, out int tx, out int ty)) { return null; }

		window.Window.GetOrigin(out int ox, out int oy);
		return new RectangleF(ox + tx + (bounds.X - (int) bounds.X), oy + ty + (bounds.Y - (int) bounds.Y), bounds.Width, bounds.Height);
	}


	/// <inheritdoc/>
	internal override _LineLayout _CreateLineLayout(Control control, string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		return ((control.ControlObject is Gtk.Widget widget) ? new _GtkLineLayout(widget, text, format, runs) : base._CreateLineLayout(control, text, format, runs));
	}
}
