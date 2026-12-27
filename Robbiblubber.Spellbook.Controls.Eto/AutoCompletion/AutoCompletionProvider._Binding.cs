namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



partial class AutoCompletionProvider
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Binding                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class represents the auto completion binding of a control and manages its auto completion sessions.</summary>
	/// <remarks>A session runs through the states <see cref="_SessionState.NONE"/>, <see cref="_SessionState.PENDING"/> (items are
	///          being requested) and <see cref="_SessionState.ACTIVE"/> (items are available and filtered locally). Each request is
	///          stamped with a version number; results of outdated requests are discarded.</remarks>
	private class _Binding: IDisposable
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private constants                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Delay in seconds before the loading indicator is shown.</summary>
		private const double _LOADING_DELAY = 0.15;

		/// <summary>Maximum width of the description window.</summary>
		private const float _DESCRIPTION_WIDTH = 320f;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Parent provider.</summary>
		private readonly AutoCompletionProvider _Parent;

		/// <summary>Access to the text of the control.</summary>
		private readonly _TextTarget _Target;

		/// <summary>Enabled flag.</summary>
		private bool _Enabled = false;

		/// <summary>Determines if the control events are hooked.</summary>
		private bool _Hooked = false;

		/// <summary>Disposed flag.</summary>
		private bool _Disposed = false;

		/// <summary>Unsorted items of the last result, used to detect repeated results.</summary>
		private IAutoCompletionItem[]? _SortCacheInput = null;

		/// <summary>Sorted items of the last result.</summary>
		private IAutoCompletionItem[]? _SortCacheOutput = null;

		/// <summary>Pattern of the last filter run, NULL if the next run has to check all items.</summary>
		private string? _LastFilterPattern = null;

		/// <summary>Indices of the items that matched in the last filter run, in ascending order.</summary>
		private int[] _LastFilterIndices = [];

		/// <summary>Timer of the typing delay, NULL if no request is waiting for the delay.</summary>
		private UITimer? _DelayTimer = null;

		/// <summary>Timer of the loading indicator, NULL if it is not running.</summary>
		private UITimer? _LoadingTimer = null;

		/// <summary>Session state.</summary>
		private _SessionState _State = _SessionState.NONE;

		/// <summary>Context of the current session.</summary>
		private AutoCompletionContext? _Context = null;

		/// <summary>Trigger of the current session.</summary>
		private AutoCompletionTrigger _Trigger = AutoCompletionTrigger.TYPING;

		/// <summary>Start index of the replaced text range.</summary>
		private int _ReplaceStart = 0;

		/// <summary>Length of the replaced text range as defined by the result.</summary>
		private int? _ReplaceLength = null;

		/// <summary>Caret index at the time of the request.</summary>
		private int _RequestCaret = 0;

		/// <summary>Sorted session items.</summary>
		private IAutoCompletionItem[] _Items = [];

		/// <summary>Displayed items.</summary>
		private readonly List<IAutoCompletionItem> _Filtered = new();

		/// <summary>Determines if the session items have images.</summary>
		private bool _HasImages = false;

		/// <summary>Determines if the session result is incomplete.</summary>
		private bool _IsIncomplete = false;

		/// <summary>Effective match mode of the session.</summary>
		private ListMatchMode _SessionMatchMode = ListMatchMode.PREFIX;

		/// <summary>Effective filter mode of the session.</summary>
		private ListFilterMode _SessionFilterMode = ListFilterMode.FILTER;

		/// <summary>Effective case sensitivity of the session.</summary>
		private bool _SessionCaseSensitive = false;

		/// <summary>Current filter pattern.</summary>
		private string _Pattern = string.Empty;

		/// <summary>Number of items that start with the pattern.</summary>
		private int _PrefixMatchCount = 0;

		/// <summary>Index of the item closest to the pattern in <see cref="ListFilterMode.SELECT"/> mode.</summary>
		private int _NearestIndex = -1;

		/// <summary>Determines if the user has selected an item explicitly.</summary>
		private bool _UserNavigated = false;

		/// <summary>Request version.</summary>
		private int _Version = 0;

		/// <summary>Cancellation token source of the current request.</summary>
		private CancellationTokenSource? _Cancellation = null;

		/// <summary>Determines if a key has been typed and the next text change results from it.</summary>
		private bool _KeyPending = false;

		/// <summary>Typed key character, '\b' for deletions.</summary>
		private char _KeyChar = '\0';

		/// <summary>Determines if an item is being inserted.</summary>
		private bool _Accepting = false;

		/// <summary>Start index of the word for which auto completion has been cancelled, -1 if auto start is not suppressed.</summary>
		private int _SuppressedWordStart = -1;

		/// <summary>Caret index after the last keystroke in the suppressed word.</summary>
		private int _SuppressedCaret = -1;

		/// <summary>Window the control belongs to while a session is running.</summary>
		private Window? _Window = null;

		/// <summary>Tracking suspension counter.</summary>
		private int _TrackingSuspended = 0;

		/// <summary>Control text after the last processed change, used to ignore formatting-only changes.</summary>
		private string? _LastText = null;

		/// <summary>Window size chosen by the user, empty if the user has not resized the window.</summary>
		private SizeF _UserBoxSize = SizeF.Empty;

		/// <summary>Window width of the current session; the window only grows within a session.</summary>
		private float _SessionBoxWidth = 0f;

		/// <summary>Font size the popup window has been measured with.</summary>
		private float _FontSize = 0f;

		/// <summary>Item reported by the last selection change notification.</summary>
		private IAutoCompletionItem? _NotifiedItem = null;

		/// <summary>Determines if the next result comes from an explicit start (shortcut keys or code).</summary>
		private bool _ExplicitPending = false;

		/// <summary>Usage counts of the session items, aligned with the sorted items; NULL if usage ranking does not apply.</summary>
		private int[]? _Usage = null;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="parent">Parent provider.</param>
		/// <param name="control">Control.</param>
		public _Binding(AutoCompletionProvider parent, Control control)
		{
			_Parent = parent;
			_Target = new _TextTarget(control);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private properties                                                                                           //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the effective word characters.</summary>
		private string _WordCharacters
		{
			get { return (WordCharacters ?? _Parent.WordCharacters ?? string.Empty); }
		}


		/// <summary>Gets the effective trigger characters.</summary>
		private string _TriggerCharacters
		{
			get { return (TriggerCharacters ?? _Parent.TriggerCharacters ?? string.Empty); }
		}


		/// <summary>Gets the effective commit characters.</summary>
		private string _CommitCharacters
		{
			get { return (CommitCharacters ?? _Parent.CommitCharacters ?? string.Empty); }
		}


		/// <summary>Gets the effective window size.</summary>
		private Size _BoxSize
		{
			get { return (BoxSize.IsEmpty ? _Parent.BoxSize : BoxSize); }
		}


		/// <summary>Gets if the window width adjusts to the items.</summary>
		private bool _BoxAutoSize
		{
			get { return (BoxAutoSize ?? _Parent.BoxAutoSize); }
		}


		/// <summary>Gets if the window can be resized by the user.</summary>
		private bool _BoxResizable
		{
			get { return (BoxResizable ?? _Parent.BoxResizable); }
		}


		/// <summary>Gets if usage ranking is enabled.</summary>
		private bool _UsageRanking
		{
			get { return (UsageRanking ?? _Parent.UsageRanking); }
		}


		/// <summary>Gets the usage history scope of the control.</summary>
		private string _Scope
		{
			get { return (Control.ID ?? string.Empty); }
		}


		/// <summary>Gets the popup window if it is visible for this binding, otherwise NULL.</summary>
		private _ListPopup? _VisiblePopup
		{
			get
			{
				if((_State == _SessionState.NONE) || (_Parent._ActiveBinding != this)) { return null; }
				if((_Parent._Popup is null) || _Parent._Popup.IsDisposed || (!_Parent._Popup.Visible)) { return null; }

				return _Parent._Popup;
			}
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
			Control.MouseWheel += Control_MouseWheel;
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
			Control.MouseWheel -= Control_MouseWheel;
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


		/// <summary>Stops a timer.</summary>
		/// <param name="timer">Timer, set to NULL.</param>
		private static void _StopTimer(ref UITimer? timer)
		{
			if(timer is null) { return; }

			timer.Stop();
			timer.Dispose();
			timer = null;
		}


		/// <summary>Returns if a character is a word character.</summary>
		/// <param name="c">Character.</param>
		/// <returns>Returns <c>true</c> if the character is a word character, otherwise returns <c>false</c>.</returns>
		private bool _IsWordCharacter(char c)
		{
			return (char.IsLetterOrDigit(c) || _WordCharacters.Contains(c));
		}


		/// <summary>Gets the start index of the word preceding a position.</summary>
		/// <param name="text">Text.</param>
		/// <param name="caret">Position.</param>
		/// <returns>Returns the word start index.</returns>
		private int _GetWordStart(string text, int caret)
		{
			int rval = caret;

			while((rval > 0) && _IsWordCharacter(text[rval - 1])) { rval--; }
			return rval;
		}


		/// <summary>Gets the qualifier of a word.</summary>
		/// <param name="text">Text.</param>
		/// <param name="wordStart">Word start index.</param>
		/// <returns>Returns the qualifier.</returns>
		private string _GetQualifier(string text, int wordStart)
		{
			if((wordStart == 0) || (text[wordStart - 1] != '.')) { return string.Empty; }

			int end = wordStart - 1;
			int start = end;

			while((start > 0) && (_IsWordCharacter(text[start - 1]) || (text[start - 1] == '.'))) { start--; }
			return text.Substring(start, end - start);
		}


		/// <summary>Gets the text of the control.</summary>
		/// <returns>Returns the text.</returns>
		private string _GetText()
		{
			return _Target._Text;
		}


		/// <summary>Gets the selection of the control.</summary>
		/// <returns>Returns the start and the length of the selection.</returns>
		private (int Start, int Length) _GetSelection()
		{
			return _Target._GetSelection();
		}


		/// <summary>Gets the caret index clamped to the text length.</summary>
		/// <param name="text">Control text.</param>
		/// <returns>Returns the caret index.</returns>
		private int _GetCaret(string text)
		{
			return Math.Clamp(_GetSelection().Start, 0, text.Length);
		}


		/// <summary>Creates a context for the current control state.</summary>
		/// <param name="trigger">Trigger.</param>
		/// <param name="triggerCharacter">Trigger character.</param>
		/// <returns>Returns the context.</returns>
		private AutoCompletionContext _CreateContext(AutoCompletionTrigger trigger, char triggerCharacter)
		{
			string text = _GetText();
			int caret = _GetCaret(text);
			int wordStart = _GetWordStart(text, caret);

			return new AutoCompletionContext(Control, text, caret, wordStart, _GetQualifier(text, wordStart), trigger, triggerCharacter);
		}


		/// <summary>Returns if the session continues after a text change.</summary>
		/// <param name="c">Typed character.</param>
		/// <param name="caret">Caret index.</param>
		/// <param name="wordStart">Word start index.</param>
		/// <returns>Returns <c>true</c> if the session continues, otherwise returns <c>false</c>.</returns>
		private bool _IsInSession(char c, int caret, int wordStart)
		{
			if(_Context is null) { return false; }
			if((c != '\b') && (!_IsWordCharacter(c))) { return false; }

			return ((wordStart == _Context.WordStart) && (caret >= _Context.WordStart));
		}


		/// <summary>Gets the screen bounds of the anchor character of the popup window.</summary>
		/// <param name="text">Control text.</param>
		/// <returns>Returns the bounds of the first replaced character, or the bounds of the control if the platform does not report
		///          character positions.</returns>
		private RectangleF _GetAnchor(string text)
		{
			RectangleF? rval = _Target._GetCharacterBounds(Math.Min(_ReplaceStart, text.Length));

			if(rval is RectangleF bounds) { return bounds; }
			return new RectangleF(Control.PointToScreen(PointF.Empty), new SizeF(1f, Control.Height));
		}


		/// <summary>Configures and positions the popup window.</summary>
		/// <param name="popup">Popup window.</param>
		/// <param name="text">Control text.</param>
		/// <remarks>Window size: the size chosen by the user, if any; otherwise the measured width (only growing within a session) if
		///          auto size is enabled; otherwise the box size. Minimum and maximum size apply to the user size and the measured size.</remarks>
		private void _Position(_ListPopup popup, string text)
		{
			SizeF minimum = _Parent.MinimumBoxSize;
			SizeF maximum = _Parent.MaximumBoxSize;
			SizeF size;

			// the completed word may have been scrolled out of the editor
			if(_Target._IsEditor && (_Target._GetCharacterBounds(Math.Min(_ReplaceStart, text.Length)) is null))
			{
				_Close(AutoCompletionCloseReason.CARET_MOVED);
				return;
			}

			maximum = new SizeF(Math.Max(maximum.Width, minimum.Width), Math.Max(maximum.Height, minimum.Height));

			if(!_UserBoxSize.IsEmpty)
			{
				size = _UserBoxSize;
			}
			else if(_BoxAutoSize)
			{
				_SessionBoxWidth = Math.Max(_SessionBoxWidth, _ListPopup._MeasureWidth(_Filtered, _HasImages, _Target._Font));
				size = new SizeF(_SessionBoxWidth, maximum.Height);
			}
			else
			{
				size = _BoxSize;
				maximum = new SizeF(Math.Max(maximum.Width, size.Width), Math.Max(maximum.Height, size.Height));
			}

			popup._SetResizable(_BoxResizable, minimum, maximum);
			popup._ShowAtLine(_GetAnchor(text), size, Control.ParentWindow);

			// a pending key may have ended the session while the window was placed
			if((_State == _SessionState.NONE) || (_Parent._ActiveBinding != this)) { return; }

			_HookWindow(Control.ParentWindow);
			UpdateSelection();
		}


		/// <summary>Shows or hides the description of the selected item.</summary>
		private void _UpdateDescription()
		{
			_ListPopup? popup = _VisiblePopup;
			IListItem? item = popup?._SelectedItem;

			if((popup is null) || (item is null) || (!_Parent.ShowDescriptions) || string.IsNullOrEmpty(item.Description))
			{
				_Parent._Description?._Hide();
				return;
			}

			(Color Back, Color Fore, Color SelectionBack, Color SelectionFore, Color Detail, Color Border, Color Highlight) colors = _Parent._GetPopupColors(Control).Colors;
			_Parent._GetDescriptionWindow()._ShowFor(popup.Bounds, item.Description, _Target._Font, colors.Back, colors.Fore, colors.Border, _DESCRIPTION_WIDTH, Control.ParentWindow, popup._RightToLeft);
		}


		/// <summary>Raises the selection changed event if the selected item has changed.</summary>
		/// <param name="item">Selected item.</param>
		private void _NotifySelection(IAutoCompletionItem? item)
		{
			if(ReferenceEquals(item, _NotifiedItem)) { return; }

			_NotifiedItem = item;
			_Parent._OnSelectionChanged(new AutoCompletionSelectionChangedEventArgs(Control, item));
		}


		/// <summary>Prepares the popup window for display.</summary>
		/// <returns>Returns the popup window.</returns>
		private _ListPopup _PreparePopup()
		{
			_ListPopup rval = _Parent._GetPopup();
			((Color Back, Color Fore, Color SelectionBack, Color SelectionFore, Color Detail, Color Border, Color Highlight) colors, Themes.Theme theme) = _Parent._GetPopupColors(Control);

			_FontSize = _Target._Font.Size;
			rval._ApplyStyle(_Target._Font, colors, theme, _Parent._GetImage, _Parent.HighlightStyle);
			rval._RightToLeft = TextDirection.IsRightToLeft(Control);

			return rval;
		}


		/// <summary>Filters the session items and updates the popup window.</summary>
		/// <param name="text">Control text.</param>
		/// <param name="caret">Caret index.</param>
		/// <param name="acceptSingleMatch">Determines if a single matching item is accepted directly instead of being shown.</param>
		private void _Refilter(string text, int caret, bool acceptSingleMatch = false)
		{
			int start = Math.Min(_ReplaceStart, text.Length);
			int selected = -1, matchCount = 0;
			int[]? usage = _Usage;
			bool explicitStart = ((_Trigger == AutoCompletionTrigger.SHORTCUT) || (_Trigger == AutoCompletionTrigger.MANUAL));

			_Pattern = ((caret > start) ? text.Substring(start, caret - start) : string.Empty);
			_Filtered.Clear();
			_PrefixMatchCount = 0;
			_NearestIndex = -1;
			_UserNavigated = false;

			if(_SessionFilterMode == ListFilterMode.FILTER)
			{
				List<(int Score, int Index)> matches = new();
				List<int> indices = new();
				bool narrowing = ((_LastFilterPattern is not null) && (_Pattern.Length > _LastFilterPattern.Length) && _Pattern.StartsWith(_LastFilterPattern, (_SessionCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)));
				int count = (narrowing ? _LastFilterIndices.Length : _Items.Length);

				for(int j = 0; j < count; j++)
				{
					int i = (narrowing ? _LastFilterIndices[j] : j);
					int score = _ListMatcher._Match(_Items[i].FilterText ?? _Items[i].Text, _Pattern, _SessionMatchMode, _SessionCaseSensitive);

					if(score < 0) { continue; }
					if(score >= _ListMatcher._SCORE_PREFIX) { _PrefixMatchCount++; }
					matches.Add((score, i));
					indices.Add(i);
				}

				_LastFilterPattern = _Pattern;
				_LastFilterIndices = indices.ToArray();

				if(_Pattern.Length > 0)
				{
					matches.Sort((m, n) =>
					{
						int rval = _ListMatcher._GetClass(n.Score).CompareTo(_ListMatcher._GetClass(m.Score));

						if((rval == 0) && (usage is not null)) { rval = usage[n.Index].CompareTo(usage[m.Index]); }
						if(rval == 0) { rval = n.Score.CompareTo(m.Score); }
						if(rval == 0) { rval = m.Index.CompareTo(n.Index); }

						return rval;
					});
				}

				foreach((int Score, int Index) i in matches) { _Filtered.Add(_Items[i.Index]); }

				matchCount = _Filtered.Count;
				if((_Filtered.Count > 0) && ((_Pattern.Length > 0) || explicitStart)) { selected = 0; }
			}
			else
			{
				int bestScore = -1, bestPrefix = 0;

				for(int i = 0; i < _Items.Length; i++)
				{
					string filterText = (_Items[i].FilterText ?? _Items[i].Text);
					int score = _ListMatcher._Match(filterText, _Pattern, _SessionMatchMode, _SessionCaseSensitive);

					if(score >= _ListMatcher._SCORE_PREFIX) { _PrefixMatchCount++; }
					if(score >= 0) { matchCount++; }

					if(_IsBetter(score, i, bestScore, selected, usage))
					{
						bestScore = score;
						selected = i;
					}
					else if((score < 0) && (bestScore < 0))
					{
						int prefix = _ListMatcher._CommonPrefixLength(filterText, _Pattern, _SessionCaseSensitive);
						if(prefix > bestPrefix)
						{
							bestPrefix = prefix;
							_NearestIndex = i;
						}
					}
				}

				_Filtered.AddRange(_Items);

				if((_Pattern.Length == 0) && (!explicitStart)) { selected = -1; }
			}

			if(acceptSingleMatch && _Parent.AcceptSingleMatch && (matchCount == 1) && (selected >= 0))
			{
				if(_Accept(_Filtered[selected])) { return; }
			}

			_ShowFiltered(text, selected);
		}


		/// <summary>Returns if a match is better than the best match so far (SELECT mode).</summary>
		/// <param name="score">Match score.</param>
		/// <param name="index">Item index.</param>
		/// <param name="bestScore">Score of the best match so far, negative if there is none.</param>
		/// <param name="bestIndex">Item index of the best match so far.</param>
		/// <param name="usage">Usage counts, NULL if usage ranking does not apply.</param>
		/// <returns>Returns <c>true</c> if the match is better, otherwise returns <c>false</c>.</returns>
		private bool _IsBetter(int score, int index, int bestScore, int bestIndex, int[]? usage)
		{
			int classDelta;

			if(score < 0) { return false; }
			if(bestScore < 0) { return true; }

			classDelta = _ListMatcher._GetClass(score) - _ListMatcher._GetClass(bestScore);
			if(classDelta != 0) { return (classDelta > 0); }

			if((usage is not null) && (usage[index] != usage[bestIndex])) { return (usage[index] > usage[bestIndex]); }

			return (score > bestScore);
		}


		/// <summary>Shows the filtered items in the popup window, or hides the window if there are no items.</summary>
		/// <param name="text">Control text.</param>
		/// <param name="selected">Selected index.</param>
		private void _ShowFiltered(string text, int selected)
		{
			if(_Filtered.Count == 0)
			{
				if(_Parent._ActiveBinding == this)
				{
					_Parent._Popup?._Hide();
					_Parent._Description?._Hide();
				}

				_NotifySelection(null);
				return;
			}

			_ListPopup popup = _PreparePopup();
			popup._SetItems(_Filtered.ToArray(), _HasImages, selected, _Pattern, _SessionMatchMode, _SessionCaseSensitive);

			// the selection notification may have closed the session
			if((_State == _SessionState.NONE) || (_Parent._ActiveBinding != this)) { return; }
			_Position(popup, text);
		}


		/// <summary>Returns if the selected item can be accepted by a commit character.</summary>
		/// <param name="item">Selected item.</param>
		/// <returns>Returns <c>true</c> if the selection is unambiguous, otherwise returns <c>false</c>.</returns>
		private bool _IsUnambiguous(IAutoCompletionItem item)
		{
			string filterText = (item.FilterText ?? item.Text);

			if(_UserNavigated) { return true; }
			if(_Pattern.Length == 0) { return false; }
			if(string.Equals(filterText, _Pattern, (_SessionCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))) { return true; }

			return ((_PrefixMatchCount == 1) && filterText.StartsWith(_Pattern, (_SessionCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)));
		}


		/// <summary>Returns if a key accepts the selected item.</summary>
		/// <param name="key">Key code.</param>
		/// <param name="modifiers">Modifier keys.</param>
		/// <returns>Returns <c>true</c> if the key accepts the selected item, otherwise returns <c>false</c>.</returns>
		private bool _AcceptsWith(Keys key, Keys modifiers)
		{
			if((_VisiblePopup?._SelectedItem is null) || (modifiers != Keys.None)) { return false; }

			return (((key == Keys.Enter) && _Parent.AcceptOnEnter) || ((key == Keys.Tab) && _Parent.AcceptOnTab));
		}


		/// <summary>Moves the selection in the popup window.</summary>
		/// <param name="popup">Popup window.</param>
		/// <param name="delta">Number of rows to move.</param>
		private void _Navigate(_ListPopup popup, int delta)
		{
			if(popup._Selected < 0)
			{
				popup._Selected = (((_SessionFilterMode == ListFilterMode.SELECT) && (_NearestIndex >= 0)) ? _NearestIndex : 0);
			}
			else { popup._MoveSelection(delta); }

			_UserNavigated = true;
		}


		/// <summary>Requests items from the source.</summary>
		/// <param name="trigger">Trigger.</param>
		/// <param name="triggerCharacter">Trigger character.</param>
		/// <param name="newSession">Determines if a new session is started.</param>
		/// <remarks>Typing requests wait for the typing delay; each keystroke during the delay restarts it.</remarks>
		private void _Request(AutoCompletionTrigger trigger, char triggerCharacter, bool newSession)
		{
			AutoCompletionContext context;
			int version;

			if(_Disposed || _Target._IsReadOnlyEditor) { return; }

			_Cancellation?.Cancel();
			_Cancellation = null;
			_StopTimer(ref _DelayTimer);
			version = ++_Version;
			context = _CreateContext(trigger, triggerCharacter);

			if(newSession)
			{
				AutoCompletionStartingEventArgs e = new(context);

				_Parent._Activate(this);
				_Parent._OnStarting(e);
				if(e.Cancel || (version != _Version))
				{
					if((_State == _SessionState.NONE) && (_Parent._ActiveBinding == this)) { _Parent._ActiveBinding = null; }
					return;
				}

				_State = _SessionState.PENDING;
				_HookWindow(Control.ParentWindow);
				_LastText = context.Text;
				_Context = context;
				_Trigger = trigger;
				_ReplaceStart = context.WordStart;
				_ReplaceLength = null;
				_RequestCaret = context.CaretIndex;
			}

			if((trigger == AutoCompletionTrigger.TYPING) && (_Parent.Delay > 0))
			{
				_DelayTimer = new UITimer() { Interval = _Parent.Delay / 1000.0 };
				_DelayTimer.Elapsed += (m, n) =>
				{
					_StopTimer(ref _DelayTimer);
					if((version != _Version) || _Disposed) { return; }
					_Query(_CreateContext(trigger, triggerCharacter), version);
				};
				_DelayTimer.Start();
				return;
			}

			_Query(context, version);
		}


		/// <summary>Queries the source.</summary>
		/// <param name="context">Request context.</param>
		/// <param name="version">Request version.</param>
		private void _Query(AutoCompletionContext context, int version)
		{
			CancellationTokenSource cancellation = _Cancellation = new CancellationTokenSource();
			IAutoCompletionSource? source = (Source ?? _Parent.Source);
			ValueTask<AutoCompletionResult?> task;

			if(_State == _SessionState.PENDING) { _ShowLoadingLater(version); }

			try
			{
				task = ((source is null) ? ValueTask.FromResult<AutoCompletionResult?>(null) : source.GetItemsAsync(context, cancellation.Token));
			}
			catch(OperationCanceledException) { return; }
			catch(Exception ex)
			{
				_Close(AutoCompletionCloseReason.ERROR, ex);
				return;
			}

			if(task.IsCompletedSuccessfully)
			{
				_Apply(context, task.Result);
				return;
			}

			_Await(task, context, version);
		}


		/// <summary>Waits for an asynchronous result of the source.</summary>
		/// <param name="task">Pending result.</param>
		/// <param name="context">Request context.</param>
		/// <param name="version">Request version.</param>
		/// <remarks>The result is applied on the UI thread.</remarks>
		private async void _Await(ValueTask<AutoCompletionResult?> task, AutoCompletionContext context, int version)
		{
			AutoCompletionResult? result = null;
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
					_Close(AutoCompletionCloseReason.ERROR, error);
				}
				else { _Apply(context, result); }
			});
		}


		/// <summary>Shows the loading indicator if a request takes longer than <see cref="_LOADING_DELAY"/>.</summary>
		/// <param name="version">Request version.</param>
		private void _ShowLoadingLater(int version)
		{
			_StopTimer(ref _LoadingTimer);

			_LoadingTimer = new UITimer() { Interval = _LOADING_DELAY };
			_LoadingTimer.Elapsed += (m, n) =>
			{
				_StopTimer(ref _LoadingTimer);
				if((version != _Version) || (_State != _SessionState.PENDING) || _Disposed || (!Control.HasFocus)) { return; }

				_ListPopup popup = _PreparePopup();
				popup._SetLoading(_Parent.LoadingText);
				_Position(popup, _GetText());
			};
			_LoadingTimer.Start();
		}


		/// <summary>Applies a source result to the session.</summary>
		/// <param name="context">Request context.</param>
		/// <param name="result">Source result.</param>
		private void _Apply(AutoCompletionContext context, AutoCompletionResult? result)
		{
			string text = _GetText();
			int caret = _GetCaret(text);

			_StopTimer(ref _LoadingTimer);

			if((caret < context.WordStart) || (_GetWordStart(text, caret) != context.WordStart))
			{
				_Close(AutoCompletionCloseReason.CARET_MOVED);
				return;
			}

			if(!Control.HasFocus)
			{
				_Close(AutoCompletionCloseReason.FOCUS_LOST);
				return;
			}

			AutoCompletionPopulatingEventArgs e = new(context, result);
			int version = _Version;

			_Parent._OnPopulating(e);

			if((_State == _SessionState.NONE) || (version != _Version)) { return; }

			_Context = context;
			_ReplaceStart = Math.Clamp(e.ReplaceStart ?? context.WordStart, 0, context.CaretIndex);
			_ReplaceLength = ((e.ReplaceLength is null) ? null : Math.Max(0, e.ReplaceLength.Value));
			_RequestCaret = context.CaretIndex;
			_IsIncomplete = e.IsIncomplete;
			_SessionMatchMode = (e.MatchMode ?? MatchMode ?? _Parent.MatchMode);
			_SessionFilterMode = (e.FilterMode ?? FilterMode ?? _Parent.FilterMode);
			_SessionCaseSensitive = (e.CaseSensitive ?? CaseSensitive ?? _Parent.CaseSensitive);

			_Items = _Sort(e.Items.Where(m => m is not null).ToArray());
			_LastFilterPattern = null;
			_Usage = _GetUsage();

			_HasImages = _Items.Any(m => (_Parent._GetImage(m) is not null));
			_State = _SessionState.ACTIVE;

			if((_Items.Length == 0) && (!_IsIncomplete))
			{
				_Close(AutoCompletionCloseReason.NO_ITEMS);
				return;
			}

			bool acceptSingleMatch = _ExplicitPending;

			_ExplicitPending = false;
			_Refilter(text, caret, acceptSingleMatch);
		}


		/// <summary>Gets the usage counts of the session items.</summary>
		/// <returns>Returns the usage counts aligned with the sorted items, or NULL if usage ranking does not apply.</returns>
		private int[]? _GetUsage()
		{
			Dictionary<string, int>? counts;
			int[] rval;

			if((!_UsageRanking) || (_Items.Length == 0)) { return null; }

			counts = _Parent.UsageHistory._GetScope(_Scope);
			if((counts is null) || (counts.Count == 0)) { return null; }

			rval = new int[_Items.Length];
			for(int i = 0; i < _Items.Length; i++)
			{
				if(counts.TryGetValue(_Items[i].InsertText ?? _Items[i].Text, out int count)) { rval[i] = count; }
			}

			return rval;
		}


		/// <summary>Continues the session after a keystroke.</summary>
		/// <param name="text">Control text.</param>
		/// <param name="caret">Caret index.</param>
		/// <remarks>While the typing delay of a pending request is running, each keystroke restarts the delay, so items are requested
		///          after the user has stopped typing. Once the source has been called, keystrokes do not restart the request; the
		///          result is filtered with the text typed in the meantime.</remarks>
		private void _Continue(string text, int caret)
		{
			if(_State == _SessionState.PENDING)
			{
				if(_DelayTimer is not null) { _Request(_Trigger, _KeyChar, false); }
				return;
			}

			if(_State != _SessionState.ACTIVE) { return; }

			_Refilter(text, caret);
			if(_IsIncomplete) { _Request(AutoCompletionTrigger.TYPING, _KeyChar, false); }
		}


		/// <summary>Sorts items by their sort text.</summary>
		/// <param name="items">Items.</param>
		/// <returns>Returns the sorted items.</returns>
		/// <remarks>Sources often return the same item list for every request (for example <see cref="AutoCompletionItemSource"/>). If the
		///          items are the same instances in the same order as last time, the cached sort result is reused. The check is linear
		///          and much cheaper than sorting large lists.</remarks>
		private IAutoCompletionItem[] _Sort(IAutoCompletionItem[] items)
		{
			IAutoCompletionItem[] rval;
			string[] keys;
			bool cached = ((_SortCacheInput is not null) && (_SortCacheOutput is not null) && (_SortCacheInput.Length == items.Length));

			for(int i = 0; cached && (i < items.Length); i++)
			{
				if(!ReferenceEquals(_SortCacheInput![i], items[i])) { cached = false; }
			}
			if(cached) { return _SortCacheOutput!; }

			rval = (IAutoCompletionItem[]) items.Clone();
			keys = rval.Select(m => (m.SortText ?? m.Text)).ToArray();
			Array.Sort(keys, rval, Comparer<string>.Create(_ListMatcher._CompareSortKeys));

			_SortCacheInput = items;
			_SortCacheOutput = rval;

			return rval;
		}


		/// <summary>Suppresses auto start for the current word until the user leaves or stops continuously typing it.</summary>
		private void _Suppress()
		{
			_LastText = _GetText();
			_SuppressedWordStart = (_Context?.WordStart ?? -1);
			_SuppressedCaret = _GetCaret(_LastText);
		}


		/// <summary>Returns if auto start is suppressed for a keystroke and updates or ends the suppression.</summary>
		/// <param name="c">Typed character, '\b' for deletions.</param>
		/// <param name="caret">Caret index after the keystroke.</param>
		/// <param name="wordStart">Word start index after the keystroke.</param>
		/// <returns>Returns <c>true</c> if auto start is suppressed, otherwise returns <c>false</c>.</returns>
		/// <remarks>The suppression only lasts while the user continues typing or deleting in the same word, one character at a time.
		///          Any other change (caret movement, replaced selection, deleting the whole word, typing a non-word character)
		///          ends it.</remarks>
		private bool _IsSuppressed(char c, int caret, int wordStart)
		{
			if(_SuppressedWordStart < 0) { return false; }

			int expected = ((c == '\b') ? (_SuppressedCaret - 1) : (_SuppressedCaret + 1));

			if((wordStart != _SuppressedWordStart) || (caret <= wordStart) || (caret != expected))
			{
				_SuppressedWordStart = _SuppressedCaret = -1;
				return false;
			}

			_SuppressedCaret = caret;
			return true;
		}


		/// <summary>Checks if the caret is still within the session range after a caret movement.</summary>
		private void _CheckCaret()
		{
			if((_State == _SessionState.NONE) || (_Context is null) || _Disposed) { return; }

			string text = _GetText();
			(int start, int length) selection = _GetSelection();
			int caret = Math.Clamp(selection.start, 0, text.Length);

			if((selection.length > 0) || (caret < _Context.WordStart) || (_GetWordStart(text, caret) != _Context.WordStart))
			{
				_Close(AutoCompletionCloseReason.CARET_MOVED);
				return;
			}

			if(_State != _SessionState.ACTIVE) { return; }

			int replaceStart = Math.Min(_ReplaceStart, text.Length);
			string pattern = ((caret > replaceStart) ? text.Substring(replaceStart, caret - replaceStart) : string.Empty);

			if(!string.Equals(pattern, _Pattern, StringComparison.Ordinal)) { _Refilter(text, caret); }
		}


		/// <summary>Checks the caret position after pending events have been processed.</summary>
		private void _CheckCaretLater()
		{
			if(_State == _SessionState.NONE) { return; }
			Application.Instance.AsyncInvoke(_CheckCaret);
		}


		/// <summary>Accepts an item.</summary>
		/// <param name="item">Item.</param>
		/// <returns>Returns <c>true</c> if the item has been inserted, <c>false</c> if the insertion has been cancelled.</returns>
		private bool _Accept(IAutoCompletionItem item)
		{
			if(_Target._IsReadOnlyEditor)
			{
				_Close(AutoCompletionCloseReason.CANCELLED);
				return false;
			}

			string text = _GetText();
			int caret = _GetCaret(text);
			int start = Math.Min(_ReplaceStart, text.Length);
			int end = ((_ReplaceLength is null) ? caret : (start + _ReplaceLength.Value + Math.Max(0, caret - _RequestCaret)));

			end = Math.Clamp(end, start, text.Length);

			AutoCompletionAcceptingEventArgs e = new(Control, item, (item.InsertText ?? item.Text), item.CaretPosition, start, end - start);
			_Parent._OnAccepting(e);

			if(e.Cancel) { return false; }

			string insert = (e.InsertText ?? string.Empty);
			int replaceStart = Math.Clamp(e.ReplaceStart, 0, text.Length);
			int replaceLength = Math.Clamp(e.ReplaceLength, 0, text.Length - replaceStart);
			int newCaret = replaceStart + Math.Clamp(e.CaretPosition ?? insert.Length, 0, insert.Length);

			_Close(AutoCompletionCloseReason.ACCEPTED);

			_Accepting = true;
			try
			{
				_Target._Replace(replaceStart, replaceLength, insert, newCaret - replaceStart);
			}
			finally { _Accepting = false; }

			_LastText = _GetText();
			if(_UsageRanking) { _Parent.UsageHistory.Increment(_Scope, item.InsertText ?? item.Text); }

			_Parent._OnAccepted(new AutoCompletionAcceptedEventArgs(Control, item, insert, replaceStart));
			return true;
		}


		/// <summary>Ends the current session.</summary>
		/// <param name="reason">Close reason.</param>
		/// <param name="exception">Exception that caused the session to end.</param>
		private void _Close(AutoCompletionCloseReason reason, Exception? exception = null)
		{
			if(_State == _SessionState.NONE) { return; }

			_State = _SessionState.NONE;
			_StopTimer(ref _DelayTimer);
			_StopTimer(ref _LoadingTimer);
			_Version++;
			_Cancellation?.Cancel();
			_Cancellation = null;

			if(_Parent._ActiveBinding == this)
			{
				_Parent._Popup?._Hide();
				_Parent._Description?._Hide();
				_Parent._ActiveBinding = null;
			}

			_NotifySelection(null);

			_Context = null;
			_Items = [];
			_LastFilterPattern = null;
			_LastFilterIndices = [];
			_Filtered.Clear();
			_Pattern = string.Empty;
			_IsIncomplete = false;
			_UserNavigated = false;
			_ExplicitPending = false;
			_SessionBoxWidth = 0f;
			_Usage = null;
			_UnhookWindow();

			_Parent._OnClosed(new AutoCompletionClosedEventArgs(Control, reason, exception));
		}


		/// <summary>Handles a key.</summary>
		/// <param name="e">Event arguments.</param>
		/// <remarks>Keys that navigate or accept are handled while the list is visible; typed characters are recorded for the text
		///          change that follows and may accept the selected item first (commit characters).</remarks>
		private void _HandleKey(KeyEventArgs e)
		{
			_ListPopup? popup;
			Keys key = e.Key;
			Keys modifiers = e.Modifiers;

			_KeyPending = false;

			if((key == Keys.Backspace) || (key == Keys.Delete))
			{
				_KeyPending = true;
				_KeyChar = '\b';
			}

			if((ShortcutKeys != Keys.None) && (key != Keys.None) && (e.KeyData == ShortcutKeys))
			{
				e.Handled = true;
				Start(AutoCompletionTrigger.SHORTCUT);
				return;
			}

			if((modifiers == Keys.None) && ((key == Keys.Home) || (key == Keys.End)) && ((popup = _VisiblePopup) is not null) && (popup._ItemCount > 0))
			{
				popup._Selected = ((key == Keys.Home) ? 0 : (popup._ItemCount - 1));
				_UserNavigated = true;

				e.Handled = true;
				return;
			}

			if((key == Keys.Left) || (key == Keys.Right) || (key == Keys.Home) || (key == Keys.End))
			{
				_CheckCaretLater();
				return;
			}

			if((popup = _VisiblePopup) is null)
			{
				if((key == Keys.Escape) && (_State != _SessionState.NONE))
				{
					_Suppress();
					_Close(AutoCompletionCloseReason.CANCELLED);
					e.Handled = true;
					return;
				}
			}
			else
			{
				switch(key)
				{
					case Keys.Up:
						_Navigate(popup, -1);
						e.Handled = true;
						return;
					case Keys.Down:
						_Navigate(popup, 1);
						e.Handled = true;
						return;
					case Keys.PageUp:
						_Navigate(popup, -Math.Max(1, popup._VisibleRows - 1));
						e.Handled = true;
						return;
					case Keys.PageDown:
						_Navigate(popup, Math.Max(1, popup._VisibleRows - 1));
						e.Handled = true;
						return;
					case Keys.Escape:
						_Suppress();
						_Close(AutoCompletionCloseReason.CANCELLED);
						e.Handled = true;
						return;
					case Keys.Enter:
					case Keys.Tab:
						if(_AcceptsWith(key, modifiers))
						{
							e.Handled = true;
							_Accept((IAutoCompletionItem) popup._SelectedItem!);
						}
						else { _Close(AutoCompletionCloseReason.CANCELLED); }
						return;
				}
			}

			Keys alt = (modifiers & (Keys.Control | Keys.Alt));
			if((!e.IsChar) || char.IsControl(e.KeyChar) || ((alt != Keys.None) && (alt != (Keys.Control | Keys.Alt)))) { return; }

			// the characters of an editor follow as text input
			if(!_Target._IsEditor) { _HandleCharacter(e.KeyChar); }
		}


		/// <summary>Handles a typed character before it is inserted.</summary>
		/// <param name="c">Character.</param>
		/// <remarks>The character is recorded for the text change that follows and may accept the selected item first (commit
		///          characters).</remarks>
		private void _HandleCharacter(char c)
		{
			if(_VisiblePopup?._SelectedItem is IAutoCompletionItem item)
			{
				bool commit = (((c == ' ') && _Parent.AcceptOnSpace) || _CommitCharacters.Contains(c));
				if(commit && _IsUnambiguous(item)) { _Accept(item); }
			}

			_KeyPending = true;
			_KeyChar = c;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the control.</summary>
		public Control Control
		{
			get { return _Target._Control; }
		}


		/// <summary>Gets or sets if auto completion is enabled.</summary>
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
					_Close(AutoCompletionCloseReason.MANUAL);
					_Unhook();
				}
			}
		}


		/// <summary>Gets or sets if auto completion starts automatically when typing.</summary>
		public bool AutoStart
		{
			get; set;
		} = true;


		/// <summary>Gets or sets the shortcut keys.</summary>
		public Keys ShortcutKeys
		{
			get; set;
		} = Keys.Control | Keys.Space;


		/// <summary>Gets or sets the source.</summary>
		public IAutoCompletionSource? Source
		{
			get; set;
		}


		/// <summary>Gets or sets the match mode.</summary>
		public ListMatchMode? MatchMode
		{
			get; set;
		}


		/// <summary>Gets or sets the filter mode.</summary>
		public ListFilterMode? FilterMode
		{
			get; set;
		}


		/// <summary>Gets or sets if matching is case-sensitive.</summary>
		public bool? CaseSensitive
		{
			get; set;
		}


		/// <summary>Gets or sets the word characters.</summary>
		public string? WordCharacters
		{
			get; set;
		}


		/// <summary>Gets or sets the trigger characters.</summary>
		public string? TriggerCharacters
		{
			get; set;
		}


		/// <summary>Gets or sets the commit characters.</summary>
		public string? CommitCharacters
		{
			get; set;
		}


		/// <summary>Gets or sets the window size.</summary>
		public Size BoxSize
		{
			get; set;
		} = Size.Empty;


		/// <summary>Gets or sets if the window width adjusts to the items.</summary>
		public bool? BoxAutoSize
		{
			get; set;
		}


		/// <summary>Gets or sets if the window can be resized by the user.</summary>
		public bool? BoxResizable
		{
			get; set;
		}


		/// <summary>Gets or sets if usage ranking is enabled.</summary>
		public bool? UsageRanking
		{
			get; set;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public methods                                                                                               //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Starts a session.</summary>
		/// <param name="trigger">Trigger.</param>
		public void Start(AutoCompletionTrigger trigger)
		{
			_SuppressedWordStart = _SuppressedCaret = -1;
			if(_State == _SessionState.NONE) { _Target._ScrollToCaret(); }
			_ExplicitPending = ((trigger == AutoCompletionTrigger.SHORTCUT) || (trigger == AutoCompletionTrigger.MANUAL));
			_Request(trigger, '\0', (_State == _SessionState.NONE));
		}


		/// <summary>Ends the current session.</summary>
		/// <param name="reason">Close reason.</param>
		public void Close(AutoCompletionCloseReason reason)
		{
			_Close(reason);
		}


		/// <summary>Accepts the selected item.</summary>
		public void AcceptSelected()
		{
			if(_VisiblePopup?._SelectedItem is IAutoCompletionItem item) { _Accept(item); }
			Focus();
		}


		/// <summary>Marks the current selection as explicitly made by the user.</summary>
		public void MarkNavigated()
		{
			_UserNavigated = true;
		}


		/// <summary>Gives the focus back to the control after a click into the popup window.</summary>
		public void Focus()
		{
			if((!_Disposed) && (!Control.HasFocus)) { Control.Focus(); }
		}


		/// <summary>Handles a key that has been pressed while a popup window had the keyboard focus.</summary>
		/// <param name="e">Event arguments.</param>
		public void HandleForeignKey(KeyEventArgs e)
		{
			_HandleKey(e);
			if(!e.Handled) { Focus(); }
		}


		/// <summary>Updates description and selection notification after the selection of the popup window has changed.</summary>
		public void UpdateSelection()
		{
			_ListPopup? popup = _VisiblePopup;

			_NotifySelection(popup?._SelectedItem as IAutoCompletionItem);
			if(popup is not null) { _UpdateDescription(); }
		}


		/// <summary>Stores the window size chosen by the user.</summary>
		public void StoreUserSize()
		{
			_ListPopup? popup = _VisiblePopup;

			if(popup is null) { return; }

			_UserBoxSize = popup.Size;
			_UpdateDescription();
		}


		/// <summary>Suspends tracking of text and selection changes.</summary>
		public void SuspendTracking()
		{
			_TrackingSuspended++;
		}


		/// <summary>Resumes tracking of text and selection changes.</summary>
		/// <remarks>When the last suspension ends, the session continues if the caret is still in the completed word, otherwise it ends.</remarks>
		public void ResumeTracking()
		{
			if(_TrackingSuspended == 0) { return; }
			if(--_TrackingSuspended > 0) { return; }

			if(_State != _SessionState.NONE)
			{
				_LastText = _GetText();
				_CheckCaret();
			}
			else if(_SuppressedWordStart >= 0) { _LastText = _GetText(); }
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
			_Close(AutoCompletionCloseReason.FOCUS_LOST);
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
			_HandleCharacter(e.Text[^1]);
		}


		/// <summary>Handles scrolling, zooming and resizing of an editor.</summary>
		/// <remarks>The popup window follows the completed word and takes the new font size. The session ends if the word is no longer
		///          visible.</remarks>
		private void Control_ViewChanged()
		{
			if(_VisiblePopup is null) { return; }

			if(_Target._Font.Size != _FontSize) { _SessionBoxWidth = 0f; }
			_Position(_PreparePopup(), _GetText());
		}


		/// <summary>Handles the TextChanged event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>Text changes while tracking is suspended are ignored completely; the pending keystroke is kept for the outer text
		///          change. Changes that are not caused by a keystroke end the session, unless the text has not changed at all (for
		///          example, a syntax highlighter changing colors of a <see cref="RichTextArea"/>).</remarks>
		private void Control_TextChanged(object? sender, EventArgs e)
		{
			if(_Accepting || _Disposed || (_TrackingSuspended > 0)) { return; }

			bool typed = _KeyPending;
			char c = _KeyChar;

			_KeyPending = false;

			if((!typed) || (!Control.HasFocus))
			{
				string current;

				if((_State == _SessionState.NONE) && (_SuppressedWordStart < 0)) { return; }

				current = _GetText();
				if(string.Equals(current, _LastText, StringComparison.Ordinal)) { return; }

				_LastText = current;
				_SuppressedWordStart = _SuppressedCaret = -1;
				_Close(AutoCompletionCloseReason.TEXT_CHANGED);
				return;
			}

			string text = _GetText();
			int caret = _GetCaret(text);
			int wordStart = _GetWordStart(text, caret);

			_LastText = text;

			if(_State != _SessionState.NONE)
			{
				if(_IsInSession(c, caret, wordStart))
				{
					_Continue(text, caret);
					return;
				}

				_Close(AutoCompletionCloseReason.CARET_MOVED);
			}

			bool suppressed = _IsSuppressed(c, caret, wordStart);

			if(c == '\b') { return; }

			if(_TriggerCharacters.Contains(c))
			{
				_Request(AutoCompletionTrigger.TRIGGER_CHARACTER, c, true);
			}
			else if(AutoStart && _IsWordCharacter(c) && ((caret - wordStart) >= _Parent.MinimumWordLength) && (!suppressed))
			{
				_Request(AutoCompletionTrigger.TYPING, c, true);
			}
		}


		/// <summary>Handles the MouseDown event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void Control_MouseDown(object? sender, MouseEventArgs e)
		{
			_CheckCaretLater();
		}


		/// <summary>Handles the MouseWheel event of the control.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		/// <remarks>Over the popup window, the wheel scrolls the list instead of the control. Elsewhere, the control scrolls and the
		///          popup window is repositioned afterwards.</remarks>
		private void Control_MouseWheel(object? sender, MouseEventArgs e)
		{
			_ListPopup? popup = _VisiblePopup;

			if(popup is null) { return; }

			if(((RectangleF) popup.Bounds).Contains(Mouse.Position))
			{
				popup._Scroll((e.Delta.Height > 0f) ? -3 : 3);
				e.Handled = true;
			}
			else if(!_Target._IsEditor)
			{
				Application.Instance.AsyncInvoke(() =>
				{
					_ListPopup? visible = _VisiblePopup;
					if(visible is not null) { _Position(visible, _GetText()); }
				});
			}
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

				_SuppressedWordStart = _SuppressedCaret = -1;
				_Close(AutoCompletionCloseReason.FOCUS_LOST);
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

				_Close(AutoCompletionCloseReason.FOCUS_LOST);
			});
		}


		/// <summary>Handles the LocationChanged and SizeChanged events of the window.</summary>
		/// <param name="sender">Sending object.</param>
		/// <param name="e">Event arguments.</param>
		private void _Window_Moved(object? sender, EventArgs e)
		{
			_ListPopup? popup = _VisiblePopup;
			if(popup is not null) { _Position(popup, _GetText()); }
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

			_Close(AutoCompletionCloseReason.CLICKED_OUTSIDE);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] IDisposable                                                                                      //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		public void Dispose()
		{
			if(_Disposed) { return; }

			_Close(AutoCompletionCloseReason.MANUAL);
			_Disposed = true;
			_Unhook();
			_UnhookWindow();
			_StopTimer(ref _DelayTimer);
			_StopTimer(ref _LoadingTimer);
			_SortCacheInput = _SortCacheOutput = null;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [enum] _SessionState                                                                                         //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>This enumeration defines the session states.</summary>
		private enum _SessionState: int
		{
			/// <summary>No session.</summary>
			NONE = 0,

			/// <summary>Items are being requested.</summary>
			PENDING = 1,

			/// <summary>Items are available.</summary>
			ACTIVE = 2
		}
	}
}
