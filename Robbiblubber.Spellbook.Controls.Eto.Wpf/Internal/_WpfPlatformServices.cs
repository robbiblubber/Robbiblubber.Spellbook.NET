namespace Robbiblubber.Spellbook.Controls;

using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Eto.Drawing;
using Eto.Forms;
using Eto.Wpf.Forms;

using Wpf = System.Windows;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;
using WpfControls = System.Windows.Controls;
using WpfDocuments = System.Windows.Documents;
using WpfImaging = System.Windows.Media.Imaging;
using WpfInput = System.Windows.Input;
using WpfInterop = System.Windows.Interop;
using WpfMedia = System.Windows.Media;
using WpfThreading = System.Windows.Threading;



/// <summary>This class provides the platform services for WPF.</summary>
/// <remarks>Exceptions on the user interface thread are caught in the <c>DispatcherUnhandledException</c> event of the WPF
///          application, where they can be marked as handled; message boxes play the system sounds of Windows. Context menus for
///          menu items open on right mouse button release; the right button does not activate the item. File icons are the small
///          shell icons of the file types.</remarks>
[SupportedOSPlatform("windows")]
internal sealed class _WpfPlatformServices: _PlatformServices
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handler for exceptions on the user interface thread, NULL if none is installed.</summary>
	private Func<Exception, bool>? _Handler = null;

	/// <summary>WPF application whose dispatcher exceptions are handled, NULL if none.</summary>
	private Wpf.Application? _Application = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <remarks>Menu items get their content alignment when they are created. The default style of WPF binds the alignment to the
	///          menu around the item, which writes binding errors when an item is created before it is added to a menu. The size of an
	///          item changes whenever it gets a new template, so this is where the compact layout is applied.</remarks>
	public _WpfPlatformServices()
	{
		Eto.Style.Add<MenuItem>(null, m =>
		{
			if(m.ControlObject is not WpfControls.MenuItem item) { return; }

			item.HorizontalContentAlignment = Wpf.HorizontalAlignment.Left;
			item.VerticalContentAlignment = Wpf.VerticalAlignment.Center;
			item.SizeChanged += _MenuItem_SizeChanged;
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text position at a character offset of a document.</summary>
	/// <param name="position">Start position.</param>
	/// <param name="offset">Character offset; paragraph ends count as one character.</param>
	/// <returns>Returns the text position.</returns>
	private static WpfDocuments.TextPointer _GetTextPosition(WpfDocuments.TextPointer position, int offset)
	{
		WpfDocuments.TextPointer? rval = position;

		while((rval is not null) && (offset > 0))
		{
			WpfDocuments.TextPointerContext context = rval.GetPointerContext(WpfDocuments.LogicalDirection.Forward);

			if(context == WpfDocuments.TextPointerContext.Text)
			{
				int length = rval.GetTextRunLength(WpfDocuments.LogicalDirection.Forward);
				if(length >= offset) { return rval.GetPositionAtOffset(offset); }
				offset -= length;
			}
			else if((context == WpfDocuments.TextPointerContext.ElementEnd) && (rval.GetAdjacentElement(WpfDocuments.LogicalDirection.Forward) is WpfDocuments.Paragraph)) { offset--; }

			WpfDocuments.TextPointer? next = rval.GetNextContextPosition(WpfDocuments.LogicalDirection.Forward);
			if(next is null) { return rval; }
			rval = next;
		}

		return rval ?? position;
	}


	/// <summary>Gets the parent of an element in the visual tree, or in the logical tree for content elements.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the parent, NULL if there is none.</returns>
	private static Wpf.DependencyObject? _GetParent(Wpf.DependencyObject element)
	{
		if((element is WpfMedia.Visual) || (element is WpfMedia.Media3D.Visual3D)) { return (WpfMedia.VisualTreeHelper.GetParent(element) ?? Wpf.LogicalTreeHelper.GetParent(element)); }
		return Wpf.LogicalTreeHelper.GetParent(element);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the SizeChanged event of a menu item.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private static void _MenuItem_SizeChanged(object sender, Wpf.SizeChangedEventArgs e)
	{
		if(sender is WpfControls.MenuItem item) { _WpfMenuLayout._Apply(item); }
	}


	/// <summary>Handles the DispatcherUnhandledException event of the WPF application.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Application_DispatcherUnhandledException(object sender, WpfThreading.DispatcherUnhandledExceptionEventArgs e)
	{
		if(_Handler is null) return;

		e.Handled = _Handler(e.Exception);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _PlatformServices                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override bool _HookExceptions(Func<Exception, bool> handler)
	{
		Wpf.Application? app = Wpf.Application.Current;
		if(app is null) { return false; }

		_UnhookExceptions();
		_Handler = handler;
		_Application = app;
		_Application.DispatcherUnhandledException += _Application_DispatcherUnhandledException;

		return true;
	}


	/// <inheritdoc/>
	internal override void _UnhookExceptions()
	{
		if(_Application is not null) { _Application.DispatcherUnhandledException -= _Application_DispatcherUnhandledException; }
		_Application = null;
		_Handler = null;
	}


	/// <inheritdoc/>
	internal override void _PlaySound(MessageBoxType type)
	{
		SystemSound sound = type switch
		{
			MessageBoxType.Error => SystemSounds.Hand,
			MessageBoxType.Question => SystemSounds.Question,
			MessageBoxType.Warning => SystemSounds.Exclamation,
			_ => SystemSounds.Asterisk
		};

		try
		{
			sound.Play();
		}
		catch(Exception) {}
	}


	/// <inheritdoc/>
	internal override bool _AttachContextMenu(MenuItem item, ContextMenu menu, Action opening)
	{
		if((item.ControlObject is not WpfControls.MenuItem native) || (menu.ControlObject is not WpfControls.ContextMenu popup)) { return false; }

		native.PreviewMouseRightButtonDown += (sender, e) => { e.Handled = true; };
		native.PreviewMouseRightButtonUp += (sender, e) =>
		{
			e.Handled = true;
			opening();

			popup.PlacementTarget = native;
			popup.Placement = WpfControls.Primitives.PlacementMode.MousePoint;
			popup.IsOpen = true;
		};

		return true;
	}


	/// <inheritdoc/>
	internal override void _CloseMenus(MenuItem item)
	{
		WpfControls.MenuItem? top = null;

		for(Wpf.DependencyObject? i = (item.ControlObject as Wpf.DependencyObject); i is not null; i = WpfControls.ItemsControl.ItemsControlFromItemContainer(i))
		{
			if(i is WpfControls.MenuItem menuItem) { top = menuItem; }
		}

		if(top is not null) { top.IsSubmenuOpen = false; }
	}


	/// <inheritdoc/>
	internal override Image? _GetFileIcon(string path, bool folder)
	{
		_NativeMethods._SHFILEINFO info = new();
		IntPtr result = _NativeMethods._SHGetFileInfo((folder ? "folder" : ("file" + Path.GetExtension(path))), (folder ? _NativeMethods._FILE_ATTRIBUTE_DIRECTORY : _NativeMethods._FILE_ATTRIBUTE_NORMAL),
														   ref info, (uint) Marshal.SizeOf<_NativeMethods._SHFILEINFO>(),
														   _NativeMethods._SHGFI_ICON | _NativeMethods._SHGFI_SMALLICON | _NativeMethods._SHGFI_USEFILEATTRIBUTES);

		if((result == IntPtr.Zero) || (info.hIcon == IntPtr.Zero)) { return null; }

		try
		{
			WpfImaging.BitmapSource source = WpfInterop.Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Wpf.Int32Rect.Empty, WpfImaging.BitmapSizeOptions.FromEmptyOptions());
			source.Freeze();

			return new Bitmap(new Eto.Wpf.Drawing.BitmapHandler(source));
		}
		finally { _NativeMethods._DestroyIcon(info.hIcon); }
	}


	/// <inheritdoc/>
	internal override bool _SetDirection(Control control, bool rightToLeft)
	{
		Wpf.FrameworkElement? element = (((control.Handler as IWpfFrameworkElement)?.ContainerControl) ?? (control.ControlObject as Wpf.FrameworkElement));

		if(element is null) { return rightToLeft; }

		if(control is Drawable)
		{
			element.FlowDirection = Wpf.FlowDirection.LeftToRight;
			return false;
		}

		element.FlowDirection = (rightToLeft ? Wpf.FlowDirection.RightToLeft : Wpf.FlowDirection.LeftToRight);
		return rightToLeft;
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleName(Control control, string? name)
	{
		if(control.ControlObject is not Wpf.DependencyObject element) { return; }

		if(name is null)
		{
			element.ClearValue(WpfAutomation.AutomationProperties.NameProperty);
		}
		else { WpfAutomation.AutomationProperties.SetName(element, name); }
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleDescription(Control control, string? description)
	{
		if(control.ControlObject is not Wpf.DependencyObject element) { return; }

		if(description is null)
		{
			element.ClearValue(WpfAutomation.AutomationProperties.HelpTextProperty);
		}
		else { WpfAutomation.AutomationProperties.SetHelpText(element, description); }
	}


	/// <inheritdoc/>
	/// <remarks>A label with a mnemonic also moves the focus to the control.</remarks>
	internal override void _SetLabeledBy(Control control, Control? old, Control? label)
	{
		if(control.ControlObject is not Wpf.DependencyObject element) { return; }

		if((old?.ControlObject is WpfControls.Label oldText) && (oldText.Target == element)) { oldText.Target = oldText; }
		if((label?.ControlObject is WpfControls.Label text) && (element is Wpf.UIElement target)) { text.Target = target; }

		if(label?.ControlObject is Wpf.UIElement labelElement)
		{
			WpfAutomation.AutomationProperties.SetLabeledBy(element, labelElement);
		}
		else { element.ClearValue(WpfAutomation.AutomationProperties.LabeledByProperty); }
	}


	/// <inheritdoc/>
	/// <remarks>The handler creates a canvas whose automation peer exposes the accessibility implementation of the control to UI
	///          Automation.</remarks>
	internal override Drawable.IHandler _CreateDrawableHandler()
	{
		_WpfAccessibleDrawableHandler rval = new();
		rval.Create();

		return rval;
	}


	/// <inheritdoc/>
	internal override void _UpdateAccessible(Control control)
	{
		if((control.ControlObject is Wpf.UIElement element) && (WpfPeers.UIElementAutomationPeer.FromElement(element) is _WpfAccessiblePeer peer)) { peer._Invalidate(); }
	}


	/// <inheritdoc/>
	internal override _TextField? _GetTextField(Control control)
	{
		if(control.ControlObject is WpfControls.TextBox textBox) { return new _WpfTextField(textBox); }

		if((control is ComboBox) && (control.ControlObject is WpfControls.ComboBox combo) && combo.IsEditable)
		{
			combo.ApplyTemplate();
			if(combo.Template?.FindName("PART_EditableTextBox", combo) is WpfControls.TextBox editor) { return new _WpfTextField(editor); }
		}

		return null;
	}


	/// <inheritdoc/>
	internal override bool _HasOwnFocus(Control control)
	{
		return ((control.ControlObject is Wpf.UIElement element) ? element.IsKeyboardFocused : control.HasFocus);
	}


	/// <inheritdoc/>
	/// <remarks>The logical focus of the window is kept while the window is inactive or a menu is open.</remarks>
	internal override bool _IsFocusWithin(Control control)
	{
		Wpf.DependencyObject? scope;

		if(control.ControlObject is not Wpf.DependencyObject element) { return control.HasFocus; }

		scope = WpfInput.FocusManager.GetFocusScope(element);
		for(Wpf.DependencyObject? i = ((scope is null) ? null : (WpfInput.FocusManager.GetFocusedElement(scope) as Wpf.DependencyObject)); i is not null; i = _GetParent(i))
		{
			if(ReferenceEquals(i, element)) { return true; }
		}

		return false;
	}


	/// <inheritdoc/>
	internal override bool _IsMenuOpen(Window window)
	{
		if(window.Menu?.ControlObject is not WpfControls.Menu menu) { return false; }
		return menu.Items.OfType<WpfControls.MenuItem>().Any(m => m.IsSubmenuOpen);
	}


	/// <inheritdoc/>
	/// <remarks>Text boxes return the rectangle of the character index, rich text boxes the rectangle of the text position at the
	///          offset, counted like the text of the rich text area (paragraph ends count as one character). The rectangle is translated to the container of the control and to the screen by the control.</remarks>
	internal override RectangleF? _GetCharacterBounds(Control control, int index)
	{
		Wpf.Rect rect;
		Wpf.FrameworkElement element;

		switch(control.ControlObject)
		{
			case WpfControls.TextBox textBox:
				{
					int length = textBox.Text?.Length ?? 0;
					int i = Math.Clamp(index, 0, length);

					textBox.UpdateLayout();
					rect = ((i < length) ? textBox.GetRectFromCharacterIndex(i) : textBox.GetRectFromCharacterIndex(i, true));
					element = textBox;
				}
				break;
			case WpfControls.RichTextBox richTextBox:
				{
					WpfDocuments.TextPointer position = _GetTextPosition(richTextBox.Document.ContentStart, Math.Max(0, index));
					rect = position.GetCharacterRect(WpfDocuments.LogicalDirection.Forward);
					element = richTextBox;
				}
				break;
			default:
				return null;
		}

		if(rect.IsEmpty || double.IsInfinity(rect.X) || double.IsInfinity(rect.Y)) { return null; }
		if(control.ToNative() is not Wpf.FrameworkElement container) { return null; }

		Wpf.Point origin = element.TranslatePoint(rect.TopLeft, container);
		PointF screen = control.PointToScreen(new PointF((float) origin.X, (float) origin.Y));

		return new RectangleF(screen.X, screen.Y, Math.Max(1f, (float) rect.Width), (float) rect.Height);
	}


	/// <inheritdoc/>
	internal override _LineLayout _CreateLineLayout(Control control, string text, _LineFormat format, IReadOnlyList<_TextRun> runs)
	{
		return ((control.ControlObject is WpfMedia.Visual visual) ? new _WpfLineLayout(visual, text, format, runs) : base._CreateLineLayout(control, text, format, runs));
	}
}
