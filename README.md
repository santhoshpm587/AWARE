# AWARE

**A portable focus timer and deadline calendar for Windows.** Track a work session, mark distractions as they happen, and review your day on a timeline. AWARE runs offline and saves your records on your PC.

**[Download AWARE for Windows x64](https://github.com/santhoshpm587/AWARE/releases/latest/download/AWARE-Windows-x64.zip)** · [User guide](docs/USER-GUIDE.md) · [Release notes and checksum](https://github.com/santhoshpm587/AWARE/releases/latest)

<table>
<tr><td valign="top"><img src="docs/images/setup.png" width="254" alt="Stopwatch controls with Start focus and Start master"><br><img src="docs/images/master.png" width="254" alt="Meal break with fifteen minutes remaining"></td><td valign="top"><img src="docs/images/range.png" width="420" alt="Example deadline with today highlighted and daily ratings"></td></tr>
</table>

*The previews use sample data.*

## Start in a minute

1. Download **AWARE-Windows-x64.zip**, extract it to a folder you plan to keep, and open **Aware.exe**.
2. Hover over the timer. Choose **Stopwatch** and click **Start focus** for a first session.
3. Press **Ctrl + Alt + 1** to mark a wandering thought. Press **Ctrl + Alt + 2** when you step away and again when you return.
4. Choose **End session**, give it a name, then open **History** to see your timeline.

AWARE enables startup at sign-in on first launch. Use **Settings** to change this or customize shortcuts. The system tray menu lets you show either widget or exit AWARE.

## Choose a timer

| Mode | How it works |
| --- | --- |
| Stopwatch | Count up until you end the session. |
| Countdown | Set a target and get an alert at zero. Extra time appears with a plus sign. |
| Pomodoro | Alternate focus and rest automatically. Customize rounds and durations in **Plan**. |
| Master | Start a fixed schedule that ends automatically. The default is eight hours. **You cannot end it early.** |

During a master run, **Ctrl + Alt + B** turns one eligible break into a meal. With the default plan, the break becomes 20 minutes and the following focus block becomes 40 minutes. The finish time stays fixed across interruptions and restarts. Sleep, screen lock and switching Windows users count as untracked time during work blocks.

## Review your progress

**History** shows individual sessions, daily timelines and weekly comparisons. Each master summary separates focused time, distractions, planned breaks and untracked time. **Deadline** puts a countdown and a scrollable calendar on your desktop. Click a past date or today to rate the day.

## Requirements and privacy

- Windows x64 with .NET Framework 4.8 or 4.8.1. Tested on Windows 11. [Microsoft runtime downloads](https://dotnet.microsoft.com/en-us/download/dotnet-framework)
- The ZIP includes the unsigned executable and an offline guide. Windows supplies the framework. [Verify your download](docs/USER-GUIDE.md#verify-your-download)
- Tracking is manual. Session names, times, deadline ratings and settings stay in local XML files under `%LOCALAPPDATA%\Aware`. Anyone with access to those files can read them. [Backup and recovery](docs/USER-GUIDE.md#data-and-recovery)

## Build from source

From the repository root in PowerShell, run ` .\Build.cmd `. The script uses the Windows .NET Framework x64 compiler and writes `Release\Aware.exe`. [Testing instructions](TESTING.md) · [Report a bug](https://github.com/santhoshpm587/AWARE/issues/new)
