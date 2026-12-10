param([string]$Destination)
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
if (-not $Destination) { $Destination = Join-Path $project 'dist\release-only' }
$package = [IO.File]::ReadAllText((Join-Path $project 'dist\latest-package.txt')).Trim()
& (Join-Path $PSScriptRoot 'verify-package.ps1') -PackageDirectory $package
New-Item -ItemType Directory -Force $Destination | Out-Null
$base = Join-Path $Destination 'WSG-OpenXR-FG-Switcher'
Copy-Item -LiteralPath ($package + '.zip') -Destination ($base + '.zip') -Force
Copy-Item -LiteralPath ($package + '.version.json') -Destination ($base + '.version.json') -Force
$hash = (Get-FileHash -LiteralPath ($base + '.zip')).Hash.ToLowerInvariant()
[IO.File]::WriteAllText(($base + '.zip.sha256'), $hash + '  WSG-OpenXR-FG-Switcher.zip' + [char]10)
Write-Output "Prepared exact signed ZIP, checksum and feed: $Destination"
Write-Output 'Upload ZIP and checksum first, verify the public ZIP, then upload the signed version JSON last.'
