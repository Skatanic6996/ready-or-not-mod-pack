[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$DotnetRoot
)

$ErrorActionPreference = 'Stop'
if (!$DotnetRoot) {
    $DotnetRoot = Split-Path -Parent (Get-Command dotnet -CommandType Application).Source
}

$source = (Resolve-Path -LiteralPath $Executable).Path
$out = New-Item -ItemType Directory -Path $OutputDirectory -Force
$exe = Join-Path $out.FullName 'RonModpack.exe'
$zip = Join-Path $out.FullName 'RON-Modpack-Windows-x64.zip'
$checksums = Join-Path $out.FullName 'SHA256SUMS.txt'
Copy-Item -LiteralPath $source -Destination $exe

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    $files = [ordered]@{
        'RonModpack.exe' = $exe
        'README.txt' = (Join-Path $PSScriptRoot 'Release-README.txt')
        'ModArchives/README.txt' = (Join-Path $PSScriptRoot 'ModArchives-README.txt')
        'scripts/New-DemoCatalog.ps1' = (Join-Path $PSScriptRoot 'New-DemoCatalog.ps1')
        'scripts/Build-LocalCatalog.ps1' = (Join-Path $PSScriptRoot 'Build-LocalCatalog.ps1')
        'AGENTS.md' = (Join-Path $PSScriptRoot '../AGENTS.md')
        'docs/Customize-Modpack.md' = (Join-Path $PSScriptRoot '../docs/Customize-Modpack.md')
        'examples/manifest.json' = (Join-Path $PSScriptRoot '../examples/manifest.json')
        'examples/recommended.json' = (Join-Path $PSScriptRoot '../examples/recommended.json')
        'licenses/dotnet/LICENSE.txt' = (Join-Path $DotnetRoot 'LICENSE.txt')
        'licenses/dotnet/ThirdPartyNotices.txt' = (Join-Path $DotnetRoot 'ThirdPartyNotices.txt')
    }
    foreach ($entry in $files.GetEnumerator()) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $entry.Value, $entry.Key, [IO.Compression.CompressionLevel]::Fastest) | Out-Null
    }
}
finally {
    $archive.Dispose()
}

$hashes = foreach ($asset in @($exe, $zip)) {
    $digest = (Get-FileHash -LiteralPath $asset -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $([IO.Path]::GetFileName($asset))"
}
$hashes | Set-Content -LiteralPath $checksums -Encoding ascii
