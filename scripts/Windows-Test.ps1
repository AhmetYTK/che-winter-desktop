# Run from the extracted test kit under Windows PowerShell.
$ErrorActionPreference='Stop'
$binary=Join-Path $PSScriptRoot 'che-Winter-0.11-Test.exe'
$expected=((Get-Content "$binary.sha256" -Raw).Trim() -split '\s+')[0]
if ((Get-FileHash $binary -Algorithm SHA256).Hash -ne $expected) { throw 'File checksum mismatch' }
$mutex=$null
if ([Threading.Mutex]::TryOpenExisting('Local\ChatGPTWinterOverlay_v1',[ref]$mutex)) {
    $mutex.Dispose()
    throw 'Close Winter from the system tray before running this test.'
}
$log=Join-Path $PSScriptRoot 'test-result.txt'
try {
    'Running panel checks and collecting 10 idle samples...' | Tee-Object -FilePath $log
    & "$PSScriptRoot/Smoke.ps1" -Exe $binary | Out-String | Tee-Object -FilePath $log -Append
    'Panel checks passed.' | Tee-Object -FilePath $log -Append
    $app=Start-Process -FilePath $binary -PassThru
    Write-Host 'Open the ChatGPT desktop app. Choose the desired Winter settings and hide the panel.'
    Read-Host 'Press Enter and switch to ChatGPT within 5 seconds' | Out-Null
    Start-Sleep -Seconds 5
    $csv=Join-Path $PSScriptRoot 'manual-session.csv'
    & "$PSScriptRoot/Measure-Winter.ps1" -ProcessId $app.Id -Seconds 60 -Scenario manual -Output $csv |
        Out-String | Tee-Object -FilePath $log -Append
    '60 samples saved in manual-session.csv. Exit Winter using the system tray.' | Tee-Object -FilePath $log -Append
} catch {
    "Error: $($_.Exception.Message)" | Out-File $log -Append
    throw
}
