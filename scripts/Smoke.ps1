# Run in a fresh Windows PowerShell process on an isolated Windows runner.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference='Stop'
$binary=(Resolve-Path $Exe).Path
$proc=Start-Process -FilePath $binary -PassThru
try {
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $element=[System.Windows.Automation.AutomationElement]
    $condition=New-Object System.Windows.Automation.PropertyCondition($element::ProcessIdProperty,$proc.Id)
    $scope=[System.Windows.Automation.TreeScope]
    $window=$null
    for ($i=0; $i -lt 60; $i++) {
        Start-Sleep -Milliseconds 250
        if ($proc.HasExited) { throw 'Early exit' }
        $candidate=$element::RootElement.FindFirst($scope::Children,$condition)
        if ($candidate -and $candidate.Current.Name -like '*Kontrol paneli*') { $window=$candidate; break }
    }
    if (!$window) { throw 'Panel missing' }
    function Find-WinterControl([string]$Name) {
        $match=New-Object System.Windows.Automation.PropertyCondition($element::AutomationIdProperty,$Name)
        $control=$window.FindFirst($scope::Descendants,$match)
        if (!$control) { throw "Missing $Name" }
        return $control
    }
    function Invoke-WinterButton([string]$Name) {
        (Find-WinterControl $Name).GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 250
    }
    function Switch-WinterOption([string]$Name) {
        $toggle=(Find-WinterControl $Name).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        $old=$toggle.Current.ToggleState
        $toggle.Toggle()
        Start-Sleep -Milliseconds 150
        if ($toggle.Current.ToggleState -eq $old) { throw "$Name did not toggle" }
        $toggle.Toggle()
    }
    foreach ($name in 'ThemeSwitch','SnowSwitch','FrostSwitch','SantaSwitch') { Switch-WinterOption $name }
    foreach ($name in 'SpeedSlider','DensitySlider') {
        $range=(Find-WinterControl $name).GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern)
        $old=$range.Current.Value
        $range.SetValue($range.Current.Maximum)
        if ($range.Current.Value -ne $range.Current.Maximum) { throw $name }
        $range.SetValue($old)
    }
    Invoke-WinterButton AdvancedTab
    foreach ($name in 'ComposerSwitch','EcoSwitch','StrongSwitch') { Switch-WinterOption $name }
    Invoke-WinterButton EffectsTab
    Invoke-WinterButton DoneButton
    if ($proc.HasExited) { throw 'Tray exit' }
    & "$PSScriptRoot/Measure-Winter.ps1" -ProcessId $proc.Id -Seconds 10 -Scenario idle -Output "$binary.idle.csv"
    $eventName=if ((Split-Path -Leaf $binary) -eq 'Winter.exe') { 'Local\CheWinterStoreExit_v1' } else { 'Local\ChatGPTWinterUpdateExit_v1' }
    $signal=[Threading.EventWaitHandle]::OpenExisting($eventName)
    try { $signal.Set() | Out-Null } finally { $signal.Dispose() }
    if (!$proc.WaitForExit(5000) -or $proc.ExitCode -ne 0) { throw 'Shutdown failed' }
} finally {
    if (!$proc.HasExited) { $proc.Kill() }
    $proc.Dispose()
}
