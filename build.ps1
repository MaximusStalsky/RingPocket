$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $sources = @(Get-ChildItem -LiteralPath src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build'))
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:assets/RingPocket.ico /resource:assets/strings.json,RingPocket.Strings.json /resource:assets/RingPocket-hub.png,RingPocket.Hub.png /out:build/RingPocket.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll $sources
    if ($LASTEXITCODE -ne 0) { throw 'RingPocket compilation failed.' }
    Copy-Item -LiteralPath assets/RingPocket.ico -Destination build/RingPocket.ico
    $check = Start-Process -FilePath (Join-Path $PSScriptRoot 'build/RingPocket.exe') -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
    if ($check.ExitCode -ne 0) { throw "RingPocket self-test failed ($($check.ExitCode))." }
    Write-Output 'Built build/RingPocket.exe. Self-test passed.'
} finally { Pop-Location }
