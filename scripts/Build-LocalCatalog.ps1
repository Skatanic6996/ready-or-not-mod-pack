[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Recipe,
    [Parameter(Mandatory)][string]$ArchiveDirectory,
    [string]$Revision,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$catalog = Get-Content -LiteralPath $Recipe -Raw | ConvertFrom-Json -AsHashtable
$folder = Get-Item -LiteralPath $ArchiveDirectory
if (!$folder.PSIsContainer) { throw 'ArchiveDirectory must be a directory.' }
$manifest = Join-Path $folder.FullName 'manifest.json'
if ((Test-Path -LiteralPath $manifest) -and !$Force) {
    throw "A manifest already exists at $manifest. Use -Force after reviewing the replacement."
}
if ($Revision) { $catalog.revision = $Revision }
$missing = [Collections.Generic.List[string]]::new()
$archives = @(Get-ChildItem -LiteralPath $folder.FullName -File -Filter '*.zip' | Select-Object -ExpandProperty Name)
$versionSuffix = '-v[0-9][A-Za-z0-9.+_-]*'
foreach ($mod in $catalog.mods) {
    if (!$mod.packages -or $mod.packages.Count -eq 0) {
        throw "Mod $($mod.id) in the recipe has no packages."
    }
    foreach ($package in $mod.packages) {
        $name = $package.archive
        if ($name -notmatch '^[^/\\:*?"<>|]+\.zip$' -or $name -ne [IO.Path]::GetFileName($name)) {
            throw "Invalid ZIP name in the recipe: $name"
        }
        $stem = [IO.Path]::GetFileNameWithoutExtension($name)
        if ($stem -notmatch ($versionSuffix + '\z')) {
            $pattern = '^' + [regex]::Escape($stem) + $versionSuffix + '\.zip\z'
            $candidates = @($archives | Where-Object { $_ -match $pattern })
            if ($candidates.Count -gt 1) {
                throw "Multiple versions for $name. Pin one filename in the recipe or keep only one version in the folder."
            }
            if ($candidates.Count -eq 1) {
                $name = $candidates[0]
            }
        }
        $path = Join-Path $folder.FullName $name
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
            $missing.Add("$name — $($mod.name) $($package.label) $($mod.sourceUrl)".Trim())
            continue
        }
        $package.archive = $name
        $package.sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    }
}
if ($missing.Count) {
    throw ("Missing required ZIP files:" + [Environment]::NewLine + ($missing -join [Environment]::NewLine))
}

$draft = Join-Path $folder.FullName ('.manifest-' + [Guid]::NewGuid().ToString('N') + '.tmp')
try {
    $catalog | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $draft -Encoding utf8
    [IO.File]::Move($draft, $manifest, [bool]$Force)
}
finally {
    if (Test-Path -LiteralPath $draft) { Remove-Item -LiteralPath $draft }
}
Get-Item -LiteralPath $manifest
