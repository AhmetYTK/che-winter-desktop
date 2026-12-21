// GitHub Windows runners are elevated. Exercise the UI in a separate test
// process after testing the real entry point. Never ship this host.
using System;

internal static class UiHost
{
    [STAThread]
    static void Main()
    {
        WinterOverlay.Program.Run();
    }
}
