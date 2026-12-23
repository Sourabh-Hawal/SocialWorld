[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\artifacts\socialworld-api'),
    [string]$Runtime,
    [switch]$SelfContained,
    [switch]$CleanOutput,
    [switch]$SkipRestore
)

$ErrorActionPreference = 'Stop'
$backendRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $backendRoot 'src\SocialWorld.Api\SocialWorld.Api.csproj'
$outputCandidate = if ([IO.Path]::IsPathRooted($OutputPath)) { $OutputPath } else { Join-Path $backendRoot $OutputPath }
$resolvedOutput = [IO.Path]::GetFullPath($outputCandidate)

if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw "API project was not found: $project"
}
if ($resolvedOutput.StartsWith($backendRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -eq $false) {
    throw "OutputPath must remain inside the backend workspace: $resolvedOutput"
}
if ($CleanOutput -and (Test-Path -LiteralPath $resolvedOutput)) {
    if ($PSCmdlet.ShouldProcess($resolvedOutput, 'Remove the previous release output')) {
        Remove-Item -LiteralPath $resolvedOutput -Recurse -Force
    }
}
New-Item -ItemType Directory -Path $resolvedOutput -Force | Out-Null

Push-Location $backendRoot
try {
    if ($SkipRestore) {
        Write-Output 'Skipping restore because a locked restore was completed by the caller.'
    } else {
        Write-Output 'Restoring the locked backend dependency graph.'
        & dotnet restore SocialWorld.sln --locked-mode -m:1
        if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE." }
    }

    $publishArguments = @('publish', $project, '--configuration', 'Release', '--no-restore', '--output', $resolvedOutput,
        '-p:DebugType=None', '-p:DebugSymbols=false', '-m:1', '-v:minimal')
    if ($Runtime) { $publishArguments += @('--runtime', $Runtime) }
    if ($SelfContained) { $publishArguments += '--self-contained' }
    Write-Output "Publishing the API to $resolvedOutput."
    & dotnet @publishArguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }
}
finally {
    Pop-Location
}

$apiAssembly = Join-Path $resolvedOutput 'SocialWorld.Api.dll'
if (-not (Test-Path -LiteralPath $apiAssembly -PathType Leaf)) {
    throw "The published API assembly is missing: $apiAssembly"
}
if (Test-Path -LiteralPath (Join-Path $resolvedOutput 'appsettings.Production.example.json')) {
    throw 'The production configuration template must not be included in a release package.'
}
if (Get-ChildItem -LiteralPath $resolvedOutput -Recurse -File -Filter 'secrets.json' -ErrorAction SilentlyContinue) {
    throw 'A user-secrets file was found in the release package.'
}

$manifest = [ordered]@{
    Application = 'SocialWorld.Api'
    Configuration = 'Release'
    CreatedUtc = [DateTime]::UtcNow.ToString('O')
    Runtime = if ($Runtime) { $Runtime } else { 'framework-dependent' }
    SelfContained = [bool]$SelfContained
    Files = @(
        Get-ChildItem -LiteralPath $resolvedOutput -Recurse -File |
            Where-Object Name -ne 'release-manifest.json' |
            ForEach-Object {
                [ordered]@{
                    Path = $_.FullName.Substring($resolvedOutput.Length).TrimStart([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar).Replace('\', '/')
                    Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
                }
            }
    )
}
$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $resolvedOutput 'release-manifest.json') -Encoding UTF8
Write-Output "Release package and manifest created at $resolvedOutput."
