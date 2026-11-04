param(
    [string]$SqlPath = 'C:\Users\havasir\Documents\Billingrequest.sql',
    [string]$ServicePath = 'C:\Users\havasir\Documents\GitHub\BillingRequestService\Server',
    [string]$ClientPath = 'C:\Users\havasir\Documents\GitHub\BillingRequestFormClient\src'
)
$ErrorActionPreference = 'Stop'
$outputRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\docs'))
$sqlText = [IO.File]::ReadAllText($SqlPath)
$matches = [regex]::Matches($sqlText, '(?im)^CREATE\s+(?<type>TABLE|VIEW|FUNCTION|PROC(?:EDURE)?|TRIGGER)\s+\[(?<schema>[^\]]+)\]\.\[(?<name>[^\]]+)\]')
$objects = foreach ($match in $matches) {
    $type = $match.Groups['type'].Value.ToUpperInvariant()
    if ($type -eq 'PROC') { $type = 'PROCEDURE' }
    $name = $match.Groups['name'].Value
    $target = switch -Regex ($name) {
        'Currency' { 'Currency/master-data adapter; pending parity'; break }
        'SeniorPlanning|SpData|Forecast' { 'SeniorPlanning adapter and application calculations; pending'; break }
        'Invoice.*Rule|InvoiceDay|FollowingInvoice|GenerateCalendar|FirstEnable' { 'RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics'; break }
        'Mail|Notification|Dispatch' { 'Application dispatch/outbox and external adapter; pending'; break }
        'Report|KPI|MissedBilling' { 'Application reporting; basic invoice report implemented, legacy reports pending'; break }
        'Responsib|Manager|Senior|Staff|User|Job' { 'Master-data and scoped authorization adapters; pending'; break }
        'CheckFormExist' { 'BillingService.CheckName; implemented for new schema'; break }
        'clearBillingData|removeOldHistories' { 'No destructive replacement; retention policy requires separate design'; break }
        default { if ($type -eq 'TABLE') { 'Data mapping required; no source data copied' } else { 'Application query/policy; pending parity' } }
    }
    $status = switch -Regex ($target) {
        'implemented for new schema' { 'Atvezetve'; break }
        'partial|basic invoice report implemented' { 'Reszleges'; break }
        'No destructive replacement' { 'Elhagyasra javasolt'; break }
        default { 'Hianyzik' }
    }
    [pscustomobject]@{
        Type = $type
        Schema = $match.Groups['schema'].Value
        Name = $name
        Line = ($sqlText.Substring(0, $match.Index) -split "`n").Count
        Status = $status
        Target = $target
    }
}
$objects | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8 (Join-Path $outputRoot 'legacy-sql-inventory.json')
$lines = @(
    '# Legacy SQL leltár',
    '',
    'Forrás: Billingrequest.sql. Csak szöveges elemzés; SQL nem lett végrehajtva.',
    '',
    'A státusz az új rendszer bizonyított készültségét jelzi. A céloszlop az alkalmazásrétegbeli kiváltás gazdáját és a még szükséges munkát rögzíti.',
    '',
    '| Típus | Objektum | Forrás | Státusz | Cél / készültség |',
    '|---|---|---:|---|---|'
)
$lines += $objects | ForEach-Object { "| $($_.Type) | $($_.Schema).$($_.Name) | [L$($_.Line)](../../../Billingrequest.sql#L$($_.Line)) | $($_.Status) | $($_.Target) |" }
$lines | Set-Content -Encoding utf8 (Join-Path $outputRoot 'legacy-sql-inventory.md')
$source = [IO.File]::ReadAllText((Join-Path $ServicePath 'SAjax.svc.cs'))
$operations = [regex]::Matches($source, '(?m)^\s*public\s+(?:async\s+)?(?:Task<Stream>|Stream|void)\s+(?<name>\w+)\s*\(') | ForEach-Object {
    [pscustomobject]@{ Name = $_.Groups['name'].Value; Line = ($source.Substring(0, $_.Index) -split "`n").Count }
}
$operations | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $outputRoot 'legacy-service-operations.json')
$manifest = @()
foreach ($sourceRoot in @($ServicePath, $ClientPath)) {
    $files = & rg --files $sourceRoot -g '*.cs' -g '*.ts' -g '*.html' -g '*.csproj' -g '*.config' -g '!**/bin/**' -g '!**/obj/**' -g '!**/node_modules/**'
    foreach ($file in $files) { $hash = Get-FileHash -LiteralPath $file -Algorithm SHA256; $manifest += [pscustomobject]@{ Path = $file; SHA256 = $hash.Hash } }
}
$manifest += [pscustomobject]@{ Path = $SqlPath; SHA256 = (Get-FileHash -LiteralPath $SqlPath -Algorithm SHA256).Hash }
$manifest | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $outputRoot 'source-fingerprints.json')
$objects | Group-Object Type | Select-Object Name,Count
"Service operations: $($operations.Count); source fingerprints: $($manifest.Count)"
