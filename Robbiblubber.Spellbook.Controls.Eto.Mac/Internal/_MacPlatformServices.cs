namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Drawing;
using Eto.Forms;
using Eto.Mac;
using Eto.Mac.Drawing;
using Eto.Mac.Forms;

using MonoMac.AppKit;
using MonoMac.Foundation;



/// <summary>This class provides the platform services for macOS.</summary>
/// <remarks><para>Self-drawn controls implement NSAccessibility (see <see cref="_MacDrawableHandler"/>), native controls get their
///          accessible name, description and label through the NSAccessibility setters. macOS has no mnemonics, so labels do not move
///          the focus.</para>
///          <para>Error and warning message boxes play the alert sound. File icons come from the workspace, recent files are added to
///          the recent documents of the application. Keys are previewed with a local event monitor. Eto does not mirror layouts on macOS,
///          so the library replaces the table layout handler with one that does.</para></remarks>
internal sealed class _MacPlatformServices: _PlatformServices
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Alignments of texts that have been mirrored for right-to-left, by their controls.</summary>
	private static readonly ConditionalWeakTable<TextControl, StrongBox<TextAlignment>> _Alignments = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <remarks>Registers the table layout and tab control handlers that mirror right-to-left layouts and installs a synchronization context on the
	///          main thread, so that <c>await</c> in event handlers continues on the main thread.</remarks>
	public _MacPlatformServices()
	{
		Eto.Platform.Instance.Add<TableLayout.IHandler>(() => new _MacTableLayoutHandler());
		Eto.Platform.Instance.Add<TabControl.IHandler>(() => new _MacTabControlHandler());
		_MacSynchronizationContext._Install();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the native view of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the view, NULL if the control has none.</returns>
	private static NSView? _GetView(Control? control)
	{
		return (control?.ControlObject as NSView);
	}


	/// <summary>Sets the layout direction of a view and its subviews.</summary>
	/// <param name="view">View, NULL to do nothing.</param>
	/// <param name="direction">Direction.</param>
	private static void _SetDirection(NSView? view, NSUserInterfaceLayoutDirection direction)
	{
		if(view is null) { return; }

		view.UserInterfaceLayoutDirection = direction;
		view.NeedsLayout = true;
		foreach(NSView i in view.Subviews) { _SetDirection(i, direction); }
	}


	/// <summary>Mirrors the alignment of a text for right-to-left, or restores it.</summary>
	/// <param name="control">Control.</param>
	/// <param name="get">Function that gets the alignment.</param>
	/// <param name="set">Action that sets the alignment.</param>
	/// <param name="rightToLeft">Determines if the control flows from right to left.</param>
	/// <remarks>macOS does not mirror the alignment of text fields, so left-aligned texts are aligned to the right and vice versa;
	///          the alignment of the control is restored when it flows from left to right again.</remarks>
	private static void _MirrorAlignment(TextControl control, Func<TextAlignment> get, Action<TextAlignment> set, bool rightToLeft)
	{
		if(_Alignments.TryGetValue(control, out StrongBox<TextAlignment>? original))
		{
			if(rightToLeft) { return; }

			_Alignments.Remove(control);
			set(original.Value);
			return;
		}
		if(!rightToLeft) { return; }

		TextAlignment alignment = get();
		_Alignments.Add(control, new StrongBox<TextAlignment>(alignment));
		if(alignment != TextAlignment.Center) { set((alignment == TextAlignment.Left) ? TextAlignment.Right : TextAlignment.Left); }
	}


	/// <summary>Gets the view that has the focus in a window.</summary>
	/// <param name="window">Window.</param>
	/// <returns>Returns the view, NULL if no view has the focus; for the field editor of a text field the text field.</returns>
	private static NSView? _GetFocusedView(NSWindow window)
	{
		NSResponder? responder = window.FirstResponder;
		if((responder is NSTextView text) && text.FieldEditor && (text.WeakDelegate is NSView owner)) { return owner; }

		return (responder as NSView);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _PlatformServices                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override void _PlaySound(MessageBoxType type)
	{
		if((type == MessageBoxType.Error) || (type == MessageBoxType.Warning)) { _MacAccessibility._Beep(); }
	}


	/// <inheritdoc/>
	internal override Image? _GetFileIcon(string path, bool folder)
	{
		NSWorkspace workspace = NSWorkspace.SharedWorkspace;
		NSImage? image;

		if(File.Exists(path) || Directory.Exists(path)) { image = workspace.IconForFile(path); }
		else { image = workspace.IconForFileType(folder ? "public.folder" : Path.GetExtension(path).TrimStart('.')); }

		if(image is null) { return null; }

		image = (NSImage) image.Copy();
		image.Size = new MonoMac.CoreGraphics.CGSize(16, 16);
		return new Bitmap(new BitmapHandler(image));
	}


	/// <inheritdoc/>
	internal override void _AddToRecentDocuments(string path)
	{
		NSUrl? url = NSUrl.FromFilename(path);
		if((url is not null) && (NSDocumentController.SharedDocumentController is NSDocumentController controller)) { controller.NoteNewRecentDocumentURL(url); }
	}


	/// <inheritdoc/>
	/// <remarks>The layout direction mirrors native controls such as check boxes; the alignments of labels and text boxes are mirrored
	///          (see <see cref="_MirrorAlignment"/>), and table layouts are mirrored by <see cref="_MacTableLayoutHandler"/>, so they are
	///          laid out again.</remarks>
	internal override bool _SetDirection(Control control, bool rightToLeft)
	{
		NSUserInterfaceLayoutDirection direction = (rightToLeft ? NSUserInterfaceLayoutDirection.RightToLeft : NSUserInterfaceLayoutDirection.LeftToRight);

		_SetDirection(((control.Handler as IMacViewHandler)?.ContainerControl ?? _GetView(control)), direction);

		IEnumerable<Control> controls = ((control is Container container) ? container.Children.Prepend(control) : new Control[] { control });
		foreach(Control i in controls)
		{
			bool flow = ((i == control) ? rightToLeft : TextDirection.IsRightToLeft(i));
			if(i is Label label) { _MirrorAlignment(label, () => label.TextAlignment, m => label.TextAlignment = m, flow); }
			else if(i is TextBox box) { _MirrorAlignment(box, () => box.TextAlignment, m => box.TextAlignment = m, flow); }
			else if(i.Handler is _MacTabControlHandler tabs) { tabs._SetReversed(flow); }
		}

		return rightToLeft;
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleName(Control control, string? name)
	{
		if(_GetView(control) is not NSView view) { return; }

		using NSString? value = ((name is null) ? null : new NSString(name));
		_MacAccessibility._Set(view, "setAccessibilityLabel:", value);
	}


	/// <inheritdoc/>
	internal override void _SetAccessibleDescription(Control control, string? description)
	{
		if(_GetView(control) is not NSView view) { return; }

		using NSString? value = ((description is null) ? null : new NSString(description));
		_MacAccessibility._Set(view, "setAccessibilityHelp:", value);
	}


	/// <inheritdoc/>
	internal override void _SetLabeledBy(Control control, Control? old, Control? label)
	{
		if(_GetView(control) is NSView view) { _MacAccessibility._Set(view, "setAccessibilityTitleUIElement:", _GetView(label)); }
	}


	/// <inheritdoc/>
	/// <remarks>The handler is enabled when it is attached to its widget, and its view implements NSAccessibility, see
	///          <see cref="_MacDrawableHandler"/>.</remarks>
	internal override Drawable.IHandler _CreateDrawableHandler()
	{
		_MacDrawableHandler rval = new();
		rval.Create();
		rval._UseAccessibleView();

		return rval;
	}


	/// <inheritdoc/>
	internal override void _UpdateAccessible(Control control)
	{
		if(control.ControlObject is _MacDrawableHandler._View view) { view._Invalidate(); }
	}


	/// <inheritdoc/>
	internal override bool _IsFocusWithin(Control control)
	{
		if((_GetView(control) is not NSView view) || (view.Window is not NSWindow window)) { return control.HasFocus; }

		for(NSView? i = _GetFocusedView(window); i is not null; i = i.Superview)
		{
			if(ReferenceEquals(i, view)) { return true; }
		}

		return false;
	}


	/// <inheritdoc/>
	/// <remarks>Key events reach the focused view first on macOS, so the keys are previewed with a local event monitor of the
	///          application.</remarks>
	internal override Action? _HookPreviewKeys(Control control, Func<Keys, bool> handler)
	{
		if(_GetView(control)?.Window is not NSWindow window) { return null; }

		NSObject monitor = NSEvent.AddLocalMonitorForEventsMatchingMask(NSEventMask.KeyDown, (NSEvent e) =>
		{
			if((!ReferenceEquals(e.Window, window)) || (!_IsFocusWithin(control))) { return e; }

			return (handler(e.ToEtoKeyEventArgs().KeyData) ? null! : e);
		});

		return () => NSEvent.RemoveMonitor(monitor);
	}
}
