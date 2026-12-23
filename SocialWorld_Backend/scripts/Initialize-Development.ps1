param([switch]$TrustCertificate)
$ErrorActionPreference = 'Stop'
$phase3Backend = Split-Path -Parent $PSScriptRoot
$phase3Project = Join-Path $phase3Backend 'src/SocialWorld.Api/SocialWorld.Api.csproj'
[xml]$phase3ProjectXml = Get-Content -LiteralPath $phase3Project
$phase3SecretsId = [string]$phase3ProjectXml.Project.PropertyGroup.UserSecretsId
$phase3SecretsFile = Join-Path ([Environment]::GetFolderPath('ApplicationData')) "Microsoft\UserSecrets\$phase3SecretsId\secrets.json"
$phase3ExistingKey = $null
if (Test-Path -LiteralPath $phase3SecretsFile) {
    $phase3Secrets = Get-Content -LiteralPath $phase3SecretsFile -Raw | ConvertFrom-Json
    $phase3ExistingKey = $phase3Secrets.'Jwt:SigningKey'
    if (-not $phase3ExistingKey -and $phase3Secrets.Jwt) { $phase3ExistingKey = $phase3Secrets.Jwt.SigningKey }
}
if ($phase3ExistingKey) {
    try { $phase3ValidKey = [Convert]::FromBase64String($phase3ExistingKey).Length -ge 32 }
    catch { $phase3ValidKey = $false }
    if (-not $phase3ValidKey) { throw 'The existing development JWT key is invalid. Update Jwt:SigningKey in user secrets; it has not been overwritten.' }
    Write-Output 'Existing development signing key preserved.'
} else {
    $phase3Bytes = New-Object byte[] 32
    $phase3Random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $phase3Random.GetBytes($phase3Bytes) } finally { $phase3Random.Dispose() }
    $phase3NewKey = [Convert]::ToBase64String($phase3Bytes)
    & dotnet user-secrets set 'Jwt:SigningKey' $phase3NewKey --project $phase3Project
    if ($LASTEXITCODE -ne 0) { throw 'Unable to save the development signing key.' }
    $phase3NewKey = $null
    [Array]::Clear($phase3Bytes, 0, $phase3Bytes.Length)
    Write-Output 'Development signing key generated outside the repository; its value is not displayed.'
}
& dotnet dev-certs https --check
if ($LASTEXITCODE -ne 0) {
    & dotnet dev-certs https
    if ($LASTEXITCODE -ne 0) { throw 'Unable to create the HTTPS development certificate.' }
}
if ($TrustCertificate) {
    & dotnet dev-certs https --trust
    if ($LASTEXITCODE -ne 0) { throw 'HTTPS certificate trust was not completed.' }
}
Write-Output 'Start from SocialWorld_Backend: dotnet run --project src/SocialWorld.Api --launch-profile https'
Write-Output 'Swagger: https://localhost:7443/swagger'
