namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using Eto.Forms;
using Eto.Wpf.Forms.Controls;

using WpfAutomation = System.Windows.Automation.Peers;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class implements the drawable handler for self-drawn controls on WPF.</summary>
/// <remarks>The handler creates a canvas that returns a <see cref="_WpfAccessiblePeer"/> for controls that implement
///          <see cref="_IAccessibleControl"/>.</remarks>
[SupportedOSPlatform("windows")]
internal sealed class _WpfAccessibleDrawableHandler: DrawableHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Canvas                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the canvas of a self-drawn control.</summary>
	private sealed class _Canvas: DrawableHandler<WpfControls.Canvas, Drawable, Drawable.ICallback>.EtoMainCanvas
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [override] UIElement                                                                                         //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		protected override WpfAutomation.AutomationPeer OnCreateAutomationPeer()
		{
			if((Handler?.Widget is Control control) && (control is _IAccessibleControl)) { return new _WpfAccessiblePeer(this, control); }

			return base.OnCreateAutomationPeer();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] DrawableHandler                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override WpfControls.Canvas CreateControl()
	{
		return new _Canvas() { Handler = this, SnapsToDevicePixels = true, FocusVisualStyle = null, Background = WpfMedia.Brushes.Transparent };
	}
}
