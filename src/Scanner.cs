// ============================================================================
// Scanner.cs  --  置顶窗口扫描与分类
//
// 分类规则:
//   系统  = 任务栏 / 桌面 / 输入法 / 缩略图 / 系统壳 —— 默认保留, 不建议动
//   应用  = 其余用户程序
//
// 常见程序额外给中文名(微信 / QQ / 酷狗 等), 通过进程名 + 窗口类 + 标题猜。
// 目标: .NET 2.0 + C# 3
// ============================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace TopmostTool
{
    internal enum Cat
    {
        System = 0,   // 系统窗口
        App    = 1    // 用户应用
    }

    internal class TopWin
    {
        public IntPtr Hwnd;
        public int    Pid;
        public string ExeName = "";       // 进程名, 如 WeChat.exe
        public string ExePath = "";       // 完整路径
        public string ClassName = "";     // 窗口类
        public string Title = "";         // 窗口标题
        public string Friendly = "";      // 常见程序中文名
        public Cat    Category = Cat.App;
        public string CategoryReason = "";// 为什么这样分类
        public bool   Visible;
        public bool   Iconic;
        public bool   IsOwner;            // 是有主窗口的附属窗口

        /// <summary>界面显示的主标题</summary>
        public string DisplayName
        {
            get
            {
                // 优先: 友好名 + 窗口标题
                if (Friendly.Length > 0)
                {
                    string t = CleanTitle(Title);
                    if (t.Length > 0 && t != Friendly)
                        return Friendly + "  ·  " + t;
                    return Friendly;
                }
                string t2 = CleanTitle(Title);
                if (t2.Length > 0) return t2;
                if (ExeName.Length > 0) return ExeName;
                return ClassName;
            }
        }

        /// <summary>副标题: 进程名(优先) + 路径, 便于识别来源。</summary>
        public string SubLine
        {
            get
            {
                if (ExeName.Length > 0 && ExePath.Length > 0)
                    return ExeName + ".exe  ·  " + ExePath;
                if (ExeName.Length > 0) return ExeName + ".exe";
                if (ExePath.Length > 0) return ExePath;
                return ClassName;
            }
        }

        /// <summary>去掉标题里的冗余(有些系统窗口标题是类名或空)。</summary>
        private static string CleanTitle(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            string s = t.Trim();
            if (s == "Default IME" || s == "MSCTFIME UI") return "";
            return s;
        }

        /// <summary>用于判断是否同一应用的键(避免同一程序多个窗口重复显示友好名)</summary>
        public string Key
        {
            get { return Hwnd.ToInt64().ToString(); }
        }
    }

    internal static class Scanner
    {
        // ---- 系统窗口类名(白名单): 这些是系统组件, 分类到"系统" ----
        private static readonly string[] SystemClasses = new string[]
        {
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "Progman",
            "WorkerW",
            "ThumbnailDeviceHelperWnd",
            "TaskListThumbnailWnd",
            "XamlExplorerHostIslandWindow",
            "DV2ControlHost",
            "MsgrIMEWindowClass",
            "SoPY_Status",
            "Windows.UI.Core.CoreWindow",
            "ApplicationManager_DesktopShellWindow",
            "ForegroundStaging",
            "MultitaskingViewFrame",
            "Windows.Internal.Shell.TabProxyWindow",
            "NotifyIconOverflowWindow",
            "Base_Pin_NotificationBar",
            "IME",
            "MSCTFIME UI",
            "CiceroUIWndFrame",
            "Default IME"
        };

        // ---- 系统进程名(白名单) ----
        private static readonly string[] SystemProcs = new string[]
        {
            "explorer", "dwm", "winlogon", "csrss", "wininit", "services",
            "lsass", "smss", "sihost", "ctfmon", "fontdrvhost",
            "searchui", "searchapp", "searchhost", "startmenuexperiencehost",
            "shellexperiencehost", "textinputhost", "runtimebroker",
            "applicationframehost", "systemsettings", "lockapp"
        };

        // ---- 常见程序: 进程名(小写, 不含.exe) -> 中文名 ----
        private static readonly string[,] KnownApps = new string[,]
        {
            { "wechat",      "微信" },
            { "weixin",      "微信" },
            { "qq",          "QQ" },
            { "tim",         "TIM" },
            { "dingtalk",    "钉钉" },
            { "wxwork",      "企业微信" },
            { "telegram",    "Telegram" },
            { "discord",     "Discord" },
            { "feishu",      "飞书" },
            { "lark",        "飞书" },
            { "cloudmusic",  "网易云音乐" },
            { "qqmusic",     "QQ音乐" },
            { "kugou",       "酷狗音乐" },
            { "kuwo",        "酷我音乐" },
            { "spotify",     "Spotify" },
            { "potplayer",   "PotPlayer" },
            { "vlc",         "VLC" },
            { "mpc-hc",      "MPC-HC" },
            { "bilibili",    "哔哩哔哩" },
            { "iqiyi",       "爱奇艺" },
            { "youku",       "优酷" },
            { "tencentvideo","腾讯视频" },
            { "chrome",      "Chrome" },
            { "msedge",      "Edge" },
            { "firefox",     "Firefox" },
            { "360se",       "360浏览器" },
            { "360chrome",   "360极速浏览器" },
            { "qqbrowser",   "QQ浏览器" },
            { "sogouexplorer","搜狗浏览器" },
            { "iexplore",    "Internet Explorer" },
            { "code",        "VS Code" },
            { "devenv",      "Visual Studio" },
            { "pycharm64",   "PyCharm" },
            { "idea64",      "IntelliJ IDEA" },
            { "notepad",     "记事本" },
            { "notepad++",   "Notepad++" },
            { "sublime_text","Sublime Text" },
            { "winword",     "Word" },
            { "excel",       "Excel" },
            { "powerpnt",    "PowerPoint" },
            { "wps",         "WPS" },
            { "et",          "WPS表格" },
            { "wpp",         "WPS演示" },
            { "acrobat",     "Acrobat" },
            { "acrord32",    "Acrobat Reader" },
            { "photoshop",   "Photoshop" },
            { "illustrator", "Illustrator" },
            { "obs64",       "OBS Studio" },
            { "obs32",       "OBS Studio" },
            { "taskmgr",     "任务管理器" },
            { "cmd",         "命令提示符" },
            { "powershell",  "PowerShell" },
            { "windowsterminal", "Windows Terminal" },
            { "wt",          "Windows Terminal" },
            { "regedit",     "注册表编辑器" },
            { "mspaint",     "画图" },
            { "calc",        "计算器" },
            { "snippingtool", "截图工具" },
            { "idman",       "IDM 下载器" },
            { "thunder",     "迅雷" },
            { "baidunetdisk","百度网盘" },
            { "aliyundrive", "阿里云盘" },
            { "quark",       "夸克网盘" },
            { "steam",       "Steam" },
            { "epicgameslauncher", "Epic Games" },
            { "wemeet",      "腾讯会议" },
            { "zoom",        "Zoom" },
            { "todesk",      "ToDesk" },
            { "sunloginclient","向日葵" },
            { "anydesk",     "AnyDesk" },
            { "lockguard",   "LockGuard 锁屏" }
        };

        /// <summary>扫描所有可见的置顶窗口。</summary>
        public static List<TopWin> Scan()
        {
            List<TopWin> list = new List<TopWin>();

            Native.EnumWindowsProc cb = delegate(IntPtr hWnd, IntPtr lParam)
            {
                try
                {
                    if (!Native.IsWindowVisible(hWnd)) return true;

                    int ex = Native.GetWindowLong(hWnd, Native.GWL_EXSTYLE);
                    if ((ex & Native.WS_EX_TOPMOST) == 0) return true;

                    uint pid = 0;
                    Native.GetWindowThreadProcessId(hWnd, out pid);

                    TopWin w = new TopWin();
                    w.Hwnd      = hWnd;
                    w.Pid       = (int)pid;
                    w.Visible   = true;
                    w.Iconic    = Native.IsIconic(hWnd);
                    w.IsOwner   = Native.GetWindow(hWnd, Native.GW_OWNER) != IntPtr.Zero;

                    StringBuilder t = new StringBuilder(512);
                    Native.GetWindowText(hWnd, t, 512);
                    w.Title = t.ToString();

                    StringBuilder c = new StringBuilder(256);
                    Native.GetClassName(hWnd, c, 256);
                    w.ClassName = c.ToString();

                    // 进程名与路径
                    try
                    {
                        System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(w.Pid);
                        w.ExeName = p.ProcessName;
                        w.ExePath = Native.GetProcessPath(w.Pid);
                    }
                    catch
                    {
                        w.ExeName = "";
                        w.ExePath = "";
                    }

                    Classify(w);
                    list.Add(w);
                }
                catch { }
                return true;
            };

            try { Native.EnumWindows(cb, IntPtr.Zero); }
            catch { }

            // 置顶层级高的排前面(EnumWindows 已经是 Z 序)
            return list;
        }

        /// <summary>判断分类 + 补友好名。</summary>
        private static void Classify(TopWin w)
        {
            string cls  = (w.ClassName ?? "").ToLowerInvariant();
            string proc = (w.ExeName ?? "").ToLowerInvariant();
            string path = (w.ExePath ?? "").ToLowerInvariant();

            // ---- 1) 系统窗口类名 ----
            for (int i = 0; i < SystemClasses.Length; i++)
            {
                if (cls == SystemClasses[i].ToLowerInvariant())
                {
                    w.Category = Cat.System;
                    w.CategoryReason = "系统窗口类 " + w.ClassName;
                    w.Friendly = FriendlyForSystemClass(w.ClassName);
                    return;
                }
            }
            if (cls.StartsWith("ime") || cls.Contains("ime"))
            {
                w.Category = Cat.System;
                w.CategoryReason = "输入法窗口";
                w.Friendly = "输入法";
                return;
            }

            // ---- 2) 系统进程名 ----
            for (int i = 0; i < SystemProcs.Length; i++)
            {
                if (proc == SystemProcs[i])
                {
                    w.Category = Cat.System;
                    w.CategoryReason = "系统进程 " + w.ExeName;
                    w.Friendly = FriendlyForSystemProc(proc);
                    return;
                }
            }

            // ---- 3) Windows 目录下的进程 -> 系统 ----
            string winDir = (Environment.GetEnvironmentVariable("windir") ?? @"C:\Windows").ToLowerInvariant();
            if (path.Length > 0 && path.StartsWith(winDir))
            {
                w.Category = Cat.System;
                w.CategoryReason = "位于 Windows 目录";
                if (w.Friendly.Length == 0) w.Friendly = "";
                return;
            }

            // ---- 4) 其余都是应用 ----
            w.Category = Cat.App;
            w.CategoryReason = "用户应用";

            // 补常见程序中文名
            for (int i = 0; i < KnownApps.GetLength(0); i++)
            {
                if (proc == KnownApps[i, 0])
                {
                    w.Friendly = KnownApps[i, 1];
                    break;
                }
            }
            // 进程名没命中就从标题里猜
            if (w.Friendly.Length == 0)
                w.Friendly = GuessFromTitle(w.Title);
        }

        private static string FriendlyForSystemClass(string cls)
        {
            switch (cls)
            {
                case "Shell_TrayWnd":              return "任务栏";
                case "Shell_SecondaryTrayWnd":     return "副屏任务栏";
                case "Progman":                    return "桌面";
                case "WorkerW":                    return "桌面壁纸";
                case "ThumbnailDeviceHelperWnd":   return "任务栏缩略图";
                case "TaskListThumbnailWnd":       return "任务栏预览";
                case "XamlExplorerHostIslandWindow": return "开始菜单/搜索";
                case "DV2ControlHost":             return "开始菜单";
                case "NotifyIconOverflowWindow":   return "托盘溢出区";
                case "MultitaskingViewFrame":      return "任务视图";
                case "SoPY_Status":                return "搜狗输入法状态条";
                case "Windows.UI.Core.CoreWindow": return "系统界面";
                default:                           return "";
            }
        }

        private static string FriendlyForSystemProc(string proc)
        {
            switch (proc)
            {
                case "explorer":   return "资源管理器";
                case "dwm":        return "桌面窗口管理器";
                case "searchhost": return "Windows 搜索";
                case "searchui":   return "Windows 搜索";
                case "textinputhost": return "输入法宿主";
                case "startmenuexperiencehost": return "开始菜单";
                case "shellexperiencehost": return "系统外壳";
                case "runtimebroker": return "运行时代理";
                default:           return "";
            }
        }

        /// <summary>从窗口标题猜常见应用(标题里通常含程序名)。</summary>
        private static string GuessFromTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return "";
            string t = title.ToLowerInvariant();
            if (t.Contains("微信")) return "微信";
            if (t.Contains("企业微信")) return "企业微信";
            if (t.Contains("qq")) return "QQ";
            if (t.Contains("钉钉")) return "钉钉";
            if (t.Contains("哔哩哔哩") || t.Contains("bilibili")) return "哔哩哔哩";
            if (t.Contains("网易云音乐")) return "网易云音乐";
            if (t.Contains("酷狗")) return "酷狗音乐";
            if (t.Contains("腾讯会议")) return "腾讯会议";
            if (t.Contains("visual studio code")) return "VS Code";
            if (t.Contains("notepad++")) return "Notepad++";
            return "";
        }
    }
}
