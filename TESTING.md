# Testing AWARE

Run these commands from the repository root on an interactive Windows x64 desktop with .NET Framework 4.8.x.

| Command | Coverage |
| --- | --- |
| `.\Build.cmd --test-build` | Compile the app into Tests. |
| `.\Tests\Run.cmd` | Run timer, reporting, calendar, rendering, global shortcut and live WPF checks. |
| `.\Tests\Run.cmd --real` | Include a 45-second real-time focus and distraction check. |

The suite uses isolated fixtures. Live checks open temporary windows, register test shortcuts, play sounds and save screenshots under Tests. Close conflicting test instances first. Generated files stay outside version control.

## Manual release checks

- Extract the release into a clean directory and run Aware.exe with the --test argument. Test mode writes TestData beside the executable and skips startup registration. It still attempts to register shortcuts.
- Check both widgets at different display scales. Toggle Show Desktop and verify the calendar stays clickable, then open another app above it.
- Verify startup and restart recovery on a disposable Windows account. Compare the master deadline before and after restart. Check that missed work appears as untracked and scheduled breaks remain breaks.

Automated tests simulate long schedules, midnight and restart recovery. Physical sleep, full-length sessions, startup and mixed-DPI behavior require separate manual checks.
