namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



partial class SignatureHelpProvider
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Binding                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class represents the signature help binding of a control and manages its sessions.</summary>
	/// <remarks>A session runs through the states <see cref="_SessionState.NONE"/>, <see cref="_SessionState.PENDING"/> (signatures are
	///          being requested) and <see cref="_SessionState.ACTIVE"/> (signatures are available). Every text change and caret movement
	///          parses the call at the caret again: within the same call, only the active parameter changes; another call requests its
	///          signatures; leaving all calls ends the session. If another call within a session has no signatures, the session stays
	///          active with the window hidden, so it continues when the caret returns to a known call. Each request is stamped with a
	///          version number; results of outdated requests are discarded.</remarks>
	private class _Binding: IDisposable
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Parent provider.</summary>
		private readonly SignatureHelpProvider _Parent;

		/// <summary>Access to the text of the control.</summary>
		private readonly _TextTarget _Target;

		/// <summary>Enabled flag.</summary>
		private bool _Enabled = false;

		/// <summary>Determines if the control events are hooked.</summary>
		private bool _Hooked = false;

		/// <summary>Disposed flag.</summary>
		private bool _Disposed = false;

		/// <summary>Session state.</summary>
		private _SessionState _State = _SessionState.NONE;

		/// <summary>Call of the current session.</summary>
		private SignatureCall? _Call = null;

		/// <summary>Signatures of the current call.</summary>
		private SignatureInfo[] _Signatures = [];

		/// <summary>Index of the displayed signature.</summary>
		private int _SignatureIndex = 0;

		/// <summary>Determines if the displayed signature has been chosen explicitly and is kept when the argument changes.</summary>
		private bool _SignatureFixed = false;

		/// <summary>Request version.</summary>
		private int _Version = 0;

		/// <summary>Cancellation token source of the current request.</summary>
		private CancellationTokenSource? _Cancellation = null;

		/// <summary>Determines if a character has been typed and the next text change may result from it.</summary>
		private bool _KeyPending = false;

		/// <summary>Typed character.</summary>
		private char _KeyChar = '\0';

		/// <summary>Tracking suspension counter.</summary>
		private int _TrackingSuspended = 0;

		/// <summary>Window the control belongs to while a session is active.</summary>
		private Window? _Window = null;

		/// <summary>Selection reported by the last selection change notification.</summary>
		private (SignatureInfo? Signature, int SignatureIndex, int ParameterIndex, int ArgumentIndex) _Notified = (null, -1, -1, -1);



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="parent">Parent provider.</param>
		/// <param name="control">Control.</param>
		public _Binding(SignatureHelpProvider parent, Control control)
		{
			_Parent = parent;
			_Target = new _TextTarget(control);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private properties                                                                                           //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the effective trigger characters.</summary>
		private string _TriggerCharacters
		{
			get { return (TriggerCharacters ?? _Parent.TriggerCharacters ?? string.Empty); }
		}


		/// <summary>Gets the effective parser.</summary>
		private ISignatureCallParser _Parser
		{
			get { return (Parser ?? _Parent.Parser); }
		}


		/// <summary>Gets if the signature window is visible for this binding.</summary>
		private bool _WindowVisible
		{
			get
			{
				if((_State != _SessionState.ACTIVE) || (_Parent._ActiveBinding != this) || (_Signatures.Length == 0)) { return false; }
				return ((_Parent._Window is not null) && (!_Parent._Window.IsDisposed) && _Parent._Window.Visible);
			}
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private static methods                                                                                       //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Returns if a key moves the caret.</summary>
		/// <param name="key">Key code.</param>
		/// <returns>Returns <c>true</c> if the key moves the caret, otherwise returns <c>false</c>.</returns>
		private static bool _IsCaretKey(Keys key)
		{
			return ((key == Keys.Left) || (key == Keys.Right) || (key == Keys.Up) || (key == Keys.Down) || (key == Keys.Home) || (key == Keys.End) || (key == Keys.PageUp) || (key == Keys.PageDown));
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private methods                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Hooks the control events.</summary>
		private void _Hook()
		{
			if(_Hooked) { return; }

			Control.KeyDown += Control_KeyDown;
			_Target._TextChanged += Control_TextChanged;
			_Target._TextInput += Control_TextInput;
			_Target._ViewChanged += Control_ViewChanged;
			Control.MouseDown += Control_MouseDown;
			Control.LostFocus += Control_LostFocus;
			Control.UnLoad += Control_UnLoad;

			_Hooked = true;
		}


		/// <summary>Unhooks the control events.</summary>
		private void _Unhook()
		{
			if(!_Hooked) { return; }

			Control.KeyDown -= Control_KeyDown;
			_Target._TextChanged -= Control_TextChanged;
			_Target._TextInput -= Control_TextInput;
			_Target._ViewChanged -= Control_ViewChanged;
			Control.MouseDown -= Control_MouseDown;
			Control.LostFocus -= Control_LostFocus;
			Control.UnLoad -= Control_UnLoad;

			_Hooked = false;
		}


		/// <summary>Hooks the events of the window the control belongs to.</summary>
		/// <param name="window">Window.</param>
		private void _HookWindow(Window? window)
		{
			if(window == _Window) { return; }

			_UnhookWindow();

			if(window is not null)
			{
				window.LostFocus += _Window_LostFocus;
				window.LocationChanged += _Window_Moved;
				window.SizeChanged += _Window_Moved;
				window.MouseDown += _Window_MouseDown;
				_Window = window;
			}
		}


		/// <summary>Unhooks the events of the window the control belongs to.</summary>
		private void _UnhookWindow()
		{
			if(_Window is null) { return; }

			_Window.LostFocus -= _Window_LostFocus;
			_Window.LocationChanged -= _Window_Moved;
			_Window.SizeChanged -= _Window_Moved;
			_Window.MouseDown -= _Window_MouseDown;
			_Window = null;
		}


		/// <summary>Gets the text of the control.</summary>
		/// <returns>Returns the text.</returns>
		private string _GetText()
		{
			return _Target._Text;
		}


		/// <summary>Gets the caret index clamped to the text length.</summary>
		/// <param name="text">Control text.</param>
		/// <returns>Returns the caret index.</returns>
		private int _GetCaret(string text)
		{
			return Math.Clamp(_Target._GetSelection().Start, 0, text.Length);
		}


		/// <summary>Gets the screen bounds of a character.</summary>
		/// <param name="index">Character index.</param>
		/// <returns>Returns the bounds of the character, or the top line of the control if the platform does not report character
		///          positions.</returns>
		private RectangleF _GetCharacterBounds(int index)
		{
			RectangleF? rval = _Target._GetCharacterBounds(index);

			if(rval is RectangleF bounds) { return bounds; }
			return new RectangleF(Control.PointToScreen(PointF.Empty), new SizeF(1f, Control.Height));
		}


		/// <summary>Gets the index of the active parameter of the displayed signature.</summary>
		/// <returns>Returns the parameter index, or -1 if no parameter is active.</returns>
		private int _GetParameterIndex()
		{
			if((_Call is null) || (_Signatures.Length == 0)) { return -1; }
			return _Signatures[_SignatureIndex].GetParameterIndex(_Call.ArgumentIndex);
		}


		/// <summary>Selects the first signature that accepts the current argument, unless a signature has been chosen explicitly.</summary>
		private void _SelectSignature()
		{
			if(_SignatureFixed || (_Call is null)) { return; }

			for(int i = 0; i < _Signatures.Length; i++)
			{
				if(!_Signatures[i].Accepts(_Call.ArgumentIndex)) { continue; }

				_SignatureIndex = i;
				return;
			}
		}


		/// <summary>Raises the selection changed event if the displayed signature or the active parameter has changed.</summary>
		private void _NotifySelection()
		{
			(SignatureInfo? Signature, int SignatureIndex, int ParameterIndex, int ArgumentIndex) current = (null, -1, -1, -1);

			if((_State == _SessionState.ACTIVE) && (_Signatures.Length > 0) && (_Call is not null))
			{
				current = (_Signatures[_SignatureIndex], _SignatureIndex, _GetParameterIndex(), _Call.ArgumentIndex);
			}

			if(ReferenceEquals(current.Signature, _Notified.Signature) && (current.SignatureIndex == _Notified.SignatureIndex) && (current.ParameterIndex == _Notified.ParameterIndex) && (current.ArgumentIndex == _Notified.ArgumentIndex)) { return; }

			_Notified = current;
			_Parent._OnSelectionChanged(new SignatureHelpSelectionChangedEventArgs(Control, current.Signature, current.SignatureIndex, current.ParameterIndex, current.ArgumentIndex));
		}


		/// <summary>Shows the displayed signature, or hides the window if the call has no signatures.</summary>
		/// <remarks>The window is anchored at the name of the call. If the name is on another line than the caret, the window is
		///          anchored at the start of the caret line.</remarks>
		private void _Show()
		{
			// the window stays hidden while the caret is scrolled out of the editor
			bool visible = ((!_Target._IsEditor) || (_Target._GetCharacterBounds(_Target._GetSelection().Start) is not null));

			if((_Call is null) || (_Signatures.Length == 0) || (!visible))
			{
				if(_Parent._ActiveBinding == this) { _Parent._Window?._Hide(); }
				_NotifySelection();
				return;
			}

			_SignatureHelpWindow window = _Parent._GetWindow();
			string text = _GetText();
			int caret = _GetCaret(text);
			int nameStart = Math.Min(_Call.NameStart, text.Length);
			bool scrolled = (_Target._IsEditor && (_Target._GetCharacterBounds(nameStart) is null));
			RectangleF anchor = _GetCharacterBounds(nameStart);
			RectangleF caretBounds = _GetCharacterBounds(caret);
			(Color Back, Color Fore, Color Detail, Color Highlight, Color Border) colors = _Parent._GetWindowColors(Control);

			if(scrolled || (Math.Abs(anchor.Top - caretBounds.Top) > (caretBounds.Height / 2f)))
			{
				int lineStart = ((caret == 0) ? 0 : (text.LastIndexOf('\n', caret - 1) + 1));
				anchor = new RectangleF(_GetCharacterBounds(lineStart).Left, caretBounds.Top, 1f, caretBounds.Height);
			}

			window._ApplyStyle(_Target._Font, colors.Back, colors.Fore, colors.Detail, colors.Highlight, _Parent.HighlightStyle, colors.Border);
			window._ShowSignature(anchor, _Signatures[_SignatureIndex], _SignatureIndex, _Signatures.Length, _GetParameterIndex(), _Parent.ShowDescriptions, _Parent.MaximumWidth, Control.ParentWindow);

			// a pending key may have ended the session while the window was placed
			if((_State == _SessionState.NONE) || (_Parent._ActiveBinding != this)) { return; }

			_HookWindow(Control.ParentWindow);
			_NotifySelection();
		}


		/// <summary>Finds the call at the caret.</summary>
		/// <returns>Returns the call, or NULL if the caret is not within a call.</returns>
		private SignatureCall? _Parse()
		{
			string text = _GetText();
			return _Parser.Parse(text, _GetCaret(text));
		}


		/// <summary>Starts a session if the caret is within a call.</summary>
		/// <param name="trigger">Trigger.</param>
		/// <param name="triggerCharacter">Trigger character.</param>
		/// <remarks>If the parser fails, no session is started; within a session, parser exceptions end the session with
		///          <see cref="SignatureHelpCloseReason.ERROR"/>.</remarks>
		private void _TryStart(SignatureHelpTrigger trigger, char triggerCharacter)
		{
			SignatureCall? call;

			if((trigger == SignatureHelpTrigger.SHORTCUT) || (trigger == SignatureHelpTrigger.MANUAL)) { _Target._ScrollToCaret(); }

			try
			{
				call = _Parse();
			}
			catch(Exception) { return; }

			if(call is not null) { _Request(trigger, triggerCharacter, call, true); }
		}


		/// <summary>Parses the call at the caret again and updates the session.</summary>
		private void _Update()
		{
			SignatureCall? call;

			if((_State == _SessionState.NONE) || _Disposed) { return; }

			try
			{
				call = _Parse();
			}
			catch(Exception ex)
			{
				_Close(SignatureHelpCloseReason.ERROR, ex);
				return;
			}

			if(call is null)
			{
				_Close(SignatureHelpCloseReason.CALL_LEFT);
				return;
			}

			if(!call.IsSameCall(_Call))
			{
				_Request(SignatureHelpTrigger.CALL_CHANGED, '\0', call, false);
				return;
			}

			_Call = call;

			if(_State == _SessionState.ACTIVE)
			{
				_SelectSignature();
				_Show();
			}
		}


		/// <summary>Parses the call at the caret after pending events have been processed.</summary>
		private void _UpdateLater()
		{
			if(_State == _SessionState.NONE) { return; }
			Application.Instance.AsyncInvoke(_Update);
		}


		/// <summary>Requests the signatures of a call.</summary>
		/// <param name="trigger">Trigger.</param>
		/// <param name="triggerCharacter">Trigger character.</param>
		/// <param name="call">Call.</param>
		/// <param name="newSession">Determines if a new session is started.</param>
		private void _Request(SignatureHelpTrigger trigger, char triggerCharacter, SignatureCall call, bool newSession)
		{
			CancellationTokenSource cancellation;
			SignatureHelpContext context;
			ISignatureHelpSource? source;
			ValueTask<SignatureHelpResult?> task;
			string text;
			int version;

			if(_Disposed) { return; }

			_Cancellation?.Cancel();
			cancellation = _Cancellation = new CancellationTokenSource();
			version = ++_Version;
			text = _GetText();
			context = new SignatureHelpContext(Control, text, _GetCaret(text), call, trigger, triggerCharacter);

			if(newSession)
			{
				SignatureHelpStartingEventArgs e = new(context);

				_Parent._Activate(this);
				_Parent._OnStarting(e);
				if(e.Cancel || (version != _Version))
				{
					if((_State == _SessionState.NONE) && (_Parent._ActiveBinding == this)) { _Parent._ActiveBinding = null; }
					return;
				}
			}

			_State = _SessionState.PENDING;
			_Call = call;
			_SignatureFixed = false;

			try
			{
				source = (Source ?? _Parent.Source);
				task = ((source is null) ? ValueTask.FromResult<SignatureHelpResult?>(null) : source.GetSignaturesAsync(context, cancellation.Token));
			}
			catch(OperationCanceledException) { return; }
			catch(Exception ex)
			{
				_Close(SignatureHelpCloseReason.ERROR, ex);
				return;
			}

			if(task.IsCompletedSuccessfully)
			{
				_Apply(context, task.Result);
				return;
			}

			if(_Parent._ActiveBinding == this) { _Parent._Window?._Hide(); }
			_Await(task, context, version);
		}


		/// <summary>Waits for an asynchronous result of the source.</summary>
		/// <param name="task">Pending result.</param>
		/// <param name="context">Request context.</param>
		/// <param name="version">Request version.</param>
		/// <remarks>The result is applied on the UI thread.</remarks>
		private async void _Await(ValueTask<SignatureHelpResult?> task, SignatureHelpContext context, int version)
		{
			SignatureHelpResult? result = null;
			Exception? error = null;

			try
			{
				result = await task;
			}
			catch(OperationCanceledException) { return; }
			catch(Exception ex) { error = ex; }

			Application.Instance.AsyncInvoke(() =>
			{
				if((version != _Version) || _Disposed) { return; }

				if(error is not null)
				{
					_Close(SignatureHelpCloseReason.ERROR, error);
				}
				else { _Apply(context, result); }
			});
		}


		/// <summary>Applies a source result to the session.</summary>
		/// <param name="context">Request context.</param>
		/// <param name="result">Source result.</param>
		private void _Apply(SignatureHelpContext context, SignatureHelpResult? result)
		{
			SignatureCall? call;
			SignatureHelpPopulatingEventArgs e;

			try
			{
				call = _Parse();
			}
			catch(Exception ex)
			{
				_Close(SignatureHelpCloseReason.ERROR, ex);
				return;
			}

			if(call is null)
			{
				_Close(SignatureHelpCloseReason.CALL_LEFT);
				return;
			}

			if(!call.IsSameCall(context.Call))
			{
				_Request(SignatureHelpTrigger.CALL_CHANGED, '\0', call, false);
				return;
			}

			if(!Control.HasFocus)
			{
				_Close(SignatureHelpCloseReason.FOCUS_LOST);
				return;
			}

			e = new SignatureHelpPopulatingEventArgs(context, result);
			_Parent._OnPopulating(e);

			if(_State == _SessionState.NONE) { return; }

			_Call = call;
			_Signatures = e.Signatures.Where(m => m is not null).ToArray();

			if((_Signatures.Length == 0) && (context.Trigger != SignatureHelpTrigger.CALL_CHANGED))
			{
				_Close(SignatureHelpCloseReason.NO_SIGNATURES);
				return;
			}

			_State = _SessionState.ACTIVE;
			_SignatureFixed = ((e.ActiveSignature is not null) && (_Signatures.Length > 0));
			_SignatureIndex = ((_Signatures.Length == 0) ? 0 : Math.Clamp(e.ActiveSignature ?? 0, 0, _Signatures.Length - 1));

			_SelectSignature();
			_Show();
		}


		/// <summary>Ends the current session.</summary>
		/// <param name="reason">Close reason.</param>
		/// <param name="exception">Exception that caused the session to end.</param>
		private void _Close(SignatureHelpCloseReason reason, Exception? exception = null)
		{
			if(_State == _SessionState.NONE) { return; }

			_State = _SessionState.NONE;
			_Version++;
			_Cancellation?.Cancel();
			_Cancellation = null;

			if(_Parent._ActiveBinding == this)
			{
				_Parent._Window?._Hide();
				_Parent._ActiveBinding = null;
			}

			_NotifySelection();

			_Call = null;
			_Signatures = [];
			_SignatureIndex = 0;
			_SignatureFixed = false;
			_UnhookWindow();

			_Parent._OnClosed(new SignatureHelpClosedEventArgs(Control, reason, exception));
		}


		/// <summary>Handles a key press.</summary>
		/// <param name="e">Event arguments.</param>
		/// <remarks>Keys that have already been handled, for example by an open auto completion list, are ignored, and so are Escape and
		///          the navigation keys while the linked auto completion list is visible.</remarks>
		private void _HandleKey(KeyEventArgs e)
		{
			bool free;

			_KeyPending = false;

			if((ShortcutKeys != Keys.None) && (e.Key != Keys.None) && (e.KeyData == ShortcutKeys))
			{
				e.Handled = true;
				Start(SignatureHelpTrigger.SHORTCUT);
				return;
			}

			// the characters of an editor follow as text input
			if(e.IsChar && (!_Target._IsEditor) && (!char.IsControl(e.KeyChar)) && ((e.Modifiers & (Keys.Control | Keys.Alt)) != Keys.Control) && ((e.Modifiers & (Keys.Control | Keys.Alt)) != Keys.Alt))
			{
				_KeyPending = true;
				_KeyChar = e.KeyChar;
			}

			if(_State == _SessionState.NONE) { return; }

			free = ((!e.Handled) && (!_Parent._IsCompletionVisible(Control)) && (e.Modifiers == Keys.None));

			if(free && (e.Key == Keys.Escape))
			{
				if(_WindowVisible) { e.Handled = true; }
				_Close(SignatureHelpCloseReason.CANCELLED);
				return;
			}

			if(free && ((e.Key == Keys.Up) || (e.Key == Keys.Down)) && _WindowVisible && (_Signatures.Length > 1))
			{
				Cycle((e.Key == Keys.Up) ? -1 : 1);
				e.Handled = true;
				return;
			}

			if((!e.Handled) && _IsCaretKey(e.Key)) { _UpdateLater(); }
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the control.</summary>
		public Control Control
		{
			get { return _Target._Control; }
		}


		/// <summary>Gets or sets if signature help is enabled.</summary>
		public bool Enabled
		{
			get { return _Enabled; }
			set
			{
				_Enabled = value;

				if(value)
				{
					_Hook();
				}
				else
				{
					_Close(SignatureHelpCloseReason.MANUAL);
					_Unhook();
				}
			}
		}


		/// <summary>Gets or sets if signature help starts automatically when a trigger character is typed.</summary>
		public bool AutoStart
		{
			get; set;
		} = true;


		/// <summary>Gets or sets the shortcut keys.</summary>
		public Keys ShortcutKeys
		{
			get; set;
		} = Keys.Control | Keys.Shift | Keys.Space;


		/// <summary>Gets or sets the trigger characters, NULL for the provider setting.</summary>
		public string? TriggerCharacters
		{
			get; set;
		}


		/// <summary>Gets or sets the source, NULL for the provider source.</summary>
		public ISignatureHelpSource? Source
		{
			get; set;
		}


		/// <summary>Gets or sets the parser, NULL for the provider parser.</summary>
		public ISignatureCallParser? Parser
		{
			get; set;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public methods                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Starts a session, or updates the running session.</summary>
		/// <param name="trigger">Trigger.</param>
		public void Start(SignatureHelpTrigger trigger)
		{
			if(_State != _SessionState.NONE)
			{
				_Update();
				return;
			}

			_TryStart(trigger, '\0');
		}


		/// <summary>Starts or updates a session after an auto completion item with an opening parenthesis has been inserted.</summary>
		public void StartAfterCompletion()
		{
			if((!_Enabled) || (!AutoStart) || _Disposed) { return; }

			if(_State != _SessionState.NONE)
			{
				_Update();
				return;
			}

			_TryStart(SignatureHelpTrigger.AUTO_COMPLETION, '\0');
		}


		/// <summary>Ends the current session.</summary>
		/// <param name="reason">Close reason.</param>
		public void Close(SignatureHelpCloseReason reason)
		{
			_Close(reason);
		}


		/// <summary>Displays another signature.</summary>
		/// <param name="delta">Number of signatures to move, negative to move backwards; the selection wraps around.</param>
		public void Cycle(int delta)
		{
			int count = _Signatures.Length;

			if((_State != _SessionState.ACTIVE) || (count < 2)) { return; }

			_SignatureIndex = (((_SignatureIndex + delta) % count) + count) % count;
			_SignatureFixed = true;
			_Show();
		}


		/// <summary>Gives the keyboard focus back to the control.</summary>
		public void Focus()
		{
			if((!_Disposed) && (!Control.HasFocus)) { Control.Focus(); }
		}


		/// <summary>Handles a key that has been pressed while the signature window had the keyboard focus.</summary>
		/// <param name="e">Event arguments.</param>
		public void HandleForeignKey(KeyEventArgs e)
		{
			_HandleKey(e);
			if(!e.Handled) { Focus(); }
		}


		/// <summary>Suspends tracking of text and caret changes.</summary>
		public void SuspendTracking()
		{
			_TrackingSuspended++;
		}


		/// <summary>Resumes tracking of text and caret changes.</summary>
		/// <remarks>When the last suspension ends, the call at the caret is checked again.</remarks>
		public void ResumeTracking()
		{
			if(_TrackingSuspended == 0) { return; }
			if(--_TrackingSuspended > 0) { return; }

			_Update();
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// event handlers                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Handles the UnLoad event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>The session ends when the control is removed from its window. A disposed control is unbound.</remarks>
		private void Control_UnLoad(object? sender, EventArgs e)
		{
			_Close(SignatureHelpCloseReason.FOCUS_LOST);
			if(Control.IsDisposed) { _Parent._Unbind(Control); }
		}


		/// <summary>Handles the KeyDown event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void Control_KeyDown(object? sender, KeyEventArgs e)
		{
			if(!_Target._IsComposing) { _HandleKey(e); }
		}


		/// <summary>Handles the TextInput event of an editor.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>An input method can insert several characters at once. The last one decides then.</remarks>
		private void Control_TextInput(object? sender, TextInputEventArgs e)
		{
			if(e.Cancel || string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[^1])) { return; }
			
			_KeyPending = true;
			_KeyChar = e.Text[^1];
		}


		/// <summary>Handles scrolling, zooming and resizing of an editor.</summary>
		/// <remarks>The window follows the call and takes the new font size. It is hidden while the caret is not visible.</remarks>
		private void Control_ViewChanged()
		{
			if(_State == _SessionState.ACTIVE) { _Show(); }
		}


		/// <summary>Handles the TextChanged event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>A text change counts as typed if a character has been typed and precedes the caret. Otherwise the change has been
		///          caused by something else (for example an auto completion inserting text before the typed character is inserted),
		///          and the typed character is kept for the next change.</remarks>
		private void Control_TextChanged(object? sender, EventArgs e)
		{
			string text;
			int caret;
			bool typed;

			if(_Disposed || (_TrackingSuspended > 0)) { return; }

			text = _GetText();
			caret = _GetCaret(text);
			typed = (_KeyPending && (caret > 0) && (text[caret - 1] == _KeyChar));

			if(typed) { _KeyPending = false; }

			if(_State != _SessionState.NONE)
			{
				_Update();
				return;
			}

			if(typed && AutoStart && _TriggerCharacters.Contains(_KeyChar)) { _TryStart(SignatureHelpTrigger.TRIGGER_CHARACTER, _KeyChar); }
		}


		/// <summary>Handles the MouseDown event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void Control_MouseDown(object? sender, MouseEventArgs e)
		{
			_UpdateLater();
		}


		/// <summary>Handles the LostFocus event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>The check is deferred, because some platforms move the focus briefly while a popup window is clicked.</remarks>
		private void Control_LostFocus(object? sender, EventArgs e)
		{
			Application.Instance.AsyncInvoke(() =>
			{
				if(_Disposed || Control.HasFocus) { return; }
				if(_Parent._ContainsPoint(Mouse.Position)) { return; }

				_Close(SignatureHelpCloseReason.FOCUS_LOST);
			});
		}


		/// <summary>Handles the LostFocus event of the window.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void _Window_LostFocus(object? sender, EventArgs e)
		{
			Application.Instance.AsyncInvoke(() =>
			{
				if(_Disposed || (_Window?.HasFocus ?? false) || Control.HasFocus) { return; }
				if(_Parent._ContainsPoint(Mouse.Position)) { return; }

				_Close(SignatureHelpCloseReason.FOCUS_LOST);
			});
		}


		/// <summary>Handles the LocationChanged and SizeChanged events of the window.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void _Window_Moved(object? sender, EventArgs e)
		{
			if(_WindowVisible) { _Show(); }
		}


		/// <summary>Handles the MouseDown event of the window.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>The window receives clicks that no control has handled, for example clicks on labels and empty areas. Clicks
		///          outside the control end the session.</remarks>
		private void _Window_MouseDown(object? sender, MouseEventArgs e)
		{
			if(_State == _SessionState.NONE) { return; }
			if(new RectangleF(Control.PointToScreen(PointF.Empty), Control.Size).Contains(Mouse.Position)) { return; }

			_Close(SignatureHelpCloseReason.CLICKED_OUTSIDE);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] IDisposable                                                                                      //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		public void Dispose()
		{
			if(_Disposed) { return; }

			_Close(SignatureHelpCloseReason.MANUAL);
			_Disposed = true;
			_Unhook();
			_UnhookWindow();
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [enum] _SessionState                                                                                         //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>This enumeration defines the session states.</summary>
		private enum _SessionState: int
		{
			/// <summary>No session.</summary>
			NONE = 0,

			/// <summary>Signatures are being requested.</summary>
			PENDING = 1,

			/// <summary>Signatures are available.</summary>
			ACTIVE = 2
		}
	}
}
