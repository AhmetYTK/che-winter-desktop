using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;

namespace WinterOverlay
{
    public static partial class Program
    {
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr h);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr h);

        delegate bool EnumWindowProc(IntPtr h, IntPtr param);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowProc callback, IntPtr param);

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        static extern bool ClientToScreen(IntPtr h, ref POINT p);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr h, StringBuilder text, int size);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr h, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetWindowLong(IntPtr h, int index, int value);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(
            IntPtr h,
            IntPtr after,
            int x,
            int y,
            int w,
            int height,
            uint flags
        );

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int L,
                T,
                R,
                B;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct POINT
        {
            public int X,
                Y;
        }

        const int GWL_EXSTYLE = -20,
            WS_EX_TRANSPARENT = 0x20,
            WS_EX_TOOLWINDOW = 0x80,
            WS_EX_NOACTIVATE = 0x08000000;
        const uint SWP_NOACTIVATE = 0x10,
            SWP_SHOWWINDOW = 0x40;

        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(POINT point);

        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(
            IntPtr hwnd,
            uint attribute,
            out int value,
            int size
        );

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr h);
    }
}
