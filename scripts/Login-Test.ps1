# Use only on an isolated Windows runner.
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path './app/UiHost.exe').Path
$path = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$name = 'che Winter Preview'
if (Get-ItemProperty -Path $path -Name $name -ErrorAction SilentlyContinue) { throw 'Occupied login entry' }
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$element = [System.Windows.Automation.AutomationElement]
$scope = [System.Windows.Automation.TreeScope]
function Find-Control($root, $property, $value, $tree) {
    $match = [System.Windows.Automation.PropertyCondition]::new($property, $value)
    for ($i=0; $i -lt 50; $i++) {
        $found = $root.FindFirst($tree, $match)
        if ($found) { return $found }
        Start-Sleep -Milliseconds 200
    }
    throw "Missing $value"
}
function Switch-Login($process) {
    $panel = Find-Control $element::RootElement $element::ProcessIdProperty $process.Id $scope::Children
    $tab = Find-Control $panel $element::AutomationIdProperty 'AdvancedTab' $scope::Descendants
    $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 400
    $toggle = Find-Control $panel $element::AutomationIdProperty 'LoginSwitch' $scope::Descendants
    $toggle.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle()
    Start-Sleep -Milliseconds 300
}
function Stop-Preview($process) {
    $signal = [Threading.EventWaitHandle]::OpenExisting('Local\ChatGPTWinterUpdateExit_v1')
    try { $signal.Set() | Out-Null } finally { $signal.Dispose() }
    if (!$process.WaitForExit(5000)) { throw 'Exit timed out' }
}
try {
    $settings = Join-Path $env:LOCALAPPDATA 'CheWinterPreview/settings.ini'
    New-Item -ItemType Directory -Force (Split-Path $settings) | Out-Null
    Set-Content $settings -Value 'enabled=1','seenRelease=0.11.0-preview' -Encoding ASCII
    $proc = Start-Process $exe -ArgumentList '/background' -PassThru
    $panel = Find-Control $element::RootElement $element::ProcessIdProperty $proc.Id $scope::Children
    $done = Find-Control $panel $element::AutomationIdProperty 'NotesDone' $scope::Descendants
    if ($done.Current.IsOffscreen) { throw 'Missing release notes' }
    $done.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 600
    if (!(Select-String -Quiet -Path $settings -Pattern '^seenRelease=0[.]11[.]0-preview[.]5$')) {
        throw 'Release acknowledgment was not saved'
    }
    Stop-Preview $proc
    $proc = Start-Process $exe -PassThru
    Switch-Login $proc
    $command = Get-ItemPropertyValue $path $name
    if ($command -ne ('"' + (Resolve-Path './app/overlay.exe').Path + '" /background')) { throw 'Unexpected command' }
    Stop-Preview $proc
    $proc = Start-Process $exe -ArgumentList '/background' -PassThru
    Start-Sleep -Seconds 3
    $proc.Refresh()
    if ($proc.HasExited -or $proc.MainWindowHandle -ne 0) { throw 'Silent start failed' }
    $second = Start-Process $exe -PassThru
    if (!$second.WaitForExit(5000)) { throw 'Duplicate process' }
    Switch-Login $proc
    if (Get-ItemProperty $path -Name $name -ErrorAction SilentlyContinue) { throw 'Entry remains' }
    Stop-Preview $proc
} finally {
    if ($proc -and !$proc.HasExited) { $proc.Kill() }
    Remove-ItemProperty $path -Name $name -ErrorAction SilentlyContinue
}
