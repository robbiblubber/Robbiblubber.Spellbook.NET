namespace Robbiblubber.Spellbook.Controls;

using System.Reflection;

using Eto.Forms;
using Eto.Mac.Forms;
using Eto.Mac.Forms.Controls;

using MonoMac.AppKit;
using MonoMac.CoreGraphics;
using MonoMac.Foundation;



/// <summary>This class implements the table layout handler on macOS, which mirrors right-to-left layouts.</summary>
/// <remarks>Eto lays out tables from the left on macOS. The handler lays out the table like the Eto handler and then mirrors the
///          positions of the cells if the layout flows from right to left (see <see cref="TextDirection"/>). Stack layouts and dynamic
///          layouts consist of table layouts, so they are mirrored as well. The platform library registers the handler when it is
///          loaded; tables created before are not mirrored.</remarks>
internal sealed class _MacTableLayoutHandler: TableLayoutHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Layout method of the Eto handler, NULL if it is not available.</summary>
	private static readonly MethodInfo? _PerformLayout = typeof(TableLayoutHandler).GetMethod("PerformLayout", BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Lays out the table.</summary>
	private void _Layout()
	{
		_PerformLayout?.Invoke(this, null);
		if((Widget is not TableLayout table) || (!TextDirection.IsRightToLeft(table))) { return; }

		double width = ContentControl.Frame.Width;
		foreach(Control i in table.Controls)
		{
			if((!i.Visible) || (i.GetMacViewHandler() is not IMacViewHandler handler)) { continue; }

			CGRect frame = handler.GetAlignmentFrame();
			frame.X = Math.Round(width - frame.X - frame.Width);
			handler.SetAlignmentFrame(frame);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] TableLayoutHandler                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override NSView CreateControl()
	{
		return ((_PerformLayout is null) ? base.CreateControl() : new _View());
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _View                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the view of a table layout.</summary>
	[Register("SpellbookTableLayoutView")]
	private sealed class _View: MacEventView
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		public _View()
		{
			AutoresizesSubviews = false;
		}


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="handle">Native handle.</param>
		public _View(nint handle): base(handle)
		{}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [override] NSView                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Lays out the subviews.</summary>
		/// <remarks>The platform library supports macOS versions that lay out the view before the subviews (10.12 and later).</remarks>
		public override void Layout()
		{
			base.Layout();
			(Handler as _MacTableLayoutHandler)?._Layout();
		}
	}
}
