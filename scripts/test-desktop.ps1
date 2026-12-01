$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'build\RingPocket.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Run build.ps1 first.' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('RingPocket-check-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($scratch)
try {
    $transfer = Join-Path $scratch 'TransferCheck.exe'
    & $compiler /nologo /target:winexe /platform:x64 /codepage:65001 "/out:$transfer" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll (Join-Path $root 'tests\TransferCheck.cs')
    if ($LASTEXITCODE) { throw 'TransferCheck compilation failed.' }
    $p = Start-Process $transfer -ArgumentList ('"' + $exe + '" "' + $scratch + '"') -PassThru -Wait -WindowStyle Hidden
    Get-Content -LiteralPath (Join-Path $scratch 'report.txt')
    if ($p.ExitCode) { throw 'TransferCheck failed.' }

    $shellCheck = Join-Path $scratch 'ShellCheck.exe'
    $sources = @(Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object { $_.FullName })
    & $compiler /nologo /target:exe /main:ShellCheck /platform:x64 /codepage:65001 "/out:$shellCheck" "/resource:$(Join-Path $root 'assets\strings.json'),RingPocket.Strings.json" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll $sources (Join-Path $root 'tests\ShellCheck.cs')
    if ($LASTEXITCODE) { throw 'ShellCheck compilation failed.' }
    & $shellCheck $scratch
    if ($LASTEXITCODE) { throw 'ShellCheck failed.' }

    $languageCheck = Join-Path $scratch 'LanguageCheck.exe'
    & $compiler /nologo /target:exe /main:LanguageCheck /platform:x64 /codepage:65001 "/out:$languageCheck" "/resource:$(Join-Path $root 'assets\strings.json'),RingPocket.Strings.json" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll $sources (Join-Path $root 'tests\LanguageCheck.cs')
    if ($LASTEXITCODE) { throw 'LanguageCheck compilation failed.' }
    & $languageCheck $scratch
    if ($LASTEXITCODE) { throw 'LanguageCheck failed.' }

    $gridCheck = Join-Path $scratch 'GridCheck.exe'
    & $compiler /nologo /target:exe /main:GridCheck /platform:x64 /codepage:65001 "/out:$gridCheck" "/resource:$(Join-Path $root 'assets\strings.json'),RingPocket.Strings.json" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll $sources (Join-Path $root 'tests\GridCheck.cs')
    if ($LASTEXITCODE) { throw 'GridCheck compilation failed.' }
    & $gridCheck $scratch
    if ($LASTEXITCODE) { throw 'GridCheck failed.' }
} finally {
    $dir = Get-Item -LiteralPath $scratch
    if ($dir.Parent.FullName -ne [IO.Path]::GetTempPath().TrimEnd('\') -or $dir.Name -notmatch '^RingPocket-check-[0-9a-f]{32}$') { throw 'Unexpected test folder.' }
    $dir.Delete($true)
}
