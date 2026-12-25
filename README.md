# NTCast

A keyboard launcher for Windows: apps, sums, clipboard history and text snippets behind one shortcut.
It is a native WinUI 3 app (Windows App SDK 2.7, .NET 10) based on the search, calculator and snippet
logic of [Tinycast](https://github.com/abue-ammar/tinycast) for macOS.

## Install

Download the zip from [Releases](https://github.com/TGS963/NTCast/releases), unzip it anywhere and run `NTCast.exe`.
It needs 64-bit Windows 10 version 2004 or later. The app is not code-signed, so Windows may warn you the first time.

## Use

Press **Alt+Space**. If another program owns it, NTCast tries Ctrl+Alt+Space, then Ctrl+Shift+Space; hover over
the tray icon to see which it got. Change it in **NTCast Settings**.

| | |
|---|---|
| Open an app | Type part of its name or its initials (`vsc`). Names in other scripts are found by how they sound: `weixin` finds 微信. Ctrl+Enter runs as administrator, Ctrl+H hides the app. |
| Switch window | Type part of its title, or run **Switch Window**. |
| Do a sum | `450 + 20%`, `10km to mi`, `255 to hex`, `85 + 20% split 3`. Enter copies the result, Ctrl+Enter pastes it. |
| Dates and times | `days until 25 dec`, `today + 3 weeks`, `time in new york`, `5pm london in tokyo`. |
| Clipboard history | Enter pastes, Ctrl+Enter copies, Ctrl+P pins, Ctrl+Del deletes. |
| Snippets | Enter inserts, Ctrl+N creates, Ctrl+E edits. Typing a snippet's keyword in any program expands it. |
| System commands | Lock, sleep, sign out, restart, shut down, empty the recycle bin, and pages of Windows Settings. The ones that cannot be undone ask first. |
| Aliases | Ctrl+K gives an app, command or snippet a short name of your own. |

Snippets understand `{date format=yyyy-MM-dd offset=+1d}`, `{time}`, `{day}`, `{clipboard offset=1}`, `{selection | uppercase}`,
`{cursor}`, `{uuid}`, `{snippet:Name}` and `{argument name="Client" options="A, B" default="A"}`.
`{selection}` is empty when a snippet is expanded by its keyword, because typing replaces what was selected.

## Limits

- Keywords do not expand in password boxes, while an input method is composing Chinese, Japanese or Korean, or when you
  carry on typing or click before the text arrives. When NTCast cannot tell whether a box holds a password, it does nothing.
- Inserting a snippet borrows the clipboard for under a second, then puts back what was there.
- The calculator has no currencies, because rates would need the network.

## Privacy

- NTCast makes no network requests of its own. "Search the web" opens your browser.
- Clipboard history is encrypted for your Windows account. It keeps 500 items for 30 days unless you change that in NTCast Settings,
  up to 500 MB of images, and pinned items until you unpin them.
  Copies marked private, as password managers do, are never recorded. A program that does not mark its copies cannot be recognised.
- Snippets, aliases, hidden apps and settings are plain JSON files in `%LOCALAPPDATA%\NTCast`.
- NTCast watches typing only while a snippet has a keyword. Recent letters stay in memory and are cleared by clicks, shortcuts,
  pauses and changes of window. Nothing typed is stored.

## Build

Needs the .NET 10 SDK. In a deeply nested folder, add `--artifacts-path` with a short path.

```powershell
dotnet test tests/NTCast.Core.Tests
dotnet publish src/NTCast -c Release
```

## Licence

AGPL-3.0, as Tinycast is: see [LICENSE](LICENSE). Parts of `src/NTCast.Core` and its tests are translated from Tinycast,
Copyright (C) 2026 Abue Ammar. NTCast is a separate project, not affiliated with Tinycast.
