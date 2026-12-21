# GitHub-hosted Windows runners have an elevated token.
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Expected an elevated test runner'
}
if ((Get-FileHash ./app/overlay.exe).Hash -ne (Get-FileHash ./dist/che-Winter-0.11-Test.exe).Hash) {
    throw 'Preview differs from the tested overlay'
}
foreach ($binary in './dist/che-Winter-0.11-Test.exe','./dist/Winter.exe') {
    $p = Start-Process $binary -ArgumentList '/background' -PassThru
    try {
        if (!$p.WaitForExit(10000) -or $p.ExitCode -ne 5) { throw "Expected access denied: $binary" }
    } finally {
        if (!$p.HasExited) { $p.Kill() }
    }
}
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
foreach ($binary in './app/overlay.exe','./dist/Winter.exe') {
    $binary = (Resolve-Path $binary).Path
    $hostPath = Join-Path (Split-Path $binary) 'UiHost.exe'
    & $compiler /nologo /target:winexe /platform:x64 "/reference:$binary" "/out:$hostPath" "$PSScriptRoot\UiHost.cs"
    if ($LASTEXITCODE) { throw 'UI host compilation failed' }
}
