<p align="center"><img src="assets/RingPocket-hub.png" width="72" alt="RingPocket RP"></p>

# RingPocket

RingPocket turns a desktop shortcut collection into a radial launcher for Windows 11. Press a group's center, slide to an app, and release to launch it. Each group can live on a different monitor.

**[Download RingPocket for Windows x64](https://github.com/MaximusStalsky/RingPocket/releases/latest)** · [Version history](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md)

English · [Русский](docs/README.ru.md) · [Español](docs/README.es.md) · [Português (Brasil)](docs/README.pt-BR.md) · [Deutsch](docs/README.de.md) · [简体中文](docs/README.zh-CN.md) · [日本語](docs/README.ja.md)

![A Windows desktop recording showing two rows of shortcuts being dragged into named groups and arranged in rings](https://raw.githubusercontent.com/MaximusStalsky/RingPocket/main/docs/ringpocket-demo.gif)

## Why I built RingPocket

I have three monitors, but only a small patch of one of them is free for desktop shortcuts. I spent a long time looking for something like an Android folder on Windows. I wanted to drop a few shortcuts onto one icon, hold it to see them in a circle, then slide to the one I wanted and let go.

I couldn't find that combination, so I built RingPocket with help from OpenAI Codex. I'm sharing it as free, open-source software in case someone else has the same little corner of desktop to reclaim. If you try it, I'd love to hear what you put in your first group.

## Layouts

![Graphite, Petals and Orbit layouts rendered by RingPocket](docs/layouts.png)

## Install and try it

1. Download the **Setup EXE** for a per-user installation. Launch RingPocket from Start. For a portable executable, extract the **x64 ZIP** into a folder of your choice and run `RingPocket.exe` using Explorer.
2. Double-click RP in the notification area to show your groups or create the first one. With the installer, you can also right-click an empty area of the desktop and use **Show more options → Create a RingPocket group**.
3. Drop a Windows shortcut (`.lnk`) or internet shortcut (`.url`) onto the center. Hold the left mouse button on the center, point to a shortcut and release. Return to the center or press **Esc** to cancel.

The application and installer support English, Russian, Spanish, Brazilian Portuguese, German, Simplified Chinese and Japanese. Setup asks for your language first, with English preselected. Your choice applies to the installer and to RingPocket when it starts. Change the application language under **Settings → Language**; the change takes effect without restarting.

| Action | Gesture or menu |
| --- | --- |
| Move a group to another monitor | Hold **Ctrl** and drag the center. |
| Align a group with desktop icons | Enable **Settings → Snap group centers to the desktop icon grid**. Creating a group or dropping it with **Ctrl** snaps its center to the nearest free cell on the destination monitor. This is off by default. |
| Rename a group or change its icon | Right-click the center. Choose a preset or import a PNG/ICO. |
| Reorder shortcuts | Right-click the center → **Edit**, then drag between items. Scroll for the next page. |
| Return a shortcut to the desktop | In Edit mode, drag it beyond the orbit onto the desktop. The app icon follows the pointer. Esc cancels. |
| Move shortcuts into a group | In **Settings**, enable **Move shortcuts from the desktop into groups**. The default is copy. |

Closed groups sit behind application windows. Hold the center or choose **Edit** to bring the entire group to the front. RingPocket remembers each group's monitor and position so it can restore your layout if Windows renumbers the displays.

## Updating RingPocket

Download the **Setup EXE** from the [latest release](https://github.com/MaximusStalsky/RingPocket/releases/latest) and run it using the same Windows account as before. The installer updates your existing installation in place. Your groups stay in their positions on each monitor, and every group keeps its shortcuts in the order you set.

## Where your shortcuts go

RingPocket keeps groups, positions and shortcut copies in `%LOCALAPPDATA%\Orbit`, the same directory used by earlier versions. Back up this directory to preserve the layout. Launch arguments and working directories stay in the copied shortcut. With **move** enabled, RingPocket removes an original from your personal desktop after saving the group and verifying the copy. Public Desktop shortcuts are copied. When returning a shortcut, filename collisions get a numbered suffix. Windows' automatic icon arrangement can override placement.

RingPocket runs at Explorer's normal privilege level. The installer registers a desktop context-menu command for the current user. Uninstalling removes the integration and leaves the saved groups available for a later installation.

## Build and inspect

On **Windows 11 x64**, run the following in Windows PowerShell from the repository root:

```powershell
.\build.ps1
```

The build uses the Windows .NET Framework 4.x C# compiler, WinForms and Windows Shell APIs. It produces `build\RingPocket.exe` and runs the built-in self-test. No NuGet restore is required. Application source is in [src](https://github.com/MaximusStalsky/RingPocket/tree/main/src), test programs in [tests](https://github.com/MaximusStalsky/RingPocket/tree/main/tests), and installer source in [packaging](https://github.com/MaximusStalsky/RingPocket/tree/main/packaging). For Windows tests and packaging instructions see [Building a release](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md).

Each release includes SHA-256 checksums. Compare a downloaded file with the matching entry in `SHA256SUMS.txt` using `Get-FileHash <path> -Algorithm SHA256`.

## Project and contributions

**Concept and original project by [MaximusStalsky](https://github.com/MaximusStalsky)**, maintainer of this repository. Open an issue with reproduction steps or submit a pull request against `main`. For changes to shortcut handling, describe what happens to the original file and how you tested it.

RingPocket is licensed under the **GNU General Public License, version 3 only** (SPDX `GPL-3.0-only`). Copyright © 2026 MaximusStalsky. See [LICENSE](LICENSE).
