param([Parameter(Mandatory=$true)][string]$Compiler)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'build\RingPocket.exe'
$icon = Join-Path $root 'build\RingPocket.ico'
$license = Join-Path $root 'LICENSE'
$readme = Join-Path $root 'README.md'
$guides = @('docs\README.ru.md','docs\README.es.md','docs\README.pt-BR.md','docs\README.de.md','docs\README.zh-CN.md','docs\README.ja.md','docs\layouts.png','assets\RingPocket-hub.png')
foreach ($path in (@($Compiler, $exe, $icon, $license, $readme) + @($guides | ForEach-Object { Join-Path $root $_ }))) {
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
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($relative in (@('build\RingPocket.exe','build\RingPocket.ico','LICENSE','README.md') + $guides)) {
        $entry = if ($relative.StartsWith('build\')) { Split-Path -Leaf $relative } else { $relative.Replace('\','/') }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $root $relative), $entry, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose() }
$lines = foreach ($path in @($setup, $zip)) { '{0}  {1}' -f (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant(), (Split-Path -Leaf $path) }
[IO.File]::WriteAllLines((Join-Path $dist 'SHA256SUMS.txt'), [string[]]$lines, [Text.UTF8Encoding]::new($false))
