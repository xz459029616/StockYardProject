param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [string]$Note = "No note"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$versionFile = Join-Path $root "VERSION.json"
$changelogFile = Join-Path $root "CHANGELOG.md"
$snapshotRoot = Join-Path $root "snapshots"

if (-not (Test-Path $versionFile)) {
    throw "VERSION.json not found: $versionFile"
}

$current = Get-Content -Path $versionFile -Raw -Encoding UTF8 | ConvertFrom-Json
$oldVersion = [string]$current.currentVersion
$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$snapshotName = "rollback-$oldVersion-$stamp"
$snapshotPath = Join-Path $snapshotRoot $snapshotName

New-Item -ItemType Directory -Force -Path $snapshotPath | Out-Null

$items = @(
    "src",
    "database",
    "tests",
    "web/StockYardWeb/src",
    "web/StockYardWeb/.env.production",
    "web/StockYardWeb/.env.development",
    "web/StockYardWeb/package.json",
    "StockYardPlatform.sln",
    "Directory.Build.props",
    "global.json",
    "README.md",
    "VERSION.json",
    "CHANGELOG.md"
)

foreach ($item in $items) {
    $src = Join-Path $root $item
    if (Test-Path $src) {
        $dst = Join-Path $snapshotPath $item
        $parent = Split-Path -Parent $dst
        if ($parent -and -not (Test-Path $parent)) {
            New-Item -ItemType Directory -Force -Path $parent | Out-Null
        }
        Copy-Item -Path $src -Destination $dst -Recurse -Force
    }
}

$current.previousVersion = $oldVersion
$current.currentVersion = $Version
$current.releasedAt = (Get-Date).ToString("yyyy-MM-ddTHH:mm:sszzz")
$current.lastSnapshot = [pscustomobject]@{
    name       = $snapshotName
    path       = $snapshotPath
    fromVersion = $oldVersion
    toVersion   = $Version
    createdAt  = (Get-Date).ToString("yyyy-MM-ddTHH:mm:sszzz")
}

$json = $current | ConvertTo-Json -Depth 8
Set-Content -Path $versionFile -Value $json -Encoding UTF8

$entry = @"
## $Version - $((Get-Date).ToString('yyyy-MM-dd HH:mm'))
- Note: $Note
- Previous version: $oldVersion
- Rollback snapshot: $snapshotPath
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.
"@

Add-Content -Path $changelogFile -Value $entry -Encoding UTF8

Write-Output "Snapshot created: $snapshotPath"
Write-Output "VERSION.json updated: $oldVersion -> $Version"
Write-Output "CHANGELOG.md appended"
