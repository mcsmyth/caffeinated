# Amphetamine for Windows

A small Windows 11 desktop app that keeps your PC awake, similar to the macOS Amphetamine utility.

Start a keep-awake session indefinitely or for a set time. While a session is running, Windows is asked not to sleep. You can keep the display on, or allow the display to turn off while the PC stays awake.

## Features

- Start a session for indefinitely, 2 hours, 1 hour, 45 minutes, 30 minutes, 15 minutes, or a custom duration
- Show whether a session is active and the time remaining
- End a session early
- Choose whether the display stays on or may turn off
- System tray menu with start, stop, and duration choices
- Optional start with Windows
- Restores normal sleep when a timed session ends or you stop it
- Uses `SetThreadExecutionState`, so it does not need administrator rights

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

Then start `publish\Amphetamine.exe`. The app opens in the tray. Click the tray icon to show the window in the bottom-right corner above the taskbar.

## Build a Windows installer

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1
```

This writes `dist\AmphetamineSetup.exe`. The installer does not need administrator rights. It installs Amphetamine for the current user under `%LOCALAPPDATA%\Programs\Amphetamine` and adds a Start menu shortcut. After install, Amphetamine starts in the tray.

## Verify keep-awake behavior

```powershell
dotnet run --project src\Amphetamine\Amphetamine.csproj -- --self-test
```

The self-test starts indefinite and timed sessions, checks display-on versus display-may-sleep, stops a session early, confirms that normal sleep is restored, and checks that the popup layout stays aligned and unclipped at 100%, 150%, 175%, and 200% scaling.

## Notes

- Launching the app shows only the tray icon. Click the tray icon to open the window in the bottom-right corner.
- Closing the window, clicking the tray icon again, or clicking away hides it back to the tray. A running session keeps going.
- Use **Exit** from the tray menu to quit.
- Start with Windows launches the app in the tray.
- The Windows installer is per-user and does not require administrator rights.
- This app asks Windows not to sleep. It does not change your power plan.
