using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace WinterOverlay
{
    // Windows shares the standard arrow across applications. Keep a private copy of the
    // exact previous shape and exchange it only on entry and exit, never on every frame.
    internal sealed class ArrowCursor : SafeHandleZeroOrMinusOneIsInvalid
    {
        const uint Normal = 32512;
        static readonly object sync = new object();
        static IntPtr previous;
        static bool failed;

        static ArrowCursor()
        {
            AppDomain.CurrentDomain.ProcessExit += delegate
            {
                Restore();
            };
            AppDomain.CurrentDomain.UnhandledException += delegate
            {
                Restore();
            };
        }

        ArrowCursor(IntPtr value)
            : base(true)
        {
            SetHandle(value);
        }

        internal static ArrowCursor FromResource(byte[] resource)
        {
            return new ArrowCursor(
                CreateIconFromResourceEx(resource, resource.Length, false, 0x30000, 0, 0, 0)
            );
        }

        internal void Show()
        {
            lock (sync)
            {
                if (previous != IntPtr.Zero || failed || IsInvalid || IsClosed)
                    return;
                IntPtr backup = CopyIcon(LoadCursor(IntPtr.Zero, new IntPtr(Normal)));
                if (backup == IntPtr.Zero)
                {
                    failed = true;
                    return;
                }
                previous = backup;
                if (!Install(handle))
                {
                    previous = IntPtr.Zero;
                    DestroyCursor(backup);
                    failed = true;
                }
            }
        }

        static bool Install(IntPtr cursor)
        {
            // SetSystemCursor takes ownership. Neither cached handle may be passed directly.
            IntPtr copy = CopyIcon(cursor);
            return copy != IntPtr.Zero && SetSystemCursor(copy, Normal);
        }

        internal static void Restore()
        {
            lock (sync)
            {
                failed = false;
                if (previous == IntPtr.Zero || !Install(previous))
                    return;
                DestroyCursor(previous);
                previous = IntPtr.Zero;
            }
        }

        protected override bool ReleaseHandle()
        {
            return DestroyCursor(handle);
        }

        [DllImport("user32.dll")]
        static extern IntPtr CreateIconFromResourceEx(
            byte[] data,
            int length,
            bool icon,
            int version,
            int width,
            int height,
            int flags
        );

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr LoadCursor(IntPtr instance, IntPtr name);

        [DllImport("user32.dll")]
        static extern IntPtr CopyIcon(IntPtr cursor);

        [DllImport("user32.dll")]
        static extern bool SetSystemCursor(IntPtr cursor, uint role);

        [DllImport("user32.dll")]
        static extern bool DestroyCursor(IntPtr cursor);
    }
}
