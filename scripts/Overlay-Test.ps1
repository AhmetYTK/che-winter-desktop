# Only run in an isolated Windows CI account. Use an empty window, never a real chat.
param([switch]$FastSnow, [switch]$BackgroundGifts)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires isolated CI profile' }
$fixture=Join-Path $env:RUNNER_TEMP ("ChatGPT.WinterFixture-"+$PID+".exe")
Add-Type -OutputAssembly $fixture -OutputType WindowsApplication -ReferencedAssemblies System.Windows.Forms,System.Drawing -TypeDefinition @'
using System;
using System.Windows.Forms;
public class SampleForm : Form {
    protected override bool ShowWithoutActivation {
        get { return Environment.GetCommandLineArgs().Length > 1; }
    }
}
public static class Fixture {
    [STAThread] public static void Main() {
        Application.Run(new SampleForm { Text="Winter CI fixture", Width=800, Height=600,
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
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr instance, IntPtr id);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor, out IconInfo info);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
    struct IconInfo { public int Icon, X, Y; public IntPtr Mask, Color; }
    public static string ArrowTip() {
        IconInfo info;
        if (!GetIconInfo(LoadCursor(IntPtr.Zero, new IntPtr(32512)), out info))
            throw new InvalidOperationException("Missing Windows arrow");
        if (info.Mask != IntPtr.Zero) DeleteObject(info.Mask);
        if (info.Color != IntPtr.Zero) DeleteObject(info.Color);
        return info.X + "," + info.Y;
    }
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
function Assert-Arrow([bool]$Candy) {
    for ($i=0; $i -lt 30; $i++) {
        Start-Sleep -Milliseconds 100
        $tip=[TargetWindow]::ArrowTip()
        if (($tip -ne $initialTip) -eq $Candy) {
            Write-Host "Candy enabled=$Candy, arrow hotspot=$tip"
            return
        }
    }
    throw "Arrow state mismatch. Original=$initialTip actual=$tip candy=$Candy"
}
$initialTip=[TargetWindow]::ArrowTip()
$checkArrow=!$FastSnow -and !$BackgroundGifts
$settings=Join-Path $env:LOCALAPPDATA 'CheWinterPreview'
New-Item -ItemType Directory -Force $settings | Out-Null
$rate=if ($FastSnow) {60} else {30}
$gifts=[int]$BackgroundGifts.IsPresent
Set-Content "$settings/settings.ini" -Value 'strong=1','snow=1', 'composerFrost=0',"candyArrow=$([int]$checkArrow)","santa=$gifts","giftMode=$gifts","fillWindow=$gifts","fastSnow=$([int]$FastSnow.IsPresent)" -Encoding ASCII
$winter=Start-Process ./dist/che-Winter-0.11-Test.exe -PassThru
try {
    Start-Sleep -Seconds 2
    $sample=if ($BackgroundGifts) {
        Start-Process $fixture -ArgumentList 'background' -PassThru
    } else {
        Start-Process $fixture -PassThru
    }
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
    if ($BackgroundGifts) {
        if ($scenario -ne 'fixture-background') { throw 'Expected an inactive test window' }
        # Request a flight explicitly so the benchmark does not depend on the random delay.
        Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
        $element=[System.Windows.Automation.AutomationElement]
        $scope=[System.Windows.Automation.TreeScope]
        $pidFilter=New-Object System.Windows.Automation.PropertyCondition($element::ProcessIdProperty,$winter.Id)
        $buttonFilter=New-Object System.Windows.Automation.PropertyCondition($element::AutomationIdProperty,'SantaTest')
        foreach ($window in $element::RootElement.FindAll($scope::Children,$pidFilter)) {
            $button=$window.FindFirst($scope::Descendants,$buttonFilter)
            if ($button) { break }
        }
        if (!$button) { throw 'Missing sleigh preview button' }
        $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        $scenario='gifts-background'
    }
    Write-Host "Strong mode: $scenario, target $rate FPS"
    & "$PSScriptRoot/Measure-Winter.ps1" -ProcessId $winter.Id -Seconds 12 -Scenario "$scenario-$rate" -Output "./dist/$scenario-$rate.csv"
    [TargetWindow]::MoveWindow($target,65,55,620,480,$true) | Out-Null
    Assert-WinterOverlay $true
    if ($checkArrow) {
        [TargetWindow]::SetCursorPos(120,160) | Out-Null
        Assert-Arrow $true
        [TargetWindow]::SetCursorPos(5,5) | Out-Null
        Assert-Arrow $false
        [TargetWindow]::SetCursorPos(120,160) | Out-Null
        Assert-Arrow $true
    }
    [TargetWindow]::ShowWindowAsync($target,6) | Out-Null
    Assert-WinterOverlay $false
    if ($checkArrow) { Assert-Arrow $false }
    [TargetWindow]::ShowWindowAsync($target,9) | Out-Null
    Assert-WinterOverlay $true
    if ($checkArrow) {
        [TargetWindow]::SetCursorPos(120,160) | Out-Null
        Assert-Arrow $true
        $signal=[Threading.EventWaitHandle]::OpenExisting('Local\ChatGPTWinterUpdateExit_v1')
        try { $signal.Set() | Out-Null } finally { $signal.Dispose() }
        if (!$winter.WaitForExit(5000)) { throw 'Winter did not exit' }
        Assert-Arrow $false
        return
    }
    $sample.CloseMainWindow() | Out-Null
    if (!$sample.WaitForExit(5000)) { throw 'Fixture did not close' }
    Assert-WinterOverlay $false
} finally {
    if ($sample -and !$sample.HasExited) { $sample.Kill() }
    if (!$winter.HasExited) { $winter.Kill(); $winter.WaitForExit() }
}
