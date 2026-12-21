# Fixed master timer

Tests\Run.cmd passed. The tested binary and Release\Aware.exe have matching SHA-256 D64DFAD223ED70289B29E83A7BD5D276643FE402102FEC84CC137EA6AA28CA9F.

CoreTests uses simulated time for the fixed deadline, early-end lock, one meal per run, following work reduction, final-break rejection, offline expiry, recovery from a missing active.xml, and untracked work across restart. Visual also tries ending a locked master from the focus widget. No real reboot or eight-hour wait was performed.

DesktopProbe with --show-desktop uses Shell.Application.ToggleDesktop and WindowFromPoint. The calendar was clickable during Show Desktop and behind the restored app. In a paired run the second toggle left the test window minimized both with and without the widget. Physical Win+D was not tested. Use --control for the hidden-widget comparison. These optional checks affect the current desktop.

## Earlier build

# Focus plans and master clock

The Windows suite passed with Tests\Run.cmd. The release is the tested x64 binary (102,912 bytes). Its SHA-256 is F5E2EC19A031C9EA8EFCAE1E146E11C89CEC2F3D9B7741A922A66E6180E56700.

- Simulated eight-hour runs covered automatic boundaries, one 40/20 meal, the final break, an interruption up to a boundary, no extension, and continued master timing. Simulated alerts covered 5 and 10 minute intervals. Report tests covered midnight, partial overlap and master-only time.
- A separate real timer test measured 35.03 seconds of focus and 10.02 seconds away. The live WPF suite exercised the calendar, settings, shortcuts, history tabs, countdown and hover. Screenshots use synthetic data.
- DesktopProbe.cs checked the original collapse and minimization issues and the updated 420-wide restore, z-order after activation and recovery from programmatic minimization. Physical Win+D, multi-monitor DPI, real sleep, banner delivery and a full eight-hour wall-clock run remain unverified.

## Previous release notes

# Continuous deadline calendar verification

The updated x64 Release\Aware.exe is 75,776 bytes. SHA-256 9EA42AEE56F7D093984ADBFFB55B6E75DC08F6D5A1909DD7865918462BE6CB40. Built with the existing .NET Framework WPF toolchain. The focus, settings, tray and shared widget source files were unchanged.

## Verified in this update

- Tests\Run.cmd --real completed successfully. Builds now go to Tests for verification so an existing running release stays undisturbed.
- All 29 calendar checks passed. These covered creation, stored start through reload, legacy backup and correction, shortening and restoring the range without losing marks, inclusive boundaries, same-day and leap dates, invalid entry, expiry, midnight arithmetic, zero elapsed days, marking and clearing today, and fractions.
- The live WPF harness verified exactly 14 cards for 19 December 2026 through 1 January 2027. The logic test checked every days-left value from 13 through 0. Tested the one-time start editor, immediate on-screen updates and saved values for all three evaluation states. The example showed 7/10, 2/10, 1/10 and 10 of 50 elapsed.
- Tested automatic Today positioning, Start, Deadline and Today buttons, scroll offset changes under a fixed header and midnight highlight changes with an injected date. The 100-year sample used 49 live cards at Today. One measured rebuild plus synchronous WPF layout was 19.734 ms on this machine, excluding startup and display presentation. This is a sample, not a speed guarantee.
- Inspected the real WPF visual tree renders in Tests/live-range.png, live-summary.png, live-editor.png and live-end.png. Fixed clipping of the scrollbar thumb at the end of long ranges.
- The packaged release launched twice in isolated test mode. A legacy fixture with an earlier evaluation was backed up, migrated, retained that mark and retained the same migrated file hash after process restart. The user's actual deadline file remained unchanged. The old running process was left open.
- Focus regression passed. The real 20/10/15 run measured 35.0458714 seconds focused, 10.0278123 away, 45.0736837 elapsed and one timed interruption. Wander, undo, overtime, checkpoints, shortcut registration, tray actions, widget placement and settings tests passed in isolation.

## Limits

The original app did not store creation dates. File creation metadata is a suggestion pending confirmation in Edit. Actual migration of personal data will occur only when the new executable is started normally. Midnight was simulated. Live UI checks used programmatic WPF controls and scroll events. Physical mouse wheel and scrollbar dragging, mixed-DPI displays, sign-in startup and the reset confirmation dialog were not manually exercised in this pass.

---

# Historical QA before the continuous calendar update

## Release identity

The final x64 build produced Release\Aware.exe (66,048 bytes) without compiler errors or warnings. SHA-256 is AC52B6274C1A49043B23F79E1881200EA099EF71F82A50E739825A35938B0F6E. The only file in Release is the executable. It uses Windows .NET Framework 4.8.x and is unsigned. It does not bundle a private .NET runtime.

## Original handover coverage

| Sections | Review and outcome |
| --- | --- |
| 1, 2, 13 | Source review found two modules and no network clients, browser runtime, application surveillance, input logging, telemetry or unrelated productivity features. Native WPF x64, asInvoker manifest, Windows Forms tray menu, XML storage and native Windows APIs. No SDK installation was needed. No load benchmark or independent network trace. |
| 3, 3A–C | Stopwatch, countdown, elapsed/away/focus accounting, overtime, manual end and naming, interruption boundaries, independent counts and event records implemented. Inspected the naming window, dismissed with Escape, then saw the saved default name. Reviewed the live timeline including the end of a session while away. See A–C and I. |
| 4 | One frameless focus window with topmost flag, drag handler, persisted position, 110 ms delay and 175 ms height animation. Inspected WPF renders in Tests/compact.png, setup.png and active.png. Windows checks below. Physical dragging and multiple monitors remain open. |
| 5 | Six native RegisterHotKey bindings with MOD_NOREPEAT, conflict rollback, reassignment, and undo. Real cross-process tests and native registration checks below. |
| 6 | Opened session list, detail, Daily and Weekly, inspected the actual timeline, totals and counts. Verified rename persistence in core tests. History groups by local start date and Monday-based week. No optional CSV export. |
| 7, 8 | Exactly one local deadline, optional time, date picker, edit and confirmed reset paths. Verified editor save, expiration logic, live countdown render, independent non-topmost window and pinned calendar. Ordinary Windows stacking means that other apps can cover it. The reset confirmation branch was inspected in source only. |
| 9, 9A | Inspected live month layout, date and days remaining, highlighted today, muted future cells and previous/next controls. Live evaluation transitions persisted. Midnight and date arithmetic tested with simulated dates. Month navigation preserves historical browsing. |
| 10 | Native tray registration, per-widget menu handlers, history, settings, minimize and restore, shortcut preference persistence, duplicate prevention, and exit exercised. Startup preferences and registration command tested with the registry write suppressed. Real sign-in and the physical tray popup remain unverified. |
| 11 | Reviewed dark widgets, settings, calendar, date picker, history, naming and recovery. Native Windows title bars and standard warning/confirmation prompts can follow OS theme. Green is reserved for positive evaluations. |
| 12 | Inspected local per-user XML, atomic replace and archive, immediate event writes, periodic checkpoint and awake-time clock. Actual process interruption and simulated recovery passed. No physical hibernation or power cut. Data is not encrypted. |
| 14–17 | Built, ran the full automated suite, launched the standalone package, reviewed the implementation and corrected issues. Source, tests, images, build scripts and guide are in the project. The original acceptance scenarios are detailed below. |

## Acceptance scenarios and evidence

| Scenario | Result and limits |
| --- | --- |
| A | Passed. The final real 20 / 10 / 15 second run measured 35.0296664 seconds focused, 10.0299731 seconds away, 45.0596395 seconds elapsed and one interruption. Deterministic results were exact. |
| B | Passed. Three distinct wander timestamps, continuous focus, no break. Verified live editor shortcut and saved XML. The short sound was invoked. |
| C | Logic passed. Countdown paused away, crossed once, and continued in overtime. Live notification and sound calls completed. Did not verify that the Windows banner appeared or the sounds were audible at an appropriate volume. |
| D | Partial. Raised WPF mouse-enter and leave events on real windows. A brief entry stayed compact. Two full cycles per window reached 60↔202 and 60↔124 DIPs. Foreground HWND stayed unchanged. Physical edge crossing, visible flicker, dragging, display changes and mixed-DPI placement were not established. |
| E | All six default combinations exercised from a separate WinForms editor process on the incoming package. Checked saved start, wander, leave, return, undo and visibility, observed end/name and history. Rechecked History after rebuilding. Final native tests covered six bindings, OS conflict, duplicate and invalid keys, unregister and remapping. Holding a key continuously was not tested. |
| F | Named session reopened, default naming survived dismissal and Unicode survived filtering. Both positions reloaded into new windows. Editor persisted a changed event name and days reloaded from XML. These were separate checks, not one combined interactive Windows restart. |
| G | Passed with simulated midnight. Verified date rollover, year/month change, historical navigation, leap date, invalid date/time rejection, default midnight, expiry, future-day guard and persisted positive, negative and cleared marks. Verified pinned 586 × 536 calendar after mouse leave. |
| H | Both native topmost flags matched. Invoked live menu items via PerformClick for both hide/show pairs, History, Settings, minimized Settings restore and exit. Startup default, quoted path, unrelated entry protection and opt-out/on persistence passed in isolation. Did not modify the real Run key or sign out. |
| I | Passed. Terminated only an active isolated test process. The rebuilt app offered recovery. Choosing Finish at checkpoint preserved the original 149,588,047 ticks (14.9588047 seconds), checkpoint end time and wander. Also tested simulated resume, no duplicate target, undo boundary, clock jumps and a crash between completion and archive. |
| J | Passed on this machine. Started the final Release file alone with --test, saw initialization finish, confirmed second invocation exited successfully while first stayed alive. No browser or IDE dependency. Test mode redirects storage beside the executable and skips startup registry writes. No clean OS or disconnected VM test. |

## Fixes verified or reviewed

- Filter XML-invalid control characters from saved names and retain Unicode.
- Make startup changes independent of conflicting hotkeys. Protect unrelated Run entries from replacement. Apply startup immediately. Save shortcut edits separately.
- Correct whole-second reconciliation, plural labels, tab selection and scroll position in History. The previously inconsistent 12 + 18 versus 31 display now shows 13 + 18 = 31 for that record.
- Offer explicit recovery actions before registering hotkeys. Closing the prompt leaves the checkpoint intact. Preserve the last placement on minimize and reclamp after display changes. Scale the pinned calendar for small work areas.
- Improve the dark date editor, keyboard evaluation handling, future-day protection and midnight navigation. Inspected live-editor.png, live-month.png and live-settings.png.

## Reproduction

Close normal Aware so its shortcuts are free. From the project directory run Tests\Run.cmd --real on an interactive Windows desktop. The suite builds first, runs real and deterministic timer checks, calendar and shortcut checks, renders the views, then runs the live WPF harness. It creates isolated test files in Tests. Tests\ShortcutTarget.cs is a separate editor fixture for manual cross-application input. Standalone launch, cross-process editor input and forced interruption checks were conducted separately. The suite does not automate sign-out, power transitions or real registry changes.
