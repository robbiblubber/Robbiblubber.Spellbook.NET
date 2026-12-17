namespace Robbiblubber.Spellbook.Controls.Docking;

using System.Reflection;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class represents a form that is shown in a dock panel.</summary>
internal sealed class _DockItem
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default settings for forms without a <see cref="DockableAttribute"/>.</summary>
	private static readonly DockableAttribute _DEFAULT = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="form">Form.</param>
	/// <remarks>The content of the form is taken from the form; the dock panel shows it in a tab.</remarks>
	internal _DockItem(Form form)
	{
		_Form = form;
		_Settings = (form.GetType().GetCustomAttribute<DockableAttribute>(true) ?? _DEFAULT);
		_Id = (_Settings.Id ?? form.GetType().FullName ?? form.GetType().Name);
		_Title = (form.Title ?? string.Empty);

		_Content = (form.Content ?? new Panel());
		form.Content = null;

		if((form.Width > 0) && (form.Height > 0)) { _LastSize = form.Size; }
		_CreateButtons();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the buttons that the form declares with <see cref="DockButtonAttribute"/>.</summary>
	private void _CreateButtons()
	{
		for(Type? t = _Form.GetType(); (t is not null) && (t != typeof(Form)); t = t.BaseType)
		{
			foreach(MethodInfo i in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
			{
				if(i.GetCustomAttribute<DockButtonAttribute>(true) is not DockButtonAttribute attr) { continue; }

				ParameterInfo[] parameters = i.GetParameters();
				bool withButton = ((parameters.Length == 1) && (parameters[0].ParameterType == typeof(DockButton)));
				if((parameters.Length > 0) && !withButton) { continue; }

				string id = (attr.Id ?? i.Name);
				if(_Buttons.Any(m => m.Id == id)) { continue; }

				MethodInfo method = i;
				DockButton button = new(id, attr.Glyph, attr.ToolTip) { Order = attr.Order, Checkable = attr.Checkable, Checked = attr.Checked };
				button.Click += (m, n) => method.Invoke(_Form, (withButton ? new object[] { button } : null));
				_Buttons.Add(button);
			}
		}
		_SortButtons();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if the user can drop the item in an area.</summary>
	/// <param name="area">Area.</param>
	/// <returns>Returns TRUE if the area is allowed, otherwise returns FALSE.</returns>
	internal bool _Allows(DockArea area)
	{
		if((area == DockArea.FLOAT) && !_Settings.Floatable) { return false; }
		return _Settings.AllowedAreas.HasFlag((DockAreas) (1 << (int) area));
	}


	/// <summary>Sorts the buttons by their order.</summary>
	internal void _SortButtons()
	{
		List<DockButton> sorted = _Buttons.OrderBy(m => m.Order).ToList();
		_Buttons.Clear();
		_Buttons.AddRange(sorted);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the form.</summary>
	internal Form _Form
	{
		get;
	}


	/// <summary>Gets the content of the form.</summary>
	internal Control _Content
	{
		get;
	}


	/// <summary>Gets the buttons of the pane.</summary>
	internal List<DockButton> _Buttons
	{
		get;
	} = new();


	/// <summary>Gets the settings of the form.</summary>
	internal DockableAttribute _Settings
	{
		get;
	}


	/// <summary>Gets the identifier of the form in layouts.</summary>
	internal string _Id
	{
		get;
	}


	/// <summary>Gets or sets the title that has been shown last.</summary>
	internal string _Title
	{
		get; set;
	}


	/// <summary>Gets or sets the dock panel that manages the item.</summary>
	internal DockPanel? _Owner
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the scope of the item, NULL to use the scope of the dock panel.</summary>
	internal object? _Scope
	{
		get; set;
	} = null;


	/// <summary>Gets the effective scope of the item.</summary>
	internal object? _EffectiveScope
	{
		get { return (_Scope ?? _Owner?.Scope); }
	}


	/// <summary>Gets or sets the group that shows the item, NULL if the item is hidden.</summary>
	internal _DockGroup? _Group
	{
		get; set;
	} = null;


	/// <summary>Gets the tab strip that shows the item, NULL if the item is not shown.</summary>
	internal _DockTabStrip? _Strip
	{
		get { return _Group?._View?._Strip; }
	}


	/// <summary>Gets if the item is shown in a floating window.</summary>
	internal bool _Floating
	{
		get { return (_Group?._Float is not null); }
	}


	/// <summary>Gets or sets the last size of the item.</summary>
	internal Size _LastSize
	{
		get; set;
	} = new Size(360, 280);
}
