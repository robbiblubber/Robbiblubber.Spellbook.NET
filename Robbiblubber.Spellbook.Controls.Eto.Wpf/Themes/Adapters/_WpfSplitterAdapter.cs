namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class applies a theme to splitters on WPF.</summary>
/// <remarks>The separator between the panels gets the separator color of the theme.</remarks>
[ThemeAdapter(typeof(Splitter))]
internal sealed class _WpfSplitterAdapter: ThemeAdapter<Splitter>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the grid splitters of a splitter.</summary>
	/// <param name="element">Element to start with.</param>
	/// <returns>Returns the grid splitters.</returns>
	/// <remarks>Only the direct children of panels are searched, so the splitters of nested splitters are left alone.</remarks>
	private static IEnumerable<WpfControls.GridSplitter> _FindSplitters(Wpf.DependencyObject element)
	{
		if(element is WpfControls.GridSplitter splitter)
		{
			yield return splitter;
		}
		else if(element is WpfControls.Panel panel)
		{
			foreach(object i in panel.Children)
			{
				if(i is WpfControls.GridSplitter child) { yield return child; }
			}
		}
		else if((element is WpfControls.ContentControl content) && (content.Content is Wpf.DependencyObject inner))
		{
			foreach(WpfControls.GridSplitter i in _FindSplitters(inner)) { yield return i; }
		}
		else if((element is WpfControls.Decorator decorator) && (decorator.Child is Wpf.DependencyObject child))
		{
			foreach(WpfControls.GridSplitter i in _FindSplitters(child)) { yield return i; }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Splitter control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is not Wpf.DependencyObject root) { return; }

		WpfMedia.SolidColorBrush separator = _WpfProperties._Brush(theme[ThemeColor.SEPARATOR]);
		foreach(WpfControls.GridSplitter i in _FindSplitters(root)) { _WpfProperties._Set(state, i, WpfControls.Control.BackgroundProperty, separator); }
	}
}
