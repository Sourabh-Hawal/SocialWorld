[CmdletBinding()]
param(
    [string]$PackagePath = (Join-Path $PSScriptRoot '..\artifacts\socialworld-api'),
    [switch]$SkipEfModelCheck
)

$ErrorActionPreference = 'Stop'
$backendRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$packageCandidate = if ([IO.Path]::IsPathRooted($PackagePath)) { $PackagePath } else { Join-Path $backendRoot $PackagePath }
$resolvedPackage = [IO.Path]::GetFullPath($packageCandidate)

if (-not (Test-Path -LiteralPath $resolvedPackage -PathType Container)) {
    throw "Release package was not found: $resolvedPackage"
}
foreach ($required in @('SocialWorld.Api.dll', 'SocialWorld.Api.deps.json', 'SocialWorld.Api.runtimeconfig.json', 'release-manifest.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $resolvedPackage $required) -PathType Leaf)) {
        throw "Required release file is missing: $required"
    }
}
if (Test-Path -LiteralPath (Join-Path $resolvedPackage 'appsettings.Production.example.json')) {
    throw 'The production configuration template must not be shipped.'
}
if (Get-ChildItem -LiteralPath $resolvedPackage -Recurse -File -Filter 'secrets.json' -ErrorAction SilentlyContinue) {
    throw 'A user-secrets file is present in the release package.'
}

$manifest = Get-Content -LiteralPath (Join-Path $resolvedPackage 'release-manifest.json') -Raw | ConvertFrom-Json
foreach ($entry in $manifest.Files) {
    $file = Join-Path $resolvedPackage $entry.Path
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Manifest file is missing: $($entry.Path)" }
    $actual = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    if ($actual -ne $entry.Sha256) { throw "Manifest hash mismatch: $($entry.Path)" }
}

$migrationCount = @(Get-ChildItem -LiteralPath (Join-Path $backendRoot 'src\SocialWorld.Infrastructure\Persistence\Migrations') -File -Filter '*.cs' |
    Where-Object { $_.Name -match '^\d{14}_.+\.cs$' -and $_.Name -notlike '*.Designer.cs' }).Count
if ($migrationCount -ne 13) { throw "Expected 13 authoritative migrations; found $migrationCount." }
Write-Output "Release package checks passed; $migrationCount authoritative migrations are present."

if (-not $SkipEfModelCheck) {
    Push-Location $backendRoot
    try {
        & dotnet ef migrations has-pending-model-changes --project src\SocialWorld.Infrastructure\SocialWorld.Infrastructure.csproj --startup-project src\SocialWorld.Infrastructure\SocialWorld.Infrastructure.csproj --no-build
        if ($LASTEXITCODE -ne 0) { throw "EF model drift check failed with exit code $LASTEXITCODE." }
    }
    finally { Pop-Location }
}
Write-Output 'Deployment release gate passed. Database backup, restore and health checks remain environment-specific runbook steps.'
