param(
    [Parameter(Mandatory=$true)][ValidateSet('InspectLegacy','ProfileLegacy','QualityLegacy','ExportLegacy','ExportAttachments','ExportUsers','Validate','ApplyDev2','ApplyAttachments','ApplyUsers','RepairBillingDetails','SyncStorno','SyncCentralEmail','ReportDev2')][string]$Mode,
    [Alias('Input')][string]$PackagePath,
    [string]$InvoicePackageId
)
$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$project = Join-Path $solutionRoot 'tools/BillingRequest.LegacyImport'
Push-Location $solutionRoot
try {
    if ($Mode -eq 'Validate') {
        if ([string]::IsNullOrWhiteSpace($PackagePath)) { throw 'A csomagfájl megadása kötelező.' }
        dotnet run --project $project -- --validate ([IO.Path]::GetFullPath($PackagePath))
    } else {
        $credentialPath = Join-Path $solutionRoot '.local/dev2.connection.dpapi'
        if (!(Test-Path -LiteralPath $credentialPath)) { throw 'A Windows által védett dev2 kapcsolat nincs beállítva.' }
        $protectedConnection = (Get-Content -LiteralPath $credentialPath -Raw).Trim() | ConvertTo-SecureString
        $connection = [Net.NetworkCredential]::new('', $protectedConnection).Password
        $previousConnection = $env:BILLINGREQUEST_DEV2_CONNECTION
        $previousLegacyConnection = $env:BILLINGREQUEST_LEGACY_CONNECTION
        try {
            if ($Mode -in @('RepairBillingDetails','SyncStorno','SyncCentralEmail')) {
                $env:BILLINGREQUEST_LEGACY_CONNECTION = $connection
                $env:BILLINGREQUEST_DEV2_CONNECTION = $connection
                $argument = if ($Mode -eq 'SyncStorno') { '--sync-storno-dev2' } elseif ($Mode -eq 'SyncCentralEmail') { '--sync-central-email-dev2' } else { '--repair-billing-details-dev2' }
                dotnet run --project $project -c Release --no-build -- $argument
            } elseif ($Mode -in @('InspectLegacy','ProfileLegacy','QualityLegacy','ExportLegacy','ExportAttachments','ExportUsers')) {
                $env:BILLINGREQUEST_LEGACY_CONNECTION = $connection
                if ($Mode -eq 'ExportLegacy') {
                    if ([string]::IsNullOrWhiteSpace($PackagePath)) { throw 'A kimeneti csomagfájl megadása kötelező.' }
                    dotnet run --project $project -- --export-legacy ([IO.Path]::GetFullPath($PackagePath))
                } elseif ($Mode -eq 'ExportAttachments') {
                    if ([string]::IsNullOrWhiteSpace($PackagePath) -or [string]::IsNullOrWhiteSpace($InvoicePackageId)) { throw 'A számlacsomag-azonosító és a kimeneti fájl kötelező.' }
                    dotnet run --project $project -- --export-legacy-attachments $InvoicePackageId ([IO.Path]::GetFullPath($PackagePath))
                } elseif ($Mode -eq 'ExportUsers') {
                    if ([string]::IsNullOrWhiteSpace($PackagePath)) { throw 'A felhasználócsomag kimeneti fájlja kötelező.' }
                    dotnet run --project $project -- --export-legacy-users ([IO.Path]::GetFullPath($PackagePath))
                } else {
                    $argument = switch ($Mode) { 'InspectLegacy' { '--inspect-legacy' }; 'ProfileLegacy' { '--profile-legacy' }; default { '--quality-legacy' } }
                    dotnet run --project $project -- $argument
                }
            } else {
                if ([string]::IsNullOrWhiteSpace($PackagePath)) { throw 'A csomagfájl vagy csomagazonosító megadása kötelező.' }
                $env:BILLINGREQUEST_DEV2_CONNECTION = $connection
                if ($Mode -eq 'ApplyDev2') { dotnet run --project $project -- --apply-dev2 ([IO.Path]::GetFullPath($PackagePath)) }
                elseif ($Mode -eq 'ApplyAttachments') { dotnet run --project $project -- --apply-dev2-attachments ([IO.Path]::GetFullPath($PackagePath)) }
                elseif ($Mode -eq 'ApplyUsers') { dotnet run --project $project -- --apply-dev2-users ([IO.Path]::GetFullPath($PackagePath)) }
                else { dotnet run --project $project -- --report-dev2 $PackagePath }
            }
        } finally {
            $env:BILLINGREQUEST_DEV2_CONNECTION = $previousConnection
            $env:BILLINGREQUEST_LEGACY_CONNECTION = $previousLegacyConnection
            $connection = $null
            $protectedConnection.Dispose()
        }
    }
    if ($LASTEXITCODE -ne 0) { throw "A legacy import művelet hibával leállt: $Mode" }
} finally { Pop-Location }
