# AWARE user guide

## Install and open AWARE

Extract the Windows ZIP into a permanent folder, such as Documents\AWARE. Double-click Aware.exe. If you built AWARE from source, the executable is in Release. This portable Windows x64 WPF application uses the Windows .NET Framework 4.8.x installation. The tested machine has 4.8.1. No installer, network connection, SDK or administrator account is needed on that system. The executable is unsigned.

The first normal launch enables sign-in startup for the current user through the Aware value in HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Turn it off in Settings before removing the file. The startup checkbox takes effect immediately. Use Save shortcuts for shortcut changes. A second launch leaves the existing instance running. Use the notification area icon, including the hidden icons menu, for widget visibility, History, Settings or Exit Aware.

## Your first session

For a quick trial, use Stopwatch and Start focus. Start master commits you to the entire plan.

Hover over the small clock. Drag the timer or a label to move the widget. Click the mode button to cycle through Stopwatch, Countdown (minutes or mm:ss) and Pomodoro. Click Start focus. M counts brief mind wanders and D counts timed interruptions. Step away records away time until Back or the next planned break. The displayed timer and all future boundaries keep moving. An away reminder repeats every five awake minutes. While away, the Back button shows the current interruption. Mind wanders are available while focused. The plus sign on the clock shows overtime. Windows notification settings can suppress banners or audio.

End session saves the session immediately. Give it a name or close the prompt to keep the default.

## Read your history

In History, click a session for its timeline and Rename. History shows session bars, local days and Monday-based weeks. Hover for interval details. Refresh to update an open view. Blue denotes focus, coral shows time away, mint represents planned breaks and gold dots mark mind wanders.

## Master timer and Pomodoro

**Start master** starts the configured Pomodoro sequence immediately from idle, regardless of the selected standalone mode. The default is 8 hours. Open Plan to customize future runs. The master displays the remaining total, locks session end and stops automatically at the saved deadline. Check-ins occur every ten minutes while Aware runs. Press Ctrl+Alt+B once during any break except the last to make that break 20 minutes from its original start. The next focus block becomes 40 minutes. Distractions and meals never extend the deadline.

Master start and end are stored in UTC in active.xml and master-checkpoint.xml. Exit, sleep or restart does not change the end time. Keep Start Aware with Windows enabled to resume at sign-in. On return, missed work time is untracked and scheduled breaks stay breaks. Aware catches up or archives an expired run without replaying missed alerts. No notification can play while the app is closed. Earlier open-ended master records are closed at their last saved checkpoint.

For standalone Pomodoro choose Pomodoro and open Plan. The eight-hour preset includes eight consecutive 50-minute work blocks with a 10-minute break after each, including the last. Set Meal round to 1–8 to replace one pair with 40/20, or 0 to skip it. Custom plans preserve each cycle's total length. Plan edits affect the next session. Every transition is automatic. The last break ends the session and saves it to History. Ending early saves only elapsed time.

For example, a master run starting at 09:00 ends at 17:00 with the eight-hour preset. At 09:50 the first break starts. If you press Ctrl+Alt+B at 09:55, that break ends at 10:10 and the next focus block runs until 10:50. The final break runs from 16:50 to 17:00.

Master totals count only time inside master runs. Focus share equals overlapping focus divided by master time. Away plus untracked excludes planned breaks. A star appears in Daily when the focus share beats the previous calendar day by the threshold in Plan (default 2 percentage points). Both days need master time. The comparison updates with the day's totals.

## What AWARE records

Fixed runs share the session archive. The master subfolder preserves older open-ended records. Local event timestamps, elapsed offsets, away intervals, phase transitions, reminders and clock discontinuities support later analysis. No screen, keystroke or app usage tracking.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + 1 | Record mind wander |
| Ctrl + Alt + 2 | Step away or return |
| Ctrl + Alt + 3 | Start or end |
| Ctrl + Alt + B | Extend the current master break into a meal once |
| Ctrl + Alt + Z | Undo last eligible recording |
| Ctrl + Alt + H | History |
| Ctrl + Alt + M | Show or hide focus |

Settings accepts a combination of Ctrl, Alt or Shift with a letter or digit. Undo reverses a wander or the latest interruption boundary. Recovery and phase transitions limit undo. A delivered target stays delivered. Undoing a return reopens the interruption. Undoing its start reclassifies that interval as focus.

## Deadline

Choose Edit and enter the event name, a local date (yyyy-MM-dd or Calendar) and optionally a 24-hour time. Blank means midnight at the beginning of that date. New countdowns start on the local creation date. Changing the name or target keeps the start and evaluations. A deadline cannot precede the start.

For countdowns saved by the older version, Aware backs up deadline.xml as deadline.xml.pre-range and suggests the file creation date, bounded by today and the deadline. The file date may reflect a copy or an earlier reset. Open Edit and check the original start before saving. After confirmation the start is fixed. Reset asks for confirmation and archives the old countdown and marks under deadline-archive. The next countdown gets a fresh start.

Hover for the live countdown. Click + to open the continuous calendar or − to collapse it. Scroll the dates or use Start, Today and Deadline. Today is available within the countdown. The bold outlined day is today. A top stripe marks the deadline. Click today or an earlier date to cycle through green, struck through and neutral. Future dates cannot be marked. Editing the target can hide marks outside the range. Extending it brings them back.

Each fraction uses completed calendar dates within the range plus today only when marked. A new unmarked countdown shows 0/0. The bar uses green for positive, light gray for negative and charcoal for unmarked. Progress counts calendar intervals separately. For example, 19 December through 1 January has 14 cards and 13 calendar intervals. After the deadline, progress stops and the last date joins completed statistics the next day.

The calendar opens expanded by default and remembers manual collapse. It stays below normal apps and restores itself after minimization. The editor opens separately.

## Data and recovery

Local XML files in %LOCALAPPDATA%\Aware are readable by the Windows user and are not encrypted. To back up, exit Aware and copy that folder. Session events are saved by atomic replacement. A completed session moves to sessions. Active sessions checkpoint about every five awake seconds and on ordinary exit. During an active session, sleep, hibernation, screen lock and switching Windows users mark work time as untracked. AWARE closes any current distraction and resumes tracking when your Windows session is active and unlocked. Scheduled breaks keep their original times. The timers continue advancing. Ordinary idle time while unlocked follows your manual selection. The deadline follows local wall time independently.

For standalone sessions after a restart or interruption, choose whether to resume or finish at the last saved checkpoint. No shutdown interval is added. Unsaved time since the last checkpoint can be lost. A resumed interruption remains an interruption. Closing the recovery prompt exits without changing the checkpoint.

## Troubleshooting

| Symptom | What to try |
| --- | --- |
| AWARE opens but the widget is missing | Expand the hidden icons in the Windows notification area. Open the Aware menu and choose Show focus widget or Show deadline widget. |
| The countdown shows a plus sign | Standalone countdowns record overtime. Choose End session to save. |
| The end button says Locked | A master run ends at its scheduled time. Hover over the master timer for the deadline. |
| The meal shortcut does nothing | Check that a master break is in progress, another round follows, and the meal is still available. Check Settings for shortcut conflicts. |
| A reminder is silent | Check the Windows volume mixer, notification permissions and Do not disturb. |
| Windows asks for a runtime | Install .NET Framework 4.8 or 4.8.1 from Microsoft, then reopen AWARE. |
| Windows displays a publisher warning | This build is unsigned. Verify the ZIP against the checksum on the GitHub release page before running it. |

## Update, move or remove AWARE

1. Exit AWARE from the tray. Back up the local data folder before updating.
2. Extract the new version over the application files in the same folder. Start Aware.exe again.
3. To move your history to a new PC, exit AWARE on both machines. Back up any existing destination data before copying the entire data folder to the same location on the new PC.
4. To uninstall, disable Start Aware with Windows, exit from the tray, then delete the application folder. Your history stays in %LOCALAPPDATA%\Aware. Deleting that separate folder permanently removes local records and settings.

## Get help

Use https://github.com/santhoshpm587/AWARE/issues for public bug reports. Include the AWARE version, Windows version, steps to reproduce and expected result. Use invented session names and dates. Keep personal XML files, backups and identifiable screenshots private.

## Verify your download

Download SHA256SUMS.txt from the same GitHub release as the ZIP. Open PowerShell in the download folder and run the following command.

    Get-FileHash .\AWARE-Windows-x64.zip -Algorithm SHA256

Compare the full hash with the ZIP entry in SHA256SUMS.txt. If the values differ, discard the download and get a fresh copy from the release page.
