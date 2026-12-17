# Spellbook Controls for Eto.Forms

Themes and themed controls for cross-platform [Eto.Forms](https://github.com/picoe/Eto)
apps on .NET 10: light and dark themes that switch at run time, self-drawn tree
view, combo box, tabs and docking, and a theme editor, identical on Windows,
Linux and macOS.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Spellbook.Controls.Eto)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Spellbook.Controls.Eto)](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto/license.txt)

[Website](https://robbiblubber.org/en/projects/spellbook/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Spellbook.Controls.Eto
dotnet add package Robbiblubber.Spellbook.Controls.Eto.Wpf    # or .Gtk, .Mac
```

```csharp
using Robbiblubber.Spellbook.Controls.Themes;

ThemeManager.Load();                // restore the saved theme
ThemeManager.Apply(mainWindow);     // theme the window and its controls
ThemeManager.Theme = Theme.DARK;    // all controls repaint immediately
```

**Contents:** [Platform libraries](#platform-libraries) ·
[Controls](#controls) · [Themes](#themes) ·
[Images and icons](#images-and-icons) · [Menus](#menus) ·
[Dialogs](#message-boxes-and-dialogs) · [Docking](#docking) ·
[Edit commands](#edit-commands) · [Auto completion](#auto-completion) ·
[Signature help](#signature-help) ·
[Unhandled exceptions](#unhandled-exceptions) ·
[Persistence](#persistence) · [Localization](#texts-and-localization) ·
[Accessibility](#accessibility-and-right-to-left-layout) ·
[Samples](#samples) · [Related packages](#related-packages)


## Overview

The robbiblubber.org Spellbook Controls Library for Eto.Forms provides themes,
themed controls, components and utilities for cross-platform user interfaces
with [Eto.Forms](https://github.com/picoe/Eto). It is the Eto.Forms counterpart
of the Spellbook Controls Library for Windows Forms and uses the same theme
model (`Theme`, `ThemeColor`, `ThemeManager`, color tables and theme stores),
so theme files, window layouts, recent lists and language tables can be shared
between both libraries.

Eto.Forms has no designer extenders, so the components of the Windows Forms
library are plain objects here: controls are configured with methods of the
component (for example `SetAutoCompletionEnabled(control, true)` or
`SetSaveLayout(control, true)`) instead of extender properties. Self-drawn
controls look the same on all platforms and take their colors from themes that
can be switched at run time.

The library targets .NET 10 and contains no platform-dependent code. The
platform libraries `Robbiblubber.Spellbook.Controls.Eto.Wpf`,
`Robbiblubber.Spellbook.Controls.Eto.Gtk` and
`Robbiblubber.Spellbook.Controls.Eto.Mac` add native theming, accessibility and
exception handling for their platform.

## Platform libraries

An application references the library and the platform library of each platform
it runs on. The theme manager loads the platform library that matches the Eto
platform when the Spellbook controls are first used; no code is needed.

| Eto platform           | Platform library                          |
|------------------------|-------------------------------------------|
| `Eto.Platform.Wpf`     | `Robbiblubber.Spellbook.Controls.Eto.Wpf` |
| `Eto.Platform.Gtk`     | `Robbiblubber.Spellbook.Controls.Eto.Gtk` |
| `Eto.Platform.Mac64`   | `Robbiblubber.Spellbook.Controls.Eto.Mac` |

Without a platform library, the self-drawn controls and the themes still work,
but native controls keep their platform colors, screen readers do not see the
self-drawn controls and the application cannot continue after an exception on
the user interface thread.


## Controls

- **`ThemedButton`**, **`ThemedCheckBox`**, **`ThemedRadioButton`** and
  **`ThemedGroupBox`** are self-drawn and look the same on all platforms. With
  `DisplayStyle = ThemedCheckBoxStyle.SWITCH`, a `ThemedCheckBox` is drawn as a
  switch. A `ThemedButton` with `IsDefault` is clicked when the user presses
  Enter in its window, also in text boxes.
- **`ThemedTextBox`** is a native text box with a themed border that changes
  its color when the mouse is over it and when it has the focus.
- **`ThemedComboBox`** is a self-drawn combo box whose items (`ThemedListItem`,
  `IListItem`) have images, detail texts, font styles and colors. With
  `DropDownStyle = ThemedComboBoxStyle.COMBO` the user can type: typing filters
  the items (`MatchMode` prefix, contains or fuzzy, matches highlighted) or
  queries an asynchronous `SearchSource` (`IAutoCompletionSource`). With
  `ShowDescriptions`, the description of the selected list item is shown in a
  window next to the list.
- **`ThemedTreeView`** is a self-drawn tree view (`ThemedTreeNode`) with
  images, detail texts, font styles, colors and its own slim scroll bars. Only
  visible rows are drawn.
  - Nodes with `LoadOnDemand` load their children when they are expanded, in
    the `BeforeExpand` event or asynchronously with the `NodeLoader`, which
    shows a loading row.
  - `MultiSelect` allows Ctrl and Shift selections. `CheckBoxes` with
    `CascadeChecks` shows three-state check boxes that are passed on to
    children and parents.
  - Nodes show their `ToolTip`, or their text if it does not fit.
  - With `LabelEdit`, F2 or a second click renames a node (`BeforeLabelEdit`,
    `AfterLabelEdit`).
  - With `AllowNodeDrag` and `AllowDrop`, nodes are moved by drag and drop
    within a tree and between trees, with drop line, automatic expanding and
    scrolling (`NodeDrag`, `NodeDragOver`, `NodeDrop`). Holding Ctrl copies the
    nodes (`ThemedTreeNode.Clone`); dragging with the right mouse button shows
    a menu on drop (`DropMoveText`, `DropCopyText`, `DropCancelText`).
- **`ThemedTabControl`** is a self-drawn tab control (`ThemedTabPage`) with
  tabs at the top or bottom (`ThemedTabAlignment`), drawn as tabs, buttons or
  flat buttons (`ThemedTabAppearance`), with images and mnemonics. Tabs that do
  not fit are reached with a list button. Ctrl+Tab and Ctrl+PageDown select the
  next page, Ctrl+Shift+Tab and Ctrl+PageUp the previous one, also when the
  focus is in a text box of the page.
- **`ProgressMeter`** is a flat progress meter, horizontal or vertical, with a
  percent, value or custom text (`ProgressMeterTextStyle`) and a marquee style
  (`ProgressMeterStyle.MARQUEE`).
- **`PasswordStrengthIndicator`** rates the password of a `TextBox`,
  `PasswordBox` or `ThemedTextBox` (`Source`) and shows the strength
  (`PasswordStrength`) in colored boxes. The `Rating` event lets the
  application apply its own policy, `ColorRequested` its own colors.
- **`ThemedMessageBox`**, **`ThemedColorDialog`** and **`ThemeEditorDialog`**
  are described under [Message boxes and dialogs](#message-boxes-and-dialogs).
- **`ThemeSelector`** is a drop-down list of the built-in and custom themes
  with color samples and an optional link "Customize..." (`ShowEditorLink`)
  that opens the theme editor. With `AutoApply` (default) the selected theme is
  the theme of the application.
- **`DockPanel`** shows docked panes, document tabs and floating windows; see
  [Docking](#docking).

`ListControlExtensions` provides the row count, the row at a position, inverted
and cleared selections and the selection for context menus
(`SelectForContextMenu`) of `GridView`, `TreeGridView` and `ListBox`.


## Themes

A theme (`Theme`, namespace `Robbiblubber.Spellbook.Controls.Themes`) assigns a
color to every color role (`ThemeColor`), for example `FIELD_BACK`, `ACCENT` or
`MENU_HIGHLIGHT_BACK`. The built-in themes are the same as in the Windows Forms
library:

- **`SYSTEM`** uses the colors of the platform.
- **`AUTO`** follows the dark or light mode of the operating system. This is
  the default theme of the application.
- **`LIGHT`** and **`DARK`** use fixed palettes.

A custom theme is based on another theme and sets only the colors that differ.
`ThemeManager` holds the theme of the application and the registered custom
themes; changing `ThemeManager.Theme` repaints all controls immediately
(`ThemeChanged`, `ThemesChanged`). With `SetsColorMode` (default), the theme
manager also switches the native controls of the platform to their dark or
light appearance; unlike Windows Forms, Eto.Forms allows this while windows are
open.

```csharp
using Robbiblubber.Spellbook.Controls.Themes;

ThemeManager.Load();

Theme green = new("Dark green", Theme.DARK);
green.SetValue(ThemeColor.ACCENT, Colors.LimeGreen);
ThemeManager.Add(green);
ThemeManager.Theme = green;

ThemeManager.Save();
```

`ThemeManager.Load()` and `Save()` keep the custom themes and the selected
theme in `app.themes` in the user configuration path (`DdnThemeStore`). To
share the custom themes between applications, use a `SharedThemeStore`: every
custom theme is then a file (`<id>.theme`, the export format of `Theme.Export`)
in the shared theme directory (`DefaultDirectory`), while each application
keeps only its selected theme. `ThemeManager.Refresh()` takes over the changes
of other applications. Other stores implement `IThemeStore` and load and save
`ThemeSettings`.

```csharp
ThemeManager.Load(new SharedThemeStore());
```

The self-drawn controls take their colors from a color table (`Colors`
property, for example `ThemedButtonColors`, `ThemedTreeViewColors` or
`DockPanelColors`). A table uses the theme that has been applied to the control
unless it has its own `Theme`, and single colors can be overridden. Own
controls use the same pattern by deriving from `ControlColorTable` and
implementing `IThemedControl`.

`ThemeManager.Apply(window)` applies the theme to a window and all its
controls, including controls added later. Standard Eto.Forms controls get their
colors from theme adapters: windows, text boxes, text areas, password boxes,
numeric steppers, buttons, link buttons, group boxes, drop-downs, combo boxes,
list boxes, grids and tab pages. `Apply(control, theme)` gives a window or a
panel its own theme, `ThemeManager.Reset(control)` restores the original colors
and `GetTheme(control)` returns the theme of a control. Own adapters derive
from `ThemeAdapter<T>` (or implement `IThemeAdapter`), change controls through
`ThemeAdapterState`, so the original values can be restored, and are registered
with `ThemeManager.RegisterAdapter()` or discovered with the `[ThemeAdapter]`
attribute (`ThemeManager.Discover()`). The platform libraries add adapters that
theme the native controls directly.


## Images and icons

`ThemeImages` adapts images to the theme. For dark themes, a registered dark
variant is shown; otherwise single-colored dark images are inverted and dark
outlines of colored images are lightened (`AutoLighten`). `Load` registers
`name_dark.png` as the dark variant of `name.png` and adds `name@2x.png` as the
frame for twice the size. `ThemeManager.Apply` switches the images of buttons,
image views, tab pages, menus, tool bars and context menus;
`ThemeImages.Resolve` resolves images you draw yourself, `Compose` puts an
overlay on an image, and the `ThemeManager.ResolveImage` event can replace any
result.

```csharp
Image save = ThemeImages.Load(typeof(MainWindow).Assembly, "DocWelder.Icons.save.png");   // + save_dark.png, save@2x.png
saveButton.Image = save;
ThemeManager.Apply(mainWindow);
```

`ThemeImages.LoadIcon` loads a window icon. An `.ico` file keeps all its sizes,
so the title bar, the task bar and the window switcher each get a sharp image;
`app_dark.ico` is registered as the dark variant. `ThemeManager.WindowIcon` is
the icon of all windows that the theme is applied to and that have no icon of
their own, including dialogs and floating dock windows. A floating dock window
shows the icon of its selected pane, or of the owner window if the pane has
none.

```csharp
ThemeManager.WindowIcon = ThemeImages.LoadIcon(typeof(MainWindow).Assembly, "DocWelder.Icons.app.ico");  // + app_dark.ico
ThemeManager.Apply(mainWindow);
```


## Menus

`ThemeManager.Apply` also themes the menu bar of a window and the context menus
of controls through menu adapters (`IThemeMenuAdapter`); the WPF and GTK
platform libraries provide them. A menu that is created right before it is
shown is themed with `ThemeManager.Apply(menu, owner)`. On macOS, the menu bar
stays native.


## Message boxes and dialogs

`ThemedMessageBox` has the same `Show` methods as `MessageBox` of Eto.Forms, so
a call is changed by replacing the class name. It shows the message in the
theme of its owner, with icons drawn in the theme colors. Esc and the close
button cancel if there is a Cancel or OK button, Enter clicks the focused
button, Ctrl+C copies caption, text and buttons, and the platform libraries
play the system sound of the message type.

```csharp
if(ThemedMessageBox.Show(this, "Save changes?", "DocWelder", MessageBoxButtons.YesNoCancel, MessageBoxType.Question) == DialogResult.Yes)
{ ... }
```

`ThemedColorDialog` shows basic and custom colors, an area for saturation and
value with a hue slider, number fields for hue, saturation, value, red, green
and blue, and the hexadecimal value, which also takes color names like `teal`.
With `AllowAlpha` the color can be transparent. Clicking the lower half of the
preview goes back to the original color. `CustomColors` keeps the custom colors
(`null` is an empty cell), so an application can save them between sessions.

```csharp
ThemedColorDialog dialog = new() { Color = panel.BackgroundColor };
if(dialog.ShowDialog(this) == DialogResult.Ok) { panel.BackgroundColor = dialog.Color; }
```

`ThemeEditorDialog` selects the theme of the application and edits custom
themes: new, copy, remove, import, export, rename, base theme and single
colors, with a preview of the themed controls. The selected theme is applied at
once; Cancel restores all themes as they were, OK keeps them and saves them
with `SaveOnOk`.

```csharp
using ThemeEditorDialog editor = new() { SaveOnOk = true };
editor.ShowDialog(this);
```


## Docking

`DockPanel` (namespace `Robbiblubber.Spellbook.Controls.Docking`) shows docked
panes, document tabs and floating windows. Any `Form` can be shown; an optional
`[Dockable]` attribute defines its default area (`DockArea`), size and
behavior. Pane buttons in the tab strip are declared with `[DockButton]` on
methods of the form. Layouts are saved and loaded as ddn, and the colors come
from `DockPanelColors`.

```csharp
[Dockable(DockArea.LEFT, Size = 260, Id = "explorer")]
public class ExplorerPane: Form
{
    public ExplorerPane()
    {
        Title = "Explorer";
        Content = new TreeGridView();
    }

    [DockButton(DockGlyph.REFRESH, ToolTip = "Refresh")]
    private void _Refresh(DockButton button)
    { ... }
}

DockPanel dock = new();
dock.Show(new ExplorerPane());
dock.Show(new EditorForm("readme.md"));     // no attribute: document area
```

Tool panes at the edges can be hidden automatically, as in Visual Studio: the
pin button in the tab strip (or "Auto Hide" in the tab menu) moves the pane
group to a strip at the window edge. Hovering a strip tab slides the pane out,
a click keeps it open until the user clicks elsewhere, and the slide can be
resized at its inner edge. Pinning restores the group at its old place and
size. The auto-hide state is part of saved layouts.

```csharp
[Dockable(DockArea.BOTTOM, AutoHide = true)]                 // starts hidden at the bottom edge
public class OutputPane: Form { }

[Dockable(DockArea.LEFT, AutoHidable = false)]               // no pin button
public class ToolboxPane: Form { }

dock.SetAutoHide(output, false);
bool hidden = dock.IsAutoHidden(output);
```

When tabs do not fit, tool pane tabs shrink and shorten their titles with an
ellipsis (the full title is the tooltip), and document tabs scroll so the
selected one stays visible; a list button at the right shows all tabs.

Dock panels are isolated by default: panes stay in their own panel and its
floating windows. Panels that share a `DockSpace` accept each other's panes. A
scope per panel or pane (`Scope`, `SetScope`) keeps related panes together,
`AllowedAreas` (`DockAreas`) restricts where a pane may go, and the `CanDrop`
event adds rules of your own.

```csharp
DockSpace space = new();
connectionA.Dock.Space = space;  connectionA.Dock.Scope = connectionA;
connectionB.Dock.Space = space;  connectionB.Dock.Scope = connectionB;

connectionA.Dock.Show(document);
connectionA.Dock.SetScope(document, DockPanel.ANY_SCOPE);      // documents may move to any window

[Dockable(DockArea.RIGHT, AllowedAreas = DockAreas.EDGES | DockAreas.FLOAT)]
public class PropertiesPane: Form { }
```


## Edit commands

`EditCommandProvider` provides cut, copy, paste, delete, undo, redo, select
all, invert selection and clear selection for the focused control of a window.
Every command is an Eto `Command` (`CutCommand`, `CopyCommand`, …) with text
and shortcut; menu items and tool bar buttons created from it execute the
command and are enabled and disabled with it. Existing items are bound with
`SetEditCommand(item, EditCommand.CUT)` as in the Windows Forms library.

```csharp
EditCommandProvider edit = new(this);

Menu = new MenuBar(new SubMenuItem() { Text = "&Edit", Items = { edit.UndoCommand, edit.RedoCommand, new SeparatorMenuItem(),
                                                              edit.CutCommand, edit.CopyCommand, edit.PasteCommand } });
edit.SetContextMenu(_ListCities, new ContextMenu(edit.CopyCommand, edit.DeleteCommand));
edit.SetEditCommandsEnabled(_LogView, false);
```

Edit adapters (`EditAdapters`) support `TextBox`, `TextArea`, `ComboBox` and
`DropDown`, `ListBox`, `GridView` and `TreeGridView`, `ThemedComboBox` and
`ThemedTreeView` (`TextBoxEditAdapter`, `ComboBoxEditAdapter`,
`ListBoxEditAdapter`, `GridViewEditAdapter`, `ThemedComboBoxEditAdapter`,
`ThemedTreeViewEditAdapter`). Controls can implement `IEditable` (or
`IEditableBearing`) instead; `EditableExtensions` provides named shortcuts such
as `Cut()` for them. Further adapters derive from `EditAdapter<T>` (or
implement `IEditAdapter`) and are registered or discovered with
`[EditAdapter]`. Text commands use the native implementation: on Windows
including the undo history of WPF, on GTK with an undo history of the library,
because GTK 3 text fields have none. The `Querying` and `Executing` events let
the application change or implement commands, for example delete in a list.

If the container is a window, the provider also follows the windows it owns
(`IncludeOwnedWindows`, on by default), such as the floating panes and the
auto-hide panes of a `DockPanel`: the commands apply to the focused control of
the window the user worked in last, so the Edit menu of the main window works
on a floating document, and the shortcuts also work inside owned windows.


## Auto completion

`AutoCompletionProvider` shows a completion list for `TextBox`, `TextArea` and
`RichTextArea`. The API follows the Windows Forms component; images are set in
`Images` by key instead of an `ImageList`, and colors that are not set (`null`)
come from the theme of the control.

```csharp
AutoCompletionProvider completion = new();

SampleImages.Fill(completion.Images);
completion.SetAutoCompletionEnabled(_TextQuery, true);
completion.SetTriggerCharacters(_TextQuery, ".[");
completion.SetSource(_TextQuery, new SqlSource());
```

Items (`AutoCompletionItem`, `IAutoCompletionItem`) have a text, an insert
text, a detail, an image key and a description. They come from an
`IAutoCompletionSource`, which may answer synchronously or asynchronously:
`AutoCompletionItemSource` provides a fixed list,
`AutoCompletionDelegateSource` calls a delegate, and own sources get an
`AutoCompletionContext` and return an `AutoCompletionResult`. Slow sources show
a loading indicator (`LoadingText`).

`MatchMode` (`ListMatchMode`: prefix, contains or fuzzy) decides which items
match, `FilterMode` (`ListFilterMode`) whether the list shows only the matches
or selects the best one, and `HighlightStyle` (`ListHighlightStyle`) how the
matched characters are shown. Commit and trigger characters,
`AcceptSingleMatch`, descriptions and the resizable list work as in the Windows
Forms library. With `UsageRanking`, items the user has chosen more often come
first; `AutoCompletionUsageHistory` keeps the counts per control and can be
exported, imported and shared by several providers.

The list is placed at the completed word on GTK and WPF, which report character
positions; on other platforms it is placed below the control.


## Signature help

`SignatureHelpProvider` shows the signature of the call at the caret above the
line, with the active parameter highlighted, the descriptions and an overload
indicator (Up/Down, or a click on the arrows). It is configured like the auto
completion provider (`SetSignatureHelpEnabled(control, true)`, `Source`,
`Parser`).

Signatures (`SignatureInfo` with `SignatureParameter`s) come from an
`ISignatureHelpSource`: `SignatureHelpItemSource` provides a fixed list,
`SignatureHelpDelegateSource` calls a delegate. The parser
(`ISignatureCallParser`) finds the call at the caret (`SignatureCall`); the
default `SignatureCallParser` is configurable for languages with C-like or
SQL-like syntax and is the same as in the Windows Forms library.

Linked with `AutoCompletion`, an open completion list keeps Escape and the
navigation keys, inserting a function from the list starts the signature help,
and the window takes the colors of the completion list.


## Unhandled exceptions

`ExceptionHandler` writes exceptions that nobody handles to the error log
(`ErrorLog.Current`) and shows them in a dialog with details, Copy, an optional
Report Error button (`ReportRequested`) and the choice to continue or exit
(`ExceptionAction`). It also shows errors reported with `ErrorLog.Report`, for
example by `Task.Forget()`, and unobserved task exceptions. The same exception
is shown only once within `RepeatInterval`; `ExceptionOccurred` lets the
application decide before the dialog is shown.

Continuing after an exception on the user interface thread needs the WPF or GTK
platform library; `ExceptionHandler.CanContinue` tells if it is available. On
macOS an exception that leaves an event handler ends the application; catch it
in the handler and pass it to `ExceptionHandler.Handle`.

```csharp
Application app = new(Platform.Detect);
ErrorLog.Current = new FileErrorLog(Path.Combine(PathOp.UserConfigurationPath, "log"), "docwelder");
ExceptionHandler.Caption = "DocWelder";
ExceptionHandler.Install();
```


## Persistence

`WindowLayoutProvider` restores the position, size and state of a window before
it is shown and saves them when it is closed; windows whose saved position is
no longer visible are moved onto a screen. Splitters, grids (`GridView`,
`TreeGridView`) and tab controls with `SetSaveLayout` keep their splitter
position, column widths, order and visibility, or selected tab. These controls
are identified by their `ID`, so give them one. The provider can also take a
panel instead of a window.

```csharp
WindowLayoutProvider layout = new(this) { LayoutName = "main" };
layout.SetSaveLayout(_SplitMain, true);       // _SplitMain.ID = "main"
layout.SetSaveLayout(_GridResults, true);     // _GridResults.ID = "results"
```

`RecentFileList` (and `RecentItemList` for other items, `RecentItem`) keeps a
list of recently used files in a menu, in the submenu of a `SubMenuItem` or in
place of a menu item (`MenuStyle = RecentListMenuStyle.INLINE`). Entries are
numbered, show the system icon of the file type, show the file name or the full
path (`RecentFileDisplayStyle`) and can be pinned; the list follows the theme
of its window. A right click on an entry opens a context menu to open, pin,
unpin or remove it. `ClearCommand` clears the list and can be bound to further
menu items or tool bar buttons.

```csharp
RecentFileList recent = new() { MenuItem = _MenuRecent };
recent.ItemSelected += (s, e) =>
{
	if(e.Available == false) { e.Remove = true; } else { _Open(e.Item.Key); }
};

recent.Add(fileName);
```

The layouts are kept in `app.layout` (`DdnWindowLayoutStore`) and the recent
lists in `recent.lists` (`DdnRecentListStore`) in the user configuration path
of the application, in the format of the Windows Forms library. Other storage
locations are supported by implementing `IWindowLayoutStore` and
`IRecentListStore`. Every change of a recent list loads, applies and saves the
list, so several windows or instances can share it.


## Applications with several windows

`MultiFormApplicationContext` runs an application with several equal top-level
windows, for example one per document, until the last one is closed. With a
`SingleInstance` from the core library, further starts pass their arguments to
the first instance (`ArgumentsReceived`, raised on the user interface thread).

```csharp
using SingleInstance instance = new("robbiblubber.org/DocWelder");
if(!instance.IsFirstInstance && MultiFormApplicationContext.Forward(instance, args)) { return; }

Application app = new(Platform.Detect);
using MultiFormApplicationContext context = new(instance);
context.ArgumentsReceived += (s, e) =>
{
    foreach(string i in e.Arguments) { context.ShowForm(new DocumentWindow(e.GetFullPath(i))); }
};
context.ShowForm(new DocumentWindow());
context.Run();
```


## Texts and localization

The texts of `ThemedMessageBox`, of the exception dialog, of the edit commands,
of the color dialog, of the theme selector and of the theme editor are English
by default. They are set in `ThemedMessageBoxTexts`, `ExceptionHandlerTexts`,
`EditCommandTexts`, `ThemedColorDialogTexts`, `ThemeSelectorTexts` and
`ThemeEditorTexts`, or taken from a localization through `ControlTexts.LookUp`,
a function that gets a symbol (`spellbook:msgbox.yes`,
`spellbook:exception.continue`, …) and the default text. The symbols are the
same as in the Windows Forms library, so the language tables can be shared.
Explicitly set texts win; setting a text to `null` uses the localization or the
default again.

The library does not depend on a localization library;
`SpellbookLocalization.Enable()` from the Localization Controls Library for
Eto.Forms (`Robbiblubber.Localization.Controls.Eto`) connects the texts to
Robbiblubber.Localization, brings language tables for German, English, French
and Indonesian and applies right-to-left layout for right-to-left locales.


## Accessibility and right-to-left layout

Eto.Forms has no accessibility properties and no text direction.
`Accessibility` sets the accessible name and description of a control and the
label that names it; the platform library passes them to the native control
(WPF: UI Automation, GTK: ATK, macOS: NSAccessibility).

```csharp
Accessibility.SetName(_ButtonSearch, "Search");
Accessibility.SetLabeledBy(_ComboCountry, _LabelCountry);
```

A `Label` with a mnemonic that is set with `SetLabeledBy` also moves the focus
to its control (`&Country:` and Alt+C).

The self-drawn controls (`ThemedButton`, `ThemedCheckBox`, `ThemedRadioButton`,
`ThemedGroupBox`, `ThemedComboBox`, `ThemedTreeView`, `ThemedTabControl`,
`ProgressMeter`, `PasswordStrengthIndicator`, the parts of `ThemedColorDialog`
and the tab strips of `DockPanel`) describe themselves to screen readers: role,
name (their text unless one is set), check, expansion and selection state, and
actions. Tree nodes and tabs are exposed as items, so screen readers can
announce and select them.

`TextDirection` lays out a window or control from right to left (`TextFlow`).
`TextDirection.Default` applies to the whole application, `TextDirection.Set`
to a control and its children; `TextFlow.INHERIT` takes the direction of the
parent. Native controls are mirrored by the platform; the self-drawn controls
mirror themselves (glyphs, images, drop-down lists, tree indentation, tab
order) and keep their texts readable.

```csharp
TextDirection.Default = TextFlow.RIGHT_TO_LEFT;               // for example for Arabic or Hebrew
TextDirection.Set(_PanelPreview, TextFlow.LEFT_TO_RIGHT);    // keep a part left to right
```


## Example

```csharp
using Eto.Forms;
using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;

Application app = new(Platform.Detect);
ThemeManager.Load();
ExceptionHandler.Install();

// A combo box in combo mode: the button shows the favorites, typing searches all cities.
ThemedComboBox city = new() { DropDownStyle = ThemedComboBoxStyle.COMBO, MatchMode = ListMatchMode.FUZZY };

city.Items.Add(new ThemedListItem("Vienna") { Detail = "Austria" });
city.Items.Add(new ThemedListItem("Berlin") { Detail = "Germany" });
city.SearchSource = new AutoCompletionItemSource(new[] { "Amsterdam", "Bern", "Budapest", "Rome", "Vienna" });
city.SelectedIndexChanged += (sender, e) => Console.WriteLine(city.Text);

Form window = new() { Title = "Cities", Content = city, Padding = 12 };
ThemeManager.Apply(window);
app.Run(window);
```


## Samples

The repository contains sample applications that run on Windows (WPF), macOS
and Linux (GTK):

- **`Robbiblubber.Spellbook.Controls.Eto.Samples.Controls`** shows the themed
  controls on tab pages (lists, tabs, progress, passwords, colors and the theme
  selector) and takes `--theme`, `--rtl` and `--page` arguments.
- **`Robbiblubber.Spellbook.Controls.Eto.Samples.Themes`** shows the themed
  controls next to standard Eto controls with theme adapters, the dialogs and
  right-to-left layout.
- **`Robbiblubber.Spellbook.Controls.Eto.Samples.Docking`** shows a dock panel
  with tool panes, documents, auto-hide panes and an Edit menu.
- **`Robbiblubber.Spellbook.Controls.Eto.Samples.EditCommands`** shows the edit
  commands in menus, tool bars and context menus.
- **`Robbiblubber.Spellbook.Controls.Eto.Samples.AutoCompletion`** shows a text
  box, a text area and a context-sensitive SQL source in a rich text area with
  keyword highlighting.
- **`Robbiblubber.Spellbook.Controls.Eto.Samples.SignatureHelp`** shows the
  signature help for a C-like and a SQL scenario.


## Related packages

| Package                                                        | Purpose                                                     |
|----------------------------------------------------------------|-------------------------------------------------------------|
| [`Robbiblubber.Spellbook`](https://www.nuget.org/packages/Robbiblubber.Spellbook) | Core: ddn, encoding, hashing, encryption, utilities |
| [`Robbiblubber.Spellbook.Backpack`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Backpack) | Appends a payload to a carrier file |
| [`Robbiblubber.Spellbook.Windows`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Windows) | Windows support: shortcuts, file types, ini files |
| [`Robbiblubber.Spellbook.Controls`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls) | Windows Forms controls                 |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls (this package) |
| [`Robbiblubber.Spellbook.Controls.Eto.Wpf`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Wpf) | Eto platform library for Windows (WPF) |
| [`Robbiblubber.Spellbook.Controls.Eto.Gtk`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Gtk) | Eto platform library for Linux (GTK)   |
| [`Robbiblubber.Spellbook.Controls.Eto.Mac`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto.Mac) | Eto platform library for macOS         |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Spellbook.NET/blob/master/Robbiblubber.Spellbook.Controls.Eto/license.txt)
