namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Runtime.CompilerServices;

using Eto.Drawing;

using Wpf = System.Windows;
using WpfMedia = System.Windows.Media;



/// <summary>This class sets properties and resources of native WPF elements and restores their original values.</summary>
/// <remarks>The original local values are remembered with the first change; <see cref="ThemeAdapterState.OnRestore(string, Action)"/>
///          puts them back when the theme manager restores the control. Values that were not set locally are cleared again, so the
///          element falls back to its style.</remarks>
internal static class _WpfProperties
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Original local values of the changed properties by element.</summary>
	private static readonly ConditionalWeakTable<Wpf.DependencyObject, Dictionary<Wpf.DependencyProperty, object>> _Originals = new();

	/// <summary>Original values of the changed resources by element; <see cref="Wpf.DependencyProperty.UnsetValue"/> for resources that
	///          did not exist.</summary>
	private static readonly ConditionalWeakTable<Wpf.FrameworkElement, Dictionary<object, object>> _Resources = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Converts a color to a WPF color.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the WPF color.</returns>
	internal static WpfMedia.Color _Color(Color color)
	{
		return WpfMedia.Color.FromArgb((byte) color.Ab, (byte) color.Rb, (byte) color.Gb, (byte) color.Bb);
	}


	/// <summary>Converts a color to a WPF brush.</summary>
	/// <param name="color">Color.</param>
	/// <param name="freeze">Determines if the brush is frozen. Brushes that the visual states of a template animate must not be
	///                      frozen.</param>
	/// <returns>Returns the brush.</returns>
	internal static WpfMedia.SolidColorBrush _Brush(Color color, bool freeze = true)
	{
		WpfMedia.SolidColorBrush rval = new(_Color(color));
		if(freeze) { rval.Freeze(); }
		return rval;
	}


	/// <summary>Sets a property of an element.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="element">Element.</param>
	/// <param name="property">Property.</param>
	/// <param name="value">Value.</param>
	internal static void _Set(ThemeAdapterState state, Wpf.DependencyObject element, Wpf.DependencyProperty property, object? value)
	{
		Dictionary<Wpf.DependencyProperty, object> originals = _Originals.GetValue(element, _ => new());
		if(!originals.ContainsKey(property))
		{
			originals.Add(property, element.ReadLocalValue(property));
			state.OnRestore("wpf-properties-" + RuntimeHelpers.GetHashCode(element).ToString(), () => _Restore(element));
		}
		element.SetValue(property, value);
	}


	/// <summary>Sets a resource of an element.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="element">Element.</param>
	/// <param name="key">Resource key, for example <see cref="Wpf.SystemColors.HighlightBrushKey"/>.</param>
	/// <param name="value">Value.</param>
	internal static void _SetResource(ThemeAdapterState state, Wpf.FrameworkElement element, object key, object value)
	{
		Dictionary<object, object> originals = _Resources.GetValue(element, _ => new());
		if(!originals.ContainsKey(key))
		{
			originals.Add(key, (element.Resources.Contains(key) ? element.Resources[key] : Wpf.DependencyProperty.UnsetValue));
			state.OnRestore("wpf-resources-" + RuntimeHelpers.GetHashCode(element).ToString(), () => _RestoreResources(element));
		}
		element.Resources[key] = value;
	}


	/// <summary>Restores the changed properties of an element.</summary>
	/// <param name="element">Element.</param>
	internal static void _Restore(Wpf.DependencyObject element)
	{
		if(!_Originals.TryGetValue(element, out Dictionary<Wpf.DependencyProperty, object>? originals)) { return; }

		foreach(KeyValuePair<Wpf.DependencyProperty, object> i in originals)
		{
			if(i.Value == Wpf.DependencyProperty.UnsetValue) { element.ClearValue(i.Key); } else { element.SetValue(i.Key, i.Value); }
		}
		_Originals.Remove(element);
	}


	/// <summary>Restores the changed resources of an element.</summary>
	/// <param name="element">Element.</param>
	internal static void _RestoreResources(Wpf.FrameworkElement element)
	{
		if(!_Resources.TryGetValue(element, out Dictionary<object, object>? originals)) { return; }

		foreach(KeyValuePair<object, object> i in originals)
		{
			if(i.Value == Wpf.DependencyProperty.UnsetValue) { element.Resources.Remove(i.Key); } else { element.Resources[i.Key] = i.Value; }
		}
		_Resources.Remove(element);
	}
}
