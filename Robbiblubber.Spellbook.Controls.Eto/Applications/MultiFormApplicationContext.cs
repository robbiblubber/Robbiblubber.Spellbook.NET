namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class runs applications that show several equal top-level windows, for example one window per document.</summary>
/// <remarks><para>The application runs until the last window added with <see cref="AddForm(Form)"/> or <see cref="ShowForm(Form)"/>
///          has been closed; then the context calls <see cref="Application.Quit"/>. The Eto application is run without a main
///          form.</para>
///          <para>With a <see cref="SingleInstance"/>, the context receives the arguments of further starts of the application and
///          raises <see cref="ArgumentsReceived"/> on the user interface thread. Further instances should pass their arguments with
///          <see cref="Forward(SingleInstance, IEnumerable{string}, int)"/>, which allows the first instance to bring its windows to
///          the foreground on Windows.</para></remarks>
/// <example><code>
/// using SingleInstance instance = new("robbiblubber.org/MyEditor");
/// if(!instance.IsFirstInstance &amp;&amp; MultiFormApplicationContext.Forward(instance, args)) { return; }
///
/// Application app = new(Platform.Detect);
/// using MultiFormApplicationContext context = new(instance);
/// context.ArgumentsReceived += (s, e) => { foreach(string i in e.Arguments) { context.ShowForm(new DocumentWindow(e.GetFullPath(i))); } };
/// context.ShowForm(new DocumentWindow());
/// context.Run();
/// </code></example>
public class MultiFormApplicationContext: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Forms.</summary>
	private readonly List<Form> _Forms = new();

	/// <summary>Single instance.</summary>
	private SingleInstance? _Instance;

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="instance">Single instance, NULL if the application does not receive arguments from further instances.</param>
	/// <remarks>The context has to be created on the user interface thread after the Eto application has been created. If
	///          <paramref name="instance"/> is the first instance, the context starts listening for arguments.</remarks>
	public MultiFormApplicationContext(SingleInstance? instance = null)
	{
		if((instance is not null) && instance.IsFirstInstance)
		{
			_Instance = instance;
			_Instance.ArgumentsReceived += _Instance_ArgumentsReceived;
			_Instance.StartListening();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Removes a form.</summary>
	/// <param name="form">Form.</param>
	private void _Remove(Form form)
	{
		if(!_Forms.Remove(form)) return;

		form.Closed -= _Form_Closed;
		_OnFormRemoved(new FormEventArgs(form));

		if((_Forms.Count == 0) && ExitOnLastFormClosed) { Application.Instance?.Quit(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="ArgumentsReceived"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnArgumentsReceived(SingleInstanceEventArgs e)
	{
		ArgumentsReceived?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="FormAdded"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnFormAdded(FormEventArgs e)
	{
		FormAdded?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="FormRemoved"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnFormRemoved(FormEventArgs e)
	{
		FormRemoved?.Invoke(this, e);
	}


	/// <summary>Releases the resources used by this instance.</summary>
	/// <param name="disposing">Determines if managed resources are released.</param>
	/// <remarks>The single instance is not disposed.</remarks>
	protected virtual void Dispose(bool disposing)
	{
		if(disposing && (!_Disposed))
		{
			_Disposed = true;
			if(_Instance is not null)
			{
				_Instance.ArgumentsReceived -= _Instance_ArgumentsReceived;
				_Instance = null;
			}
			foreach(Form i in _Forms) { i.Closed -= _Form_Closed; }
			_Forms.Clear();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when a further instance of the application has passed its arguments.</summary>
	/// <remarks>The event is raised on the user interface thread.</remarks>
	public event EventHandler<SingleInstanceEventArgs>? ArgumentsReceived;


	/// <summary>Occurs when a form has been added.</summary>
	public event EventHandler<FormEventArgs>? FormAdded;


	/// <summary>Occurs when a form has been removed because it has been closed.</summary>
	public event EventHandler<FormEventArgs>? FormRemoved;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the forms of the application in the order they have been added.</summary>
	public IReadOnlyList<Form> Forms
	{
		get { return _Forms.AsReadOnly(); }
	}


	/// <summary>Gets the single instance, NULL if the context does not receive arguments from further instances.</summary>
	public SingleInstance? Instance
	{
		get { return _Instance; }
	}


	/// <summary>Gets or sets if the application ends when the last form has been closed.</summary>
	public bool ExitOnLastFormClosed
	{
		get; set;
	} = true;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Passes arguments to the first instance and allows it to bring its windows to the foreground.</summary>
	/// <param name="instance">Single instance; this must not be the first instance.</param>
	/// <param name="arguments">Arguments.</param>
	/// <param name="timeout">Time in milliseconds to wait for the first instance.</param>
	/// <returns>Returns TRUE if the first instance has received the arguments, otherwise returns FALSE.</returns>
	/// <exception cref="InvalidOperationException">Thrown when <paramref name="instance"/> is the first instance.</exception>
	/// <remarks>The method does not need an Eto application.</remarks>
	public static bool Forward(SingleInstance instance, IEnumerable<string> arguments, int timeout = SingleInstance.DEFAULT_TIMEOUT)
	{
		ArgumentNullException.ThrowIfNull(instance);

		if(OperatingSystem.IsWindows())
		{
			try
			{
				_NativeMethods._AllowSetForegroundWindow(_NativeMethods._ASFW_ANY);
			}
			catch(Exception) {}
		}
		return instance.Forward(arguments, timeout);
	}


	/// <summary>Shows a window if it is hidden, restores it if it is minimized and brings it to the foreground.</summary>
	/// <param name="form">Form.</param>
	public static void ActivateForm(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);

		if(!form.Visible) { form.Show(); }
		if(form.WindowState == WindowState.Minimized) { form.WindowState = WindowState.Normal; }
		form.BringToFront();
		form.Focus();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds a form to the application.</summary>
	/// <param name="form">Form.</param>
	/// <remarks>The form is removed when it is closed. Adding a form twice has no effect.</remarks>
	public virtual void AddForm(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		ObjectDisposedException.ThrowIf(_Disposed, this);

		if(_Forms.Contains(form)) return;

		_Forms.Add(form);
		form.Closed += _Form_Closed;
		_OnFormAdded(new FormEventArgs(form));
	}


	/// <summary>Adds a form to the application, shows and activates it.</summary>
	/// <param name="form">Form.</param>
	public virtual void ShowForm(Form form)
	{
		AddForm(form);
		form.Show();
		form.BringToFront();
	}


	/// <summary>Runs the Eto application until the last form has been closed.</summary>
	/// <exception cref="InvalidOperationException">Thrown when there is no Eto application.</exception>
	/// <remarks>If no form has been added when the method is called, the application runs until <see cref="Application.Quit"/> is
	///          called.</remarks>
	public void Run()
	{
		Application app = (Application.Instance ?? throw new InvalidOperationException("Create the Eto application before running the context."));
		app.Run();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ArgumentsReceived event of the single instance.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The event is raised on another thread; it is passed to the user interface thread.</remarks>
	private void _Instance_ArgumentsReceived(object? sender, SingleInstanceEventArgs e)
	{
		Application.Instance?.AsyncInvoke(() => { if(!_Disposed) { _OnArgumentsReceived(e); } });
	}


	/// <summary>Handles the Closed event of a form.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Form_Closed(object? sender, EventArgs e)
	{
		if(sender is Form f) { _Remove(f); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Releases the resources used by this instance.</summary>
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}
}
