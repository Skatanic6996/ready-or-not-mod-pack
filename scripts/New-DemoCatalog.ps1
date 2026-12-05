[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$recipe = Join-Path $PSScriptRoot 'examples/manifest.json'
if (!(Test-Path -LiteralPath $recipe)) {
    $recipe = Join-Path (Split-Path -Parent $PSScriptRoot) 'examples/manifest.json'
}
$definition = Get-Content -LiteralPath $recipe -Raw | ConvertFrom-Json
$demo = Join-Path ([IO.Path]::GetTempPath()) ('RON-Modpack-Demo-' + [guid]::NewGuid().ToString('N'))
$game = Join-Path $demo 'FakeGame'
$catalog = Join-Path $demo 'Catalog'
New-Item -ItemType Directory -Path (Join-Path $game 'ReadyOrNot/Content/Paks'), $catalog | Out-Null
New-Item -ItemType File -Path (Join-Path $game 'ReadyOrNot.exe') | Out-Null

Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($mod in $definition.mods) {
    foreach ($package in $mod.packages) {
        $archivePath = Join-Path $catalog $package.archive
        $zip = [IO.Compression.ZipFile]::Open($archivePath, [IO.Compression.ZipArchiveMode]::Create)
        try {
            $stem = [IO.Path]::GetFileNameWithoutExtension($package.archive)
            $entry = if ($package.target -eq 'voice') { "VO_MOD/Demo/$stem.ogg" } else { "$stem.pak" }
            $writer = [IO.StreamWriter]::new($zip.CreateEntry($entry).Open())
            try { $writer.Write('Synthetic installer fixture; not a game asset.') }
            finally { $writer.Dispose() }
        }
        finally { $zip.Dispose() }
    }
}

$manifest = & (Join-Path $PSScriptRoot 'Build-LocalCatalog.ps1') -Recipe $recipe -ArchiveDirectory $catalog
[pscustomobject]@{ Root = $demo; FakeGame = $game; Manifest = $manifest.FullName }
