# Caffeinated

I missed Amphetamine from my Mac when I was using Windows. I wanted a Windows app that made it easy to manage power and sleep settings, so I built Caffeinated.

Caffeinated keeps this PC awake for a chosen duration or indefinitely. I can keep the display on, or allow the display to turn off while the PC stays awake.

## Screenshots

The popup opens from the tray in the bottom-right corner:

![Caffeinated popup in the bottom-right corner](docs/screenshots/window.png)

The tray tooltip shows the current state:

![Caffeinated tray tooltip](docs/screenshots/tray.png)

The coffee mug tray icon is empty when idle and filled when a session is active:

![Empty and filled coffee mug icons](docs/screenshots/icons-preview.png)

Idle tray icon, zoomed:

![Empty coffee mug tray icon](docs/screenshots/tray-empty-zoom.png)

Active tray icon, zoomed:

![Filled coffee mug tray icon](docs/screenshots/tray-filled-zoom.png)

## Features

- Keep the PC awake indefinitely, or for 2 hours, 1 hour, 45 minutes, 30 minutes, 15 minutes, or a custom duration
- Keep the display on, or allow the display to turn off
- Tray-only app with a popup in the bottom-right corner
- End a session early
- Optional Run on Startup
- Empty coffee mug tray icon when idle, filled green coffee mug when a session is active
- Restores normal sleep when a timed session ends or a session is stopped

## Requirements

- Windows 11 (Windows 10 also works)
- To build from source: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

The published app is self-contained and does not need a separate .NET install.

## Run from source

```powershell
dotnet run --project src\Amphetamine\Amphetamine.csproj
```

## Build a standalone executable

```powershell
dotnet publish src\Amphetamine\Amphetamine.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Then start `publish\Caffeinated.exe`. The app opens in the tray. Click the tray icon to show the window in the bottom-right corner above the taskbar.

## Build a Windows installer

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1
```

This writes `dist\CaffeinatedSetup.exe`. The installer does not need administrator rights. It installs Caffeinated for the current user under `%LOCALAPPDATA%\Programs\Caffeinated` and adds a Start menu shortcut. After install, Caffeinated starts in the tray.

## Verify keep-awake behavior

```powershell
dotnet run --project src\Amphetamine\Amphetamine.csproj -- --self-test
```

The self-test starts indefinite and timed sessions, checks display-on versus display-may-sleep, stops a session early, confirms that normal sleep is restored, and checks that the popup layout stays aligned and unclipped at 100%, 150%, 175%, and 200% scaling.

## Notes

- Launching the app shows only the tray icon. Click the tray icon to open the window in the bottom-right corner.
- Closing the window, clicking the tray icon again, or clicking away hides it back to the tray. A running session keeps going.
- Use **Exit** from the tray menu to quit.
- Run on Startup launches the app in the tray.
- The Windows installer is per-user and does not require administrator rights.
- This app asks Windows not to sleep. It does not change the power plan.
