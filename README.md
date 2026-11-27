# Nova Desktop

A portable, Mac-inspired desktop companion for Windows 10/11, built in C# and WPF. It runs alongside Explorer and works with your existing Windows applications.

## Run

Double-click **Start Nova.cmd** or **dist/NovaDesktop.exe**. No installer, administrator access, download, or .NET SDK is needed. Windows' included .NET Framework 4.x supplies the runtime.

On first launch, preferences open. Enable **Hide the Windows taskbar** and **Use the Nova Coast wallpaper** for the complete desktop appearance. Nova reserves space for its menu bar and Dock, so maximized windows fit between them. It currently targets the primary monitor; the taskbar toggle hides Windows taskbars on all monitors.

Open preferences later from the star at the top left, Control Center, or Nova's notification-area icon. Running Nova again also opens preferences.

## Included

- Top menu bar with active process, live clock, network availability, and battery information.
- Animated centered Dock with Files, application search, browser, Downloads, Task View, settings, and Recycle Bin.
- Pinned applications: search a Start menu application, choose **+**, and launch it from the Dock. Right-click to unpin. Long Docks can scroll horizontally.
- Spotlight-style application search, folder-path navigation, and a clearly labeled browser search fallback. Windows applications without Start menu shortcuts are available through **All applications**.
- A Finder-inspired file browser: favorites, drives, back and up navigation, editable path, folder filtering, file details, copy path, and opening files in their associated Windows apps.
- Control Center with native Windows settings links and working mute / volume buttons. Wi-Fi, Bluetooth, brightness, and notification configuration open their Windows pages.
- Original vector landscape wallpaper, light and dark appearance, and optional sign-in startup.
- Top bar and Dock yield visually to fullscreen applications on the primary monitor.

Nova changes its own surfaces. Third-party app title bars, Start, Windows notifications, and system dialogs retain their Windows design. It does not implement AI control, gestures, a replacement Windows shell, or a replacement notification system. The menu bar's Files and Windows menus are Nova actions, not menus extracted from other applications. Network status indicates connectivity; it does not display a Wi-Fi signal measurement.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + Space | Open / close search |
| Ctrl + Alt + Q | Quit and restore Windows |
| Esc | Close the current Nova panel |
| Up / Down, Enter | Select and open a search result |

If another program has registered the search shortcut, preferences display a message; the menu bar search button remains available.

## Restore / remove

Use **Quit & restore Windows**, or double-click **Restore Windows.cmd**. Nova shows taskbars it hid, releases its reserved desktop space, and restores its wallpaper snapshot if the current wallpaper is still Nova's. A separate hidden watchdog performs recovery if the main process crashes. It does not overwrite a wallpaper manually selected after Nova started.

Recovery files and preferences live in **dist/data/**. Keep the entire folder in place while Nova runs. The previous wallpaper is copied into **Wallpaper before Nova.png**, because Windows can overwrite its own wallpaper cache. Single-image restoration is supported; Windows slideshow / Spotlight scheduling and separate per-monitor wallpapers are not captured. Startup is opt-in and uses a shortcut named **Nova Desktop.lnk** in your Startup folder.

To remove Nova: turn off **Launch when I sign in**, quit, then delete the project folder whenever desired. Windows may still reference `dist/data/Wallpaper before Nova.png` after restoration; select a wallpaper in Windows Personalization before deleting that backup. Nova does not patch system files or replace Explorer.

## Build and verify

Run `./build.ps1` in PowerShell from this folder. It uses the C# compiler included with Windows' .NET Framework. Source is in `src/` and the portable executable is written to `dist/`.

Run `./tests/verify.ps1` for component and WPF integration checks. Tests use `dist/test-output/` and `dist/test-ui/`, separate from your preferences. Rendered panel PNGs and result files are retained there for inspection. UI tests briefly create their own menu bar and Dock, so run them with Nova closed if you want to avoid temporary duplicate surfaces.

`NovaDesktop.exe --status` writes the current wallpaper path, visible taskbar count, and primary working area to `dist/data/status.txt`. Errors are written to `dist/data/nova.log`.

Windows integrations follow Microsoft's [application desktop toolbar API](https://learn.microsoft.com/en-us/windows/win32/shell/application-desktop-toolbars) and [wallpaper system parameters API](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow).
