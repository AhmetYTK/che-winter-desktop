# Run only on the disposable Windows build host.
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Requires isolated CI profile' }

# Prepare exercises extraction without installing shortcuts or registry entries.
function Test-WinterExtraction {
    $env:LOCALAPPDATA=Join-Path $env:RUNNER_TEMP 'WinterExtraction'
    $expected=(Get-FileHash ./app/overlay.exe).Hash
    foreach ($phase in 'clean','corrupt','reuse') {
        if ($phase -eq 'corrupt') { Set-Content -Path $file.FullName -Value 'broken' }
        $worker=Start-Process ./setup/app.exe -ArgumentList '/prepare' -PassThru -Wait
        if ($worker.ExitCode -ne 0) { throw "Preparation failed: $phase" }
        $file=Get-ChildItem $env:LOCALAPPDATA -Recurse -Filter 'ChatGPT Winter.exe'
        if (@($file).Count -ne 1 -or (Get-FileHash $file.FullName).Hash -ne $expected) { throw "Payload mismatch: $phase" }
        Write-Host "Payload check passed ($phase)"
    }
}
$original=$env:LOCALAPPDATA
try { Test-WinterExtraction } finally { $env:LOCALAPPDATA=$original }

# Test-only identity. Never submit this package or upload it as a release artifact.
$env:STORE_NAME='Winter.PackageValidation'
$env:STORE_PUBLISHER='CN=Local Packaging Test'
$env:STORE_DISPLAY='Local Packaging Test'
python build.py msix
if ($LASTEXITCODE) { throw 'MakeAppx failed' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path dist/che-Winter.msix).Path)
try {
    $binaries=@($archive.Entries | Where-Object { $_.FullName -match '\.(exe|dll|ps1|go|cs)$' })
    if ($binaries.Count -ne 1 -or $binaries[0].FullName -ne 'Winter.exe') { throw 'Unexpected Store contents' }
    Write-Host 'MSIX contains only the precompiled Store application and packaging assets'
} finally { $archive.Dispose() }
