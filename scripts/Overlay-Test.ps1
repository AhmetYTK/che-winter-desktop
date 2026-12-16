# Only run in an isolated Windows CI account. Use an empty window, never a real chat.
param([switch]$FastSnow)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires isolated CI profile' }
$fixture=Join-Path $env:RUNNER_TEMP ("ChatGPT.WinterFixture-"+$PID+".exe")
Add-Type -OutputAssembly $fixture -OutputType WindowsApplication -ReferencedAssemblies System.Windows.Forms,System.Drawing -TypeDefinition @'
using System;
using System.Windows.Forms;
public static class Fixture {
    [STAThread] public static void Main() {
        Application.Run(new Form { Text="Winter CI fixture", Width=800, Height=600,
            StartPosition=FormStartPosition.Manual, Left=20, Top=20 });
    }
}
'@
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class TargetWindow {
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(IntPtr cls, string name);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h,int x,int y,int w,int height,bool paint);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
    struct Rect { public int X,Y,Right,Bottom; }
    struct Point { public int X,Y; }
    public static bool Matches(IntPtr target,IntPtr overlay) {
        Rect r,b; Point p=new Point();
        return GetClientRect(target,out r) && ClientToScreen(target,ref p) && GetWindowRect(overlay,out b)
            && p.X==b.X && p.Y==b.Y && b.Right-b.X==r.Right && b.Bottom-b.Y==r.Bottom;
    }
}
'@
function Assert-WinterOverlay([bool]$Visible) {
    for ($i=0; $i -lt 50; $i++) {
        Start-Sleep -Milliseconds 100
        if ($winter.HasExited) { throw 'Unexpected Winter exit' }
        $overlay=[TargetWindow]::FindWindow([IntPtr]::Zero,'Winter Overlay')
        if ([TargetWindow]::IsWindowVisible($overlay) -ne $Visible) { continue }
        if (!$Visible) { return }
        if ([TargetWindow]::Matches($target,$overlay) -and [TargetWindow]::GetWindow($target,3) -eq $overlay) { return }
    }
    throw "Overlay mismatch: expected visibility $Visible, target $target, overlay $overlay"
}
$settings=Join-Path $env:LOCALAPPDATA 'CheWinterPreview'
New-Item -ItemType Directory -Force $settings | Out-Null
$rate=if ($FastSnow) {60} else {30}
Set-Content "$settings/settings.ini" -Value 'strong=1','snow=1','composerFrost=0','santa=0',"fastSnow=$([int]$FastSnow.IsPresent)" -Encoding ASCII
$winter=Start-Process ./dist/che-Winter-0.11-Test.exe -PassThru
try {
    Start-Sleep -Seconds 2
    $sample=Start-Process $fixture -PassThru
    if (!$sample.WaitForInputIdle(5000)) { throw 'Fixture failed to start' }
    for ($i=0; $i -lt 50; $i++) {
        $sample.Refresh()
        $target=$sample.MainWindowHandle
        if ($target -ne [IntPtr]::Zero) { break }
        Start-Sleep -Milliseconds 100
    }
    if ($target -eq [IntPtr]::Zero) { throw 'No fixture window' }
    Assert-WinterOverlay $true
    $scenario=if ([TargetWindow]::GetForegroundWindow() -eq $target) {'fixture-foreground'} else {'fixture-background'}
    Write-Host "Strong mode: $scenario, target $rate FPS"
    & "$PSScriptRoot/Measure-Winter.ps1" -ProcessId $winter.Id -Seconds 12 -Scenario "$scenario-$rate" -Output "./dist/fixture-$rate.csv"
    [TargetWindow]::MoveWindow($target,65,55,620,480,$true) | Out-Null
    Assert-WinterOverlay $true
    [TargetWindow]::ShowWindowAsync($target,6) | Out-Null
    Assert-WinterOverlay $false
    [TargetWindow]::ShowWindowAsync($target,9) | Out-Null
    Assert-WinterOverlay $true
    $sample.CloseMainWindow() | Out-Null
    if (!$sample.WaitForExit(5000)) { throw 'Fixture did not close' }
    Assert-WinterOverlay $false
} finally {
    if ($sample -and !$sample.HasExited) { $sample.Kill() }
    if (!$winter.HasExited) { $winter.Kill(); $winter.WaitForExit() }
}
