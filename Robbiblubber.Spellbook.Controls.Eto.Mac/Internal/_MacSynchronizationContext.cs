namespace Robbiblubber.Spellbook.Controls;

using MonoMac.AppKit;
using MonoMac.Foundation;



/// <summary>This class implements a synchronization context that runs callbacks on the main thread of the application.</summary>
/// <remarks>Eto.Forms installs no synchronization context on macOS, so the code after an <c>await</c> in an event handler would run on
///          a thread pool thread, where Cocoa must not be used. The platform services install this context on the main thread.</remarks>
internal sealed class _MacSynchronizationContext: SynchronizationContext
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Installs the synchronization context on the current thread if it is the main thread and has no context.</summary>
	internal static void _Install()
	{
		if(NSThread.IsMain && (Current is null)) { SetSynchronizationContext(new _MacSynchronizationContext()); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] SynchronizationContext                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public override void Post(SendOrPostCallback d, object? state)
	{
		NSApplication.SharedApplication.BeginInvokeOnMainThread(() => d(state));
	}


	/// <inheritdoc/>
	public override void Send(SendOrPostCallback d, object? state)
	{
		if(NSThread.IsMain) { d(state); }
		else { NSApplication.SharedApplication.InvokeOnMainThread(() => d(state)); }
	}


	/// <inheritdoc/>
	public override SynchronizationContext CreateCopy()
	{
		return new _MacSynchronizationContext();
	}
}
