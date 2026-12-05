[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$demo = Join-Path ([System.IO.Path]::GetTempPath()) ('RON-Modpack-Demo-' + [guid]::NewGuid().ToString('N'))
$game = Join-Path $demo 'FakeGame'
$catalog = Join-Path $demo 'Catalog'
New-Item -ItemType Directory -Path (Join-Path $game 'ReadyOrNot\Content\Paks'), $catalog | Out-Null
New-Item -ItemType File -Path (Join-Path $game 'ReadyOrNot.exe') | Out-Null

$mods = foreach ($item in @(
    @{ Id = 'demo-recommended'; Name = 'Demo · recommended package'; NameUk = 'Демо · рекомендований пакет'; Requires = @('demo-support') },
    @{ Id = 'demo-optional'; Name = 'Demo · alternative package'; NameUk = 'Демо · альтернативний пакет'; Conflicts = @('demo-recommended') },
    @{ Id = 'demo-support'; Name = 'Demo · shared files'; NameUk = 'Демо · спільні файли' }
)) {
    $package = Join-Path $demo ($item.Id + '.pak')
    $archiveName = $item.Id + '.zip'
    $archive = Join-Path $catalog $archiveName
    Set-Content -LiteralPath $package -Value 'Synthetic installer fixture; not a game asset.'
    Compress-Archive -LiteralPath $package -DestinationPath $archive
    @{
        Id = $item.Id
        Name = $item.Name
        NameUk = $item.NameUk
        Version = '1.0'
        Description = 'Test package for checking the manager in a separate folder.'
        DescriptionUk = 'Тестовий пакет для перевірки менеджера в окремій папці.'
        Coop = 'Demo'
        CoopUk = 'Демонстрація'
        Archive = $archiveName
        Sha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
        Requires = @($item.Requires | Where-Object { $_ })
        Conflicts = @($item.Conflicts | Where-Object { $_ })
    }
}
$manifest = Join-Path $catalog 'manifest.json'
@{ Revision = 'demo-3'; Recommended = @('demo-recommended'); Mods = @($mods) } |
    ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifest -Encoding utf8

[pscustomobject]@{ Root = $demo; FakeGame = $game; Manifest = $manifest }
