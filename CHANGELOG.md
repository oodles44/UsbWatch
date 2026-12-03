# Changelog

All notable changes to UsbWatch, newest first. Releases follow [Semantic Versioning](https://semver.org/).

This file is embedded in the exe and shown in Settings > About, and `Build.bat` reads the release
version from it. Keep the format: a `## [x.y.z] - date` heading per release followed by `- ` bullets,
with the newest release first (do not add an `[Unreleased]` heading above it). The build date/time is
appended to the version automatically at build time.

## [1.6.2] - 2026-12-03
- Fixed: clicking nickname (or terminal) on a popup while the UsbWatch window was closed to the tray or minimized opened the dialog and closed it again right away. The same applied to other dialogs opened from the tray menu
- Dialogs opened with the UsbWatch window hidden appear centered on screen and on the taskbar

## [1.6.1] - 2026-11-30
- Fixed: a dev board whose COM port is one interface of a USB composite device showed a "USB Composite Device" popup without its port or chips. The popup is now about the COM port (name, port, copy / terminal / nickname chips), with the device's other parts counted as "+ N interfaces", including when the device appears a moment before its COM port
- Notification options: "Skip while this window is in front" is now "Show popups while UsbWatch is open" (off by default, same behavior). Turn it on to get popups while you work in UsbWatch, handy for debugging. Your current choice carries over
- Popups now appear top right by default (gear > Notification options > Popup position). A position you already chose is kept

## [1.6.0] - 2026-11-30
- Themes: gear > Theme... opens a gallery of preview cards for Dracula (default), Catppuccin (Mocha, Macchiato, Frappé, Latte), Nord, Gruvbox (Dark, Light), Tokyo Night (Night, Storm), One Dark, Rosé Pine (main, Moon, Dawn) and Solarized (Dark, Light). Clicking one switches the whole app right away: title bar, menus, dialogs and popups, including light themes
- Match Windows: pick one theme for dark mode and one for light mode, and UsbWatch switches when Windows' app mode changes. While the picker is open it previews the theme you are picking, even for the mode Windows is not in
- Open a COM port in your serial terminal: a terminal chip on a COM device's popup, or right-click a row and choose Open COMn in serial terminal
- New Serial terminal setting (gear menu): presets for PuTTY, PuTTY plink in Windows Terminal and Tera Term (found automatically when installed), or any command with {port}, {num} and {baud}; plus the baud rate. The first open asks for it
- A COM device now gets a popup of its own instead of sharing a box with other devices, so its copy, terminal and nickname chips always have room (on a row of their own). If it disconnects or reconnects while the popup is up, that popup updates
- New Text size setting (gear menu): 100% to 175% for popups and the device list
- Quiet update check: once at startup and once a day UsbWatch asks GitHub for the latest release. A newer one only puts a dot on the gear and an "Update available" item at the top of its menu. Turn it off with gear > Check for updates

## [1.5.0] - 2026-11-30
- New Clean up COM ports window (gear menu or tray menu): frees the COM numbers Windows keeps reserved for unplugged serial devices, so new devices get low numbers again
- Lists each unplugged COM device with its port, Windows name, nickname, when Windows last saw it and its type, plus any COM numbers still reserved with no device behind them
- Check the ones to remove, or use Select all, Select none or Unseen 30+ days; Remove asks for admin rights once (UsbWatch stays unelevated) and works like Uninstall device in Device Manager
- Only USB serial devices can be removed; Bluetooth and other COM ports are listed but left alone. Nicknamed devices start unchecked
- Drivers stay installed: a removed device that comes back gets the lowest free COM number and keeps its nickname

## [1.4.0] - 2026-11-29
- Device nicknames: give a device a nickname like "power supply" and it shows as "power supply (COM7)" in the list, popups and log. The COM number is always the current one
- Nicknames follow the device itself (its Windows instance ID, usually its serial number), so they stay right when its COM number changes
- Right-click any row and choose Nickname, or click the nickname chip on a COM device's popup
- New Device nicknames window (gear menu or tray menu) lists connected COM devices and every nicknamed device, with last port and last seen time, updating as devices come and go; edit, remove or clear all
- A device without a serial number is flagged when you nickname it, because Windows ties its identity to the USB port it is plugged into
- Nicknames are labels inside UsbWatch only; they change nothing in Windows

## [1.3.0] - 2026-11-29
- New Popup duration setting in Notification options: 3, 5, 8, 15 or 30 seconds, or type a custom time from 1 to 120 seconds (warnings and problems still stay at least 12 s and 30 s)
- New Popup position setting: any screen corner, on the primary screen or the screen with the mouse
- Choosing either shows a preview popup; popups already on screen move to the new spot

## [1.2.0] - 2026-11-28
- New UsbWatch popups replace the Windows balloons: dark, color-coded, stacked bottom-right, never steal focus
- Each popup shows the device, its COM port and VID:PID, and whether it enumerated OK; click one to jump to its row, or click the chip to copy the COM port
- Problems stay on screen until clicked, and close themselves if the device is unplugged or recovers
- Recovery hint: "OK after ~1.4 s" when a device that errored starts working
- Flapping alert when a device reconnects 3 times in 20 seconds (usually a cable, hub or power problem)
- Notification options menu: popup or Windows balloon style, skip popups while the window is in front, optional sound, choose connect / disconnect / problems
- Right-click a row to mute notifications for that device (VID:PID); Clear muted devices undoes it
- Errors always notify immediately, even during a burst of other changes
- A composite device (device plus its interfaces) now produces one notification instead of one per interface
- Popups condense: devices that change together share one box, and one that connects while it is up joins it instead of opening another
- A hub that arrives with a device (common with USB-C ports) folds into that device's popup as "+ 1 USB hub"
- Send test notification in Notification options previews the popups without plugging anything in
- Problems stay until clicked is optional; when off, a problem popup stays for 30 seconds

## [1.1.0] - 2026-11-11
- New setting: Start with Windows (in tray). Launches UsbWatch at sign-in, hidden in the tray
- New command-line flag: --tray starts with only the tray icon, no window
- Only one copy runs at a time: launching it again brings the running window forward
- The startup entry follows the exe if you move or rebuild it, and honors Task Manager > Startup apps

## [1.0.0] - 2026-11-11
- First public release
- Live table of USB arrivals, removals and status changes, color-coded, with Windows error codes explained in plain English
- Optional columns: Time, Event, Device, Class, VID:PID, Port, Status (pick them in Settings > Columns)
- Toast notifications: the first change shows instantly and the rest of a burst collapses into one summary; clicking a toast brings the window forward
- Runs in the tray: close to tray, right-click the tray icon to exit
- Gear settings menu, plus Pause, List current and Clear on the toolbar
- Settings, columns and window size/position are remembered in UsbWatch.ini
- Optional log file that records everything shown in the list, including List current snapshots
- About dialog with this changelog, the release version plus exact build date/time, a link to the project page and a support link

## Development history (before 1.0.0)
- 2026-10-30: PowerShell command-line prototype
- 2026-11-03: first GUI version with live table, toasts and a one-click build script
- 2026-11-06: Dracula dark theme, auto-scroll, error 45/21 handling and a device-query fix
- 2026-11-10: notification batching and click-to-focus
- 2026-11-11: tray mode, saved settings, gear menu, column picker, app icon, About dialog and embedded changelog
