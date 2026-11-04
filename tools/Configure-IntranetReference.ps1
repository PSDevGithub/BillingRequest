param([Parameter(Mandatory)][Security.SecureString]$ConnectionString)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$output = Join-Path $root '.local/intranet-reference.dpapi'
$directory = Split-Path -Parent $output
[IO.Directory]::CreateDirectory($directory) | Out-Null
$plain = [Net.NetworkCredential]::new('', $ConnectionString).Password
try {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($plain)
    if ($builder.DataSource -ne '10.0.1.19\PSDEV1,15000' -or $builder.InitialCatalog.Trim() -ne 'PS_Intranet_Latest') {
        throw 'Only the approved PS_Intranet_Latest read source can be configured.'
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes($builder.ConnectionString)
    try {
        $cipher = [Security.Cryptography.ProtectedData]::Protect($bytes, $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
        [IO.File]::WriteAllText($output, [Convert]::ToBase64String($cipher))
    } finally { [Array]::Clear($bytes, 0, $bytes.Length) }
} finally {
    $plain = $null
    $ConnectionString.Dispose()
}
Write-Host 'Az Intranet jobforrás Windows DPAPI védelemmel beállítva.'
