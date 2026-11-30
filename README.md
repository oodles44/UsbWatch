# UsbWatch

A small, dark-themed Windows tool that shows USB devices as they connect and disconnect, and tells you whether they enumerated correctly. It was built for the "did my dev board / drone / flight controller actually show up?" moment, when Device Manager is too slow and too buried.

![UsbWatch screenshot](docs/screenshot.png)

- **Single source file, no installer, no dependencies.** `Build.bat` compiles it with the C# compiler that already ships with Windows.
- **Live event table.** Every arrival, removal and status change is a timestamped row, newest on top, color-coded: green arrived, red removed, cyan changed, orange problem.
- **Enumeration problems explained.** Windows error codes are spelled out ("ERROR 43: reported problems (enumeration failure)") instead of left as bare numbers.
- **COM ports at a glance.** Serial devices show their `COMn` port in its own column.
- **Device nicknames.** Nickname a port "power supply" and it shows as **power supply (COM7)** everywhere. The nickname follows the device, not the number (see [Device nicknames](#device-nicknames)).
- **Useful popups.** Dark, color-coded popups appear in a corner of your choice (top-right by default) without stealing focus, showing the device, its COM port, VID:PID and whether it enumerated OK. Click one to jump to that device's row, or use its chip to copy the COM port. Each COM device gets a popup of its own; other devices that change together share one. Problems stay up until clicked (optional). A composite device and its interfaces count as one notification. A device that errors and then recovers reports how long it took, and one that keeps reconnecting is flagged as flapping.
- **One box, not a pile.** Devices that change together share one popup, and a device that connects while that popup is up joins it instead of opening another. A hub that shows up alongside a device (USB-C ports often bring their root hub) folds into a "+ 1 USB hub" line. Errors get their own popup and are never held back. Popups are skipped while you are working in UsbWatch (unless you turn that off), filtered by connect / disconnect / problems, or muted per device.
- **COM number cleanup.** Free the COM numbers Windows keeps for unplugged serial devices, so new boards get low numbers again (see [Cleaning up COM ports](#cleaning-up-com-ports)).
- **Open a port in your terminal.** A **terminal** chip on COM popups (and a right-click item) opens the port in PuTTY, Tera Term or any command you set.
- **Themes.** Dracula by default, plus Catppuccin, Nord, Gruvbox, Tokyo Night, One Dark, Rosé Pine and Solarized, dark and light variants, picked from preview cards and switched live. Optionally follows Windows' light / dark mode.
- **Adjustable text size.** Make popups and the device list larger, up to 175%.
- **Runs in the tray.** Closing the window can hide it to the tray; right-click the tray icon to exit.
- **Remembers your setup.** Toggles, visible columns and window size/position are saved to `UsbWatch.ini` next to the exe.

## Build and run

Requirements: Windows 10 or 11. The .NET Framework 4.x compiler it uses is part of Windows.

1. Put `UsbWatch.cs`, `Build.bat`, `UsbWatch.ico` and `CHANGELOG.md` in one folder (a local folder like `C:\Tools\UsbWatch` is best, not a cloud-synced one).
2. Double-click `Build.bat`.

The script stops any running copy, compiles `UsbWatch.exe`, launches it, and closes itself after a few seconds. If the build fails it stays open so you can read the compiler error. The status bar and About dialog show the release version plus the exact build date/time, for example `v1.0.0 (build 2026.11.11-1549)`.

## Using it

The toolbar has **Pause**, **List current** (shows what is plugged in right now) and **Clear**. Everything else lives in the gear menu:

| Setting | What it does |
| --- | --- |
| USB devices only | Off watches every Plug and Play device, not just USB |
| Hide sub-interfaces | Hides the extra `MI_xx` rows of composite devices |
| Notifications | Toast notifications on or off |
| Auto-scroll | Jump back to the newest event when rows arrive |
| Log to file | Append everything shown in the list (including "List current" snapshots) to `UsbWatch.log` next to the exe |
| Always on top | Keep the window above others |
| Close to tray | X hides to the tray instead of exiting |
| Start with Windows (in tray) | Launch at sign-in, hidden in the tray (see below) |
| Check for updates | Ask GitHub for the latest release at startup and once a day; a newer one only marks the gear (see below) |
| Notification options | UsbWatch popups or Windows balloons, show popups while UsbWatch is open, problems stay until clicked, optional sound, popup duration (3 to 30 s presets, or a custom 1 to 120 s), popup position (any corner, on the primary screen or the one with the mouse), notify on connect / disconnect / problems, send test notification, clear muted devices |
| Columns | Choose any of Time, Event, Device, Class, VID:PID, Port, Status |
| Theme... | Pick a color theme from previews, or one for Windows dark mode and one for light mode (see [Themes](#themes)) |
| Text size | 100% (default) to 175%, for popups and the device list |
| Device nicknames... | Add, edit or remove device nicknames, or clear them all (also in the tray menu) |
| Clean up COM ports... | Remove unplugged COM devices from Windows to free their COM numbers (also in the tray menu) |
| Serial terminal... | The command and baud rate used to open a COM port in your terminal |
| Copy all rows | Copy the whole list to the clipboard |
| About | Version and changelog |

Select rows and press Ctrl+C, or right-click, to copy a row or its full device instance ID. Right-click also offers **Mute notifications for this device** (by VID:PID); muted devices still appear in the list, and the mute list is saved to `UsbWatch.ini`. It also offers **Nickname this device...** (**Nickname COMn...** on a COM device) and, for a connected COM device, **Open COMn in serial terminal**.

### Device nicknames

A nickname is a label for your own benefit: UsbWatch shows it in place of the Windows name, and changes nothing in Windows. A nicknamed COM device shows as **nickname (COMn)** in the list, popups and log, always with its current COM number. Hover a nicknamed row to see its Windows name.

- **Add one:** right-click a row and choose **Nickname this device...** (**Nickname COMn...** on a COM device), click the **nickname** chip on a COM device's popup, or use **Device nicknames...** in the gear or tray menu.
- **It follows the device, not the number.** A nickname is stored against the Windows device instance ID, which for most devices ends in the device's USB serial number (for example `USB\VID_1209&PID_5741\2A001A000251343131383035`). If Windows gives the device a different COM number later, the nickname moves with it, and a different device that gets that COM number does not inherit it. Two identical boards can have different nicknames.
- **Devices without a serial number** get an ID that Windows builds from the USB port they are plugged into, so their nickname only applies on that same port. UsbWatch warns you when you nickname one.
- **Composite devices** (a device with several interfaces, such as a debug probe) show one row per interface. A nickname labels only the row you gave it to.
- **The Device nicknames window** lists the COM devices connected now and every nicknamed device, with its last COM number and when it was last seen. Edit (double-click or F2), remove (Delete) or **Clear all nicknames** (click twice to confirm).
- Nicknames are saved to `UsbWatch.ini` as `Nickname.N` lines. Clearing them only affects UsbWatch, not Windows' own COM port numbering.

### Cleaning up COM ports

Windows gives a serial device a COM number the first time it sees it, and keeps that number reserved after the device is unplugged. It also remembers the device as a hidden ("ghost") entry. Plug in enough boards and new ones land on COM30 and up. **Clean up COM ports...** frees those numbers.

- **The list** shows each unplugged COM device with its port, Windows name, nickname, when Windows last saw it and its type. It also shows any COM number that is still reserved with no device behind it. Hover a row for its device instance ID.
- **Pick what to remove:** click the box at the start of a row (or press Space), or use **Select all**, **Select none** or **Unseen 30+ days**. Nicknamed devices start unchecked.
- **Remove** (click twice to confirm) asks for admin rights through the usual Windows prompt. UsbWatch itself keeps running as a normal user: it starts a second copy of itself with admin rights (`UsbWatch.exe --purge-com <job file>`) that does the removal and exits.
- **What removal does:** the same as **Uninstall device** in Device Manager (with hidden devices shown). Afterwards, any COM number the device held that no other device claims is released in the Windows COM port database. A device that was plugged back in since the scan is skipped.
- **What it does not do:** drivers stay installed, and only USB serial devices (including FTDI) can be removed. Bluetooth and other COM ports are listed but left alone. A removed device that comes back is set up again as normal: it gets the lowest free COM number, and its nickname still applies because nicknames follow the device ID, not the number.

### Serial terminal

Click the **terminal** chip on a COM device's popup, or right-click its row and choose **Open COMn in serial terminal**, to open that port in your terminal program. The first time, UsbWatch asks which program to use (also under gear > **Serial terminal...**):

- **Presets:** PuTTY, PuTTY's plink inside Windows Terminal, and Tera Term. Installed copies are found in their usual folders and filled in with their full path.
- **Custom:** any command. `{port}` becomes `COM7`, `{num}` becomes `7` and `{baud}` the baud rate you choose (115200 by default). For example `putty.exe -serial {port} -sercfg {baud},8,n,1,N`.
- If the program cannot be started, the setting opens again with the error.

Only one program can have a COM port open at a time, so close the terminal before flashing or connecting other software to that port.

### Themes

gear > **Theme...** shows a preview card for each theme. Click one and every window, menu and popup switches right away; the choice is saved.

Choose **Match Windows** to pick two themes, one for dark mode and one for light mode (Dracula and Catppuccin Latte to start with). UsbWatch then follows Windows' app mode (Settings > Personalization > Colors) and switches as soon as it changes. The palettes come from these open-source projects (all MIT licensed); thanks to their authors:

| Theme | Project |
| --- | --- |
| Dracula (default) | [draculatheme.com](https://draculatheme.com) |
| Catppuccin Mocha, Macchiato, Frappé, Latte (light) | [catppuccin.com](https://catppuccin.com) |
| Nord | [nordtheme.com](https://www.nordtheme.com) |
| Gruvbox Dark, Light | [github.com/morhetz/gruvbox](https://github.com/morhetz/gruvbox) |
| Tokyo Night, Storm | [github.com/enkia/tokyo-night-vscode-theme](https://github.com/enkia/tokyo-night-vscode-theme) |
| One Dark | [Atom (One Dark)](https://github.com/atom/atom) |
| Rosé Pine, Moon, Dawn (light) | [rosepinetheme.com](https://rosepinetheme.com) |
| Solarized Dark, Light | [ethanschoonover.com/solarized](https://ethanschoonover.com/solarized/) |

UsbWatch maps each palette onto its own color roles (background, panels, text, and green / red / cyan / orange for arrived / removed / changed / problem), so some colors are UsbWatch's choice rather than the theme's.

### Update check

With **Check for updates** on (the default), UsbWatch makes one request to GitHub's public releases API for this repository 15 seconds after it starts and once a day after that. It sends nothing about you or your devices. If a newer release exists, a small green dot appears on the gear and the first menu item becomes **Update available: vX.Y.Z**, which opens the release page. Nothing pops up and nothing is downloaded.

### Starting with Windows

**Start with Windows (in tray)** adds a per-user entry (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) that runs `UsbWatch.exe --tray` when you sign in. No admin rights are needed, and it also appears under Windows Settings > Apps > Startup, where you can switch it off too. The checkmark always reflects the real registry state, so it is not stored in `UsbWatch.ini`.

- Keep the exe in a local folder. A cloud-synced folder (Google Drive, OneDrive) may not be available yet at sign-in.
- If you move or rebuild the exe elsewhere, the entry repoints itself the next time you run it.
- Untick the setting before deleting UsbWatch, since there is no uninstaller to remove the entry.
- Only one copy runs at a time. Launching UsbWatch again brings the running window forward.
- `UsbWatch.exe --tray` can also be used on its own to start hidden in the tray.

### Settings file

`UsbWatch.ini` is a plain `Key=1` / `Key=0` text file (plus window position and size, popup settings, theme, terminal command, muted devices and device nicknames). It is safe to edit while the app is closed, and deleting it restores the defaults.

## How it works

Windows device-change messages trigger an immediate refresh, and a 2-second background poll catches changes that happen without a message (for example a driver finishing its install). Each refresh queries `Win32_PnPEntity`, diffs the result against the previous snapshot by device instance ID, and turns the differences into events. Devices reporting error 45 or 21 ("not connected" / "being removed") are treated as already gone.

## Limitations

- It reports devices Windows has created a device entry for. A port that resets without ever creating a device node will not show up; for that, look at the Kernel-PnP log in Event Viewer (`Applications and Services Logs > Microsoft > Windows > Kernel-PnP > Configuration`).
- UsbWatch popups are drawn by the app itself, so they do not follow Windows Focus Assist / Do Not Disturb and do not appear in Action Center history. Switch to Windows balloons in Notification options if you prefer that. Windows already plays its own connect and disconnect sounds, so the optional UsbWatch sound is off by default.
- The executable is unsigned, so Windows SmartScreen may warn the first time you run a copy you built or downloaded ("More info", then "Run anyway").
- Developed and tested on Windows 11. On older Windows 10 builds the dark title bar and scrollbars may stay light.

## Related tools

If you want a long-lived history of every USB device a PC has ever seen, or a more forensic view, NirSoft's [USBLogView](https://www.nirsoft.net/utils/usb_log_view.html) and USBDeview are well established. UsbWatch aims at a different job: a quick, glanceable live view while you plug things in.

## Changelog

See [CHANGELOG.md](CHANGELOG.md). The same file is embedded in the exe and shown in Settings > About, so there is only one copy to maintain.

### Versioning and releases

UsbWatch follows [Semantic Versioning](https://semver.org/). The release version is taken from the newest `## [x.y.z]` heading in the changelog; the build date/time is added automatically on every build.

To cut a release:

1. Add a new `## [x.y.z] - date` section with bullets at the top of `CHANGELOG.md`.
2. Run `Build.bat`.
3. Tag and push: `git tag vx.y.z` then `git push origin vx.y.z`.
4. Create a GitHub Release for the tag and attach `UsbWatch.exe`. Include its SHA-256 in the notes (`Get-FileHash UsbWatch.exe` in PowerShell) so downloaders can verify it.

## Support

UsbWatch is free and open source. If it saves you some time, you can [buy me a coffee](https://buymeacoffee.com/oodles44).

## License

MIT, see [LICENSE](LICENSE).
