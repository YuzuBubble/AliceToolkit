[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$manifestPath = Join-Path $PSScriptRoot 'GameMedia.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$files = @($manifest.Icons) + @($manifest.Announcements)
$allowedHosts = @('cdn.gachabase.net', 'enka.network', 'patchwiki.biligame.com', 'sdk-webstatic.mihoyo.com')
$restored = 0

foreach ($group in ($files | Group-Object -Property File)) {
    $entry = $group.Group[0]
    if ($entry.File -cnotmatch '^(icons|announcements)/[a-z0-9-]+\.(png|jpeg|jpg)$') {
        throw "无效的素材路径：$($entry.File)"
    }

    $uri = [uri]$entry.Url
    $origins = @($group.Group | Select-Object -Property Url, Sha256 -Unique)
    if (!$uri.IsAbsoluteUri -or $uri.Scheme -ne 'https' -or $uri.DnsSafeHost -notin $allowedHosts -or
        $uri.UserInfo -or !$uri.IsDefaultPort -or $entry.Sha256 -notmatch '^[a-f0-9]{64}$' -or $origins.Count -ne 1) {
        throw "无效的素材来源或校验值：$($entry.File)"
    }

    $target = Join-Path $PSScriptRoot $entry.File
    if ((Test-Path -LiteralPath $target -PathType Leaf) -and
        (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -eq $entry.Sha256) {
        continue
    }

    $directory = Split-Path -Parent $target
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $temporary = Join-Path $directory ([IO.Path]::GetRandomFileName() + '.download')
    try {
        Invoke-WebRequest -Uri $uri -OutFile $temporary -UseBasicParsing -MaximumRedirection 2 -TimeoutSec 30
        if ((Get-FileHash -LiteralPath $temporary -Algorithm SHA256).Hash -ne $entry.Sha256) {
            throw "素材内容与清单不一致：$($entry.File)"
        }
        Move-Item -LiteralPath $temporary -Destination $target -Force
        $restored++
    }
    finally {
        if (Test-Path -LiteralPath $temporary -PathType Leaf) {
            Remove-Item -LiteralPath $temporary -Force
        }
    }
}

Write-Output "素材校验完成，本次下载 $restored 张。"
