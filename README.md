# TopmostManager · 置顶窗口管理

> **See every "always-on-top" window in one list — and cancel it with one click.**
> Including the ones you could never cover before. Pure WinForms, no install, nothing left behind.

![C#](https://img.shields.io/badge/C%23-.NET%202.0%2B-blue?logo=csharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Win%207%20%2F%2010%20%2F%2011-2563eb?logo=windows&logoColor=windowsbg)
![Size](https://img.shields.io/badge/EXE-~270%20KB-success)
![License](https://img.shields.io/badge/License-MIT-green)
![Install](https://img.shields.io/badge/Install-None%20needed-brightgreen)

[中文说明见下](#中文说明) · **English**

---

## What problem does this solve

Many apps mark themselves **TOPMOST** (`WS_EX_TOPMOST`) — chat tools, floating assistants,
desktop lyrics, screen-recording toolbars, certain game overlays. Once a window is topmost,
Windows' Z-order rule puts it above **every** normal window, forever:

> **All `WS_EX_TOPMOST` windows always sit above all normal windows** — no matter which window
> was clicked, dragged, or just got focus.

So you can't cover a topmost window with anything else. Dragging doesn't help, minimizing it
defeats the purpose, and the built-in Task Manager can only kill the whole process.

This tool gives you the missing switch: **a live list of every topmost window on screen**,
each with a **取消置顶 (Cancel topmost)** button. Click it, and that window drops back into
the normal Z-order — coverable like everything else.

---

## Features

- 🔍 **Live scan** — enumerates all topmost windows the moment you open it; rescan anytime
- 🏷️ **App vs System classification** — system surfaces (taskbar, desktop, IME status bar…) are
  auto-detected and **protected from batch operations**; everything else is an app window
- 🏷️ **Friendly names** — 70+ popular apps are shown with their Chinese display names
  (chat, media, browsers, IDEs, system tools); unmatched processes fall back to
  title-based guessing, then to the raw process name
- 🖼️ **Real icons** — each card shows the actual icon extracted from the window's executable
- 📝 **Search** — filter live by window title, process name, or window class
- ✅ **Verified results** — after toggling, the tool **reads `WS_EX_TOPMOST` back** instead of
  trusting the API return value; it reports success only when the style really changed
- 🪶 **Portable & clean** — one ~270 KB exe, no installation, no registry writes, no background
  process; close it and it's gone

---

## Usage

### Get the exe

- **Download from [Releases](../../releases)** — grab `TopmostManager-v1.0.0.exe`
  (the compiled 置顶窗口管理.exe) and double-click it, or
- **Build it yourself** — see [Build from source](#build-from-source) below (uses the compiler
  that ships with Windows; Visual Studio is not needed)

### The window

```
┌──────────┬────────────────────────────────────────────┐
│ 置顶窗口  │  共 3 个置顶窗口 · 应用 1 · 系统 2           │
│          │  [搜索框]          [重新扫描] [全部取消置顶] │
│ ● 全部 3 ├────────────────────────────────────────────┤
│ ● 应用 1 │  ● 应用 1                                   │
│ ● 系统 2 │  ┌──────────────────────────────────────┐  │
│          │  │▎[icon] App name · title   TOPMOST [取消]│ │
│          │  └──────────────────────────────────────┘  │
└──────────┴────────────────────────────────────────────┘
```

Left rail: category filters (全部 All / 应用 Apps / 系统 System) with live counts.
Main area: one card per topmost window — color strip (orange = app, purple = system),
real program icon, friendly name + window title, process name + full path, and a
`TOPMOST` pill with a cancel button.

### Operations

| Action | What it does |
|---|---|
| **Single 取消** | Un-topmosts that one window only |
| **全部取消置顶** | Batch-cancels every **app** window in the current filter — system windows are skipped automatically |
| **重新扫描** | Re-enumerates the current topmost windows |
| **Search box** | Live filter by title / process name / window class |

> The UI is in Chinese. Control reference: 全部=All, 应用=Apps, 系统=System,
> 取消置顶=Cancel topmost, 重新扫描=Rescan, 搜索=Search.

### What a card tells you

- **Color strip**: orange = app window, purple = system window
- **Icon**: extracted from the window's exe
- **Main line**: friendly name + window title (e.g. `记事本 · 无标题 - 记事本`)
- **Sub line**: process name + full exe path
- **Pill**: `TOPMOST` marker and the cancel button

---

## How classification works

Two categories, judged by **most-reliable signal first**:

### Judged "System"

1. **Window class** on the system whitelist (`Shell_TrayWnd`, `Progman`,
   `XamlExplorerHostIslandWindow`, IME status bars…)
2. **Process name** on the system whitelist (`explorer`, `dwm`, `searchhost`, `textinputhost`…)
3. **Exe path** inside the Windows directory

System windows get proper Chinese labels: 任务栏 (taskbar), 桌面 (desktop), 开始菜单
(Start menu), 输入法状态条 (IME status bar), 任务视图 (Task View), and more.

### Judged "App"

Everything else.

### Why system windows are protected

Un-topmosting the **taskbar** means any maximized window covers it — no Start menu, no clock.
Un-topmosting the **IME status bar** sends it behind other windows. So the batch button
**only processes app windows**; system windows are skipped automatically. The per-card button
still works on them, but that's your call.

---

## Good to know (honest limitations)

1. **Not persistent.** Many apps re-assert topmost on their own the next time they start (or
   periodically, some lock-screen tools re-apply it every second or so). If the window comes
   back topmost, open the tool and cancel it again — that's Windows behavior, not a bug.
2. **Some windows can't be changed.** A window running with higher privileges than this tool
   can't have its styles modified. The tool **tells you that in a dialog instead of pretending
   to succeed**.
3. **Results are verified, not assumed.** Success messages are backed by reading the actual
   `WS_EX_TOPMOST` style back from the window.
4. **Nothing is written anywhere.** No registry, no config files, no background process.

---

## Build from source

Double-click **`一键编译.bat`** — it finds the C# compiler that ships with Windows
(.NET Framework 3.5 or 4.x), checks the sources, and produces the exe. No Visual Studio.

Manual equivalent:

```bat
C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe /nologo /target:winexe /platform:x86 ^
  /out:"置顶窗口管理.exe" /win32icon:app.ico ^
  src\*.cs /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll
```

- Target: **32-bit PE32**, .NET 2.0+ — Win7 SP1 (ships with 3.5.1) and Win10/11 (ship with 4.x)
  can all run it, nothing to install
- If `NoTopmost.cs` (a plain CLI variant) is dropped next to the sources, the script also
  builds `NoTopmost.exe` automatically

### Source layout

```
TopmostManager/
├── 一键编译.bat          One-click build (finds csc.exe, compiles GUI [+ optional CLI])
├── app.ico              Program icon (see icon notice below)
├── src/
│   ├── Program.cs       Entry point
│   ├── Native.cs        Win32 declarations (EnumWindows, icons, style changes)
│   ├── Scanner.cs       Scan + classification + friendly-name table
│   └── MainForm.cs      UI and interaction
└── README.md            This document
```

---

## Icon notice

The program icon `app.ico` is the author's **own original character (OC) artwork**.
You are welcome to use it **for personal, non-commercial purposes** — but **commercial use
is not permitted**. The MIT license below covers the **source code only** and does **not**
apply to this icon.

---

## 中文说明

一个常驻桌面的「总在最前」窗口管理器：打开就列出当前所有 TOPMOST 窗口，
左边按 全部 / 应用 / 系统 分类，顶部搜索框实时过滤，每张卡片带真实图标、
友好名、进程路径和一个「取消置顶」按钮；「全部取消置顶」只批量处理应用窗口，
任务栏、输入法状态条等系统窗口自动跳过。取消后工具会读回窗口样式确认真的生效，
失败（如对方权限更高）会明确弹窗说明原因，绝不假装成功。

**为什么需要它**：所有 `WS_EX_TOPMOST` 窗口永远压在普通窗口之上，这是 Windows 的
Z 序规则，跟谁被点击、谁刚获得焦点无关。所以聊天悬浮窗、桌面歌词、录屏工具条
这类置顶窗口，用普通窗口永远盖不住——本工具就是缺的那一个开关。

**使用**：到 [Releases](../../releases) 下载 `TopmostManager-v1.0.0.exe`（即编译好的
置顶窗口管理.exe）双击即可；或双击 `一键编译.bat` 自行编译（用 Windows 自带的
.NET 编译器，无需 Visual Studio）。

---

## License

The **source code** is released under the [MIT License](LICENSE).

The **`app.ico` icon is excluded from the MIT license**: it is the author's own original
character artwork, free for personal / non-commercial use only — **not for commercial use**.
