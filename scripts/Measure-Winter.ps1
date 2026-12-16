param(
    [Parameter(Mandatory)][int]$ProcessId,
    [ValidateRange(3,3600)][int]$Seconds=60,
    [string]$Scenario='foreground',
    [string]$Output='winter-metrics.csv'
)
$ErrorActionPreference='Stop'
$proc=Get-Process -Id $ProcessId
$cores=[Environment]::ProcessorCount
$clock=[Diagnostics.Stopwatch]::StartNew()
$previous=$proc.TotalProcessorTime.TotalSeconds
$last=$clock.Elapsed.TotalSeconds
$rows=for ($i=0; $i -lt $Seconds; $i++) {
    Start-Sleep -Seconds 1
    $gpu=$null
    try {
        $engines=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter "Name LIKE 'pid[_]${ProcessId}[_]%'" -ErrorAction Stop
        if ($engines) { $gpu=($engines | Measure-Object UtilizationPercentage -Maximum).Maximum }
    } catch { if ($i -eq 0) { Write-Warning 'GPU counter unavailable' } }
    $proc.Refresh()
    if ($proc.HasExited) { throw 'Winter exited during measurement' }
    $current=$proc.TotalProcessorTime.TotalSeconds
    $now=$clock.Elapsed.TotalSeconds
    [pscustomobject]@{
        Scenario=$Scenario
        ProcessId=$ProcessId
        Seconds=[math]::Round($now,3)
        CPUPercent=[math]::Round(100*($current-$previous)/($cores*($now-$last)),3)
        GPUBusiestEnginePercent=$gpu
        WorkingSetMiB=[math]::Round($proc.WorkingSet64/1MB,2)
        PrivateMiB=[math]::Round($proc.PrivateMemorySize64/1MB,2)
    }
    $last=$now
    $previous=$current
}
$rows | Export-Csv -Path $Output -NoTypeInformation -Encoding UTF8
foreach ($field in 'CPUPercent','GPUBusiestEnginePercent','WorkingSetMiB','PrivateMiB') {
    $rows | Where-Object { $null -ne $_.$field } | Measure-Object -Property $field -Average -Maximum
}
