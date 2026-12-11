using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;
using AsyncStatus = Windows.Foundation.AsyncStatus;
using Ellipse = System.Windows.Shapes.Ellipse;
using Drawing = System.Drawing;

[assembly: System.Reflection.AssemblyTitle("lsle岛")]
[assembly: System.Reflection.AssemblyProduct("lsle岛")]
[assembly: System.Reflection.AssemblyDescription("lsle岛：悬停查看运行中的应用，点击切换。")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace lsle
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Log.Write("main start args=" + string.Join(" ", args) +
                      " temp=" + Path.GetTempPath());

            bool startExpanded = false;
            bool menuTest = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "--expanded", StringComparison.OrdinalIgnoreCase)) startExpanded = true;
                if (string.Equals(a, "--menu-test", StringComparison.OrdinalIgnoreCase)) menuTest = true;
            }

            bool created;
            Mutex mutex = new Mutex(true, "Local\\lsle.SingleInstance", out created);
            if (!created)
            {
                Log.Write("another instance already running");
                return;
            }

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log.Write("UNHANDLED " + e.ExceptionObject);
            };

            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
                {
                    Log.Write("DISPATCHER " + e.Exception);
                    e.Handled = true;
                };
                IslandWindow window = new IslandWindow(startExpanded, menuTest);
                window.Closed += delegate { Log.Write("window closed"); app.Shutdown(); };
                app.Startup += delegate { window.Start(); };
                app.Exit += delegate { Log.Write("app exit"); };
                app.Run();
                Log.Write("app.Run returned");
            }
            catch (Exception ex)
            {
                Log.Write("FATAL " + ex);
            }
            finally
            {
                GC.KeepAlive(mutex);
            }
        }
    }

    internal static class Log
    {
        private static readonly string FilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lsle.log");
        private static bool _checked;

        public static void Write(string message)
        {
            try
            {
                if (!_checked)
                {
                    _checked = true;
                    if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 512 * 1024)
                        File.Delete(FilePath);
                }
                File.AppendAllText(FilePath,
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + Environment.NewLine);
            }
            catch { }
        }
    }

    internal static class NativeMethods
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        [DllImport("user32.dll")]
        public static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        public static extern bool RegisterShellHookWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool DeregisterShellHookWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool FlashWindowEx(ref FLASHWINFO pfwi);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
        public static extern IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam,
            IntPtr lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowName);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int read);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr thumb);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref DWM_THUMBNAIL_PROPERTIES props);

        [DllImport("dwmapi.dll")]
        public static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out SIZE size);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool LockSetForegroundWindow(uint uLockCode);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern void SHCreateItemFromParsingName(
            string pszPath, IntPtr pbc, ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out object ppv);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FLASHWINFO
        {
            public uint cbSize;
            public IntPtr hwnd;
            public uint dwFlags;
            public uint uCount;
            public uint dwTimeout;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT
        {
            public int length;
            public int flags;
            public int showCmd;
            public POINT ptMinPosition;
            public POINT ptMaxPosition;
            public RECT rcNormalPosition;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int x, int y) { cx = x; cy = y; }
        }

        [Flags]
        public enum SIIGBF : uint
        {
            RESIZETOFIT = 0x00,
            BIGGERSIZEOK = 0x01,
            MEMORYONLY = 0x02,
            ICONONLY = 0x04,
            THUMBNAILONLY = 0x08,
            INCACHEONLY = 0x10,
            CROPTOSQUARE = 0x20,
            WIDETHUMBNAILS = 0x40,
            ICONBACKGROUND = 0x80,
            SCALEUP = 0x100
        }

        [ComImport]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
        }

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;

        public const long WS_EX_TOOLWINDOW = 0x00000080L;
        public const long WS_EX_APPWINDOW = 0x00040000L;
        public const long WS_EX_NOACTIVATE = 0x08000000L;

        public const uint GW_OWNER = 4;

        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;
        public const int SW_SHOW = 5;
        public const uint WM_SYSCOMMAND = 0x0112;
        public const int SC_RESTORE = 0xF120;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_LBUTTONDBLCLK = 0x0203;
        public const uint TB_BUTTONCOUNT = 0x0418;
        public const uint TB_GETBUTTON = 0x0417;
        public const uint PROCESS_VM_OPERATION = 0x0008;
        public const uint PROCESS_VM_READ = 0x0010;
        public const uint PROCESS_VM_WRITE = 0x0020;
        public const uint PROCESS_QUERY_INFORMATION = 0x0400;
        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_RELEASE = 0x8000;
        public const uint PAGE_READWRITE = 0x04;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "ShellExecuteW")]
        public static extern IntPtr ShellExecute(IntPtr hwnd, string operation, string file,
            string parameters, string directory, int show);

        public const int DWMWA_CLOAK = 13;
        public const uint DWMWA_CLOAKED = 14;
        public const long WS_EX_LAYERED = 0x00080000L;
        public const uint LWA_ALPHA = 0x2;
        public const uint LSFW_LOCK = 1;
        public const uint LSFW_UNLOCK = 2;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public const int DWM_TNP_RECTDESTINATION = 0x00000001;
        public const int DWM_TNP_VISIBLE = 0x00000008;
        public const int DWM_TNP_OPACITY = 0x00000004;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;

        [StructLayout(LayoutKind.Sequential)]
        public struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            public byte pad1;
            public byte pad2;
            public byte pad3;
            public int fVisible;
            public int fSourceClientAreaOnly;
        }

        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint FLASHW_STOP = 0;
        public const int HSHELL_FLASH = 0x8006;

        public const uint WM_GETICON = 0x007F;
        public const int ICON_SMALL = 0;
        public const int ICON_BIG = 1;
        public const int ICON_SMALL2 = 2;
        public const int GCLP_HICON = -14;
        public const int GCLP_HICONSM = -34;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
    }

    internal sealed class WindowRef
    {
        public IntPtr Hwnd;
        public string Title;
    }

    internal sealed class AppItem
    {
        public string Key;
        public string ExePath;
        public string Name;
        public int Order;
        public IntPtr IconHwnd;
        public List<WindowRef> Windows = new List<WindowRef>();
    }

    internal sealed class OrderState
    {
        private readonly Dictionary<string, int> _orders =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _next;

        public int Get(string key)
        {
            int value;
            if (!_orders.TryGetValue(key, out value))
            {
                value = _next++;
                _orders[key] = value;
            }
            return value;
        }
    }

    internal sealed class ProcessInfo
    {
        public string ExePath;
        public string DisplayName;
        public bool Skip;
    }

    internal static class WindowScanner
    {
        private static readonly HashSet<string> SkipProcesses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ApplicationFrameHost", "TextInputHost", "StartMenuExperienceHost",
                "SearchHost", "ShellExperienceHost", "LockApp", "SystemSettings",
                "RuntimeBroker", "dwm", "csrss", "winlogon", "smss", "wininit",
                "fontdrvhost", "LogonUI", "SecurityHealthSystray"
            };

        private static readonly HashSet<string> SkipClasses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
                "Windows.UI.Core.CoreWindow", "ApplicationFrameWindow",
                "MultitaskingViewFrame", "ForegroundStaging", "XamlExplorerHostIslandWindow",
                "Windows.Internal.Shell.TabProxyWindow", "EdgeUiInputTopWndClass",
                "TaskListThumbnailWnd", "MSCTFIME UI", "IME", "Default IME",
                "GDI+ Window (explorer.exe)", "SysShadow"
            };

        private static readonly HashSet<string> SkipTitles =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Program Manager", "Windows 输入体验", "Windows Input Experience",
                "Microsoft Text Input Application", "Default IME", "MSCTFIME UI",
                "Task View", "任务视图", "Start", "开始", "Search", "搜索",
                "Action Center", "操作中心", "Notification Center", "通知中心",
                "Widgets", "小组件", "Copilot", "快速设置", "Quick Settings",
                "Lock screen", "锁定屏幕", "DesktopWindowXamlSource"
            };

        public static List<AppItem> Scan(int ownPid, OrderState order)
        {
            Dictionary<string, AppItem> found =
                new Dictionary<string, AppItem>(StringComparer.OrdinalIgnoreCase);
            Dictionary<uint, ProcessInfo> procCache = new Dictionary<uint, ProcessInfo>();

            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lparam)
            {
                try { Collect(hwnd, ownPid, order, found, procCache); }
                catch (Exception ex) { Log.Write("scan window: " + ex.Message); }
                return true;
            }, IntPtr.Zero);

            try { CollectBackground(ownPid, order, found); }
            catch (Exception ex) { Log.Write("scan background: " + ex.Message); }

            List<AppItem> list = new List<AppItem>(found.Values);
            list.Sort(delegate(AppItem a, AppItem b) { return a.Order.CompareTo(b.Order); });
            return list;
        }

        private static readonly HashSet<uint> _procFailureLogged = new HashSet<uint>();

        private static readonly string[] KnownSuffixes = new string[]
        {
            "Google Chrome", "Microsoft Edge", "WPS Office",
            "Visual Studio Code", "IntelliJ IDEA", "WebStorm", "DataGrip", "Cursor",
            "WeMail", "企业微信", "微信"
        };

        private static readonly Dictionary<string, string> FirstWordMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "datagrip", "DataGrip" },
                { "intellij", "IntelliJ IDEA" },
                { "webstorm", "WebStorm" },
                { "clion", "CLion" },
                { "pycharm", "PyCharm" },
                { "tykf-ssvue", "tykf-ssvue" }
            };

        private static void Collect(IntPtr hwnd, int ownPid, OrderState order,
            Dictionary<string, AppItem> found, Dictionary<uint, ProcessInfo> procCache)
        {
            if (!NativeMethods.IsWindowVisible(hwnd)) return;

            int len = NativeMethods.GetWindowTextLength(hwnd);
            if (len <= 0) return;
            StringBuilder sb = new StringBuilder(len + 1);
            NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
            string title = (sb.ToString() ?? "").Trim();
            if (title.Length == 0) return;
            title = title.Replace("\u200B", "").Replace("\u200C", "").Replace("\u200D", "");
            if (SkipTitles.Contains(title)) return;

            StringBuilder cls = new StringBuilder(256);
            NativeMethods.GetClassName(hwnd, cls, cls.Capacity);
            string className = cls.ToString();
            if (SkipClasses.Contains(className)) return;

            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0 &&
                (exStyle & NativeMethods.WS_EX_APPWINDOW) == 0) return;
            if ((exStyle & NativeMethods.WS_EX_NOACTIVATE) != 0) return;

            IntPtr owner = NativeMethods.GetWindow(hwnd, NativeMethods.GW_OWNER);
            if (owner != IntPtr.Zero && (exStyle & NativeMethods.WS_EX_APPWINDOW) == 0) return;

            int cloaked;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, (int)NativeMethods.DWMWA_CLOAKED,
                    out cloaked, sizeof(int)) == 0 && cloaked != 0) return;

            NativeMethods.RECT rect;
            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return;
            if (rect.Right - rect.Left <= 1 || rect.Bottom - rect.Top <= 1) return;

            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0 || pid == (uint)ownPid) return;

            ProcessInfo info;
            if (!procCache.TryGetValue(pid, out info))
            {
                info = ReadProcess(pid, ownPid);
                procCache[pid] = info;
            }
            if (info.Skip) return;

            string key;
            string name;
            if (!string.IsNullOrEmpty(info.ExePath))
            {
                key = "exe:" + info.ExePath.ToLowerInvariant();
                name = !string.IsNullOrEmpty(info.DisplayName)
                    ? info.DisplayName
                    : DeriveName(title, className);
            }
            else
            {
                name = DeriveName(title, className);
                key = "name:" + name.ToLowerInvariant();
                if (string.IsNullOrEmpty(name) || name == "应用")
                {
                    key = "pid:" + pid;
                }
            }

            AppItem app;
            if (!found.TryGetValue(key, out app))
            {
                app = new AppItem();
                app.Key = key;
                app.ExePath = info.ExePath;
                app.Name = name;
                app.Order = order.Get(key);
                app.IconHwnd = hwnd;
                found[key] = app;
            }

            WindowRef w = new WindowRef();
            w.Hwnd = hwnd;
            w.Title = title;
            app.Windows.Add(w);
        }

        private sealed class BgPick
        {
            public string Key;
            public string ExePath;
            public string Name;
            public string Title;
            public IntPtr Hwnd;
            public int Area;
        }

        private sealed class MessengerProc
        {
            public string ExePath;
            public string Name;
            public IntPtr Hwnd;
        }

        private static readonly Dictionary<string, string> MessengerProcesses =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Weixin", "微信" },
                { "WeChat", "微信" },
                { "WXWork", "企业微信" },
                { "QQ", "QQ" },
                { "QQEX", "QQ" },
                { "TIM", "TIM" },
                { "DingTalk", "钉钉" },
                { "Feishu", "飞书" },
                { "Lark", "飞书" },
                { "Telegram", "Telegram" },
                { "Discord", "Discord" },
                { "Slack", "Slack" },
                { "WhatsApp", "WhatsApp" },
                { "Skype", "Skype" },
                { "Teams", "Teams" },
                { "ms-teams", "Teams" },
                { "Line", "Line" }
            };

        public static bool IsMessengerName(string procName)
        {
            return !string.IsNullOrEmpty(procName) && MessengerProcesses.ContainsKey(procName);
        }

        public static string MessengerLabel(string procName)
        {
            string display;
            if (string.IsNullOrEmpty(procName)) return null;
            if (!MessengerProcesses.TryGetValue(procName, out display)) return null;
            return display;
        }

        private static Dictionary<uint, MessengerProc> FindMessengers(int ownPid)
        {
            Dictionary<uint, MessengerProc> map = new Dictionary<uint, MessengerProc>();
            Process[] list;
            try { list = Process.GetProcesses(); }
            catch { return map; }
            for (int i = 0; i < list.Length; i++)
            {
                Process process = list[i];
                try
                {
                    if (process.Id == ownPid) continue;
                    string procName = process.ProcessName;
                    string display;
                    if (string.IsNullOrEmpty(procName) ||
                        !MessengerProcesses.TryGetValue(procName, out display)) continue;
                    MessengerProc info = new MessengerProc();
                    info.Name = display;
                    try
                    {
                        ProcessModule mod = process.MainModule;
                        if (mod != null) info.ExePath = mod.FileName;
                    }
                    catch { }
                    try { info.Hwnd = process.MainWindowHandle; }
                    catch { }
                    map[(uint)process.Id] = info;
                }
                catch { }
                finally
                {
                    try { process.Dispose(); } catch { }
                }
            }
            return map;
        }

        private static void CollectBackground(int ownPid, OrderState order,
            Dictionary<string, AppItem> found)
        {
            Dictionary<uint, MessengerProc> messengers = FindMessengers(ownPid);
            if (messengers.Count == 0) return;

            Dictionary<string, BgPick> best =
                new Dictionary<string, BgPick>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<uint, MessengerProc> pair in messengers)
            {
                MessengerProc info = pair.Value;
                if (found.ContainsKey(MessengerKey(info))) continue;
                if (info.Hwnd == IntPtr.Zero) continue;
                try { ConsiderBackground(info.Hwnd, messengers, found, best); }
                catch (Exception ex) { Log.Write("scan background window: " + ex.Message); }
            }
            Dictionary<uint, MessengerProc> pending = new Dictionary<uint, MessengerProc>();
            foreach (KeyValuePair<uint, MessengerProc> pair in messengers)
            {
                string key = MessengerKey(pair.Value);
                if (found.ContainsKey(key) || best.ContainsKey(key)) continue;
                pending[pair.Key] = pair.Value;
            }
            if (pending.Count > 0)
            {
                NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lparam)
                {
                    try { ConsiderBackground(hwnd, pending, found, best); }
                    catch (Exception ex) { Log.Write("scan background window: " + ex.Message); }
                    return true;
                }, IntPtr.Zero);
            }

            foreach (KeyValuePair<string, BgPick> pair in best)
            {
                if (found.ContainsKey(pair.Key)) continue;
                BgPick pick = pair.Value;
                AppItem app = new AppItem();
                app.Key = pick.Key;
                app.ExePath = pick.ExePath;
                app.Name = pick.Name;
                app.Order = order.Get(pick.Key);
                app.IconHwnd = pick.Hwnd;
                WindowRef w = new WindowRef();
                w.Hwnd = pick.Hwnd;
                w.Title = pick.Title;
                app.Windows.Add(w);
                found[pick.Key] = app;
            }
        }

        private static void ConsiderBackground(IntPtr hwnd,
            Dictionary<uint, MessengerProc> messengers, Dictionary<string, AppItem> found,
            Dictionary<string, BgPick> best)
        {
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            MessengerProc info;
            if (!messengers.TryGetValue(pid, out info)) return;

            string key = MessengerKey(info);
            if (found.ContainsKey(key)) return;

            StringBuilder cls = new StringBuilder(256);
            NativeMethods.GetClassName(hwnd, cls, cls.Capacity);
            string className = cls.ToString();
            int len = NativeMethods.GetWindowTextLength(hwnd);
            if (len <= 0) return;
            StringBuilder sb = new StringBuilder(len + 1);
            NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
            string title = (sb.ToString() ?? "").Trim();
            if (title.Length == 0) return;
            if (IsHelperWindow(className, title)) return;

            IntPtr owner = NativeMethods.GetWindow(hwnd, NativeMethods.GW_OWNER);
            if (owner != IntPtr.Zero) return;

            int cloaked;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, (int)NativeMethods.DWMWA_CLOAKED,
                    out cloaked, sizeof(int)) == 0 && cloaked != 0) return;

            int width;
            int height;
            if (!TryNormalSize(hwnd, out width, out height)) return;
            if (width < 400 || height < 300) return;

            string name = info.Name;

            BgPick pick = new BgPick();
            pick.Key = key;
            pick.ExePath = info.ExePath;
            pick.Name = name;
            pick.Title = title;
            pick.Hwnd = hwnd;
            pick.Area = width * height;

            BgPick prev;
            if (!best.TryGetValue(key, out prev) || pick.Area > prev.Area)
                best[key] = pick;
        }

        private static string MessengerKey(MessengerProc info)
        {
            if (!string.IsNullOrEmpty(info.ExePath))
                return "exe:" + info.ExePath.ToLowerInvariant();
            return "name:" + info.Name.ToLowerInvariant();
        }

        private static bool IsHelperWindow(string className, string title)
        {
            if (SkipClasses.Contains(className) || SkipTitles.Contains(title)) return true;
            if (string.Equals(title, className, StringComparison.OrdinalIgnoreCase)) return true;
            string[] classParts = new string[]
            {
                "IME", "MSCTF", "Shadow", "Tooltip", "tooltips", "GDI+",
                "MessageWindow", "SystemMessage", "PowerMessage", "Thread Task",
                "Device Monitor", "TrayIcon", "WebViewInitial", "OpenAPI",
                "TitleBar", "SearchResult", "Dummy"
            };
            for (int i = 0; i < classParts.Length; i++)
            {
                if (className.IndexOf(classParts[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            string[] titleParts = new string[]
            {
                "Hidden", "Task Host", "Monitor", "Toolkit", "IPC", "Channel",
                "Notification", "PowerManager"
            };
            for (int i = 0; i < titleParts.Length; i++)
            {
                if (title.IndexOf(titleParts[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool TryNormalSize(IntPtr hwnd, out int width, out int height)
        {
            width = 0;
            height = 0;
            NativeMethods.WINDOWPLACEMENT place = new NativeMethods.WINDOWPLACEMENT();
            place.length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT));
            if (!NativeMethods.GetWindowPlacement(hwnd, ref place)) return false;
            width = place.rcNormalPosition.Right - place.rcNormalPosition.Left;
            height = place.rcNormalPosition.Bottom - place.rcNormalPosition.Top;
            return width > 0 && height > 0;
        }

        private static string DeriveName(string title, string className)
        {
            foreach (string suffix in KnownSuffixes)
            {
                if (title.EndsWith(" - " + suffix, StringComparison.OrdinalIgnoreCase) ||
                    title.EndsWith(" — " + suffix, StringComparison.OrdinalIgnoreCase) ||
                    title.EndsWith(" – " + suffix, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(title, suffix, StringComparison.OrdinalIgnoreCase))
                {
                    return suffix;
                }
            }

            if (title.StartsWith("Cursor", StringComparison.OrdinalIgnoreCase)) return "Cursor";

            bool hasSeparator = title.IndexOf(" - ", StringComparison.Ordinal) > 0 ||
                                title.IndexOf(" — ", StringComparison.Ordinal) > 0 ||
                                title.IndexOf(" – ", StringComparison.Ordinal) > 0;

            if (!hasSeparator && title.Length <= 24) return title;

            string[] separators = new string[] { " – ", " — ", " - " };
            foreach (string sep in separators)
            {
                int index = title.IndexOf(sep, StringComparison.Ordinal);
                if (index > 0)
                {
                    string first = title.Substring(0, index).Trim();
                    if (first.Length > 0)
                    {
                        string mapped;
                        if (FirstWordMap.TryGetValue(first, out mapped)) return mapped;
                        return first;
                    }
                }
            }

            return "应用";
        }

        private static ProcessInfo ReadProcess(uint pid, int ownPid)
        {
            ProcessInfo info = new ProcessInfo();
            if (pid == (uint)ownPid) { info.Skip = true; return info; }

            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    string name = null;
                    try { name = p.ProcessName; }
                    catch { }
                    if (!string.IsNullOrEmpty(name) && SkipProcesses.Contains(name))
                    {
                        info.Skip = true;
                        return info;
                    }

                    try
                    {
                        ProcessModule mod = p.MainModule;
                        if (mod != null)
                        {
                            info.ExePath = mod.FileName;
                            try { info.DisplayName = mod.FileVersionInfo.FileDescription; }
                            catch { }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (_procFailureLogged.Add(pid))
                        {
                            Log.Write("process metadata unavailable pid=" + pid + ": " + ex.Message);
                        }
                    }

                    string ownExe = null;
                    try { ownExe = Process.GetCurrentProcess().MainModule.FileName; }
                    catch { }
                    if (!string.IsNullOrEmpty(info.ExePath) && !string.IsNullOrEmpty(ownExe) &&
                        string.Equals(info.ExePath, ownExe, StringComparison.OrdinalIgnoreCase))
                    {
                        info.Skip = true;
                        return info;
                    }

                    if (string.IsNullOrEmpty(info.DisplayName)) info.DisplayName = name;
                    if (!string.IsNullOrEmpty(info.DisplayName))
                    {
                        info.DisplayName = info.DisplayName.Replace("\r", " ")
                            .Replace("\n", " ").Trim();
                        if (info.DisplayName.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            info.DisplayName.IndexOf("Windows", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            !string.IsNullOrEmpty(name))
                        {
                            info.DisplayName = name;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (_procFailureLogged.Add(pid))
                {
                    Log.Write("process unavailable pid=" + pid + ": " + ex.Message);
                }
            }
            return info;
        }
    }

    internal sealed class IconLoader
    {
        private readonly Dictionary<string, ImageSource> _cache =
            new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        public ImageSource Load(string exePath, string name)
        {
            string key = "exe:" + (exePath ?? "").ToLowerInvariant();
            ImageSource cached;
            if (_cache.TryGetValue(key, out cached)) return cached;

            ImageSource src = null;
            if (!string.IsNullOrEmpty(exePath))
            {
                try { src = FromShell(exePath); }
                catch (Exception ex) { Log.Write("icon shell: " + ex.Message); }
                if (src == null)
                {
                    try { src = FromAssociated(exePath); }
                    catch (Exception ex) { Log.Write("icon assoc: " + ex.Message); }
                }
            }
            if (src == null) src = LetterIcon(name);
            _cache[key] = src;
            return src;
        }

        public ImageSource LoadWindow(IntPtr hwnd, string name)
        {
            string key = "hwnd:" + hwnd.ToInt64();
            ImageSource cached;
            if (_cache.TryGetValue(key, out cached)) return cached;

            ImageSource src = null;
            if (hwnd != IntPtr.Zero)
            {
                try { src = FromWindow(hwnd); }
                catch (Exception ex) { Log.Write("icon window: " + ex.Message); }
            }
            if (src == null) src = LetterIcon(name);
            _cache[key] = src;
            return src;
        }

        private static ImageSource FromWindow(IntPtr hwnd)
        {
            IntPtr icon = IntPtr.Zero;
            IntPtr result;
            NativeMethods.SendMessageTimeout(hwnd, NativeMethods.WM_GETICON,
                new IntPtr(NativeMethods.ICON_BIG), IntPtr.Zero,
                NativeMethods.SMTO_ABORTIFHUNG, 250, out result);
            icon = result;
            if (icon == IntPtr.Zero)
            {
                NativeMethods.SendMessageTimeout(hwnd, NativeMethods.WM_GETICON,
                    new IntPtr(NativeMethods.ICON_SMALL2), IntPtr.Zero,
                    NativeMethods.SMTO_ABORTIFHUNG, 250, out result);
                icon = result;
            }
            if (icon == IntPtr.Zero)
            {
                NativeMethods.SendMessageTimeout(hwnd, NativeMethods.WM_GETICON,
                    new IntPtr(NativeMethods.ICON_SMALL), IntPtr.Zero,
                    NativeMethods.SMTO_ABORTIFHUNG, 250, out result);
                icon = result;
            }
            if (icon == IntPtr.Zero)
                icon = NativeMethods.GetClassLongPtr(hwnd, NativeMethods.GCLP_HICON);
            if (icon == IntPtr.Zero)
                icon = NativeMethods.GetClassLongPtr(hwnd, NativeMethods.GCLP_HICONSM);
            if (icon == IntPtr.Zero) return null;

            BitmapSource src = Imaging.CreateBitmapSourceFromHIcon(
                icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }

        private static ImageSource FromShell(string path)
        {
            Guid iid = typeof(NativeMethods.IShellItemImageFactory).GUID;
            object shellObj = null;
            try
            {
                NativeMethods.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out shellObj);
                NativeMethods.IShellItemImageFactory factory =
                    shellObj as NativeMethods.IShellItemImageFactory;
                if (factory == null) return null;

                IntPtr hbm;
                int hr = factory.GetImage(
                    new NativeMethods.SIZE(128, 128),
                    NativeMethods.SIIGBF.ICONONLY | NativeMethods.SIIGBF.BIGGERSIZEOK,
                    out hbm);
                if (hr != 0 || hbm == IntPtr.Zero) return null;

                try
                {
                    BitmapSource src = Imaging.CreateBitmapSourceFromHBitmap(
                        hbm, IntPtr.Zero, Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    return src;
                }
                finally
                {
                    NativeMethods.DeleteObject(hbm);
                }
            }
            finally
            {
                if (shellObj != null)
                {
                    try { Marshal.ReleaseComObject(shellObj); }
                    catch { }
                }
            }
        }

        private static ImageSource FromAssociated(string path)
        {
            using (Drawing.Icon icon = Drawing.Icon.ExtractAssociatedIcon(path))
            {
                if (icon == null) return null;
                BitmapSource src = Imaging.CreateBitmapSourceFromHIcon(
                    icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
        }

        private static ImageSource LetterIcon(string name)
        {
            string letter = "?";
            if (!string.IsNullOrEmpty(name))
            {
                letter = name.Substring(0, 1).ToUpperInvariant();
            }

            Color[] palette = new Color[]
            {
                Color.FromRgb(0x4D, 0x6B, 0xFE), Color.FromRgb(0xFF, 0x6B, 0x6B),
                Color.FromRgb(0x30, 0xD1, 0x58), Color.FromRgb(0xFF, 0x9F, 0x0A),
                Color.FromRgb(0xBF, 0x5A, 0xF2), Color.FromRgb(0x64, 0xD2, 0xFF),
                Color.FromRgb(0xFF, 0x37, 0x5F), Color.FromRgb(0x5E, 0x5C, 0xE6)
            };
            int hash = (name ?? "").GetHashCode() & 0x7fffffff;
            Color color = palette[hash % palette.Length];

            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(color), null,
                    new Rect(0, 0, 128, 128), 30, 30);
                Typeface tf = new Typeface(new FontFamily("Segoe UI"),
                    FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                FormattedText ft = new FormattedText(letter, CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, tf, 66, Brushes.White, 1.0);
                dc.DrawText(ft, new Point((128 - ft.Width) / 2, (128 - ft.Height) / 2));
            }

            RenderTargetBitmap bmp = new RenderTargetBitmap(128, 128, 96, 96,
                PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }
    }

    internal sealed class PreviewPopup : Window
    {
        private sealed class Slot
        {
            public IntPtr Hwnd;
            public IntPtr Thumb;
            public Border Frame;
        }

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly Action<IntPtr> _onPick;
        private bool _attached;
        private int _attachTries;
        private double _firstThumbInset = 11;

        public double FirstThumbInset
        {
            get { return _firstThumbInset; }
        }

        public PreviewPopup(IList<WindowRef> windows, Action<IntPtr> onPick)
        {
            _onPick = onPick;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            Background = new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x18));
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Focusable = true;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");

            int count = windows == null ? 0 : windows.Count;
            if (count < 1) count = 1;
            double gap = 8;
            double pad = 10;
            double avail = SystemParameters.WorkArea.Width - 48;
            double inner = avail - pad * 2 - 2;
            double thumbW = 168;
            if (count > 1)
            {
                double needed = count * thumbW + (count - 1) * gap;
                if (needed > inner)
                    thumbW = Math.Floor((inner - (count - 1) * gap) / count);
            }
            if (thumbW < 88) thumbW = 88;
            if (thumbW > 168) thumbW = 168;
            double thumbH = Math.Max(64, Math.Round(thumbW * 0.56));
            _firstThumbInset = pad + 1;

            Border root = new Border();
            root.Background = new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x18));
            root.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x44));
            root.BorderThickness = new Thickness(1);
            root.Padding = new Thickness(pad, pad, pad, 8);
            root.CornerRadius = new CornerRadius(14);

            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            root.Child = row;
            Content = root;

            SolidColorBrush normalBorder = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x44));
            SolidColorBrush hoverBorder = new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xEA));
            SolidColorBrush normalFg = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD0));

            if (windows != null)
            {
                for (int i = 0; i < windows.Count; i++)
                {
                    WindowRef item = windows[i];
                    IntPtr hwndCopy = item.Hwnd;
                    Slot slot = new Slot();
                    slot.Hwnd = hwndCopy;

                    Border card = new Border();
                    card.Width = thumbW;
                    card.Margin = new Thickness(i == 0 ? 0 : gap, 0, 0, 0);
                    card.Background = Brushes.Transparent;
                    card.Cursor = Cursors.Hand;

                    StackPanel col = new StackPanel();
                    card.Child = col;

                    Border frame = new Border();
                    frame.Width = thumbW;
                    frame.Height = thumbH;
                    frame.CornerRadius = new CornerRadius(8);
                    frame.Background = new SolidColorBrush(Color.FromRgb(0x0C, 0x0C, 0x10));
                    frame.BorderBrush = normalBorder;
                    frame.BorderThickness = new Thickness(1);
                    frame.SnapsToDevicePixels = true;
                    col.Children.Add(frame);
                    slot.Frame = frame;

                    TextBlock title = new TextBlock();
                    title.Text = TrimTitle(item.Title);
                    title.Width = thumbW;
                    title.Margin = new Thickness(0, 4, 0, 0);
                    title.FontSize = 10.5;
                    title.Foreground = normalFg;
                    title.TextAlignment = TextAlignment.Center;
                    title.TextTrimming = TextTrimming.CharacterEllipsis;
                    col.Children.Add(title);

                    card.MouseEnter += delegate
                    {
                        frame.BorderBrush = hoverBorder;
                        title.Foreground = Brushes.White;
                    };
                    card.MouseLeave += delegate
                    {
                        frame.BorderBrush = normalBorder;
                        title.Foreground = normalFg;
                    };
                    card.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                    {
                        e.Handled = true;
                        if (_onPick != null) _onPick(hwndCopy);
                    };

                    row.Children.Add(card);
                    _slots.Add(slot);
                }
            }

            double cardsW = count * thumbW + Math.Max(0, count - 1) * gap;
            Width = cardsW + pad * 2 + 2;
            Height = thumbH + 4 + 16 + pad + 8 + 2;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            exStyle |= NativeMethods.WS_EX_TOOLWINDOW;
            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
            int pref = NativeMethods.DWMWCP_ROUND;
            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, 4);
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            Dispatcher.BeginInvoke(new Action(AttachThumbs), DispatcherPriority.Loaded);
        }

        protected override void OnClosed(EventArgs e)
        {
            ReleaseThumbs();
            base.OnClosed(e);
        }

        private void AttachThumbs()
        {
            if (_attached) return;
            UpdateLayout();
            if (_slots.Count > 0 && _slots[0].Frame.ActualWidth < 1)
            {
                if (_attachTries++ < 4)
                    Dispatcher.BeginInvoke(new Action(AttachThumbs), DispatcherPriority.Render);
                return;
            }

            IntPtr dest = new WindowInteropHelper(this).Handle;
            if (dest == IntPtr.Zero) return;
            _attached = true;

            double sx = 1;
            double sy = 1;
            PresentationSource source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                sx = source.CompositionTarget.TransformToDevice.M11;
                sy = source.CompositionTarget.TransformToDevice.M22;
            }
            if (sx < 0.5) sx = 1;
            if (sy < 0.5) sy = 1;

            for (int i = 0; i < _slots.Count; i++)
            {
                Slot slot = _slots[i];
                try
                {
                    Point origin = slot.Frame.TranslatePoint(new Point(3, 3), this);
                    int x = (int)Math.Round(origin.X * sx);
                    int y = (int)Math.Round(origin.Y * sy);
                    int w = (int)Math.Round((slot.Frame.ActualWidth - 6) * sx);
                    int h = (int)Math.Round((slot.Frame.ActualHeight - 6) * sy);
                    if (w < 8 || h < 8) continue;

                    IntPtr thumb;
                    int hr = NativeMethods.DwmRegisterThumbnail(dest, slot.Hwnd, out thumb);
                    if (hr != 0 || thumb == IntPtr.Zero)
                    {
                        Log.Write("thumb fail hwnd=" + slot.Hwnd + " hr=" + hr);
                        continue;
                    }
                    slot.Thumb = thumb;

                    int srcW = w;
                    int srcH = h;
                    NativeMethods.SIZE src;
                    if (NativeMethods.DwmQueryThumbnailSourceSize(thumb, out src) == 0 &&
                        src.cx > 0 && src.cy > 0)
                    {
                        srcW = src.cx;
                        srcH = src.cy;
                    }

                    NativeMethods.DWM_THUMBNAIL_PROPERTIES props = new NativeMethods.DWM_THUMBNAIL_PROPERTIES();
                    props.dwFlags = NativeMethods.DWM_TNP_RECTDESTINATION |
                                    NativeMethods.DWM_TNP_VISIBLE |
                                    NativeMethods.DWM_TNP_OPACITY;
                    props.opacity = 255;
                    props.fVisible = 1;
                    props.rcDestination = FitRect(srcW, srcH, x, y, w, h);
                    NativeMethods.DwmUpdateThumbnailProperties(thumb, ref props);
                }
                catch (Exception ex)
                {
                    Log.Write("thumb: " + ex.Message);
                }
            }
        }

        private void ReleaseThumbs()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Thumb == IntPtr.Zero) continue;
                try { NativeMethods.DwmUnregisterThumbnail(_slots[i].Thumb); }
                catch { }
                _slots[i].Thumb = IntPtr.Zero;
            }
        }

        private static NativeMethods.RECT FitRect(int srcW, int srcH, int x, int y, int w, int h)
        {
            NativeMethods.RECT rect = new NativeMethods.RECT();
            if (srcW <= 0 || srcH <= 0)
            {
                rect.Left = x;
                rect.Top = y;
                rect.Right = x + w;
                rect.Bottom = y + h;
                return rect;
            }
            double scale = Math.Min((double)w / srcW, (double)h / srcH);
            int dw = Math.Max(1, (int)Math.Round(srcW * scale));
            int dh = Math.Max(1, (int)Math.Round(srcH * scale));
            int dx = x + (w - dw) / 2;
            int dy = y + (h - dh) / 2;
            rect.Left = dx;
            rect.Top = dy;
            rect.Right = dx + dw;
            rect.Bottom = dy + dh;
            return rect;
        }

        private static string TrimTitle(string value)
        {
            if (string.IsNullOrEmpty(value)) return "窗口";
            value = value.Replace("\r", " ").Replace("\n", " ").Trim();
            if (value.Length <= 36) return value;
            return value.Substring(0, 35) + "…";
        }
    }

    public sealed class IslandWindow : Window
    {
        private const double CollapsedW = 196;
        private const double CollapsedH = 38;
        private const double ExpandedH = 124;
        private const double TileW = 56;
        private const double TileOuterW = TileW + 6;
        private const double ExpandedChromeX = 38;
        private const int MinVisibleApps = 3;
        private const int MaxVisibleApps = 10;
        private const double WindowW = 760;
        private const double WindowH = 200;
        private const double IslandTop = 10;

        private readonly bool _startExpanded;
        private readonly bool _menuTest;
        private readonly bool _pinned;
        private readonly IconLoader _icons = new IconLoader();
        private readonly OrderState _order = new OrderState();
        private readonly Dictionary<string, IntPtr> _lastActivated =
            new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);

        private Border _island;
        private Border _closeButton;
        private Grid _contentRoot;
        private Grid _collapsedView;
        private Grid _expandedView;
        private ScrollViewer _scroll;
        private StackPanel _tilesPanel;
        private TextBlock _countText;
        private TextBlock _headerCount;
        private TextBlock _caption;
        private TextBlock _emptyText;
        private Ellipse _liveDot;
        private Border _previewBridge;
        private PreviewPopup _preview;
        private string _previewKey;
        private DispatcherTimer _previewHoverTimer;
        private AppItem _previewHoverApp;
        private FrameworkElement _previewHoverTile;
        private bool _closingPreview;
        private bool _rebuildingTiles;
        private bool _dragging;
        private bool _dragMoved;
        private Point _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private Border _resetButton;
        private FrameworkElement _previewAnchor;

        private DispatcherTimer _pollTimer;
        private DispatcherTimer _collapseTimer;
        private bool _expanded;
        private int _appliedSlots = -1;
        private bool _contextOpen;
        private List<AppItem> _apps = new List<AppItem>();
        private string _signature = "";
        private bool _started;

        private int _collapseDelayMs = 150;
        private int _expandDurationMs = 200;
        private int _collapseDurationMs = 150;

        private Grid _brandMark;
        private Border _coverHost;
        private Image _coverImage;
        private TextBlock _brandText;
        private DispatcherTimer _mediaTimer;
        private int _mediaBusy;
        private string _mediaTitle;
        private bool _mediaHasCover;
        private string _loggedAumid;
        private string _coverLookupTitle;
        private DateTime _coverRetryUtc;
        private StackPanel _transport;
        private StackPanel _transportExpanded;
        private readonly List<TextBlock> _pauseGlyphs = new List<TextBlock>();
        private readonly List<RotateTransform> _pauseSpins = new List<RotateTransform>();
        private readonly List<Border> _transportButtons = new List<Border>();
        private bool _showingPause = true;
        private bool _transportBusy;
        private string _transportWaitCmd;
        private string _transportWaitTitle;
        private DispatcherTimer _transportWaitTimer;
        private int _transportWaitTicks;
        private int _orpheusGen;
        private int _orpheusReleaseGen;
        private OrpheusQuiet _orpheusLive;
        private double _collapsedWidth = CollapsedW;
        private TextBlock _btGlyph;
        private TextBlock _btLabel;
        private Grid _brandSlot;
        private TranslateTransform _brandShift;
        private TranslateTransform _btShift;
        private ScaleTransform _btScale;
        private bool _btActive;
        private bool _btRolling;
        private bool _btLeaving;
        private int _btGen;
        private int _btShownGen;
        private string _btToastName;
        private DispatcherTimer _btTimer;
        private Windows.Devices.Enumeration.DeviceWatcher _btWatcher;
        private bool _btReady;
        private readonly Dictionary<string, bool> _btConnected =
            new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _btNames =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTime> _btToastAt =
            new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private HwndSource _msgHook;
        private uint _shellHookMsg;
        private DispatcherTimer _msgTimer;
        private StackPanel _msgHost;
        private bool _msgHold;
        private string _msgLatest;
        private string _msgShownName;
        private bool _msgLeaving;
        private bool _msgMotion;
        private int _msgExitGen;
        private readonly Dictionary<string, MsgAlert> _msgAlerts =
            new Dictionary<string, MsgAlert>(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTime> _msgBurst =
            new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private DispatcherTimer _qqTimer;
        private bool _qqToastBusy;
        private bool _qqAccessAsked;
        private bool _qqAccessOk;
        private bool _qqToastReady;
        private readonly HashSet<string> _qqToastSeen = new HashSet<string>();

        private sealed class MsgAlert
        {
            public string Name;
            public string ProcessName;
            public uint Pid;
            public IntPtr Hwnd;
            public string ExePath;
            public DateTime UntilUtc;
            public ImageSource Icon;
        }

        public IslandWindow(bool startExpanded, bool menuTest)
        {
            _startExpanded = startExpanded;
            _menuTest = menuTest;
            _pinned = startExpanded;

            Title = "lsle岛";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Width = WindowW;
            Height = WindowH;
            Left = (SystemParameters.PrimaryScreenWidth - WindowW) / 2;
            Top = 0;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            FocusVisualStyle = null;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");

            LoadTuning();
            BuildUi();
            BuildMainMenu();

            SourceInitialized += OnSourceInitialized;
            Loaded += delegate { Log.Write("window loaded"); };
        }

        public void Start()
        {
            if (_started) return;
            _started = true;

            _pollTimer = new DispatcherTimer(DispatcherPriority.Background);
            _pollTimer.Interval = TimeSpan.FromSeconds(2);
            _pollTimer.Tick += delegate { if (IsVisible) RefreshApps(false); };

            _mediaTimer = new DispatcherTimer(DispatcherPriority.Background);
            _mediaTimer.Interval = TimeSpan.FromMilliseconds(1200);
            _mediaTimer.Tick += delegate { PollNowPlaying(); };
            _mediaTimer.Start();
            PollNowPlaying();
            StartBluetoothWatch();
            StartMessageWatch();

            _collapseTimer = new DispatcherTimer(DispatcherPriority.Background);
            _collapseTimer.Interval = TimeSpan.FromMilliseconds(_collapseDelayMs);
            _collapseTimer.Tick += delegate
            {
                _collapseTimer.Stop();
                if (_contextOpen || _dragging) return;
                if (_rebuildingTiles)
                {
                    _collapseTimer.Start();
                    return;
                }
                if (_island.IsMouseOver || IsPreviewHot()) return;
                HideWindowPreview();
                if (_pinned || !_expanded) return;
                Collapse();
            };

            RefreshApps(false);

            ShowIsland();

            if (_startExpanded)
            {
                DispatcherTimer demo = new DispatcherTimer(DispatcherPriority.Background);
                demo.Interval = TimeSpan.FromMilliseconds(700);
                demo.Tick += delegate
                {
                    demo.Stop();
                    if (IsVisible) Expand();
                };
                demo.Start();
            }

            if (_menuTest)
            {
                DispatcherTimer menuTimer = new DispatcherTimer(DispatcherPriority.Background);
                menuTimer.Interval = TimeSpan.FromMilliseconds(1300);
                menuTimer.Tick += delegate
                {
                    menuTimer.Stop();
                    if (!IsVisible || _island.ContextMenu == null) return;
                    _island.ContextMenu.PlacementTarget = _island;
                    _island.ContextMenu.Placement = PlacementMode.Bottom;
                    _island.ContextMenu.IsOpen = true;
                };
                menuTimer.Start();
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            exStyle |= NativeMethods.WS_EX_TOOLWINDOW;
            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
            Log.Write("hwnd " + hwnd + " exstyle " + exStyle.ToString("X"));
        }

        private void ShowIsland()
        {
            Log.Write("show island, visible=" + IsVisible);
            if (!IsVisible)
            {
                Show();
                Topmost = true;
                _contentRoot.BeginAnimation(UIElement.OpacityProperty,
                    new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(260))));
            }
            RefreshApps(false);
            if (_pollTimer != null) _pollTimer.Start();
        }

        private void BuildUi()
        {
            _contentRoot = new Grid();
            _contentRoot.Opacity = 1;
            Content = _contentRoot;

            Grid host = new Grid();
            host.HorizontalAlignment = HorizontalAlignment.Center;
            host.VerticalAlignment = VerticalAlignment.Top;
            host.Margin = new Thickness(0, IslandTop, 0, 0);
            _contentRoot.Children.Add(host);

            _island = new Border();
            _island.Width = CollapsedW;
            _island.Height = CollapsedH;
            _island.CornerRadius = new CornerRadius(19);
            _island.Background = MakeIslandBrush();
            _island.BorderBrush = MakeStrokeBrush();
            _island.BorderThickness = new Thickness(1);
            _island.ClipToBounds = true;
            _island.Cursor = Cursors.SizeAll;
            _island.FocusVisualStyle = null;
            _island.PreviewMouseLeftButtonDown += OnIslandDragDown;
            _island.PreviewMouseMove += OnIslandDragMove;
            _island.MouseEnter += delegate
            {
                _collapseTimer.Stop();
                if (!_expanded && QuietZoneAt(Mouse.GetPosition(_island)) == null) Expand();
            };
            _island.MouseLeave += delegate
            {
                if (_contextOpen || _rebuildingTiles || _dragging) return;
                _collapseTimer.Stop();
                _collapseTimer.Start();
            };
            _island.PreviewMouseLeftButtonUp += OnIslandLeftUp;
            _island.PreviewMouseRightButtonUp += OnIslandRightUp;
            host.Children.Add(_island);

            _closeButton = BuildCloseButton();
            _closeButton.HorizontalAlignment = HorizontalAlignment.Right;
            _closeButton.VerticalAlignment = VerticalAlignment.Top;
            _closeButton.Margin = new Thickness(0, -1, -1, 0);
            _closeButton.Visibility = Visibility.Collapsed;
            Panel.SetZIndex(_closeButton, 20);
            host.Children.Add(_closeButton);

            _previewBridge = new Border();
            _previewBridge.Background = Brushes.Transparent;
            _previewBridge.VerticalAlignment = VerticalAlignment.Top;
            _previewBridge.HorizontalAlignment = HorizontalAlignment.Stretch;
            _previewBridge.Margin = new Thickness(0, IslandTop + ExpandedH + 2, 0, 0);
            _previewBridge.Height = WindowH - IslandTop - ExpandedH - 2;
            _previewBridge.IsHitTestVisible = false;
            _previewBridge.MouseEnter += delegate
            {
                if (_collapseTimer != null) _collapseTimer.Stop();
            };
            _previewBridge.MouseLeave += delegate { ScheduleCollapseIfOutside(); };
            _contentRoot.Children.Add(_previewBridge);

            Grid content = new Grid();
            content.ClipToBounds = true;
            _island.Child = content;

            _collapsedView = BuildCollapsed();
            _expandedView = BuildExpanded();
            _expandedView.Opacity = 0;
            _expandedView.IsHitTestVisible = false;
            content.Children.Add(_collapsedView);
            content.Children.Add(_expandedView);
            RegisterQuietZones();
        }

        private static readonly ControlTemplate IslandMenuTemplate = (ControlTemplate)XamlReader.Parse(
            @"<ControlTemplate TargetType='{x:Type ContextMenu}' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
                <Border Background='#18181E' BorderBrush='#3A3A44' BorderThickness='1' CornerRadius='10' Padding='4' SnapsToDevicePixels='True'>
                  <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
                </Border>
              </ControlTemplate>");

        private static readonly ControlTemplate IslandMenuItemTemplate = (ControlTemplate)XamlReader.Parse(
            @"<ControlTemplate TargetType='{x:Type MenuItem}' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
                <Border x:Name='Bd' Background='Transparent' CornerRadius='6' Padding='12,7' Margin='2,1'>
                  <ContentPresenter ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center'/>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsHighlighted' Value='True'>
                    <Setter TargetName='Bd' Property='Background' Value='#2B2B35'/>
                  </Trigger>
                  <Trigger Property='IsEnabled' Value='False'>
                    <Setter Property='Opacity' Value='0.5'/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>");

        private static void StyleMenu(ContextMenu menu)
        {
            menu.Template = IslandMenuTemplate;
            menu.HasDropShadow = false;
            menu.FocusVisualStyle = null;
            menu.Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1E));
            menu.Foreground = new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xF0));
            menu.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x44));
            menu.BorderThickness = new Thickness(1);
            menu.FontSize = 12.5;
            menu.FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI");

            foreach (object obj in menu.Items)
            {
                MenuItem item = obj as MenuItem;
                if (item == null) continue;
                item.Template = IslandMenuItemTemplate;
                item.Foreground = new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xF0));
                item.FontSize = 12.5;
                item.FocusVisualStyle = null;
            }
        }

        private void BuildMainMenu()
        {
            ContextMenu menu = new ContextMenu();

            MenuItem refresh = new MenuItem();
            refresh.Header = "刷新应用列表";
            refresh.Click += delegate { RefreshApps(true); };
            menu.Items.Add(refresh);

            MenuItem startup = new MenuItem();
            startup.Header = StartupMenuText();
            startup.Click += delegate { ToggleStartup(); };
            menu.Items.Add(startup);

            MenuItem quit = new MenuItem();
            quit.Header = "退出 lsle岛";
            quit.Click += delegate { Close(); };
            menu.Items.Add(quit);

            StyleMenu(menu);

            menu.Opened += delegate
            {
                _contextOpen = true;
                startup.Header = StartupMenuText();
            };
            menu.Closed += delegate
            {
                _contextOpen = false;
                ScheduleCollapseIfOutside();
            };
            _island.ContextMenu = menu;
        }

        private static string StartupFolder()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        }

        private static string StartupLinkPath()
        {
            return Path.Combine(StartupFolder(), "lsle岛.lnk");
        }

        private static void DeleteOldStartupLinks()
        {
            string[] names = new string[] { "Isle岛.lnk", "DeepSeek Island.lnk" };
            for (int i = 0; i < names.Length; i++)
            {
                string path = Path.Combine(StartupFolder(), names[i]);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static bool IsStartupEnabled()
        {
            if (File.Exists(StartupLinkPath())) return true;
            string[] names = new string[] { "Isle岛.lnk", "DeepSeek Island.lnk" };
            for (int i = 0; i < names.Length; i++)
            {
                if (File.Exists(Path.Combine(StartupFolder(), names[i]))) return true;
            }
            return false;
        }

        private static string StartupMenuText()
        {
            return IsStartupEnabled() ? "关闭开机自启" : "开启开机自启";
        }

        private static void ToggleStartup()
        {
            try
            {
                if (IsStartupEnabled())
                {
                    if (File.Exists(StartupLinkPath())) File.Delete(StartupLinkPath());
                    DeleteOldStartupLinks();
                    Log.Write("startup off");
                    return;
                }

                string exe = Process.GetCurrentProcess().MainModule.FileName;
                string dir = Path.GetDirectoryName(exe);
                CreateStartupShortcut(StartupLinkPath(), exe, "", dir);
                DeleteOldStartupLinks();
                Log.Write("startup on " + exe);
            }
            catch (Exception ex)
            {
                Log.Write("startup: " + ex);
            }
        }

        private static void CreateStartupShortcut(string linkPath, string exe, string arguments, string workingDir)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod,
                null, shell, new object[] { linkPath });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exe });
            shortcutType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
            shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { exe + ",0" });
            shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut,
                new object[] { "lsle岛：悬停查看运行中的应用，点击切换" });
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private void ScheduleCollapseIfOutside()
        {
            if (_closingPreview || _rebuildingTiles || _dragging) return;
            if (!_expanded || _contextOpen || _island.IsMouseOver || IsPreviewHot()) return;
            _collapseTimer.Stop();
            _collapseTimer.Start();
        }

        private bool IsPreviewHot()
        {
            if (_preview != null && _preview.IsVisible && _preview.IsMouseOver) return true;
            if (_previewBridge != null && _previewBridge.IsHitTestVisible && _previewBridge.IsMouseOver) return true;
            return false;
        }

        private void QueueWindowPreview(AppItem app, FrameworkElement tile)
        {
            if (!_expanded || app == null || app.Windows.Count < 2)
            {
                CancelPreviewHover();
                HideWindowPreview();
                return;
            }
            if (_preview != null && _previewKey == app.Key && _preview.IsVisible)
            {
                CancelPreviewHover();
                PositionPreview(tile);
                return;
            }
            _previewHoverApp = app;
            _previewHoverTile = tile;
            if (_preview != null)
            {
                ShowWindowPreview(app, tile);
                return;
            }
            if (_previewHoverTimer == null)
            {
                _previewHoverTimer = new DispatcherTimer();
                _previewHoverTimer.Interval = TimeSpan.FromMilliseconds(140);
                _previewHoverTimer.Tick += delegate
                {
                    _previewHoverTimer.Stop();
                    if (_previewHoverApp != null && _expanded)
                        ShowWindowPreview(_previewHoverApp, _previewHoverTile);
                };
            }
            _previewHoverTimer.Stop();
            _previewHoverTimer.Start();
        }

        private void CancelPreviewHover()
        {
            _previewHoverApp = null;
            _previewHoverTile = null;
            if (_previewHoverTimer != null) _previewHoverTimer.Stop();
        }

        private void ShowWindowPreview(AppItem app, FrameworkElement tile)
        {
            if (app == null || tile == null || app.Windows.Count < 2)
            {
                HideWindowPreview();
                return;
            }
            CancelPreviewHover();
            if (_preview != null && _previewKey == app.Key && _preview.IsVisible)
            {
                _previewAnchor = tile;
                PositionPreview(tile);
                return;
            }

            string key = app.Key;
            List<WindowRef> windows = new List<WindowRef>(app.Windows);
            HideWindowPreview();
            _previewAnchor = tile;
            _previewKey = key;
            _preview = new PreviewPopup(windows, delegate(IntPtr hwnd)
            {
                _lastActivated[key] = hwnd;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    ForceForeground(hwnd);
                    HideWindowPreview();
                    Collapse();
                }));
            });
            _preview.Owner = this;
            _preview.MouseEnter += delegate
            {
                if (_collapseTimer != null) _collapseTimer.Stop();
            };
            _preview.MouseLeave += delegate
            {
                if (_closingPreview) return;
                ScheduleCollapseIfOutside();
            };
            PositionPreview(tile);
            _preview.Show();
            if (_previewBridge != null) _previewBridge.IsHitTestVisible = true;
            IntPtr popupHwnd = new WindowInteropHelper(_preview).Handle;
            if (popupHwnd != IntPtr.Zero)
            {
                NativeMethods.SetWindowPos(popupHwnd, NativeMethods.HWND_TOPMOST,
                    0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
            }
            if (_caption != null) _caption.Text = "选择窗口";
        }

        private UIElement PreviewAnchor(FrameworkElement tile)
        {
            StackPanel panel = tile as StackPanel;
            if (panel != null && panel.Children.Count > 0)
            {
                Grid host = panel.Children[0] as Grid;
                if (host != null)
                {
                    for (int i = 0; i < host.Children.Count; i++)
                    {
                        Image image = host.Children[i] as Image;
                        if (image != null) return image;
                    }
                    return host;
                }
            }
            return tile;
        }

        private void PositionPreview(FrameworkElement tile)
        {
            if (_preview == null || tile == null) return;
            try
            {
                UIElement anchor = PreviewAnchor(tile);
                Point origin = anchor.TranslatePoint(new Point(0, 0), this);
                double width = _preview.Width;
                double left = Left + origin.X - _preview.FirstThumbInset;
                double screenLeft = SystemParameters.VirtualScreenLeft + 8;
                double screenRight = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 8;
                if (left < screenLeft) left = screenLeft;
                if (left + width > screenRight) left = Math.Max(screenLeft, screenRight - width);
                double islandBottom = _island.TranslatePoint(new Point(0, _island.ActualHeight), this).Y;
                _preview.Left = left;
                _preview.Top = Top + islandBottom + 8;
            }
            catch (Exception ex)
            {
                Log.Write("preview position: " + ex.Message);
            }
        }

        private void HideWindowPreview()
        {
            CancelPreviewHover();
            _previewAnchor = null;
            _previewKey = null;
            if (_previewBridge != null) _previewBridge.IsHitTestVisible = false;
            if (_preview == null) return;
            PreviewPopup popup = _preview;
            _preview = null;
            _closingPreview = true;
            try { popup.Close(); }
            catch (Exception ex) { Log.Write("preview close: " + ex.Message); }
            finally { _closingPreview = false; }
        }

        private void LoadTuning()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lsle.ini");
                if (!File.Exists(path)) return;

                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("#", StringComparison.Ordinal) ||
                        line.StartsWith(";", StringComparison.Ordinal)) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();
                    int n;
                    if (!int.TryParse(value, out n)) continue;

                    if (key == "collapse-delay-ms")
                        _collapseDelayMs = Math.Max(0, Math.Min(1500, n));
                    else if (key == "expand-ms")
                        _expandDurationMs = Math.Max(80, Math.Min(1500, n));
                    else if (key == "collapse-ms")
                        _collapseDurationMs = Math.Max(60, Math.Min(1500, n));
                }
                Log.Write("tuning delay=" + _collapseDelayMs + " expand=" + _expandDurationMs +
                          " collapse=" + _collapseDurationMs);
            }
            catch (Exception ex)
            {
                Log.Write("tuning: " + ex.Message);
            }
        }

        private void PollNowPlaying()
        {
            if (Interlocked.CompareExchange(ref _mediaBusy, 1, 0) != 0) return;
            try
            {
                Windows.Foundation.IAsyncOperation<GlobalSystemMediaTransportControlsSessionManager> op =
                    GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                op.Completed = OnMediaManager;
            }
            catch (Exception ex)
            {
                Log.Write("media: " + ex.Message);
                PublishNowPlaying(NeteaseWindowTitle(), null);
            }
        }

        private void OnMediaManager(
            Windows.Foundation.IAsyncOperation<GlobalSystemMediaTransportControlsSessionManager> info,
            AsyncStatus status)
        {
            try
            {
                if (status != AsyncStatus.Completed)
                {
                    PublishNowPlaying(NeteaseWindowTitle(), null);
                    return;
                }

                GlobalSystemMediaTransportControlsSessionManager mgr = info.GetResults();
                GlobalSystemMediaTransportControlsSession playing = null;
                GlobalSystemMediaTransportControlsSession paused = null;
                bool sawNetease = false;

                foreach (GlobalSystemMediaTransportControlsSession s in mgr.GetSessions())
                {
                    if (s == null) continue;
                    if (!IsNeteaseId(s.SourceAppUserModelId))
                    {
                        NoteForeign(s);
                        continue;
                    }
                    sawNetease = true;
                    if (IsPlayback(s, GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing))
                        playing = s;
                    else if (paused == null &&
                             IsPlayback(s, GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused))
                        paused = s;
                }

                GlobalSystemMediaTransportControlsSession hit = playing != null ? playing : paused;
                if (hit == null)
                {
                    PublishNowPlaying(sawNetease ? null : NeteaseWindowTitle(), null);
                    return;
                }

                Windows.Foundation.IAsyncOperation<GlobalSystemMediaTransportControlsSessionMediaProperties> pop =
                    hit.TryGetMediaPropertiesAsync();
                pop.Completed = OnMediaProperties;
            }
            catch (Exception ex)
            {
                Log.Write("media: " + ex.Message);
                PublishNowPlaying(NeteaseWindowTitle(), null);
            }
        }

        private void OnMediaProperties(
            Windows.Foundation.IAsyncOperation<GlobalSystemMediaTransportControlsSessionMediaProperties> info,
            AsyncStatus status)
        {
            try
            {
                if (status != AsyncStatus.Completed)
                {
                    PublishNowPlaying(NeteaseWindowTitle(), null);
                    return;
                }

                GlobalSystemMediaTransportControlsSessionMediaProperties props = info.GetResults();
                if (props == null)
                {
                    PublishNowPlaying(NeteaseWindowTitle(), null);
                    return;
                }

                string title = props.Title;
                if (string.IsNullOrEmpty(title)) title = props.Artist;
                if (title != null) title = title.Trim();
                if (string.IsNullOrEmpty(title)) title = NeteaseWindowTitle();

                IRandomAccessStreamReference thumb = props.Thumbnail;
                if (thumb == null || (_mediaTitle == title && _mediaHasCover))
                {
                    PublishNowPlaying(title, null);
                    return;
                }
                ReadCover(title, thumb);
            }
            catch (Exception ex)
            {
                Log.Write("media: " + ex.Message);
                PublishNowPlaying(NeteaseWindowTitle(), null);
            }
        }

        private void ReadCover(string title, IRandomAccessStreamReference thumb)
        {
            try
            {
                Windows.Foundation.IAsyncOperation<IRandomAccessStreamWithContentType> rop = thumb.OpenReadAsync();
                rop.Completed = delegate(Windows.Foundation.IAsyncOperation<IRandomAccessStreamWithContentType> op, AsyncStatus st)
                {
                    try
                    {
                        if (st != AsyncStatus.Completed)
                        {
                            PublishNowPlaying(title, null);
                            return;
                        }
                        IRandomAccessStreamWithContentType ras = op.GetResults();
                        DataReader reader = new DataReader(ras.GetInputStreamAt(0));
                        ulong size = ras.Size;
                        uint n = size > 4000000UL ? 4000000u : (uint)size;
                        if (n == 0)
                        {
                            reader.Dispose();
                            PublishNowPlaying(title, null);
                            return;
                        }
                        Windows.Foundation.IAsyncOperation<uint> load = reader.LoadAsync(n);
                        load.Completed = delegate(Windows.Foundation.IAsyncOperation<uint> lop, AsyncStatus lst)
                        {
                            byte[] bytes = null;
                            try
                            {
                                if (lst == AsyncStatus.Completed)
                                {
                                    uint got = lop.GetResults();
                                    if (got > 0)
                                    {
                                        bytes = new byte[got];
                                        reader.ReadBytes(bytes);
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Write("media thumb: " + ex.Message);
                            }
                            finally
                            {
                                try { reader.Dispose(); } catch { }
                            }
                            PublishNowPlaying(title, bytes);
                        };
                    }
                    catch (Exception ex)
                    {
                        Log.Write("media thumb: " + ex.Message);
                        PublishNowPlaying(title, null);
                    }
                };
            }
            catch (Exception ex)
            {
                Log.Write("media thumb: " + ex.Message);
                PublishNowPlaying(title, null);
            }
        }

        private void PublishNowPlaying(string title, byte[] cover)
        {
            string text = string.IsNullOrEmpty(title) ? null : title.Trim();
            byte[] art = cover;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                Interlocked.Exchange(ref _mediaBusy, 0);
                ApplyNowPlaying(text, art);
            }));
        }

        private void ApplyNowPlaying(string title, byte[] cover)
        {
            if (_brandText == null) return;
            if (string.IsNullOrEmpty(title))
            {
                if (_mediaTitle == null) return;
                _mediaTitle = null;
                _mediaHasCover = false;
                _coverLookupTitle = null;
                _coverRetryUtc = DateTime.MinValue;
                _brandText.Text = "lsle岛";
                _brandText.ToolTip = null;
                _brandText.Cursor = null;
                _coverHost.Cursor = null;
                _coverImage.Source = null;
                _coverHost.Visibility = Visibility.Collapsed;
                _brandMark.Visibility = Visibility.Visible;
                ShowPauseIcon(true);
                UpdateTransport();
                ApplyCollapsedWidth();
                if (_btActive) PresentBluetoothToast();
                if (_msgHold) PresentMessageChrome(false);
                return;
            }

            bool same = _mediaTitle == title;
            if (!same)
            {
                Log.Write("media now: " + title);
                ShowPauseIcon(true);
            }
            _mediaTitle = title;
            if (!same && _transportBusy &&
                (_transportWaitCmd == "previous" || _transportWaitCmd == "next"))
                EndTransportWait(true);
            _brandText.Text = title;
            _brandText.ToolTip = title;
            _brandText.Cursor = Cursors.Hand;
            _coverHost.Cursor = Cursors.Hand;
            _coverHost.ToolTip = "打开网易云音乐";

            if (cover != null && cover.Length > 0)
            {
                try
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    MemoryStream ms = new MemoryStream(cover);
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    ms.Dispose();
                    _coverImage.Source = bmp;
                    _coverHost.Visibility = Visibility.Visible;
                    _brandMark.Visibility = Visibility.Collapsed;
                    _mediaHasCover = true;
                }
                catch (Exception ex)
                {
                    Log.Write("media cover: " + ex.Message);
                }
            }
            else if (!same)
            {
                _coverImage.Source = null;
                _coverHost.Visibility = Visibility.Collapsed;
                _brandMark.Visibility = Visibility.Visible;
                _mediaHasCover = false;
            }

            UpdateTransport();
            ApplyCollapsedWidth();
            if (!_mediaHasCover) MaybeLookupCover(title);
            if (_btActive) PresentBluetoothToast();
            if (_msgHold) PresentMessageChrome(false);
        }

        private void MaybeLookupCover(string title)
        {
            if (_coverLookupTitle == title && DateTime.UtcNow < _coverRetryUtc) return;
            _coverLookupTitle = title;
            _coverRetryUtc = DateTime.UtcNow.AddSeconds(25);
            ThreadPool.QueueUserWorkItem(delegate { LookupNeteaseCover(title); });
        }

        private void LookupNeteaseCover(string title)
        {
            try
            {
                byte[] bytes = DownloadNeteaseCover(title);
                if (bytes == null || bytes.Length < 32)
                {
                    Log.Write("media art miss: " + title);
                    return;
                }
                Log.Write("media art " + bytes.Length);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_mediaTitle != title) return;
                    ApplyNowPlaying(title, bytes);
                }));
            }
            catch (Exception ex)
            {
                Log.Write("media art: " + ex.Message);
            }
        }

        private static byte[] DownloadNeteaseCover(string title)
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            }
            catch { }

            string song;
            string artist;
            SplitTrack(title, out song, out artist);
            string query = artist.Length == 0 ? song : song + " " + artist;
            string searchUrl = "https://music.163.com/api/search/get?s="
                + Uri.EscapeDataString(query) + "&type=1&limit=8&offset=0";
            long id = PickSongId(HttpGet(searchUrl), song, artist);
            if (id <= 0) return null;

            string detailUrl = "https://music.163.com/api/song/detail/?id=" + id
                + "&ids=%5B" + id + "%5D";
            string pic = PickAlbumPic(HttpGet(detailUrl));
            if (string.IsNullOrEmpty(pic)) return null;
            if (pic.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                pic = "https://" + pic.Substring("http://".Length);
            if (pic.IndexOf('?') < 0) pic = pic + "?param=128y128";
            return HttpBytes(pic);
        }

        private static void SplitTrack(string title, out string song, out string artist)
        {
            song = title.Trim();
            artist = "";
            int cut = song.IndexOf(" - ", StringComparison.Ordinal);
            if (cut <= 0 || cut + 3 >= song.Length) return;
            artist = song.Substring(cut + 3).Trim();
            song = song.Substring(0, cut).Trim();
        }

        private static long PickSongId(string json, string song, string artist)
        {
            Dictionary<string, object> root = ParseJson(json);
            if (root == null || !root.ContainsKey("result")) return 0;
            Dictionary<string, object> result = root["result"] as Dictionary<string, object>;
            if (result == null || !result.ContainsKey("songs")) return 0;
            object[] songs = result["songs"] as object[];
            if (songs == null) return 0;

            long nameOnly = 0;
            for (int i = 0; i < songs.Length; i++)
            {
                Dictionary<string, object> item = songs[i] as Dictionary<string, object>;
                if (item == null || !item.ContainsKey("name")) continue;
                string name = item["name"] as string;
                if (!string.Equals(name, song, StringComparison.OrdinalIgnoreCase)) continue;
                long id = ReadLong(item.ContainsKey("id") ? item["id"] : null);
                if (id <= 0) continue;
                if (nameOnly == 0) nameOnly = id;
                if (artist.Length > 0 && ArtistMatches(item, artist)) return id;
            }
            return artist.Length == 0 ? nameOnly : 0;
        }

        private static bool ArtistMatches(Dictionary<string, object> song, string artist)
        {
            if (!song.ContainsKey("artists")) return false;
            object[] artists = song["artists"] as object[];
            if (artists == null) return false;
            for (int i = 0; i < artists.Length; i++)
            {
                Dictionary<string, object> one = artists[i] as Dictionary<string, object>;
                if (one == null || !one.ContainsKey("name")) continue;
                string name = one["name"] as string;
                if (string.Equals(name, artist, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string PickAlbumPic(string json)
        {
            Dictionary<string, object> root = ParseJson(json);
            if (root == null || !root.ContainsKey("songs")) return null;
            object[] songs = root["songs"] as object[];
            if (songs == null || songs.Length == 0) return null;
            Dictionary<string, object> song = songs[0] as Dictionary<string, object>;
            if (song == null || !song.ContainsKey("album")) return null;
            Dictionary<string, object> album = song["album"] as Dictionary<string, object>;
            if (album == null || !album.ContainsKey("picUrl")) return null;
            return album["picUrl"] as string;
        }

        private static Dictionary<string, object> ParseJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            return ser.DeserializeObject(json) as Dictionary<string, object>;
        }

        private static long ReadLong(object value)
        {
            if (value == null) return 0;
            try { return Convert.ToInt64(value); }
            catch { return 0; }
        }

        private static string HttpGet(string url)
        {
            byte[] bytes = HttpBytes(url);
            if (bytes == null || bytes.Length == 0 || bytes.Length > 200000) return "";
            return Encoding.UTF8.GetString(bytes);
        }

        private static byte[] HttpBytes(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 5000;
            req.ReadWriteTimeout = 5000;
            req.UserAgent = "Mozilla/5.0";
            req.Referer = "https://music.163.com/";
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (WebResponse resp = req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            {
                if (stream == null) return null;
                MemoryStream ms = new MemoryStream();
                stream.CopyTo(ms);
                if (ms.Length > 1500000) return null;
                return ms.ToArray();
            }
        }

        private void ApplyCollapsedWidth()
        {
            ApplyCollapsedWidth(true);
        }

        private void ApplyCollapsedWidth(bool animate)
        {
            if (_expanded || _island == null) return;
            double target = CollapsedTargetWidth();
            if (Math.Abs(target - _collapsedWidth) < 1) return;
            _collapsedWidth = target;
            if (!animate)
            {
                _island.BeginAnimation(FrameworkElement.WidthProperty, null);
                _island.Width = target;
                return;
            }
            AnimateSize(target, CollapsedH, 19, 180);
        }

        private double CollapsedTargetWidth()
        {
            if (_btActive && _btLabel != null)
            {
                _btLabel.Measure(new Size(double.PositiveInfinity, CollapsedH));
                double btNeed = 15 + 16 + 8 + _btLabel.DesiredSize.Width + MessageChipWidth() + 15;
                if (btNeed < CollapsedW) return CollapsedW;
                if (btNeed > 440) return 440;
                return Math.Ceiling(btNeed);
            }
            if (_msgHold && _brandText != null && string.IsNullOrEmpty(_mediaTitle))
            {
                _brandText.Measure(new Size(double.PositiveInfinity, CollapsedH));
                double msgNeed = 15 + 16 + 8 + _brandText.DesiredSize.Width + 8 + MessageChipWidth() + 15;
                if (msgNeed < CollapsedW) return CollapsedW;
                if (msgNeed > 440) return 440;
                return Math.Ceiling(msgNeed);
            }
            if (_brandText == null || string.IsNullOrEmpty(_mediaTitle)) return CollapsedW;
            _brandText.Measure(new Size(double.PositiveInfinity, CollapsedH));
            double extra = 0;
            if (_transport != null && _transport.Visibility == Visibility.Visible)
            {
                _transport.Measure(new Size(double.PositiveInfinity, CollapsedH));
                extra = _transport.DesiredSize.Width + 8;
            }
            double icon = _mediaHasCover ? 22 : 16;
            double need = 15 + icon + 8 + _brandText.DesiredSize.Width + 8 + extra + MessageChipWidth() + 15;
            if (need < CollapsedW) return CollapsedW;
            if (need > 440) return 440;
            return Math.Ceiling(need);
        }

        private void NoteForeign(GlobalSystemMediaTransportControlsSession session)
        {
            try
            {
                if (!IsPlayback(session, GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing))
                    return;
                string id = session.SourceAppUserModelId;
                if (string.IsNullOrEmpty(id) || id == _loggedAumid) return;
                _loggedAumid = id;
                Log.Write("media other: " + id);
            }
            catch { }
        }

        private static bool IsPlayback(
            GlobalSystemMediaTransportControlsSession session,
            GlobalSystemMediaTransportControlsSessionPlaybackStatus expected)
        {
            try
            {
                GlobalSystemMediaTransportControlsSessionPlaybackInfo info = session.GetPlaybackInfo();
                return info != null && info.PlaybackStatus == expected;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsNeteaseId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id.IndexOf("网易云", StringComparison.Ordinal) >= 0) return true;
            string s = id.ToLowerInvariant();
            return s.IndexOf("cloudmusic", StringComparison.Ordinal) >= 0
                || s.IndexOf("netease", StringComparison.Ordinal) >= 0
                || s.IndexOf("orpheus", StringComparison.Ordinal) >= 0;
        }

        private static string NeteaseWindowTitle()
        {
            try
            {
                string[] names = new string[] { "cloudmusic", "orpheus" };
                for (int i = 0; i < names.Length; i++)
                {
                    Process[] list = Process.GetProcessesByName(names[i]);
                    try
                    {
                        for (int p = 0; p < list.Length; p++)
                        {
                            try
                            {
                                string song = CleanNeteaseTitle(list[p].MainWindowTitle);
                                if (!string.IsNullOrEmpty(song)) return song;
                            }
                            catch { }
                        }
                    }
                    finally
                    {
                        for (int p = 0; p < list.Length; p++)
                        {
                            try { list[p].Dispose(); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("media title: " + ex.Message);
            }
            return null;
        }

        private static string CleanNeteaseTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return null;
            string t = title.Trim();
            if (t.Length == 0) return null;
            string[] idle = new string[]
            {
                "网易云音乐", "NetEase Cloud Music", "CloudMusic", "cloudmusic"
            };
            for (int i = 0; i < idle.Length; i++)
            {
                if (string.Equals(t, idle[i], StringComparison.OrdinalIgnoreCase)) return null;
            }
            string suffix = " - 网易云音乐";
            if (t.EndsWith(suffix, StringComparison.Ordinal) && t.Length > suffix.Length)
                t = t.Substring(0, t.Length - suffix.Length).Trim();
            if (t.Length == 0) return null;
            if (string.Equals(t, "网易云音乐", StringComparison.Ordinal)) return null;
            return t;
        }

        private StackPanel BuildTransport()
        {
            StackPanel panel = new StackPanel();
            panel.Orientation = Orientation.Horizontal;
            panel.VerticalAlignment = VerticalAlignment.Center;
            panel.Children.Add(MakeTransportButton("\uE892", "上一首", "prev", false));
            panel.Children.Add(MakeTransportButton("\uE769", "暂停", "pause", true));
            panel.Children.Add(MakeTransportButton("\uE893", "下一首", "next", false));
            return panel;
        }

        private Border MakeTransportButton(string glyph, string tip, string command, bool pause)
        {
            Border button = new Border();
            button.Width = 22;
            button.Height = 22;
            button.Margin = new Thickness(1, 0, 1, 0);
            button.CornerRadius = new CornerRadius(11);
            button.Background = Brushes.Transparent;
            button.Cursor = Cursors.Hand;
            button.ToolTip = tip;
            button.Tag = command;
            button.FocusVisualStyle = null;

            TextBlock icon = new TextBlock();
            icon.Text = glyph;
            icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
            icon.FontSize = 12;
            icon.Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF7));
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.IsHitTestVisible = false;
            button.Child = icon;
            icon.RenderTransformOrigin = new Point(0.5, 0.5);
            RotateTransform spin = new RotateTransform();
            icon.RenderTransform = spin;
            _transportButtons.Add(button);
            if (pause)
            {
                _pauseGlyphs.Add(icon);
                _pauseSpins.Add(spin);
            }

            button.MouseEnter += delegate
            {
                if (_transportBusy) return;
                button.Background = new SolidColorBrush(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF));
            };
            button.MouseLeave += delegate { button.Background = Brushes.Transparent; };
            button.MouseLeftButtonUp += OnTransportClick;
            return button;
        }

        private void OnTransportClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            if (_transportBusy) return;
            Border button = sender as Border;
            if (button == null) return;
            string command = button.Tag as string;
            string cmd = null;
            if (command == "prev") cmd = "previous";
            else if (command == "next") cmd = "next";
            else if (command == "pause") cmd = _showingPause ? "pause" : "resume";
            if (cmd == null) return;
            BeginTransportWait(cmd);
            if (!SendOrpheus(cmd)) EndTransportWait(false);
        }

        private void BeginTransportWait(string cmd)
        {
            _transportBusy = true;
            _transportWaitCmd = cmd;
            _transportWaitTitle = string.IsNullOrEmpty(_mediaTitle) ? NeteaseWindowTitle() : _mediaTitle;
            _transportWaitTicks = 0;
            for (int i = 0; i < _transportButtons.Count; i++)
            {
                Border button = _transportButtons[i];
                button.Cursor = Cursors.Arrow;
                button.Background = Brushes.Transparent;
                button.ToolTip = null;
                string command = button.Tag as string;
                button.Visibility = command == "pause" ? Visibility.Visible : Visibility.Collapsed;
            }
            for (int i = 0; i < _pauseGlyphs.Count; i++)
                _pauseGlyphs[i].Text = "\uE895";
            for (int i = 0; i < _pauseSpins.Count; i++)
            {
                DoubleAnimation turn = new DoubleAnimation(0, 360, new Duration(TimeSpan.FromMilliseconds(650)));
                turn.RepeatBehavior = RepeatBehavior.Forever;
                _pauseSpins[i].BeginAnimation(RotateTransform.AngleProperty, turn);
            }
            if (_transportWaitTimer == null)
            {
                _transportWaitTimer = new DispatcherTimer();
                _transportWaitTimer.Interval = TimeSpan.FromMilliseconds(200);
                _transportWaitTimer.Tick += delegate { OnTransportWait(); };
            }
            _transportWaitTimer.Stop();
            _transportWaitTimer.Start();
        }

        private void OnTransportWait()
        {
            if (!_transportBusy)
            {
                if (_transportWaitTimer != null) _transportWaitTimer.Stop();
                return;
            }
            _transportWaitTicks++;
            int elapsed = _transportWaitTicks * 200;
            bool skip = _transportWaitCmd == "previous" || _transportWaitCmd == "next";
            if (skip)
            {
                string title = NeteaseWindowTitle();
                if (!string.IsNullOrEmpty(title) && title != _transportWaitTitle)
                {
                    EndTransportWait(true);
                    return;
                }
                if (elapsed >= 4000) EndTransportWait(true);
            }
            else if (elapsed >= 2000)
            {
                EndTransportWait(true);
            }
        }

        private void EndTransportWait(bool applied)
        {
            if (!_transportBusy) return;
            string cmd = _transportWaitCmd;
            _transportBusy = false;
            _transportWaitCmd = null;
            if (_transportWaitTimer != null) _transportWaitTimer.Stop();
            for (int i = 0; i < _pauseSpins.Count; i++)
                _pauseSpins[i].BeginAnimation(RotateTransform.AngleProperty, null);
            for (int i = 0; i < _transportButtons.Count; i++)
                _transportButtons[i].Visibility = Visibility.Visible;
            if (!applied) ShowPauseIcon(_showingPause);
            else if (cmd == "pause") ShowPauseIcon(false);
            else ShowPauseIcon(true);
            for (int i = 0; i < _transportButtons.Count; i++)
            {
                Border button = _transportButtons[i];
                button.Cursor = Cursors.Hand;
                string command = button.Tag as string;
                if (command == "prev") button.ToolTip = "上一首";
                else if (command == "next") button.ToolTip = "下一首";
                if (button.IsMouseOver)
                    button.Background = new SolidColorBrush(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF));
            }
        }

        private void ShowPauseIcon(bool pause)
        {
            _showingPause = pause;
            if (_transportBusy) return;
            string glyph = pause ? "\uE769" : "\uE768";
            string tip = pause ? "暂停" : "播放";
            for (int i = 0; i < _pauseGlyphs.Count; i++)
            {
                _pauseGlyphs[i].Text = glyph;
                Border host = _pauseGlyphs[i].Parent as Border;
                if (host != null) host.ToolTip = tip;
            }
        }

        private void UpdateTransport()
        {
            bool on = !string.IsNullOrEmpty(_mediaTitle);
            Visibility state = on ? Visibility.Visible : Visibility.Collapsed;
            if (_transport != null) _transport.Visibility = state;
            if (_transportExpanded != null) _transportExpanded.Visibility = state;
            if (_countText != null)
                _countText.Visibility = on || _btRolling || _msgHold ? Visibility.Collapsed : Visibility.Visible;
            if (_caption != null)
                _caption.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
            if (_expanded) FitExpandedWidth();
        }

        private static bool IsCloudMusicRunning()
        {
            try
            {
                Process[] list = Process.GetProcessesByName("cloudmusic");
                bool running = list.Length > 0;
                for (int i = 0; i < list.Length; i++)
                {
                    try { list[i].Dispose(); } catch { }
                }
                if (running) return true;
                list = Process.GetProcessesByName("orpheus");
                running = list.Length > 0;
                for (int i = 0; i < list.Length; i++)
                {
                    try { list[i].Dispose(); } catch { }
                }
                return running;
            }
            catch
            {
                return false;
            }
        }

        private sealed class OrpheusQuiet
        {
            public int Gen;
            public IntPtr Hwnd;
            public uint Pid;
            public bool Conceal;
            public bool WasIconic;
            public long ExStyle;
            public bool AddedLayered;
        }

        private bool SendOrpheus(string cmd)
        {
            if (!IsCloudMusicRunning())
            {
                Log.Write("media cmd skipped, cloudmusic not running");
                return false;
            }
            string json = "{\"cmd\":\"" + cmd + "\"}";
            string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
            uint pid;
            IntPtr hwnd = FindCloudMusicWindow(out pid);
            OrpheusQuiet quiet = new OrpheusQuiet();
            quiet.Gen = System.Threading.Interlocked.Increment(ref _orpheusGen);
            quiet.Hwnd = hwnd;
            quiet.Pid = pid;
            quiet.WasIconic = hwnd != IntPtr.Zero && NativeMethods.IsIconic(hwnd);
            bool visible = hwnd != IntPtr.Zero && NativeMethods.IsWindowVisible(hwnd);
            quiet.Conceal = hwnd != IntPtr.Zero && (quiet.WasIconic || !visible);
            if (quiet.Conceal) CoverCloudMusic(quiet);
            bool locked = false;
            try { locked = NativeMethods.LockSetForegroundWindow(NativeMethods.LSFW_LOCK); }
            catch { locked = false; }
            try
            {
                NativeMethods.ShellExecute(IntPtr.Zero, "open", "orpheus://" + b64, null, null, 0);
                Log.Write("media cmd " + cmd);
            }
            catch (Exception ex)
            {
                Log.Write("media cmd: " + ex.Message);
                if (quiet.Conceal && quiet.Gen == _orpheusGen) UncoverCloudMusic(quiet);
                if (locked) NativeMethods.LockSetForegroundWindow(NativeMethods.LSFW_UNLOCK);
                return false;
            }
            System.Threading.Thread thread = new System.Threading.Thread(
                delegate() { HoldOrpheusQuiet(quiet, locked); });
            thread.IsBackground = true;
            thread.Start();
            return true;
        }

        private void HoldOrpheusQuiet(OrpheusQuiet quiet, bool locked)
        {
            _orpheusLive = quiet;
            try
            {
                int start = Environment.TickCount;
                int calm = 0;
                bool pressed = false;
                while (quiet.Gen == _orpheusGen && _orpheusReleaseGen != quiet.Gen)
                {
                    int elapsed = unchecked(Environment.TickCount - start);
                    if (elapsed >= 2600) break;
                    IntPtr hwnd = quiet.Hwnd;
                    if (quiet.Conceal && hwnd != IntPtr.Zero && NativeMethods.IsWindow(hwnd))
                    {
                        CoverCloudMusic(quiet);
                        bool shown = NativeMethods.IsWindowVisible(hwnd) && !NativeMethods.IsIconic(hwnd);
                        if (shown && elapsed >= 1700 && quiet.WasIconic)
                        {
                            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_MINIMIZE);
                            pressed = true;
                            calm = 0;
                        }
                        else if (pressed)
                        {
                            calm += 20;
                            if (calm >= 400 && elapsed >= 2000) break;
                        }
                    }
                    System.Threading.Thread.Sleep(20);
                }
            }
            catch (Exception ex)
            {
                Log.Write("media quiet: " + ex.Message);
            }
            finally
            {
                if (_orpheusLive == quiet) _orpheusLive = null;
                bool release = _orpheusReleaseGen == quiet.Gen;
                if (quiet.Gen == _orpheusGen)
                {
                    try
                    {
                        if (!release && quiet.Conceal && quiet.WasIconic && quiet.Hwnd != IntPtr.Zero &&
                            NativeMethods.IsWindow(quiet.Hwnd) && !NativeMethods.IsIconic(quiet.Hwnd))
                        {
                            NativeMethods.ShowWindow(quiet.Hwnd, NativeMethods.SW_MINIMIZE);
                            System.Threading.Thread.Sleep(60);
                        }
                    }
                    catch { }
                    try { if (quiet.Conceal && quiet.Gen == _orpheusGen) UncoverCloudMusic(quiet); }
                    catch { }
                    if (locked)
                    {
                        try { NativeMethods.LockSetForegroundWindow(NativeMethods.LSFW_UNLOCK); }
                        catch { }
                    }
                }
                if (release && quiet.Hwnd != IntPtr.Zero)
                {
                    IntPtr hwnd = quiet.Hwnd;
                    Dispatcher.BeginInvoke(new Action(delegate { ForceForeground(hwnd); }));
                }
            }
        }

        private static void CoverCloudMusic(OrpheusQuiet quiet)
        {
            IntPtr hwnd = quiet.Hwnd;
            if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd)) return;
            int cloak = 1;
            try { NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_CLOAK, ref cloak, 4); }
            catch { }
            try
            {
                long ex = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
                if (!quiet.AddedLayered)
                {
                    quiet.ExStyle = ex;
                    if ((ex & NativeMethods.WS_EX_LAYERED) == 0)
                    {
                        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE,
                            (IntPtr)(ex | NativeMethods.WS_EX_LAYERED));
                        quiet.AddedLayered = true;
                    }
                }
                else if ((ex & NativeMethods.WS_EX_LAYERED) == 0)
                {
                    NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE,
                        (IntPtr)(ex | NativeMethods.WS_EX_LAYERED));
                }
                NativeMethods.SetLayeredWindowAttributes(hwnd, 0, 0, NativeMethods.LWA_ALPHA);
            }
            catch { }
            CloakShadows(quiet.Pid, true);
        }

        private static void UncoverCloudMusic(OrpheusQuiet quiet)
        {
            IntPtr hwnd = quiet.Hwnd;
            CloakShadows(quiet.Pid, false);
            if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd)) return;
            try
            {
                long ex = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
                if ((ex & NativeMethods.WS_EX_LAYERED) != 0)
                    NativeMethods.SetLayeredWindowAttributes(hwnd, 0, 255, NativeMethods.LWA_ALPHA);
                if (quiet.AddedLayered)
                {
                    NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, (IntPtr)quiet.ExStyle);
                    NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE |
                        NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE |
                        NativeMethods.SWP_FRAMECHANGED);
                }
            }
            catch { }
            int cloak = 0;
            try { NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_CLOAK, ref cloak, 4); }
            catch { }
        }

        private static void CloakShadows(uint pid, bool on)
        {
            if (pid == 0) return;
            int cloak = on ? 1 : 0;
            try
            {
                NativeMethods.EnumWindows(delegate(IntPtr h, IntPtr l)
                {
                    uint owner;
                    NativeMethods.GetWindowThreadProcessId(h, out owner);
                    if (owner != pid) return true;
                    StringBuilder cls = new StringBuilder(64);
                    NativeMethods.GetClassName(h, cls, 64);
                    if (cls.ToString() == "OrpheusShadow")
                    {
                        try { NativeMethods.DwmSetWindowAttribute(h, NativeMethods.DWMWA_CLOAK, ref cloak, 4); }
                        catch { }
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
        }

        private static IntPtr FindCloudMusicWindow(out uint pid)
        {
            pid = 0;
            IntPtr found = IntPtr.Zero;
            uint foundPid = 0;
            try
            {
                Process[] list = Process.GetProcessesByName("cloudmusic");
                var pids = new System.Collections.Generic.HashSet<uint>();
                for (int i = 0; i < list.Length; i++)
                {
                    pids.Add((uint)list[i].Id);
                    try { list[i].Dispose(); } catch { }
                }
                NativeMethods.EnumWindows(delegate(IntPtr h, IntPtr l)
                {
                    uint owner;
                    NativeMethods.GetWindowThreadProcessId(h, out owner);
                    if (!pids.Contains(owner)) return true;
                    StringBuilder cls = new StringBuilder(64);
                    NativeMethods.GetClassName(h, cls, 64);
                    if (cls.ToString() == "OrpheusBrowserHost")
                    {
                        found = h;
                        foundPid = owner;
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                Log.Write("media hwnd: " + ex.Message);
            }
            pid = foundPid;
            return found;
        }

        private sealed class QuietZone
        {
            public FrameworkElement[] Targets;
            public Func<bool> Enabled;
            public Action Click;
        }

        private readonly List<QuietZone> _quietZones = new List<QuietZone>();

        private void AddQuietZone(Func<bool> enabled, Action click, params FrameworkElement[] targets)
        {
            QuietZone zone = new QuietZone();
            zone.Targets = targets;
            zone.Enabled = enabled;
            zone.Click = click;
            _quietZones.Add(zone);
        }

        private void RegisterQuietZones()
        {
            AddQuietZone(MediaQuiet, OpenCloudMusic, _coverHost, _brandText);
            AddQuietZone(MediaQuiet, null, _transport);
            AddQuietZone(MediaQuiet, null, _transportExpanded);
            AddQuietZone(MessageNameQuiet, OpenLatestMessage, _brandText);
            AddQuietZone(MessageQuiet, null, _msgHost);
        }

        private bool MediaQuiet()
        {
            return !string.IsNullOrEmpty(_mediaTitle);
        }

        private QuietZone QuietZoneAt(Point islandPoint)
        {
            QuietZone found = null;
            for (int i = 0; i < _quietZones.Count; i++)
            {
                QuietZone zone = _quietZones[i];
                if (zone.Enabled != null && !zone.Enabled()) continue;
                Rect rect;
                if (!TryQuietRect(zone, out rect)) continue;
                if (rect.Contains(islandPoint)) found = zone;
            }
            return found;
        }

        private static bool IsBranchHitVisible(DependencyObject node)
        {
            while (node != null)
            {
                UIElement element = node as UIElement;
                if (element != null && !element.IsHitTestVisible) return false;
                node = VisualTreeHelper.GetParent(node);
            }
            return true;
        }

        private bool TryQuietRect(QuietZone zone, out Rect rect)
        {
            rect = Rect.Empty;
            if (zone.Targets == null || _island == null) return false;
            bool any = false;
            double left = 0;
            double top = 0;
            double right = 0;
            double bottom = 0;
            for (int i = 0; i < zone.Targets.Length; i++)
            {
                FrameworkElement target = zone.Targets[i];
                if (target == null || !target.IsVisible || !IsBranchHitVisible(target)) continue;
                if (target.ActualWidth <= 0 || target.ActualHeight <= 0) continue;
                try
                {
                    Point origin = target.TranslatePoint(new Point(0, 0), _island);
                    double l = origin.X;
                    double t = origin.Y;
                    double r = origin.X + target.ActualWidth;
                    double b = origin.Y + target.ActualHeight;
                    if (!any || l < left) left = l;
                    if (!any || t < top) top = t;
                    if (!any || r > right) right = r;
                    if (!any || b > bottom) bottom = b;
                    any = true;
                }
                catch { }
            }
            if (!any || right <= left || bottom <= top) return false;
            double padY = 4;
            rect = new Rect(left, top - padY, right - left, (bottom - top) + padY * 2);
            return true;
        }

        private void OpenCloudMusic()
        {
            _orpheusReleaseGen = _orpheusGen;
            try { NativeMethods.LockSetForegroundWindow(NativeMethods.LSFW_UNLOCK); }
            catch { }
            OrpheusQuiet live = _orpheusLive;
            if (live != null && live.Gen == _orpheusGen && live.Conceal)
            {
                try { UncoverCloudMusic(live); }
                catch { }
            }
            uint pid;
            IntPtr hwnd = FindCloudMusicWindow(out pid);
            if (hwnd == IntPtr.Zero) return;
            ForceForeground(hwnd);
            Log.Write("media open");
        }

        private void StartBluetoothWatch()
        {
            try
            {
                string selector =
                    "System.Devices.Aep.ProtocolId:=\"{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}\""
                    + " OR System.Devices.Aep.ProtocolId:=\"{bb7bb05e-5972-42b5-94fc-76eaa7084d49}\"";
                string[] extra = new string[] { "System.Devices.Aep.IsConnected" };
                _btWatcher = Windows.Devices.Enumeration.DeviceInformation.CreateWatcher(
                    selector, extra, Windows.Devices.Enumeration.DeviceInformationKind.AssociationEndpoint);
                _btWatcher.Added += OnBluetoothAdded;
                _btWatcher.Updated += OnBluetoothUpdated;
                _btWatcher.Removed += OnBluetoothRemoved;
                _btWatcher.EnumerationCompleted += OnBluetoothEnumerated;
                _btWatcher.Stopped += OnBluetoothStopped;
                _btWatcher.Start();
                Log.Write("bluetooth watch " + _btWatcher.Status);
            }
            catch (Exception ex)
            {
                Log.Write("bluetooth watch: " + ex.Message);
            }
        }

        private void OnBluetoothAdded(Windows.Devices.Enumeration.DeviceWatcher sender,
            Windows.Devices.Enumeration.DeviceInformation info)
        {
            if (info == null) return;
            bool connected;
            try { connected = ReadBluetoothConnected(info.Properties); }
            catch (Exception ex)
            {
                Log.Write("bluetooth added: " + ex.Message);
                return;
            }
            string id = info.Id;
            string name = CleanBluetoothName(info.Name);
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _btConnected[id] = connected;
                if (!string.IsNullOrEmpty(name)) _btNames[id] = name;
                if (_btReady && connected) ShowBluetoothToast(id, name);
            }));
        }

        private void OnBluetoothUpdated(Windows.Devices.Enumeration.DeviceWatcher sender,
            Windows.Devices.Enumeration.DeviceInformationUpdate update)
        {
            if (update == null) return;
            bool hasConnected = false;
            bool connected = false;
            object value;
            if (update.Properties != null &&
                update.Properties.TryGetValue("System.Devices.Aep.IsConnected", out value) &&
                value is bool)
            {
                hasConnected = true;
                connected = (bool)value;
            }
            if (!hasConnected) return;
            string id = update.Id;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                bool was;
                _btConnected.TryGetValue(id, out was);
                _btConnected[id] = connected;
                if (_btReady && connected && !was)
                {
                    string name;
                    _btNames.TryGetValue(id, out name);
                    ShowBluetoothToast(id, name);
                }
            }));
        }

        private void OnBluetoothRemoved(Windows.Devices.Enumeration.DeviceWatcher sender,
            Windows.Devices.Enumeration.DeviceInformationUpdate update)
        {
            if (update == null) return;
            string id = update.Id;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _btConnected.Remove(id);
                _btNames.Remove(id);
            }));
        }

        private void OnBluetoothEnumerated(Windows.Devices.Enumeration.DeviceWatcher sender, object args)
        {
            Log.Write("bluetooth enumerated");
            Dispatcher.BeginInvoke(new Action(delegate { _btReady = true; }));
        }

        private void OnBluetoothStopped(Windows.Devices.Enumeration.DeviceWatcher sender, object args)
        {
            Log.Write("bluetooth stopped");
        }

        private static bool ReadBluetoothConnected(IReadOnlyDictionary<string, object> props)
        {
            object value;
            if (props != null &&
                props.TryGetValue("System.Devices.Aep.IsConnected", out value) &&
                value is bool)
                return (bool)value;
            return false;
        }

        private static string CleanBluetoothName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            name = name.Trim();
            if (name.Length == 0) return null;
            if (name.IndexOf("适配器", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (name.IndexOf("Adapter", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (name.IndexOf("枚举", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (name.IndexOf("Enumerator", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (string.Equals(name, "Bluetooth", StringComparison.OrdinalIgnoreCase)) return null;
            return name;
        }

        private void ShowBluetoothToast(string id, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                _btNames.TryGetValue(id, out name);
            }
            name = CleanBluetoothName(name);
            if (string.IsNullOrEmpty(name)) return;
            DateTime last;
            if (_btToastAt.TryGetValue(id, out last) && (DateTime.UtcNow - last).TotalSeconds < 8)
                return;
            _btToastAt[id] = DateTime.UtcNow;
            _btToastName = name;
            _btActive = true;
            _btRolling = true;
            _btLeaving = false;
            int gen = ++_btGen;
            PresentBluetoothToast();
            if (_btTimer == null)
            {
                _btTimer = new DispatcherTimer();
                _btTimer.Interval = TimeSpan.FromMilliseconds(2400);
            }
            _btTimer.Stop();
            _btTimer.Tick -= OnBluetoothToastTick;
            _btTimer.Tick += OnBluetoothToastTick;
            _btTimer.Tag = gen;
            _btTimer.Start();
            Log.Write("bluetooth connected: " + name);
        }

        private void OnBluetoothToastTick(object sender, EventArgs e)
        {
            DispatcherTimer timer = sender as DispatcherTimer;
            if (timer != null) timer.Stop();
            int gen = timer != null && timer.Tag is int ? (int)timer.Tag : 0;
            if (gen != _btGen) return;
            EndBluetoothToast();
        }

        private void PresentBluetoothToast()
        {
            if (_brandText == null || _btGlyph == null || _btLabel == null) return;
            string name = string.IsNullOrEmpty(_btToastName) ? "蓝牙设备" : _btToastName;
            _brandMark.Visibility = Visibility.Collapsed;
            _coverHost.Visibility = Visibility.Collapsed;
            _btGlyph.Visibility = Visibility.Visible;
            _btLabel.Text = name;
            _btLabel.ToolTip = "已连接 " + name;
            if (_countText != null) _countText.Visibility = Visibility.Collapsed;
            if (_expanded && _caption != null) _caption.Text = "蓝牙已连接";
            ApplyCollapsedWidth();
            if (_btShownGen == _btGen) return;
            _btShownGen = _btGen;
            _btScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _btScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            DoubleAnimation pop = new DoubleAnimation(0.2, 1,
                new Duration(TimeSpan.FromMilliseconds(420)));
            pop.EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.55 };
            _btScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            _btScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            _btGlyph.BeginAnimation(UIElement.OpacityProperty, null);
            DoubleAnimation fade = new DoubleAnimation(0.2, 1,
                new Duration(TimeSpan.FromMilliseconds(420)));
            fade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            _btGlyph.BeginAnimation(UIElement.OpacityProperty, fade);
            RollBluetoothText(true, _btGen);
        }

        private void EndBluetoothToast()
        {
            if (!_btRolling || _btLeaving) return;
            _btLeaving = true;
            int gen = _btGen;
            if (_btGlyph != null)
            {
                _btGlyph.BeginAnimation(UIElement.OpacityProperty, null);
                DoubleAnimation fade = new DoubleAnimation(_btGlyph.Opacity, 0,
                    new Duration(TimeSpan.FromMilliseconds(500)));
                fade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut };
                _btGlyph.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            if (_btScale != null)
            {
                _btScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _btScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                DoubleAnimation shrink = new DoubleAnimation(1, 0.72,
                    new Duration(TimeSpan.FromMilliseconds(500)));
                shrink.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut };
                _btScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
                _btScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
            }
            RollBluetoothText(false, gen);
        }

        private void RollBluetoothText(bool inward, int gen)
        {
            if (_brandText == null || _btLabel == null || _brandShift == null || _btShift == null)
            {
                if (!inward) FinishBluetoothToast(gen);
                return;
            }
            double travel = CollapsedH;
            if (_brandSlot != null && _brandSlot.ActualHeight > 8)
                travel = _brandSlot.ActualHeight;

            _brandShift.BeginAnimation(TranslateTransform.YProperty, null);
            _btShift.BeginAnimation(TranslateTransform.YProperty, null);
            _brandText.BeginAnimation(UIElement.OpacityProperty, null);
            _btLabel.BeginAnimation(UIElement.OpacityProperty, null);

            Duration dur = new Duration(TimeSpan.FromMilliseconds(500));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseInOut;
            ease.Freeze();

            _brandText.Visibility = Visibility.Visible;
            _btLabel.Visibility = Visibility.Visible;

            double brandFrom = inward ? 0 : travel;
            double brandTo = inward ? travel : 0;
            double btFrom = inward ? -travel : 0;
            double btTo = inward ? 0 : -travel;
            double brandOpFrom = inward ? 1 : 0;
            double brandOpTo = inward ? 0 : 1;
            double btOpFrom = inward ? 0 : 1;
            double btOpTo = inward ? 1 : 0;

            _brandShift.Y = brandFrom;
            _btShift.Y = btFrom;
            _brandText.Opacity = brandOpFrom;
            _btLabel.Opacity = btOpFrom;

            DoubleAnimation brandY = new DoubleAnimation(brandFrom, brandTo, dur);
            brandY.EasingFunction = ease;
            DoubleAnimation brandOp = new DoubleAnimation(brandOpFrom, brandOpTo, dur);
            brandOp.EasingFunction = ease;
            DoubleAnimation btY = new DoubleAnimation(btFrom, btTo, dur);
            btY.EasingFunction = ease;
            DoubleAnimation btOp = new DoubleAnimation(btOpFrom, btOpTo, dur);
            btOp.EasingFunction = ease;
            if (!inward)
            {
                btOp.Completed += delegate(object sender, EventArgs e)
                {
                    Clock clock = sender as Clock;
                    if (clock != null && clock.CurrentState != ClockState.Filling) return;
                    FinishBluetoothToast(gen);
                };
            }

            _brandShift.BeginAnimation(TranslateTransform.YProperty, brandY);
            _brandText.BeginAnimation(UIElement.OpacityProperty, brandOp);
            _btShift.BeginAnimation(TranslateTransform.YProperty, btY);
            _btLabel.BeginAnimation(UIElement.OpacityProperty, btOp);
        }

        private void FinishBluetoothToast(int gen)
        {
            if (gen != _btGen) return;
            _btActive = false;
            _btRolling = false;
            _btLeaving = false;
            if (_btGlyph != null)
            {
                _btGlyph.BeginAnimation(UIElement.OpacityProperty, null);
                _btGlyph.Opacity = 1;
                _btGlyph.Visibility = Visibility.Collapsed;
            }
            if (_btScale != null)
            {
                _btScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                _btScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                _btScale.ScaleX = 1;
                _btScale.ScaleY = 1;
            }
            if (_btShift != null)
            {
                _btShift.BeginAnimation(TranslateTransform.YProperty, null);
                _btShift.Y = 0;
            }
            if (_btLabel != null)
            {
                _btLabel.BeginAnimation(UIElement.OpacityProperty, null);
                _btLabel.Opacity = 0;
                _btLabel.Visibility = Visibility.Collapsed;
            }
            if (_brandShift != null)
            {
                _brandShift.BeginAnimation(TranslateTransform.YProperty, null);
                _brandShift.Y = 0;
            }
            if (_brandText != null)
            {
                _brandText.BeginAnimation(UIElement.OpacityProperty, null);
                _brandText.Opacity = 1;
            }
            if (_expanded && _caption != null && _caption.Text == "蓝牙已连接")
                _caption.Text = "点击切换";
            if (!string.IsNullOrEmpty(_mediaTitle))
            {
                if (_brandText != null)
                {
                    _brandText.Text = _mediaTitle;
                    _brandText.ToolTip = _mediaTitle;
                }
                if (_mediaHasCover)
                {
                    _coverHost.Visibility = Visibility.Visible;
                    _brandMark.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _coverHost.Visibility = Visibility.Collapsed;
                    _brandMark.Visibility = Visibility.Visible;
                }
            }
            else if (_brandText != null)
            {
                _brandText.Text = "lsle岛";
                _brandText.ToolTip = null;
                if (_coverHost != null) _coverHost.Visibility = Visibility.Collapsed;
                if (_brandMark != null) _brandMark.Visibility = Visibility.Visible;
            }
            if (_countText != null)
            {
                bool mediaOn = _transport != null && _transport.Visibility == Visibility.Visible;
                _countText.Visibility = mediaOn || _msgHold ? Visibility.Collapsed : Visibility.Visible;
                if (!mediaOn)
                {
                    int count = _apps == null ? 0 : _apps.Count;
                    _countText.Text = count == 0 ? "就绪" : count + " 个应用";
                }
            }
            ApplyCollapsedWidth();
            if (_msgHold) PresentMessageChrome(false);
        }

        private bool MessageQuiet()
        {
            return _msgHold && _msgHost != null;
        }

        private bool MessageNameQuiet()
        {
            return _msgHold && !_btActive && string.IsNullOrEmpty(_mediaTitle);
        }

        private double MessageChipWidth()
        {
            if (!_msgHold || _msgAlerts.Count == 0) return 0;
            return _msgAlerts.Count * 24;
        }

        private void StartMessageWatch()
        {
            try
            {
                HwndSourceParameters parameters = new HwndSourceParameters("lsle-msg");
                parameters.WindowStyle = unchecked((int)0x80000000);
                parameters.ExtendedWindowStyle = 0x00000080 | 0x08000000;
                parameters.Width = 0;
                parameters.Height = 0;
                parameters.PositionX = 0;
                parameters.PositionY = 0;
                _msgHook = new HwndSource(parameters);
                _msgHook.AddHook(OnMessageHook);
                _shellHookMsg = NativeMethods.RegisterWindowMessage("SHELLHOOK");
                if (_shellHookMsg == 0 || !NativeMethods.RegisterShellHookWindow(_msgHook.Handle))
                    Log.Write("message watch failed");
                else
                    Log.Write("message watch");
                _msgTimer = new DispatcherTimer();
                _msgTimer.Interval = TimeSpan.FromMilliseconds(250);
                _msgTimer.Tick += OnMessageTick;
                Closed += delegate { StopMessageWatch(); };
                StartQqToastWatch();
            }
            catch (Exception ex)
            {
                Log.Write("message watch: " + ex.Message);
            }
        }

        private void StopMessageWatch()
        {
            if (_msgTimer != null) _msgTimer.Stop();
            if (_qqTimer != null) _qqTimer.Stop();
            if (_msgHook != null)
            {
                try { NativeMethods.DeregisterShellHookWindow(_msgHook.Handle); }
                catch { }
                _msgHook.RemoveHook(OnMessageHook);
                _msgHook.Dispose();
                _msgHook = null;
            }
        }

        private IntPtr OnMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (_shellHookMsg != 0 && msg == (int)_shellHookMsg && wParam.ToInt32() == NativeMethods.HSHELL_FLASH)
                NoteMessageFlash(lParam);
            return IntPtr.Zero;
        }

        private void NoteMessageFlash(IntPtr hwnd)
        {
            try
            {
                if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd)) return;
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return;
                string label = WindowScanner.MessengerLabel(ProcessNameOf(pid));
                if (string.IsNullOrEmpty(label)) return;
                RaiseMessage(label, pid, hwnd, ProcessPath(pid), ProcessNameOf(pid));
            }
            catch (Exception ex)
            {
                Log.Write("message flash: " + ex.Message);
            }
        }

        private void RaiseMessage(string label, uint pid, IntPtr hwnd, string exe, string processName)
        {
            if (string.IsNullOrEmpty(label)) return;
            DateTime now = DateTime.UtcNow;
            DateTime last;
            if (_msgBurst.TryGetValue(label, out last) && (now - last).TotalSeconds < 5)
                return;
            _msgBurst[label] = now;
            if (MessengerIsOpen(label))
            {
                StopFlash(hwnd);
                DismissMessage(label);
                return;
            }
            MsgAlert alert;
            if (!_msgAlerts.TryGetValue(label, out alert))
            {
                alert = new MsgAlert();
                alert.Name = label;
                _msgAlerts[label] = alert;
            }
            alert.ProcessName = processName;
            alert.Pid = pid;
            alert.Hwnd = hwnd;
            alert.ExePath = exe;
            alert.UntilUtc = now.AddMilliseconds(3500);
            if (alert.Icon == null)
                alert.Icon = _icons.Load(exe, label);
            _msgLatest = label;
            _msgHold = true;
            Log.Write("message " + label);
            PresentMessageChrome(true);
            if (_msgTimer != null && !_msgTimer.IsEnabled) _msgTimer.Start();
        }

        private void StartQqToastWatch()
        {
            _qqTimer = new DispatcherTimer(DispatcherPriority.Background);
            _qqTimer.Interval = TimeSpan.FromSeconds(2);
            _qqTimer.Tick += delegate { PollQqToasts(); };
            _qqTimer.Start();
            PollQqToasts();
        }

        private void PollQqToasts()
        {
            if (_qqToastBusy) return;
            _qqToastBusy = true;
            try
            {
                Windows.UI.Notifications.Management.UserNotificationListener listener =
                    Windows.UI.Notifications.Management.UserNotificationListener.Current;
                if (!_qqAccessAsked)
                {
                    _qqAccessAsked = true;
                    Windows.Foundation.IAsyncOperation<Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus> access =
                        listener.RequestAccessAsync();
                    access.Completed = OnQqAccess;
                    return;
                }
                if (!_qqAccessOk)
                {
                    _qqToastBusy = false;
                    return;
                }
                Windows.Foundation.IAsyncOperation<System.Collections.Generic.IReadOnlyList<Windows.UI.Notifications.UserNotification>> op =
                    listener.GetNotificationsAsync(Windows.UI.Notifications.NotificationKinds.Toast);
                op.Completed = OnQqToasts;
            }
            catch (Exception ex)
            {
                _qqToastBusy = false;
                if (_qqTimer != null) _qqTimer.Stop();
                Log.Write("qq toast: " + ex.Message);
            }
        }

        private void OnQqAccess(
            Windows.Foundation.IAsyncOperation<Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus> op,
            AsyncStatus status)
        {
            Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus access =
                Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Denied;
            try
            {
                if (status == AsyncStatus.Completed)
                    access = op.GetResults();
            }
            catch (Exception ex)
            {
                Log.Write("qq toast access: " + ex.Message);
            }
            bool allowed = access == Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Allowed;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _qqToastBusy = false;
                _qqAccessOk = allowed;
                if (!allowed)
                {
                    if (_qqTimer != null) _qqTimer.Stop();
                    Log.Write("qq toast denied");
                    return;
                }
                Log.Write("qq toast allowed");
                PollQqToasts();
            }));
        }

        private void OnQqToasts(
            Windows.Foundation.IAsyncOperation<System.Collections.Generic.IReadOnlyList<Windows.UI.Notifications.UserNotification>> op,
            AsyncStatus status)
        {
            List<string> fresh = new List<string>();
            try
            {
                if (status == AsyncStatus.Completed)
                {
                    System.Collections.Generic.IReadOnlyList<Windows.UI.Notifications.UserNotification> list = op.GetResults();
                    if (list != null)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            Windows.UI.Notifications.UserNotification note = list[i];
                            if (note == null || !IsQqNotification(note)) continue;
                            string key = note.Id.ToString(CultureInfo.InvariantCulture);
                            try
                            {
                                System.DateTimeOffset created = note.CreationTime;
                                key = key + ":" + created.UtcTicks.ToString(CultureInfo.InvariantCulture);
                            }
                            catch { }
                            if (_qqToastSeen.Contains(key)) continue;
                            _qqToastSeen.Add(key);
                            if (_qqToastReady) fresh.Add(key);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("qq toast read: " + ex.Message);
            }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _qqToastBusy = false;
                if (_qqToastSeen.Count > 400) _qqToastSeen.Clear();
                if (!_qqToastReady)
                {
                    _qqToastReady = true;
                    Log.Write("qq toast ready");
                    return;
                }
                if (fresh.Count == 0) return;
                uint pid;
                string exe;
                IntPtr hwnd;
                ReadQqProcess(out pid, out exe, out hwnd);
                RaiseMessage("QQ", pid, hwnd, exe, "QQ");
            }));
        }

        private static bool IsQqNotification(Windows.UI.Notifications.UserNotification note)
        {
            Windows.ApplicationModel.AppInfo info = null;
            try { info = note.AppInfo; }
            catch { return false; }
            if (info == null) return false;
            string name = null;
            string aumid = null;
            try
            {
                if (info.DisplayInfo != null) name = info.DisplayInfo.DisplayName;
            }
            catch { }
            try { aumid = info.AppUserModelId; }
            catch { }
            if (!string.IsNullOrEmpty(name) && string.Equals(name.Trim(), "QQ", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.IsNullOrEmpty(aumid)) return false;
            if (aumid.IndexOf("QQMusic", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (aumid.IndexOf("QQBrowser", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (aumid.IndexOf("QQPlayer", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (aumid.IndexOf("QQLive", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (string.Equals(aumid, "QQ", StringComparison.OrdinalIgnoreCase)) return true;
            if (aumid.IndexOf("Tencent.QQ", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (aumid.IndexOf("QQNT", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (aumid.EndsWith(".QQ", StringComparison.OrdinalIgnoreCase)) return true;
            if (aumid.EndsWith("!QQ", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void ReadQqProcess(out uint pid, out string exe, out IntPtr hwnd)
        {
            pid = 0;
            exe = null;
            hwnd = IntPtr.Zero;
            string[] names = new string[] { "QQ", "QQEX" };
            for (int n = 0; n < names.Length; n++)
            {
                Process[] list;
                try { list = Process.GetProcessesByName(names[n]); }
                catch { continue; }
                for (int i = 0; i < list.Length; i++)
                {
                    try
                    {
                        if (pid == 0)
                        {
                            pid = (uint)list[i].Id;
                            hwnd = list[i].MainWindowHandle;
                            try
                            {
                                ProcessModule module = list[i].MainModule;
                                if (module != null) exe = module.FileName;
                            }
                            catch { }
                        }
                    }
                    catch { }
                    finally
                    {
                        try { list[i].Dispose(); }
                        catch { }
                    }
                }
                if (pid != 0) return;
            }
        }

        private void OnMessageTick(object sender, EventArgs e)
        {
            if (_msgAlerts.Count == 0)
            {
                if (_msgTimer != null) _msgTimer.Stop();
                return;
            }
            List<string> gone = new List<string>();
            DateTime now = DateTime.UtcNow;
            foreach (KeyValuePair<string, MsgAlert> pair in _msgAlerts)
            {
                if (!_msgMotion && MessengerIsOpen(pair.Key))
                {
                    StopFlash(pair.Value.Hwnd);
                    gone.Add(pair.Key);
                }
                else if (now >= pair.Value.UntilUtc)
                {
                    gone.Add(pair.Key);
                }
            }
            if (gone.Count == 0) return;
            for (int i = 0; i < gone.Count; i++)
                _msgAlerts.Remove(gone[i]);
            if (_msgAlerts.Count == 0) EndMessageChrome();
            else PresentMessageChrome(false);
        }

        private void DismissMessage(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            _msgAlerts.Remove(name);
            if (_msgAlerts.Count == 0) EndMessageChrome();
            else PresentMessageChrome(false);
        }

        private void PresentMessageChrome(bool animateName)
        {
            if (_msgHost == null) return;
            if (_msgAlerts.Count == 0)
            {
                EndMessageChrome();
                return;
            }
            _msgExitGen++;
            _msgLeaving = false;
            _msgHold = true;
            ResetMessageHost();
            if (_brandText != null) _brandText.CacheMode = null;
            _msgHost.Children.Clear();
            _msgHost.Visibility = Visibility.Visible;
            List<MsgAlert> list = new List<MsgAlert>(_msgAlerts.Values);
            list.Sort(delegate(MsgAlert a, MsgAlert b) { return a.UntilUtc.CompareTo(b.UntilUtc); });
            if (string.IsNullOrEmpty(_msgLatest) || !_msgAlerts.ContainsKey(_msgLatest))
                _msgLatest = list[list.Count - 1].Name;
            for (int i = 0; i < list.Count; i++)
            {
                MsgAlert alert = list[i];
                Border chip = new Border();
                chip.Width = 18;
                chip.Height = 18;
                chip.Margin = new Thickness(6, 0, 0, 0);
                chip.Background = Brushes.Transparent;
                chip.Cursor = Cursors.Hand;
                chip.ToolTip = "打开" + alert.Name;
                chip.Tag = alert.Name;
                chip.VerticalAlignment = VerticalAlignment.Center;
                Image image = new Image();
                image.Width = 18;
                image.Height = 18;
                image.Stretch = Stretch.Uniform;
                image.Source = alert.Icon;
                image.IsHitTestVisible = false;
                chip.Child = image;
                chip.MouseLeftButtonUp += OnMessageChipClick;
                _msgHost.Children.Add(chip);
            }
            if (_countText != null && string.IsNullOrEmpty(_mediaTitle))
                _countText.Visibility = Visibility.Collapsed;
            bool slideName = false;
            if (!_btActive && string.IsNullOrEmpty(_mediaTitle))
                slideName = ShowMessageName(_msgLatest, animateName);
            bool slideIcon = animateName && _msgHost.Children.Count > 0;
            if (slideIcon)
            {
                _msgHost.Opacity = 0;
                ScaleTransform hostScale = _msgHost.RenderTransform as ScaleTransform;
                if (hostScale != null)
                {
                    hostScale.ScaleX = 0.86;
                    hostScale.ScaleY = 0.86;
                }
            }
            ApplyCollapsedWidth(false);
            if (slideName || slideIcon)
                QueueMessageEnter(slideName, slideIcon);
        }

        private bool ShowMessageName(string name, bool animate)
        {
            if (_brandText == null || string.IsNullOrEmpty(name)) return false;
            bool changed = _msgShownName != name || _brandText.Text != name;
            _msgShownName = name;
            _brandText.CacheMode = null;
            _brandText.Text = name;
            _brandText.ToolTip = "打开" + name;
            if (!animate || !changed || _brandShift == null) return false;
            Handoff(_brandShift, TranslateTransform.YProperty);
            Handoff(_brandText, UIElement.OpacityProperty);
            _brandShift.Y = -16;
            _brandText.Opacity = 0;
            return true;
        }

        private void QueueMessageEnter(bool slideName, bool slideIcon)
        {
            int gen = _msgExitGen;
            _msgMotion = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                if (gen != _msgExitGen || _msgLeaving)
                {
                    if (gen == _msgExitGen) _msgMotion = false;
                    return;
                }
                if (slideName) SlideBrand(-16, 0, 0, 1, gen, false);
                if (slideIcon) SlideMessageIcon(gen);
            }));
        }

        private void SlideBrand(double fromY, double toY, double fromOpacity, double toOpacity, int gen, bool releaseCache)
        {
            if (_brandText == null || _brandShift == null) return;
            _brandShift.Y = fromY;
            _brandText.Opacity = fromOpacity;
            Duration dur = new Duration(TimeSpan.FromMilliseconds(460));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseInOut;
            ease.Freeze();
            DoubleAnimation y = new DoubleAnimation(fromY, toY, dur);
            y.EasingFunction = ease;
            DoubleAnimation op = new DoubleAnimation(fromOpacity, toOpacity, dur);
            op.EasingFunction = ease;
            op.Completed += delegate(object sender, EventArgs e)
            {
                Clock clock = sender as Clock;
                if (clock != null && clock.CurrentState != ClockState.Filling) return;
                if (gen != _msgExitGen) return;
                if (!releaseCache)
                {
                    _msgMotion = false;
                    return;
                }
                DispatcherTimer timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(140);
                timer.Tick += delegate
                {
                    timer.Stop();
                    if (gen != _msgExitGen || _brandText == null) return;
                    Handoff(_brandShift, TranslateTransform.YProperty);
                    Handoff(_brandText, UIElement.OpacityProperty);
                    _brandText.CacheMode = null;
                    _msgMotion = false;
                };
                timer.Start();
            };
            _brandShift.BeginAnimation(TranslateTransform.YProperty, y);
            _brandText.BeginAnimation(UIElement.OpacityProperty, op);
        }

        private void SlideMessageIcon(int gen)
        {
            if (_msgHost == null || _msgHost.Children.Count == 0) return;
            Duration dur = new Duration(TimeSpan.FromMilliseconds(460));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseInOut;
            ease.Freeze();
            DoubleAnimation fade = new DoubleAnimation(0, 1, dur);
            fade.EasingFunction = ease;
            fade.Completed += delegate(object sender, EventArgs e)
            {
                Clock clock = sender as Clock;
                if (clock != null && clock.CurrentState != ClockState.Filling) return;
                if (gen != _msgExitGen) return;
                _msgMotion = false;
            };
            _msgHost.BeginAnimation(UIElement.OpacityProperty, fade);
            ScaleTransform scale = _msgHost.RenderTransform as ScaleTransform;
            if (scale == null) return;
            DoubleAnimation sx = new DoubleAnimation(0.86, 1, dur);
            sx.EasingFunction = ease;
            DoubleAnimation sy = new DoubleAnimation(0.86, 1, dur);
            sy.EasingFunction = ease;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
        }

        private void EndMessageChrome()
        {
            if (_msgLeaving) return;
            if (_msgTimer != null) _msgTimer.Stop();
            bool slideName = !_btActive && string.IsNullOrEmpty(_mediaTitle) &&
                _brandText != null && _brandShift != null && _msgShownName != null;
            bool slideIcon = _msgHost != null && _msgHost.Visibility == Visibility.Visible &&
                _msgHost.Children.Count > 0;
            if (!slideName && !slideIcon)
            {
                FinishMessageChrome();
                return;
            }
            _msgLeaving = true;
            _msgMotion = true;
            int gen = ++_msgExitGen;
            Duration dur = new Duration(TimeSpan.FromMilliseconds(460));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseInOut;
            ease.Freeze();
            bool hooked = false;
            if (slideName)
            {
                Handoff(_brandShift, TranslateTransform.YProperty);
                Handoff(_brandText, UIElement.OpacityProperty);
                _brandText.CacheMode = null;
                double fromY = _brandShift.Y;
                DoubleAnimation y = new DoubleAnimation(fromY, fromY - 16, dur);
                y.EasingFunction = ease;
                DoubleAnimation op = new DoubleAnimation(_brandText.Opacity, 0, dur);
                op.EasingFunction = ease;
                op.Completed += delegate(object sender, EventArgs e)
                {
                    Clock clock = sender as Clock;
                    if (clock != null && clock.CurrentState != ClockState.Filling) return;
                    if (gen != _msgExitGen) return;
                    FinishMessageChrome();
                };
                hooked = true;
                _brandShift.BeginAnimation(TranslateTransform.YProperty, y);
                _brandText.BeginAnimation(UIElement.OpacityProperty, op);
            }
            if (slideIcon)
            {
                _msgHost.IsHitTestVisible = false;
                Handoff(_msgHost, UIElement.OpacityProperty);
                ScaleTransform scale = _msgHost.RenderTransform as ScaleTransform;
                if (scale != null)
                {
                    Handoff(scale, ScaleTransform.ScaleXProperty);
                    Handoff(scale, ScaleTransform.ScaleYProperty);
                }
                CacheMotion(_msgHost);
                DoubleAnimation fade = new DoubleAnimation(_msgHost.Opacity, 0, dur);
                fade.EasingFunction = ease;
                if (!hooked)
                {
                    fade.Completed += delegate(object sender, EventArgs e)
                    {
                        Clock clock = sender as Clock;
                        if (clock != null && clock.CurrentState != ClockState.Filling) return;
                        if (gen != _msgExitGen) return;
                        FinishMessageChrome();
                    };
                }
                _msgHost.BeginAnimation(UIElement.OpacityProperty, fade);
                if (scale != null)
                {
                    DoubleAnimation sx = new DoubleAnimation(scale.ScaleX, 0.86, dur);
                    sx.EasingFunction = ease;
                    DoubleAnimation sy = new DoubleAnimation(scale.ScaleY, 0.86, dur);
                    sy.EasingFunction = ease;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
            }
        }

        private static void Handoff(DependencyObject target, DependencyProperty property)
        {
            IAnimatable anim = target as IAnimatable;
            if (anim == null) return;
            object value = target.GetValue(property);
            anim.BeginAnimation(property, null);
            target.SetValue(property, value);
        }

        private static void CacheMotion(UIElement element)
        {
            if (element == null || element.CacheMode != null) return;
            double scale = 1;
            try
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(element);
                if (dpi.PixelsPerDip > 0) scale = dpi.PixelsPerDip;
            }
            catch { }
            BitmapCache cache = new BitmapCache(scale);
            cache.EnableClearType = false;
            element.CacheMode = cache;
        }

        private void ResetMessageHost()
        {
            if (_msgHost == null) return;
            _msgHost.BeginAnimation(UIElement.OpacityProperty, null);
            _msgHost.Opacity = 1;
            _msgHost.IsHitTestVisible = true;
            _msgHost.CacheMode = null;
            ScaleTransform scale = _msgHost.RenderTransform as ScaleTransform;
            if (scale == null) return;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }

        private void FinishMessageChrome()
        {
            _msgLeaving = false;
            _msgMotion = false;
            _msgHold = false;
            _msgLatest = null;
            _msgShownName = null;
            if (_msgTimer != null) _msgTimer.Stop();
            if (_brandText != null) _brandText.CacheMode = null;
            if (_msgHost != null)
            {
                _msgHost.Visibility = Visibility.Collapsed;
                _msgHost.Children.Clear();
                ResetMessageHost();
            }
            if (_btActive)
            {
                ApplyCollapsedWidth(false);
                return;
            }
            if (!string.IsNullOrEmpty(_mediaTitle))
            {
                if (_brandText != null)
                {
                    _brandText.BeginAnimation(UIElement.OpacityProperty, null);
                    _brandText.Opacity = 1;
                    _brandText.Text = _mediaTitle;
                    _brandText.ToolTip = _mediaTitle;
                }
                if (_brandShift != null)
                {
                    _brandShift.BeginAnimation(TranslateTransform.YProperty, null);
                    _brandShift.Y = 0;
                }
            }
            else if (_brandText != null)
            {
                Handoff(_brandText, UIElement.OpacityProperty);
                if (_brandShift != null)
                    Handoff(_brandShift, TranslateTransform.YProperty);
                _brandText.Text = "lsle岛";
                _brandText.ToolTip = null;
                _brandText.Opacity = 0;
                if (_brandShift != null) _brandShift.Y = 16;
            }
            UpdateTransport();
            ApplyCollapsedWidth(false);
            if (_btActive || !string.IsNullOrEmpty(_mediaTitle) || _brandText == null || _brandShift == null)
                return;
            int settleGen = _msgExitGen;
            _msgMotion = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                if (settleGen != _msgExitGen || _msgLeaving)
                {
                    if (settleGen == _msgExitGen) _msgMotion = false;
                    return;
                }
                SlideBrand(16, 0, 0, 1, settleGen, true);
            }));
        }

        private void OnMessageChipClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            FrameworkElement chip = sender as FrameworkElement;
            OpenMessageAlert(chip == null ? null : chip.Tag as string);
        }

        private void OpenLatestMessage()
        {
            OpenMessageAlert(_msgLatest);
        }

        private void OpenMessageAlert(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            MsgAlert alert;
            if (!_msgAlerts.TryGetValue(name, out alert)) return;
            AppItem app = FindMessengerApp(alert);
            if (app != null) ActivateApp(app);
            else OpenMessengerProcess(alert);
            StopFlash(alert.Hwnd);
            DismissMessage(name);
        }

        private AppItem FindMessengerApp(MsgAlert alert)
        {
            if (_apps == null || alert == null) return null;
            AppItem fallback = null;
            for (int i = 0; i < _apps.Count; i++)
            {
                AppItem app = _apps[i];
                if (!AppMatchesMessenger(app, alert.Name)) continue;
                if (fallback == null) fallback = app;
                for (int w = 0; w < app.Windows.Count; w++)
                {
                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(app.Windows[w].Hwnd, out pid);
                    if (pid == alert.Pid) return app;
                }
            }
            return fallback;
        }

        private static bool AppMatchesMessenger(AppItem app, string label)
        {
            if (app == null || string.IsNullOrEmpty(label)) return false;
            string fromExe = WindowScanner.MessengerLabel(Path.GetFileNameWithoutExtension(app.ExePath ?? ""));
            if (string.Equals(fromExe, label, StringComparison.Ordinal)) return true;
            return string.Equals(app.Name, label, StringComparison.Ordinal);
        }

        private void OpenMessengerProcess(MsgAlert alert)
        {
            if (alert.Hwnd != IntPtr.Zero && InTray(alert.Hwnd) && ActivateTrayIcon(alert.Hwnd))
                return;
            IntPtr main = LargestMessengerWindow(alert.Name);
            if (main == IntPtr.Zero) return;
            if (InTray(main) && ActivateTrayIcon(main)) return;
            if (IsBigMessengerWindow(main)) ForceForeground(main);
        }

        private bool MessengerIsOpen(string label)
        {
            return LargestMessengerWindow(label) != IntPtr.Zero;
        }

        private IntPtr LargestMessengerWindow(string label)
        {
            MessengerScan scan = new MessengerScan();
            scan.Label = label;
            NativeMethods.EnumWindowsProc proc = delegate(IntPtr hwnd, IntPtr lParam)
            {
                ConsiderMessengerWindow(hwnd, scan);
                return true;
            };
            NativeMethods.EnumWindows(proc, IntPtr.Zero);
            return scan.Best;
        }

        private static void ConsiderMessengerWindow(IntPtr hwnd, MessengerScan scan)
        {
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return;
            NativeMethods.RECT rect;
            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return;
            if (rect.Left <= -2000) return;
            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            if (width < 400 || height < 300) return;
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            string label = WindowScanner.MessengerLabel(ProcessNameOf(pid));
            if (!string.Equals(label, scan.Label, StringComparison.Ordinal)) return;
            int area = width * height;
            if (area > scan.BestArea)
            {
                scan.BestArea = area;
                scan.Best = hwnd;
            }
        }

        private static bool IsBigMessengerWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
                return false;
            NativeMethods.RECT rect;
            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return false;
            if (rect.Left <= -2000) return false;
            return rect.Right - rect.Left >= 400 && rect.Bottom - rect.Top >= 300;
        }

        private static string ProcessPath(uint pid)
        {
            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                {
                    try
                    {
                        ProcessModule module = process.MainModule;
                        if (module != null) return module.FileName;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        private static void StopFlash(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd)) return;
            NativeMethods.FLASHWINFO info = new NativeMethods.FLASHWINFO();
            info.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.FLASHWINFO));
            info.hwnd = hwnd;
            info.dwFlags = NativeMethods.FLASHW_STOP;
            NativeMethods.FlashWindowEx(ref info);
        }

        private sealed class MessengerScan
        {
            public string Label;
            public IntPtr Best;
            public int BestArea;
        }

        private Grid BuildCollapsed()
        {
            Grid g = new Grid();
            g.Margin = new Thickness(15, 0, 15, 0);
            g.VerticalAlignment = VerticalAlignment.Stretch;
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid mark = new Grid();
            mark.Width = 16;
            mark.Height = 16;
            mark.VerticalAlignment = VerticalAlignment.Center;
            _brandMark = mark;

            Ellipse sea = new Ellipse();
            sea.Width = 16;
            sea.Height = 16;
            sea.Fill = new SolidColorBrush(Color.FromArgb(0x40, 0x6C, 0x8C, 0xFF));
            mark.Children.Add(sea);

            Ellipse shore = new Ellipse();
            shore.Width = 11;
            shore.Height = 6;
            shore.Fill = new SolidColorBrush(Color.FromRgb(0xB7, 0xC8, 0xFF));
            shore.HorizontalAlignment = HorizontalAlignment.Center;
            shore.VerticalAlignment = VerticalAlignment.Bottom;
            shore.Margin = new Thickness(0, 0, 0, 3);
            mark.Children.Add(shore);

            Ellipse peak = new Ellipse();
            peak.Width = 5;
            peak.Height = 5;
            peak.Fill = new SolidColorBrush(Color.FromRgb(0xF4, 0xF6, 0xFF));
            peak.HorizontalAlignment = HorizontalAlignment.Center;
            peak.VerticalAlignment = VerticalAlignment.Bottom;
            peak.Margin = new Thickness(0, 0, 0, 6);
            mark.Children.Add(peak);

            Grid.SetColumn(mark, 0);
            g.Children.Add(mark);

            TextBlock bt = new TextBlock();
            bt.Text = "\uE702";
            bt.FontFamily = new FontFamily("Segoe MDL2 Assets");
            bt.FontSize = 15;
            bt.Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0xD2, 0xFF));
            bt.HorizontalAlignment = HorizontalAlignment.Center;
            bt.VerticalAlignment = VerticalAlignment.Center;
            bt.Visibility = Visibility.Collapsed;
            bt.RenderTransformOrigin = new Point(0.5, 0.5);
            _btScale = new ScaleTransform(1, 1);
            bt.RenderTransform = _btScale;
            _btGlyph = bt;
            Grid.SetColumn(bt, 0);
            g.Children.Add(bt);

            _coverHost = new Border();
            _coverHost.Width = 22;
            _coverHost.Height = 22;
            _coverHost.CornerRadius = new CornerRadius(6);
            _coverHost.Clip = new RectangleGeometry(new Rect(0, 0, 22, 22), 6, 6);
            _coverHost.VerticalAlignment = VerticalAlignment.Center;
            _coverHost.Background = Brushes.Transparent;
            _coverHost.Visibility = Visibility.Collapsed;
            _coverImage = new Image();
            _coverImage.Width = 22;
            _coverImage.Height = 22;
            _coverImage.Stretch = Stretch.UniformToFill;
            _coverHost.Child = _coverImage;
            Grid.SetColumn(_coverHost, 0);
            g.Children.Add(_coverHost);

            Grid slot = new Grid();
            slot.Margin = new Thickness(8, 0, 0, 0);
            slot.VerticalAlignment = VerticalAlignment.Stretch;
            slot.ClipToBounds = true;
            _brandSlot = slot;

            TextBlock brand = new TextBlock();
            brand.Text = "lsle岛";
            brand.FontSize = 12.5;
            brand.FontWeight = FontWeights.SemiBold;
            brand.Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF7));
            brand.VerticalAlignment = VerticalAlignment.Center;
            brand.TextTrimming = TextTrimming.CharacterEllipsis;
            brand.TextWrapping = TextWrapping.NoWrap;
            brand.MaxWidth = 260;
            _brandShift = new TranslateTransform(0, 0);
            brand.RenderTransform = _brandShift;
            _brandText = brand;
            slot.Children.Add(brand);

            TextBlock toast = new TextBlock();
            toast.FontSize = 12.5;
            toast.FontWeight = FontWeights.SemiBold;
            toast.Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF7));
            toast.VerticalAlignment = VerticalAlignment.Center;
            toast.TextTrimming = TextTrimming.CharacterEllipsis;
            toast.TextWrapping = TextWrapping.NoWrap;
            toast.MaxWidth = 260;
            toast.Opacity = 0;
            toast.Visibility = Visibility.Collapsed;
            _btShift = new TranslateTransform(0, 0);
            toast.RenderTransform = _btShift;
            _btLabel = toast;
            slot.Children.Add(toast);

            Grid.SetColumn(slot, 1);
            g.Children.Add(slot);

            _countText = new TextBlock();
            _countText.Text = "就绪";
            _countText.FontSize = 10.5;
            _countText.Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93));
            _countText.VerticalAlignment = VerticalAlignment.Center;
            _countText.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(_countText, 3);
            g.Children.Add(_countText);

            _transport = BuildTransport();
            _transport.HorizontalAlignment = HorizontalAlignment.Right;
            _transport.VerticalAlignment = VerticalAlignment.Stretch;
            _transport.Background = Brushes.Transparent;
            _transport.Visibility = Visibility.Collapsed;
            Grid.SetColumn(_transport, 3);
            g.Children.Add(_transport);

            _msgHost = new StackPanel();
            _msgHost.Orientation = Orientation.Horizontal;
            _msgHost.VerticalAlignment = VerticalAlignment.Center;
            _msgHost.HorizontalAlignment = HorizontalAlignment.Right;
            _msgHost.RenderTransformOrigin = new Point(1, 0.5);
            _msgHost.RenderTransform = new ScaleTransform(1, 1);
            _msgHost.Visibility = Visibility.Collapsed;
            Grid.SetColumn(_msgHost, 2);
            g.Children.Add(_msgHost);

            return g;
        }

        private Grid BuildExpanded()
        {
            Grid g = new Grid();
            g.Margin = new Thickness(18, 13, 18, 12);
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid();
            header.VerticalAlignment = VerticalAlignment.Center;
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Horizontal;
            left.VerticalAlignment = VerticalAlignment.Center;

            _liveDot = new Ellipse();
            _liveDot.Width = 6;
            _liveDot.Height = 6;
            _liveDot.Fill = new SolidColorBrush(Color.FromRgb(0x30, 0xD1, 0x58));
            _liveDot.VerticalAlignment = VerticalAlignment.Center;
            DoubleAnimation pulse = new DoubleAnimation(0.35, 1.0,
                new Duration(TimeSpan.FromSeconds(1.15)));
            pulse.AutoReverse = true;
            pulse.RepeatBehavior = RepeatBehavior.Forever;
            _liveDot.BeginAnimation(UIElement.OpacityProperty, pulse);
            left.Children.Add(_liveDot);

            TextBlock running = new TextBlock();
            running.Text = "正在运行";
            running.FontSize = 11.5;
            running.Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
            running.VerticalAlignment = VerticalAlignment.Center;
            running.Margin = new Thickness(8, 0, 0, 0);
            left.Children.Add(running);

            _headerCount = new TextBlock();
            _headerCount.Text = "· 0 个应用";
            _headerCount.FontSize = 11;
            _headerCount.Foreground = new SolidColorBrush(Color.FromRgb(0x6E, 0x6E, 0x76));
            _headerCount.VerticalAlignment = VerticalAlignment.Center;
            _headerCount.Margin = new Thickness(6, 0, 0, 0);
            left.Children.Add(_headerCount);

            Grid.SetColumn(left, 0);
            header.Children.Add(left);

            _caption = new TextBlock();
            _caption.Text = "点击切换";
            _caption.FontSize = 10.5;
            _caption.Foreground = new SolidColorBrush(Color.FromRgb(0x6E, 0x6E, 0x76));
            _caption.VerticalAlignment = VerticalAlignment.Center;
            _caption.HorizontalAlignment = HorizontalAlignment.Stretch;
            _caption.TextAlignment = TextAlignment.Right;
            _caption.TextTrimming = TextTrimming.CharacterEllipsis;
            _caption.Margin = new Thickness(12, 0, 30, 0);
            Grid.SetColumn(_caption, 1);
            header.Children.Add(_caption);

            _transportExpanded = BuildTransport();
            _transportExpanded.HorizontalAlignment = HorizontalAlignment.Right;
            _transportExpanded.VerticalAlignment = VerticalAlignment.Center;
            _transportExpanded.Margin = new Thickness(0, 0, 26, 0);
            _transportExpanded.Visibility = Visibility.Collapsed;
            Grid.SetColumn(_transportExpanded, 1);
            header.Children.Add(_transportExpanded);

            _resetButton = BuildResetButton();
            _resetButton.HorizontalAlignment = HorizontalAlignment.Right;
            _resetButton.VerticalAlignment = VerticalAlignment.Center;
            _resetButton.Margin = new Thickness(0, 0, 2, 0);
            Grid.SetColumn(_resetButton, 1);
            header.Children.Add(_resetButton);

            Grid.SetRow(header, 0);
            g.Children.Add(header);

            Grid iconArea = new Grid();
            iconArea.Margin = new Thickness(0, 8, 0, 0);
            Grid.SetRow(iconArea, 1);

            _scroll = new ScrollViewer();
            _scroll.Height = 72;
            _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
            _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _scroll.CanContentScroll = false;
            _scroll.PanningMode = PanningMode.HorizontalOnly;
            _scroll.FocusVisualStyle = null;
            _scroll.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if (_apps != null && _apps.Count > MaxVisibleApps)
                    _scroll.ScrollToHorizontalOffset(_scroll.HorizontalOffset - e.Delta);
                e.Handled = true;
            };

            _tilesPanel = new StackPanel();
            _tilesPanel.Orientation = Orientation.Horizontal;
            _tilesPanel.VerticalAlignment = VerticalAlignment.Top;
            _scroll.Content = _tilesPanel;
            iconArea.Children.Add(_scroll);

            _emptyText = new TextBlock();
            _emptyText.Text = "暂无运行中的应用";
            _emptyText.FontSize = 12;
            _emptyText.Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93));
            _emptyText.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyText.VerticalAlignment = VerticalAlignment.Center;
            _emptyText.Visibility = Visibility.Collapsed;
            iconArea.Children.Add(_emptyText);

            g.Children.Add(iconArea);

            return g;
        }

        private Border BuildCloseButton()
        {
            SolidColorBrush normalBg = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x18));
            SolidColorBrush hoverBg = new SolidColorBrush(Color.FromRgb(0xFF, 0x45, 0x3A));
            SolidColorBrush normalBorder = new SolidColorBrush(Color.FromArgb(0x48, 0xFF, 0xFF, 0xFF));
            SolidColorBrush hoverBorder = new SolidColorBrush(Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF));
            SolidColorBrush normalFg = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD0));

            Border button = new Border();
            button.Width = 20;
            button.Height = 20;
            button.CornerRadius = new CornerRadius(10);
            button.Background = normalBg;
            button.BorderBrush = normalBorder;
            button.BorderThickness = new Thickness(1);
            button.Cursor = Cursors.Hand;
            button.FocusVisualStyle = null;

            TextBlock glyph = new TextBlock();
            glyph.Text = "\u2715";
            glyph.FontSize = 9.5;
            glyph.FontWeight = FontWeights.SemiBold;
            glyph.Foreground = normalFg;
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            button.Child = glyph;

            button.MouseEnter += delegate
            {
                if (_collapseTimer != null) _collapseTimer.Stop();
                button.Background = hoverBg;
                button.BorderBrush = hoverBorder;
                glyph.Foreground = Brushes.White;
            };
            button.MouseLeave += delegate
            {
                button.Background = normalBg;
                button.BorderBrush = normalBorder;
                glyph.Foreground = normalFg;
                ScheduleCollapseIfOutside();
            };
            button.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                Close();
            };

            ToolTip tip = new ToolTip();
            tip.Content = "退出 lsle岛";
            tip.Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1E));
            tip.Foreground = new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xF0));
            tip.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x44));
            tip.Padding = new Thickness(8, 4, 8, 4);
            tip.FontSize = 11;
            button.ToolTip = tip;
            return button;
        }

        private Border BuildResetButton()
        {
            SolidColorBrush normalBg = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x18));
            SolidColorBrush hoverBg = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x34));
            SolidColorBrush normalBorder = new SolidColorBrush(Color.FromArgb(0x48, 0xFF, 0xFF, 0xFF));
            SolidColorBrush hoverBorder = new SolidColorBrush(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF));
            SolidColorBrush normalFg = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD0));

            Border button = new Border();
            button.Width = 18;
            button.Height = 18;
            button.CornerRadius = new CornerRadius(9);
            button.Background = normalBg;
            button.BorderBrush = normalBorder;
            button.BorderThickness = new Thickness(1);
            button.Cursor = Cursors.Hand;
            button.FocusVisualStyle = null;
            button.Opacity = 0.72;
            button.ToolTip = "恢复默认位置";

            TextBlock glyph = new TextBlock();
            glyph.Text = "\u21BA";
            glyph.FontSize = 11;
            glyph.FontWeight = FontWeights.SemiBold;
            glyph.Foreground = normalFg;
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            glyph.Margin = new Thickness(0, -1, 0, 0);
            button.Child = glyph;

            button.MouseEnter += delegate
            {
                if (_collapseTimer != null) _collapseTimer.Stop();
                button.Background = hoverBg;
                button.BorderBrush = hoverBorder;
                glyph.Foreground = Brushes.White;
            };
            button.MouseLeave += delegate
            {
                button.Background = normalBg;
                button.BorderBrush = normalBorder;
                glyph.Foreground = normalFg;
                ScheduleCollapseIfOutside();
            };
            button.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            button.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                RestoreHome();
            };
            return button;
        }

        private static bool IsDescendantOf(DependencyObject root, DependencyObject node)
        {
            if (root == null || node == null) return false;
            while (node != null)
            {
                if (node == root) return true;
                node = VisualTreeHelper.GetParent(node);
            }
            return false;
        }

        private static StackPanel FindTileFrom(DependencyObject current)
        {
            while (current != null)
            {
                StackPanel panel = current as StackPanel;
                if (panel != null && panel.Tag is AppItem) return panel;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void OnIslandDragDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || _dragging) return;
            DependencyObject src = e.OriginalSource as DependencyObject;
            if (IsDescendantOf(_resetButton, src) || IsDescendantOf(_closeButton, src)) return;
            if (QuietZoneAt(e.GetPosition(_island)) != null) return;
            if (_expanded && FindTileFrom(src) != null) return;

            _dragging = true;
            _dragMoved = false;
            _dragStartScreen = _island.PointToScreen(e.GetPosition(_island));
            _dragStartLeft = Left;
            _dragStartTop = Top;
            _island.CaptureMouse();
            if (_collapseTimer != null) _collapseTimer.Stop();
        }

        private void OnIslandDragMove(object sender, MouseEventArgs e)
        {
            if (!_dragging && !_expanded && QuietZoneAt(e.GetPosition(_island)) == null)
            {
                _collapseTimer.Stop();
                Expand();
            }
            if (!_dragging || e.LeftButton != MouseButtonState.Pressed) return;
            Point now = _island.PointToScreen(e.GetPosition(_island));
            double dx = now.X - _dragStartScreen.X;
            double dy = now.Y - _dragStartScreen.Y;
            if (Math.Abs(dx) >= 3 || Math.Abs(dy) >= 3) _dragMoved = true;
            if (!_dragMoved) return;
            MoveIsland(_dragStartLeft + dx, _dragStartTop + dy);
            e.Handled = true;
        }

        private void EndDrag()
        {
            if (!_dragging) return;
            _dragging = false;
            if (_island != null && _island.IsMouseCaptured) _island.ReleaseMouseCapture();
            UpdateResetVisual();
            ScheduleCollapseIfOutside();
        }

        private void MoveIsland(double left, double top)
        {
            double islandW = _island != null && _island.ActualWidth > 1 ? _island.ActualWidth : CollapsedW;
            double islandH = _island != null && _island.ActualHeight > 1
                ? _island.ActualHeight
                : (_expanded ? ExpandedH : CollapsedH);
            double windowW = ActualWidth > 1 ? ActualWidth : WindowW;
            double offsetX = (windowW - islandW) / 2.0;

            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            double minLeft = vLeft - offsetX;
            double maxLeft = vRight - islandW - offsetX;
            if (left < minLeft) left = minLeft;
            if (left > maxLeft) left = maxLeft;

            double minTop = vTop;
            double maxTop = vBottom - IslandTop - islandH - 6;
            if (maxTop < minTop) maxTop = minTop;
            if (top < minTop) top = minTop;
            if (top > maxTop) top = maxTop;

            Left = left;
            Top = top;
            UpdateResetVisual();
            if (_preview != null && _preview.IsVisible && _previewAnchor != null)
                PositionPreview(_previewAnchor);
        }

        private bool IsHomePosition()
        {
            double left = (SystemParameters.PrimaryScreenWidth - WindowW) / 2.0;
            return Math.Abs(Left - left) < 1.5 && Math.Abs(Top) < 1.5;
        }

        private void UpdateResetVisual()
        {
            if (_resetButton == null) return;
            _resetButton.Opacity = IsHomePosition() ? 0.72 : 1;
        }

        private void RestoreHome()
        {
            BeginAnimation(LeftProperty, null);
            BeginAnimation(TopProperty, null);
            Left = (SystemParameters.PrimaryScreenWidth - WindowW) / 2.0;
            Top = 0;
            UpdateResetVisual();
            if (_preview != null && _preview.IsVisible && _previewAnchor != null)
                PositionPreview(_previewAnchor);
        }

        private static Brush MakeIslandBrush()
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0.5, 0);
            b.EndPoint = new Point(0.5, 1);
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0xF5, 0x16, 0x16, 0x1C), 0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0xF7, 0x07, 0x07, 0x0A), 1));
            return b;
        }

        private static Brush MakeStrokeBrush()
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(0, 1);
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0x4A, 0xFF, 0xFF, 0xFF), 0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF), 1));
            return b;
        }

        private void OnIslandLeftUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragging)
            {
                bool moved = _dragMoved;
                EndDrag();
                if (moved)
                {
                    e.Handled = true;
                    return;
                }
            }
            if (!_expanded)
            {
                QuietZone zone = QuietZoneAt(e.GetPosition(_island));
                if (zone != null && zone.Click != null)
                {
                    e.Handled = true;
                    zone.Click();
                }
                return;
            }
            StackPanel tile = FindTile(e.GetPosition(_island));
            if (tile == null) return;
            e.Handled = true;
            AppItem app = tile.Tag as AppItem;
            if (app == null) return;
            ActivateApp(app);
            Collapse();
        }

        private void OnIslandRightUp(object sender, MouseButtonEventArgs e)
        {
            if (!_expanded) return;
            StackPanel tile = FindTile(e.GetPosition(_island));
            if (tile == null || tile.ContextMenu == null) return;
            e.Handled = true;
            tile.ContextMenu.PlacementTarget = tile;
            tile.ContextMenu.IsOpen = true;
        }

        private StackPanel FindTile(Point point)
        {
            HitTestResult hit = VisualTreeHelper.HitTest(_island, point);
            if (hit == null) return null;
            DependencyObject current = hit.VisualHit;
            while (current != null && current != _island)
            {
                StackPanel panel = current as StackPanel;
                if (panel != null && panel.Tag is AppItem) return panel;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void Expand()
        {
            if (_expanded) return;
            _expanded = true;
            RefreshApps(true);
            FitExpandedWidth();
            Fade(_collapsedView, 0, 70, 0);
            Fade(_expandedView, 1, 110, 35);
            _collapsedView.IsHitTestVisible = false;
            _expandedView.IsHitTestVisible = true;
            _caption.Text = "点击切换";

            if (_closeButton != null)
            {
                _closeButton.Visibility = Visibility.Visible;
                _closeButton.Opacity = 0;
                DoubleAnimation fade = new DoubleAnimation(0, 1,
                    new Duration(TimeSpan.FromMilliseconds(90)));
                fade.BeginTime = TimeSpan.FromMilliseconds(80);
                _closeButton.BeginAnimation(UIElement.OpacityProperty, fade);
            }
        }

        private void Collapse()
        {
            if (!_expanded) return;
            _expanded = false;
            _appliedSlots = -1;
            HideWindowPreview();

            _collapsedWidth = CollapsedTargetWidth();
            AnimateSize(_collapsedWidth, CollapsedH, 19, _collapseDurationMs);
            Fade(_expandedView, 0, 70, 0);
            Fade(_collapsedView, 1, 95, 40);
            _expandedView.IsHitTestVisible = false;
            _collapsedView.IsHitTestVisible = true;
            _caption.Text = "点击切换";
            if (_closeButton != null) _closeButton.Visibility = Visibility.Collapsed;
        }

        private void AnimateSize(double width, double height, double radius, int ms)
        {
            QuarticEase ease = new QuarticEase();
            ease.EasingMode = EasingMode.EaseOut;
            Duration duration = new Duration(TimeSpan.FromMilliseconds(ms));

            DoubleAnimation w = new DoubleAnimation(_island.ActualWidth, width, duration);
            w.EasingFunction = ease;
            w.FillBehavior = FillBehavior.HoldEnd;
            _island.BeginAnimation(FrameworkElement.WidthProperty, w);

            DoubleAnimation h = new DoubleAnimation(_island.ActualHeight, height, duration);
            h.EasingFunction = ease;
            h.FillBehavior = FillBehavior.HoldEnd;
            _island.BeginAnimation(FrameworkElement.HeightProperty, h);

            _island.CornerRadius = new CornerRadius(radius);
        }

        private static void Fade(UIElement el, double to, int ms, int delayMs)
        {
            DoubleAnimation a = new DoubleAnimation(to,
                new Duration(TimeSpan.FromMilliseconds(ms)));
            a.BeginTime = TimeSpan.FromMilliseconds(delayMs);
            a.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            el.BeginAnimation(UIElement.OpacityProperty, a);
        }

        private void RefreshApps(bool rebuild)
        {
            try
            {
                int ownPid = Process.GetCurrentProcess().Id;
                List<AppItem> apps = WindowScanner.Scan(ownPid, _order);
                _apps = apps;

                if (!_btActive && !_msgHold)
                    _countText.Text = apps.Count == 0 ? "就绪" : apps.Count + " 个应用";
                _headerCount.Text = "· " + apps.Count + " 个应用";

                StringBuilder sig = new StringBuilder();
                foreach (AppItem a in apps)
                {
                    sig.Append(a.Key).Append('#').Append(a.Windows.Count)
                       .Append('#').Append(a.Name).Append('|');
                }
                string newSignature = sig.ToString();
                bool changed = newSignature != _signature;
                _signature = newSignature;

                if (_expanded && (rebuild || changed))
                {
                    RebuildTiles();
                }
                else if (rebuild && _tilesPanel.Children.Count == 0)
                {
                    RebuildTiles();
                }

                if (_expanded) FitExpandedWidth();
            }
            catch (Exception ex)
            {
                Log.Write("refresh: " + ex);
            }
        }

        private static int VisibleSlots(int appCount)
        {
            if (appCount < MinVisibleApps) return MinVisibleApps;
            if (appCount > MaxVisibleApps) return MaxVisibleApps;
            return appCount;
        }

        private static double ExpandedWidthFor(int appCount)
        {
            return ExpandedChromeX + VisibleSlots(appCount) * TileOuterW;
        }

        private void FitExpandedWidth()
        {
            if (!_expanded || _apps == null) return;
            double width = ExpandedWidthFor(_apps.Count);
            if (!string.IsNullOrEmpty(_mediaTitle) && width < 380) width = 380;
            int sig = VisibleSlots(_apps.Count) + (string.IsNullOrEmpty(_mediaTitle) ? 0 : 100);
            if (sig == _appliedSlots) return;
            _appliedSlots = sig;
            AnimateSize(width, ExpandedH, 30, _expandDurationMs);
        }

        private void RebuildTiles()
        {
            _rebuildingTiles = true;
            try
            {
                RebuildTilesCore();
            }
            finally
            {
                _rebuildingTiles = false;
            }
        }

        private void RebuildTilesCore()
        {
            _tilesPanel.Children.Clear();
            if (_preview == null) _caption.Text = "点击切换";

            bool empty = _apps.Count == 0;
            _emptyText.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            _scroll.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;

            foreach (AppItem app in _apps)
            {
                _tilesPanel.Children.Add(CreateTile(app));
            }

            double contentW = _apps.Count * TileOuterW;
            double viewport = VisibleSlots(_apps.Count) * TileOuterW;
            double margin = contentW < viewport ? (viewport - contentW) / 2.0 : 0;
            _tilesPanel.Margin = new Thickness(margin, 0, 0, 0);
            _scroll.PanningMode = _apps.Count > MaxVisibleApps
                ? PanningMode.HorizontalOnly
                : PanningMode.None;
            double keep = _scroll.HorizontalOffset;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                if (_scroll != null) _scroll.ScrollToHorizontalOffset(keep);
            }));
        }

        private FrameworkElement CreateTile(AppItem app)
        {
            StackPanel tile = new StackPanel();
            tile.Width = TileW;
            tile.Margin = new Thickness(3, 0, 3, 0);
            tile.Background = Brushes.Transparent;
            tile.Cursor = Cursors.Hand;

            Grid iconHost = new Grid();
            iconHost.Width = 52;
            iconHost.Height = 52;
            iconHost.HorizontalAlignment = HorizontalAlignment.Center;
            iconHost.RenderTransformOrigin = new Point(0.5, 0.5);
            ScaleTransform scale = new ScaleTransform(1, 1);
            iconHost.RenderTransform = scale;

            Border bg = new Border();
            bg.CornerRadius = new CornerRadius(15);
            bg.Background = new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
            iconHost.Children.Add(bg);

            Image img = new Image();
            img.Width = 42;
            img.Height = 42;
            img.Stretch = Stretch.Uniform;
            img.Source = !string.IsNullOrEmpty(app.ExePath)
                ? _icons.Load(app.ExePath, app.Name)
                : _icons.LoadWindow(app.IconHwnd, app.Name);
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            iconHost.Children.Add(img);

            if (app.Windows.Count > 1)
            {
                Border badge = new Border();
                badge.Width = 16;
                badge.Height = 16;
                badge.CornerRadius = new CornerRadius(8);
                badge.Background = new SolidColorBrush(Color.FromArgb(0xE8, 0x3A, 0x3A, 0x46));
                badge.BorderBrush = new SolidColorBrush(Color.FromArgb(0x88, 0x00, 0x00, 0x00));
                badge.BorderThickness = new Thickness(1);
                badge.HorizontalAlignment = HorizontalAlignment.Right;
                badge.VerticalAlignment = VerticalAlignment.Top;
                badge.Margin = new Thickness(0, -3, -3, 0);
                TextBlock bt = new TextBlock();
                bt.Text = app.Windows.Count.ToString(CultureInfo.InvariantCulture);
                bt.FontSize = 9;
                bt.FontWeight = FontWeights.SemiBold;
                bt.Foreground = Brushes.White;
                bt.HorizontalAlignment = HorizontalAlignment.Center;
                bt.VerticalAlignment = VerticalAlignment.Center;
                badge.Child = bt;
                iconHost.Children.Add(badge);
            }

            tile.Children.Add(iconHost);

            TextBlock label = new TextBlock();
            label.Text = ShortLabel(app.Name);
            label.FontSize = 9.5;
            label.Foreground = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD0));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.TextAlignment = TextAlignment.Center;
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.Width = TileW;
            label.Margin = new Thickness(0, 4, 0, 0);
            tile.Children.Add(label);

            SolidColorBrush normalBg = new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
            SolidColorBrush hoverBg = new SolidColorBrush(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));
            bg.Background = normalBg;

            tile.MouseEnter += delegate
            {
                if (!_expanded) return;
                AnimateScale(scale, 1.08, 110);
                bg.Background = hoverBg;
                label.Foreground = Brushes.White;
                _caption.Text = app.Windows.Count > 1
                    ? "选择窗口"
                    : app.Name;
                QueueWindowPreview(app, tile);
            };
            tile.MouseLeave += delegate
            {
                AnimateScale(scale, 1.0, 130);
                bg.Background = normalBg;
                label.Foreground = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xD0));
                if (_preview == null) _caption.Text = "点击切换";
                if (_previewHoverApp == app) CancelPreviewHover();
            };

            tile.Tag = app;

            if (app.Windows.Count > 1)
            {
                ContextMenu menu = new ContextMenu();
                menu.Opened += delegate { _contextOpen = true; };
                menu.Closed += delegate
                {
                    _contextOpen = false;
                    ScheduleCollapseIfOutside();
                };
                foreach (WindowRef w in app.Windows)
                {
                    MenuItem mi = new MenuItem();
                    mi.Header = Shorten(w.Title, 58);
                    IntPtr hwndCopy = w.Hwnd;
                    mi.Click += delegate
                    {
                        _contextOpen = false;
                        _lastActivated[app.Key] = hwndCopy;
                        ForceForeground(hwndCopy);
                        Collapse();
                    };
                    menu.Items.Add(mi);
                }
                StyleMenu(menu);
                tile.ContextMenu = menu;
            }

            return tile;
        }

        private static void AnimateScale(ScaleTransform scale, double to, int ms)
        {
            DoubleAnimation ax = new DoubleAnimation(to, new Duration(TimeSpan.FromMilliseconds(ms)));
            ax.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            DoubleAnimation ay = new DoubleAnimation(to, new Duration(TimeSpan.FromMilliseconds(ms)));
            ay.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        private void ActivateApp(AppItem app)
        {
            if (app == null || app.Windows.Count == 0) return;

            IntPtr target = app.Windows[0].Hwnd;
            IntPtr last;
            if (_lastActivated.TryGetValue(app.Key, out last))
            {
                foreach (WindowRef w in app.Windows)
                {
                    if (w.Hwnd == last) { target = last; break; }
                }
            }
            if (!NativeMethods.IsWindow(target)) target = app.Windows[0].Hwnd;
            _lastActivated[app.Key] = target;
            ForceForeground(target);
        }

        private static bool InTray(IntPtr hwnd)
        {
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return false;
            string name = null;
            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                    name = process.ProcessName;
            }
            catch { return false; }
            if (!WindowScanner.IsMessengerName(name)) return false;
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return true;
            NativeMethods.RECT rect;
            if (NativeMethods.GetWindowRect(hwnd, out rect) && rect.Left <= -20000) return true;
            return false;
        }

        private static bool ActivateTrayIcon(IntPtr hwnd)
        {
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return false;
            IntPtr tray = NativeMethods.FindWindow("Shell_TrayWnd", null);
            IntPtr notify = NativeMethods.FindWindowEx(tray, IntPtr.Zero, "TrayNotifyWnd", null);
            IntPtr pager = NativeMethods.FindWindowEx(notify, IntPtr.Zero, "SysPager", null);
            IntPtr overflow = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
            IntPtr[] bars = new IntPtr[]
            {
                NativeMethods.FindWindowEx(pager, IntPtr.Zero, "ToolbarWindow32", null),
                NativeMethods.FindWindowEx(notify, IntPtr.Zero, "ToolbarWindow32", null),
                NativeMethods.FindWindowEx(overflow, IntPtr.Zero, "ToolbarWindow32", null)
            };
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i] != IntPtr.Zero && ClickTrayBar(bars[i], pid, hwnd)) return true;
            }
            return false;
        }

        private static bool ClickTrayBar(IntPtr bar, uint pid, IntPtr appHwnd)
        {
            uint explorerPid;
            NativeMethods.GetWindowThreadProcessId(bar, out explorerPid);
            if (explorerPid == 0) return false;
            uint access = NativeMethods.PROCESS_VM_OPERATION | NativeMethods.PROCESS_VM_READ |
                NativeMethods.PROCESS_VM_WRITE | NativeMethods.PROCESS_QUERY_INFORMATION;
            IntPtr process = NativeMethods.OpenProcess(access, false, explorerPid);
            if (process == IntPtr.Zero) return false;
            IntPtr remote = IntPtr.Zero;
            try
            {
                remote = NativeMethods.VirtualAllocEx(process, IntPtr.Zero, new UIntPtr(64),
                    NativeMethods.MEM_COMMIT, NativeMethods.PAGE_READWRITE);
                if (remote == IntPtr.Zero) return false;
                IntPtr countResult;
                IntPtr countReturn = NativeMethods.SendMessageTimeout(bar, NativeMethods.TB_BUTTONCOUNT,
                    IntPtr.Zero, IntPtr.Zero, NativeMethods.SMTO_ABORTIFHUNG, 200, out countResult);
                int count = countResult.ToInt32();
                if (count <= 0) count = countReturn.ToInt32();
                if (count <= 0 || count > 64) return false;
                byte[] button = new byte[32];
                byte[] data = new byte[16];
                for (int i = 0; i < count; i++)
                {
                    IntPtr ignored;
                    NativeMethods.SendMessageTimeout(bar, NativeMethods.TB_GETBUTTON,
                        new IntPtr(i), remote, NativeMethods.SMTO_ABORTIFHUNG, 200, out ignored);
                    int read;
                    if (!NativeMethods.ReadProcessMemory(process, remote, button, button.Length, out read) || read < 24)
                        continue;
                    long dwData = BitConverter.ToInt64(button, 16);
                    if (dwData == 0) continue;
                    if (!NativeMethods.ReadProcessMemory(process, new IntPtr(dwData), data, data.Length, out read) || read < 16)
                        continue;
                    IntPtr iconHwnd = new IntPtr(BitConverter.ToInt64(data, 0));
                    uint uid = BitConverter.ToUInt32(data, 8);
                    uint callback = BitConverter.ToUInt32(data, 12);
                    if (iconHwnd == IntPtr.Zero || callback == 0) continue;
                    uint iconPid;
                    NativeMethods.GetWindowThreadProcessId(iconHwnd, out iconPid);
                    if (iconPid != pid && !SameProcessName(iconPid, pid)) continue;
                    IntPtr w = new IntPtr((long)uid);
                    if (TrayUsesClick(pid))
                    {
                        NativeMethods.PostMessage(iconHwnd, callback, w, new IntPtr(NativeMethods.WM_LBUTTONDOWN));
                        NativeMethods.PostMessage(iconHwnd, callback, w, new IntPtr(NativeMethods.WM_LBUTTONUP));
                    }
                    else
                    {
                        IntPtr clickResult;
                        NativeMethods.SendMessageTimeout(iconHwnd, callback, w,
                            new IntPtr(NativeMethods.WM_LBUTTONDBLCLK),
                            NativeMethods.SMTO_ABORTIFHUNG, 500, out clickResult);
                    }
                    if (appHwnd != IntPtr.Zero && NativeMethods.IsWindow(appHwnd))
                        NativeMethods.SetForegroundWindow(appHwnd);
                    return true;
                }
            }
            finally
            {
                if (remote != IntPtr.Zero)
                    NativeMethods.VirtualFreeEx(process, remote, UIntPtr.Zero, NativeMethods.MEM_RELEASE);
                NativeMethods.CloseHandle(process);
            }
            return false;
        }

        private static bool TrayUsesClick(uint pid)
        {
            string name = ProcessNameOf(pid);
            return string.Equals(name, "QQ", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "QQEX", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "TIM", StringComparison.OrdinalIgnoreCase);
        }

        private static bool SameProcessName(uint a, uint b)
        {
            string left = ProcessNameOf(a);
            string right = ProcessNameOf(b);
            return !string.IsNullOrEmpty(left) &&
                string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static string ProcessNameOf(uint pid)
        {
            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                    return process.ProcessName;
            }
            catch { return null; }
        }

        private static void ForceForeground(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd)) return;

            if (InTray(hwnd) && ActivateTrayIcon(hwnd))
            {
                Log.Write("activate tray hwnd=" + hwnd);
                return;
            }

            IntPtr restoreResult;
            NativeMethods.SendMessageTimeout(hwnd, NativeMethods.WM_SYSCOMMAND,
                new IntPtr(NativeMethods.SC_RESTORE), IntPtr.Zero,
                NativeMethods.SMTO_ABORTIFHUNG, 300, out restoreResult);
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
            if (NativeMethods.IsIconic(hwnd) || !NativeMethods.IsWindowVisible(hwnd))
            {
                NativeMethods.SwitchToThisWindow(hwnd, true);
                NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
            }

            IntPtr foreground = NativeMethods.GetForegroundWindow();
            uint fgPid;
            uint fgThread = foreground == IntPtr.Zero
                ? 0
                : NativeMethods.GetWindowThreadProcessId(foreground, out fgPid);
            uint myThread = NativeMethods.GetCurrentThreadId();
            bool attached = false;
            if (fgThread != 0 && fgThread != myThread)
            {
                attached = NativeMethods.AttachThreadInput(myThread, fgThread, true);
            }

            NativeMethods.BringWindowToTop(hwnd);
            NativeMethods.SetForegroundWindow(hwnd);

            if (attached)
            {
                NativeMethods.AttachThreadInput(myThread, fgThread, false);
            }
            Log.Write("activate hwnd=" + hwnd);
        }

        private static string Shorten(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return "";
            value = value.Replace("\r", " ").Replace("\n", " ").Trim();
            if (value.Length <= max) return value;
            return value.Substring(0, max - 1) + "…";
        }

        private static string ShortLabel(string name)
        {
            if (string.IsNullOrEmpty(name)) return "应用";
            switch (name)
            {
                case "Microsoft Edge": return "Edge";
                case "Google Chrome": return "Chrome";
                case "WPS Office": return "WPS";
                case "Visual Studio Code": return "VS Code";
                case "IntelliJ IDEA": return "IDEA";
                case "WebStorm": return "WebStorm";
                case "DataGrip": return "DataGrip";
                case "企业微信": return "企微";
                case "WeChat": return "微信";
                case "Weixin": return "微信";
                case "WXWork": return "企微";
                case "Microsoft Teams": return "Teams";
                case "Mozilla Firefox": return "Firefox";
                default: return name;
            }
        }
    }
}
