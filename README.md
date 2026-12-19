# Zapret Panel

A compact Windows panel for the [zapret](https://github.com/bol-van/zapret) DPI‑bypass engine (`winws2`).

One self‑contained exe: the zapret folder is embedded as a zip resource and unpacked to
`%LOCALAPPDATA%\ZapretPanel\zapret-<hash>` on first run, so there is no separate zapret or
WinDivert installation to manage.

## 📸 Screenshot

![ZapretPanel](screenshots/zapretpanel.png)

## Features

- Power button to start / stop the engine, live status (`ON`, `OFF`, `STARTING…`, `STOPPING…`, `ERROR`)
- 24 scenario slots mapped to the `.bat` files found in the zapret folder
- Add domains to the user list (`list-general-user.txt`) directly from the panel
- Runs elevated (`requireAdministrator`) with an automatic UAC relaunch if started unelevated
- Tray icon, single instance, autostart through Task Scheduler (`--tray --start`)
- Custom dark UI, no dependencies beyond .NET Framework 4.x

## Build

Requires .NET Framework 4.x (`csc.exe` from `Framework64\v4.0.30319`).

Put the zapret distribution into `вшит запрет\` (or change `$embedDir` in `app\build.ps1`), then:

```powershell
powershell -ExecutionPolicy Bypass -File app\build.ps1          # ZapretPanel.exe + ZapretPanel-MIT.exe
powershell -ExecutionPolicy Bypass -File setup\build-setup.ps1  # ZapretPanel-Setup.exe
```

## Install

Run `ZapretPanel-Setup.exe` (or `ZapretPanel-Setup.exe /silent`). It installs to
`%LOCALAPPDATA%\Programs\ZapretPanel`, creates Desktop and Start Menu shortcuts, registers an
uninstaller and points the autostart task at the installed copy.

## Notes

- Administrator rights are required: the engine cannot start without them.
- The zapret binaries are not part of this repository — they are embedded at build time.
- The MIT build (`ZapretPanel-MIT.exe`) uses its own settings file and task name.

## Layout

```
app/      panel sources (ZapretPanel.cs), build.ps1, icon and manifest
setup/    installer sources (Setup.cs), build-setup.ps1
```

## License

MIT — see [LICENSE](LICENSE). The MIT license here covers **this panel and the installer sources only**.

The zapret engine itself (`winws2`, WinDivert and the `.bat` scenarios) is a separate project by
[bol-van](https://github.com/bol-van/zapret), distributed under its own MIT license. Its binaries are
embedded into the built exe at build time and are **not** part of this repository: that code,
its copyright and its licensing belong to its author, not to this project.

