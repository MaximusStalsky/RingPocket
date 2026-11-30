<p align="center"><img src="assets/RingPocket-hub.png" width="72" alt="RingPocket RP"></p>

# RingPocket

RingPocket turns a desktop shortcut collection into a radial launcher for Windows 11. Press a group's center, slide to an app, and release to launch it. Each group can live on a different monitor.

**[Download RingPocket for Windows x64](https://github.com/MaximusStalsky/RingPocket/releases/latest)** · [Русское руководство](docs/README.ru.md) · [Version history](CHANGELOG.md)

![Graphite, Petals and Orbit layouts rendered by RingPocket](docs/layouts.png)

## Install and try it

1. Download the **Setup EXE** for a per-user installation. Launch RingPocket from Start. For a portable executable, extract the **x64 ZIP** into a folder of your choice and run `RingPocket.exe` using Explorer.
2. Double-click RP in the notification area to show your groups or create the first one. With the installer, you can also right-click an empty area of the desktop and use **Show more options → Create a RingPocket group**.
3. Drop a Windows shortcut (`.lnk`) or internet shortcut (`.url`) onto the center. Hold the left mouse button on the center, point to a shortcut and release. Return to the center or press **Esc** to cancel.

The application menus in 0.5.0 are in Russian. The installer includes English and Russian.

| Action | Gesture or menu |
| --- | --- |
| Move a group to another monitor | Hold **Ctrl** and drag the center. |
| Rename a group or change its icon | Right-click the center. Choose a preset or import a PNG/ICO. |
| Reorder shortcuts | Right-click the center → **Изменить** (Edit), then drag between items. Scroll for the next page. |
| Return a shortcut to the desktop | In Edit mode, drag it beyond the orbit onto the desktop. The app icon follows the pointer. Esc cancels. |
| Move shortcuts into a group | In **Настройки** (Settings), enable **Переносить ярлыки с рабочего стола в группу**. The default is copy. |

## Where your shortcuts go

RingPocket keeps groups, positions and shortcut copies in `%LOCALAPPDATA%\Orbit`, the same directory used by earlier versions. Back up this directory to preserve the layout. Launch arguments and working directories stay in the copied shortcut. With **move** enabled, RingPocket removes an original from your personal desktop after saving the group and verifying the copy. Public Desktop shortcuts are copied. When returning a shortcut, filename collisions get a numbered suffix. Windows' automatic icon arrangement can override placement.

RingPocket runs at Explorer's normal privilege level. The installer registers a desktop context-menu command for the current user. Uninstalling removes the integration and leaves the saved groups available for a later installation.

## Build and inspect

On **Windows 11 x64**, run the following in Windows PowerShell from the repository root:

```powershell
.\build.ps1
```

The build uses the Windows .NET Framework 4.x C# compiler, WinForms and Windows Shell APIs. It produces `build\RingPocket.exe` and runs the built-in self-test. No NuGet restore is required. Application source is in [src](src), test programs in [tests](tests), and installer source in [packaging](packaging). For Windows tests and packaging instructions see [Building a release](docs/BUILD.md).

Each release includes SHA-256 checksums. Compare a downloaded file with the matching entry in `SHA256SUMS.txt` using `Get-FileHash <path> -Algorithm SHA256`.

## Project and contributions

**Concept and original project by [MaximusStalsky](https://github.com/MaximusStalsky)**, maintainer of this repository. Open an issue with reproduction steps or submit a pull request against `main`. For changes to shortcut handling, describe what happens to the original file and how you tested it.

RingPocket is licensed under the **GNU General Public License, version 3 only** (SPDX `GPL-3.0-only`). Copyright © 2026 MaximusStalsky. See [LICENSE](LICENSE).
