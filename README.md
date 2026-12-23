# ☕ Caffeinated

I really missed **Amphetamine** from my Mac whenever I jumped over to Windows. Digging through Windows power settings just to stop my PC from nodding off mid-task got old fast — so I brewed up **Caffeinated**, a lightweight Windows tray app that makes managing power and sleep settings effortless.

Pour your PC a quick cup (or an endless pot), choose whether the screen stays lit, and get back to what you were doing.

![Caffeinated popup in the bottom-right corner](docs/screenshots/caffeinated.png)

## ✨ Features

### ☕ Flexible Keep-Awake Sessions
Keep your PC wide awake **indefinitely**, pick a quick preset (**2 hours**, **1 hour**, **45 minutes**, **30 minutes**, or **15 minutes**), or dial in a **custom duration** when you need an exact timer.

### 🖥️ Display Control Your Way
Choose to **keep the display on** for dashboards, calls, and presentations — or **allow the display to turn off** while the PC stays awake in the background for long downloads, builds, or renders.

### 🌙 Compact Tray-First Popup
Caffeinated lives quietly in your system tray with zero taskbar clutter. Click the tray icon to pop open a sleek, compact dark control panel anchored in the bottom-right corner right above the taskbar.

### 🟢 Glanceable Coffee Mug Tray Icon
Know your status in a split second: an **empty coffee mug** when idle, and a **filled, steaming coffee mug** whenever a keep-awake session is active (with a tooltip showing the current state or time left).

### ⏹️ End Sessions Anytime
Done early? Hit **End session** in the popup or from the tray menu to wrap things up immediately — no waiting out the clock.

### 💤 Clean, Automatic Sleep Restoration
The moment a timed session expires or you stop a session early, Caffeinated automatically hands sleep control right back to Windows. It never edits or messes with your Windows power plan.

### 🚀 Optional Run on Startup
Toggle **Run on Startup** right in the popup to have Caffeinated launch straight into the system tray whenever you sign in to Windows.

### 📦 Hassle-Free Per-User Installer
Build a clean Windows installer (`CaffeinatedSetup.exe`) that installs strictly for your user account — **no administrator rights required**.

## 📋 Requirements

- **Windows 11** (Windows 10 also works)
- To build from source: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

The published app is self-contained and does not need a separate .NET install.

## ▶️ Run from source

```powershell
dotnet run --project src\Amphetamine\Amphetamine.csproj
```

## 🛠️ Build a standalone executable

```powershell
dotnet publish src\Amphetamine\Amphetamine.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Then start `publish\Caffeinated.exe`. The app opens in the tray — click the coffee mug icon to show the popup in the bottom-right corner above the taskbar.

## 📦 Build a Windows installer

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1
```

This writes `dist\CaffeinatedSetup.exe`. The installer does not need administrator rights — it installs Caffeinated for the current user under `%LOCALAPPDATA%\Programs\Caffeinated` and adds a Start menu shortcut. After install, Caffeinated starts in the tray.

## 🧪 Verify keep-awake behavior

```powershell
dotnet run --project src\Amphetamine\Amphetamine.csproj -- --self-test
```

The self-test starts indefinite and timed sessions, checks display-on versus display-may-sleep, stops a session early, confirms that normal sleep is restored, verifies the Run on Startup toggle, and checks that the popup layout stays aligned and unclipped at 100%, 150%, 175%, and 200% scaling.

## 📝 Notes

- Launching the app shows only the tray icon. Click the tray icon to open the popup in the bottom-right corner.
- Closing the window, clicking the tray icon again, or clicking away hides it back to the tray. A running session keeps going.
- Use **Exit** from the tray menu to quit.
- **Run on Startup** launches the app quietly in the tray.
- The Windows installer is per-user and does not require administrator rights.
- Caffeinated asks Windows not to sleep (`SetThreadExecutionState`) and does not change your Windows power plan.

## 🔐 Code Signing

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/). See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md) for details.

## 📄 License

[MIT](LICENSE)


