param([Parameter(Mandatory=$true)][string]$Compiler)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'build\RingPocket.exe'
$icon = Join-Path $root 'build\RingPocket.ico'
$license = Join-Path $root 'LICENSE'
$readme = Join-Path $root 'README.md'
foreach ($path in @($Compiler, $exe, $icon, $license, $readme)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Required file missing: $path" }
}
$version = (Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid product version: $version" }
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$setup = Join-Path $dist "RingPocket-Setup-$version-x64.exe"
$zip = Join-Path $dist "RingPocket-$version-x64.zip"
& $Compiler "/DAppVersion=$version" (Join-Path $root 'packaging\RingPocket.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compiler failed: $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) { throw 'Installer was not produced.' }
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -LiteralPath $exe,$icon,$license,$readme -DestinationPath $zip
$lines = foreach ($path in @($setup, $zip)) { '{0}  {1}' -f (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant(), (Split-Path -Leaf $path) }
[IO.File]::WriteAllLines((Join-Path $dist 'SHA256SUMS.txt'), [string[]]$lines, [Text.UTF8Encoding]::new($false))
