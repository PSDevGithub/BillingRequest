param([ValidateSet('Inspect','Apply','Reset','RuleJobs','Smoke','Performance','Reference','LookupRepair','Document','Api','Email','EmailStatus','Developer','Generation')][string]$Mode = 'Inspect', [string]$Subject = '')
$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$credentialPath = Join-Path $solutionRoot '.local/dev2.connection.dpapi'
if (!(Test-Path -LiteralPath $credentialPath)) { throw 'The local Windows-protected dev2 connection is not configured.' }
$protectedConnection = (Get-Content -LiteralPath $credentialPath -Raw).Trim() | ConvertTo-SecureString
$connection = [Net.NetworkCredential]::new('', $protectedConnection).Password
$previousConnection = $env:BILLINGREQUEST_DEV2_CONNECTION
$previousApiConnection = $env:ConnectionStrings__BillingRequest
$previousProvider = $env:Database__Provider
$previousDeveloperSubject = $env:BILLINGREQUEST_DEVELOPER_SUBJECT
Push-Location $solutionRoot
try {
    if ($Mode -eq 'Api') {
        dotnet run --project src/BillingRequest.Api --no-build --launch-profile http
    } else {
        $env:BILLINGREQUEST_DEV2_CONNECTION = $connection
        if ($Mode -eq 'Developer') { if ([string]::IsNullOrWhiteSpace($Subject)) { throw 'Developer mode requires -Subject.' }; $env:BILLINGREQUEST_DEVELOPER_SUBJECT = $Subject }
        $argument = switch ($Mode) { 'Inspect' { '--inspect-dev2' }; 'Apply' { '--apply-dev2' }; 'Reset' { '--reset-dev2' }; 'RuleJobs' { '--repair-rule-jobs-dev2' }; 'Smoke' { '--smoke-dev2' }; 'Performance' { '--measure-performance-dev2' }; 'Reference' { '--sync-reference-dev2' }; 'LookupRepair' { '--repair-invoice-lookups-dev2' }; 'Document' { '--inspect-document-dev2' }; 'Email' { '--send-test-email-dev2' }; 'EmailStatus' { '--inspect-test-email-dev2' }; 'Developer' { '--promote-developer-dev2' }; 'Generation' { '--generate-rules-dev2' } }
        dotnet run --project tools/BillingRequest.Schema -c Release --no-build -- $argument
    }
    if ($LASTEXITCODE -ne 0) { throw ('Dev2 operation failed: ' + $Mode) }
} finally {
    $env:BILLINGREQUEST_DEV2_CONNECTION = $previousConnection
    $env:ConnectionStrings__BillingRequest = $previousApiConnection
    $env:Database__Provider = $previousProvider
    $env:BILLINGREQUEST_DEVELOPER_SUBJECT = $previousDeveloperSubject
    $connection = $null
    $protectedConnection.Dispose()
    Pop-Location
}
