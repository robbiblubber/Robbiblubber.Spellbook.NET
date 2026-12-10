# Exception Handling – Manual Test Checklist

Run the sample application. The log list on the right shows the `ExceptionOccurred` and `ReportRequested` events; its first line
shows the path of the log file (`%TEMP%\spellbook-samples\log\exceptionhandling-yyyy-MM-dd.log`). Start each section with the
default options ("Report handler" checked, the others unchecked).

## 1. Exception dialog

- [ ] "Exception in event handler": a dialog titled "Exception Handling Sample" opens with an error icon and the text "An unexpected
      error has occurred.", the message "Test exception in an event handler.", the hint "You can continue working. …" and "The
      error has been written to the log:" with the path of the log file. The Windows Forms default dialog ("Unhandled exception has
      occurred …") does not appear.
- [ ] Buttons: "Details" and "Copy" on the left; "Report Error…", "Exit", "Continue" on the right. "Continue" is the default button
      (Enter) and Esc closes the dialog like "Continue".
- [ ] "Details" expands the window by a text box with application, time, context `UI thread`, system, runtime, log path and the
      exception with stack trace (monospace, scrollable). Clicking "Details" again collapses the window to its former size.
- [ ] With the details expanded, the window can be resized; the details grow with it.
- [ ] "Copy" (and Ctrl+C outside a selection in the details) puts the details text on the clipboard; paste it into Notepad to check.
- [ ] "Continue" closes the dialog; the sample keeps working. The log list shows
      `ExceptionOccurred: UI thread, InvalidOperationException: Test exception in an event handler., repeated = False, dialog = True`.
- [ ] The log file contains an entry with time, `[process/thread] UI thread` and the exception with stack trace.
- [ ] Dark Windows theme or not: the dialog is readable (the sample does not set a theme; in rqoon the dialog follows the theme of
      the window).

## 2. Kinds of errors

- [ ] "Exception in async void handler": after about 0.2 s the same dialog opens with "Test exception in an async void handler
      after await."; context `UI thread`.
- [ ] "Error in forgotten task (Forget)": the dialog opens with "Test exception in a forgotten task."; the details show
      `Context: sample task`.
- [ ] "Unobserved task": after about 0.5 s the log list shows "Garbage collection done." and the dialog opens with "Test exception
      in a task that nobody observes."; context `unobserved task`. (If the dialog does not appear, click again: the garbage collector
      decides when the task is finalized.)
- [ ] "Write handled error to log": no dialog; the log list shows "Written to the log: Could not find file …"; the log file contains
      the entry with context `sample, handled`.
- [ ] "Handle error, cannot continue": the dialog says "An unexpected error has occurred. The application cannot continue and will be
      closed.", shows no hint and no "Continue" button; "Exit" is the default. After "Exit" the log list shows
      "Handle returned EXIT; the sample does not end itself." and the sample keeps running.

## 3. Repeats

- [ ] "Same exception 3 times": one dialog opens. While it is open, the log list shows two more lines with `repeated = True,
      dialog = False`. After "Continue" no further dialog appears.
- [ ] Click "Same exception 3 times" again within 10 seconds: no dialog, three lines with `repeated = True`. The log file has one
      entry per exception (all of them are written).
- [ ] Wait more than 10 seconds and click again: the dialog appears again.

## 4. Options

- [ ] Uncheck "Report handler" and provoke an error: the dialog has no "Report Error…" button.
- [ ] Check "Report handler", provoke an error and click "Report Error…": a message box "Here the application would open its
      feedback window …" appears on top of the dialog; the log list shows `ReportRequested: …, n characters of details`. After OK the
      exception dialog is still open.
- [ ] Check "Suppress dialog" and provoke an error: no dialog; the log list shows `dialog = False`; the error is in the log file.
- [ ] Check "German texts" and provoke an error: title "Fehler" (the sample's caption is still used, so the title stays "Exception
      Handling Sample"), texts and buttons in German: "Details", "Kopieren", "Fehler melden…", "Beenden", "Weiter".
- [ ] Uncheck "German texts": the texts are English again.

## 5. Ending the application

- [ ] Provoke an error and click "Exit": the sample ends immediately (exit code 1).
- [ ] Restart. "Exception on other thread (ends app)": a plain Windows message box "An unexpected error has occurred. The application
      cannot continue and will be closed." with the message and the log path appears; after OK the sample ends (Windows may show
      its own crash notice). The log file contains the entry with context `unhandled, terminating`.
- [ ] "Open log folder" opens the log folder in the Explorer.
- [ ] Log files older than 14 days in the folder (rename one to `exceptionhandling-2020-01-01.log`) are deleted when the next entry
      is written after a restart.
