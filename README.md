# MondClock

A tiny, standalone Windows desktop clock in the minimalist "Mond" Rainmeter
style — built with C# / .NET 8 / WPF. No Rainmeter, no Windhawk, no
Electron, no runtime dependency after publishing.

---

## 1. Folder structure

```
MondClock/
├── MondClock.csproj
├── app.manifest
├── App.xaml
├── App.xaml.cs
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── config.json
├── Models/
│   └── AppConfig.cs
├── Services/
│   ├── NativeMethods.cs
│   ├── ConfigService.cs
│   └── StartupManager.cs
└── README.md
```

## 2. Creating the files on your PC

1. Create a folder named `MondClock` anywhere, e.g. `C:\Projects\MondClock`.
2. Inside it, create the `Models` and `Services` subfolders.
3. Create every file listed above with exactly the contents given, in the
   matching folder.
4. Open a terminal (PowerShell or `cmd`) in the `MondClock` folder.

You'll need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
installed to build/publish (the SDK, not just the runtime).

## 3. Build commands

```powershell
dotnet restore
dotnet build
```

To just try it out without publishing a standalone exe:

```powershell
dotnet run
```

## 4. Publishing a standalone .exe

This produces a single-file, self-contained executable that runs on a
normal Windows 10/11 x64 PC with **no .NET runtime install required**:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:PublishTrimmed=false
```

The resulting executable is generated at:

```
MondClock\bin\Release\net8.0-windows\win-x64\publish\MondClock.exe
```

`config.json` is copied alongside it automatically. Copy the whole
`publish` folder (exe + config.json) wherever you want to run it from —
the app reads/writes `config.json` from its own folder.

> `PublishTrimmed=false` is intentional: WPF apps do not trim reliably, and
> trimming risks incorrect XAML/reflection behavior at runtime.

## 5. Running it

Double-click `MondClock.exe`. There is no window border, no taskbar
button, and no visible chrome — you should just see the time and date
appear on the desktop, click-through by default (clicks pass straight to
your desktop icons/windows underneath).

### Keyboard shortcuts (global — work even though the window has no focus)

| Shortcut       | Action                                                      |
|----------------|--------------------------------------------------------------|
| `Ctrl+Alt+E`   | Toggle **edit mode**. While active, click-through is disabled, a faint highlight appears around the widget, and you can drag it with the left mouse button to reposition it. Press again to save the new position and return to normal click-through operation. |
| `Ctrl+Alt+Q`   | Quit the application completely. |

Since the app has no taskbar icon or title bar, `Ctrl+Alt+Q` is the normal
way to close it (killing it from Task Manager also works, of course).

## 6. Configuration (`config.json`)

Edit `config.json` (next to the exe) and relaunch the app to apply changes.
Position changes made by dragging in edit mode are saved back to this file
automatically.

| Field              | Meaning                                                                 |
|--------------------|--------------------------------------------------------------------------|
| `Monitor`          | Index into your monitor list (0 = first/primary, 1 = second, ...).      |
| `X`, `Y`           | Pixel offset from the top-left corner of that monitor.                  |
| `FontFamily`       | Any installed font name, e.g. `"Segoe UI Light"`, `"Consolas"`.         |
| `TimeFontSize`     | Font size (px) for the time line.                                      |
| `DateFontSize`     | Font size (px) for the date line.                                      |
| `FontWeight`       | `Thin`, `ExtraLight`, `Light`, `Normal`, `Medium`, `SemiBold`, `Bold`, `ExtraBold`, `Black`. |
| `LetterSpacing`    | Letter spacing, in 1/1000-em units (WPF `CharacterSpacing`); try 0–50.  |
| `LineSpacing`      | Pixel gap between the time line and the date line.                     |
| `TextAlignment`    | `Left`, `Center`, or `Right`.                                           |
| `TextColor`        | Any WPF color string, e.g. `"#FFFFFFFF"`, `"#FFCCCCCC"`, `"White"`.     |
| `Opacity`          | `0.0`–`1.0`, overall widget opacity.                                    |
| `Use24HourFormat`  | `true` for 24-hour time, `false` for 12-hour with AM/PM.                |
| `DateFormat`       | .NET custom date format string, e.g. `"MMMM d"`, `"dd.MM.yyyy"`.        |
| `DayFormat`        | .NET custom date format string for the weekday, e.g. `"dddd"`, `"ddd"`. |
| `ClickThrough`     | `true` = mouse clicks pass through to the desktop underneath (normal operating mode). |
| `StartWithWindows` | `true` = adds/keeps a per-user registry entry to launch at logon.       |

## 7. Testing checklist

- **Launch**: double-click the exe — clock appears at the configured
  position, no border/taskbar button, updates every second.
- **Click-through**: with `ClickThrough: true`, click where the clock is
  displayed — you should be interacting with whatever is underneath (a
  desktop icon, another window), not the clock.
- **Edit mode**: press `Ctrl+Alt+E`, confirm a faint highlight appears,
  drag the clock to a new spot, press `Ctrl+Alt+E` again — it should stay
  put and click-through should resume. Re-launch the app and confirm it
  reopens at the new position (check `config.json` — `X`/`Y`/`Monitor`
  should have updated).
- **Multi-monitor**: drag the clock to a second monitor in edit mode,
  toggle edit mode off, relaunch — it should reappear on that monitor.
- **DPI**: test on monitors set to 100%/125%/150%/175% scaling (or a
  mixed-DPI dual-monitor setup) — text should stay crisp, not blurry.
- **Sleep/resume**: put the PC to sleep for a minute and wake it — the
  time should be correct immediately, with no drift.
- **Start with Windows**: set `"StartWithWindows": true`, log off/on (or
  reboot) — the clock should appear automatically. Check
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` for a
  `MondClock` value to confirm.
- **Exit**: press `Ctrl+Alt+Q` — the process should terminate completely
  (confirm via Task Manager, no lingering background process).

## 8. Design notes / decisions

- **Multi-monitor + positioning**: uses `System.Windows.Forms.Screen`
  (via `<UseWindowsForms>true</UseWindowsForms>`) purely for its
  `AllScreens`/`FromHandle` APIs — no Windows Forms UI is used anywhere.
  Positioning is applied with a direct native `SetWindowPos` call in
  physical pixels rather than WPF's `Left`/`Top`, to avoid any DPI-scaling
  ambiguity on mixed-DPI multi-monitor setups.
- **Click-through**: implemented with the standard `WS_EX_TRANSPARENT` +
  `WS_EX_LAYERED` extended window style combination — the only reliable,
  documented Windows mechanism for this.
- **Staying behind other windows**: Windows does not provide a documented,
  guaranteed way for an ordinary top-level window to stay permanently
  behind every other window forever (that would require attaching to the
  hidden `WorkerW`/`Progman` desktop layer, which is an undocumented,
  Explorer-version-dependent trick and was deliberately avoided here for
  reliability). Instead, MondClock combines `WS_EX_NOACTIVATE` (it can
  never be focused/activated) with a one-time `SetWindowPos` to the bottom
  of the Z-order at startup and again after you finish editing its
  position — in practice this keeps it out of the way of normal desktop
  use without any fragile, unsupported API calls.
- **Global hotkeys**: because the resting window has `WS_EX_NOACTIVATE`,
  it can never receive normal WPF `KeyDown` events, so `RegisterHotKey` is
  used instead — this is also what makes the shortcuts work regardless of
  which window currently has focus.
- **Clock update strategy**: a 200ms `DispatcherTimer` compares the newly
  formatted time string against the last one rendered and only touches the
  `TextBlock` when it actually changes — this keeps CPU usage minimal
  while every tick still reads `DateTime.Now` directly, so there's no
  drift-prone tick-counting logic and the display self-corrects instantly
  after sleep/resume.
- **`InvariantGlobalization` is disabled** in the `.csproj` so that
  `DateFormat`/`DayFormat` render using the real Windows system locale
  (e.g. correct month/weekday names for non-English locales) rather than
  the stripped-down invariant culture some trimmed/self-contained .NET
  publishes default to.
