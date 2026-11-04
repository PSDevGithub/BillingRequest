param(
    [Parameter(Mandatory)][string]$TenantId,
    [Parameter(Mandatory)][string]$ClientId,
    [Parameter(Mandatory)][Security.SecureString]$ClientSecret
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$output = Join-Path $root '.local/business-central-document.dpapi'
$directory = Split-Path -Parent $output
[IO.Directory]::CreateDirectory($directory) | Out-Null
$plain = [Net.NetworkCredential]::new('', $ClientSecret).Password
try {
    $json = @{ tenantId = $TenantId; clientId = $ClientId; clientSecret = $plain } | ConvertTo-Json -Compress
    $bytes = [Text.Encoding]::UTF8.GetBytes($json)
    try {
        $cipher = [Security.Cryptography.ProtectedData]::Protect($bytes, $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
        [IO.File]::WriteAllText($output, [Convert]::ToBase64String($cipher))
    } finally { [Array]::Clear($bytes, 0, $bytes.Length) }
} finally {
    $plain = $null
    $ClientSecret.Dispose()
}
Write-Host 'A Business Central dokumentumtár hitelesítése Windows DPAPI védelemmel beállítva.'
