param(
    [string]$DocsPath = (Join-Path $PSScriptRoot '..\docs'),
    [string]$LegacyClientPath = 'C:\Users\havasir\Documents\GitHub\BillingRequestFormClient\src\app'
)

$ErrorActionPreference = 'Stop'
$docs = [IO.Path]::GetFullPath($DocsPath)
$operations = Get-Content -LiteralPath (Join-Path $docs 'legacy-service-operations.json') -Raw | ConvertFrom-Json
$sql = Get-Content -LiteralPath (Join-Path $docs 'legacy-sql-inventory.json') -Raw | ConvertFrom-Json
$matrix = Get-Content -LiteralPath (Join-Path $docs 'BR-01-FUNCTION-MATRIX.md') -Raw
$tests = Get-Content -LiteralPath (Join-Path $docs 'BR-01-PARITY-TESTS.md') -Raw
$decisions = Get-Content -LiteralPath (Join-Path $docs 'BR-01-DECISIONS.md') -Raw

if ($operations.Count -ne 58) { throw "Expected 58 legacy operations, found $($operations.Count)." }
$matrixNames = [regex]::Matches($matrix, '(?m)^\| OP-\d{3} \| \[(?<name>[^\]]+)\]') |
    ForEach-Object { $_.Groups['name'].Value }
if ($matrixNames.Count -ne 58) { throw "Expected 58 operation rows in BR-01 matrix, found $($matrixNames.Count)." }
$missingOperations = $operations.Name | Where-Object { $_ -notin $matrixNames }
$extraOperations = $matrixNames | Where-Object { $_ -notin $operations.Name }
if ($missingOperations -or $extraOperations) {
    throw "Operation mismatch. Missing: $($missingOperations -join ', '); extra: $($extraOperations -join ', ')."
}

$clientEndpointPattern = 'ServiceURL\s*\+\s*["''](?<name>[^"'']+)'
$clientEndpoints = Get-ChildItem -LiteralPath $LegacyClientPath -Recurse -Filter '*.ts' |
    ForEach-Object { [regex]::Matches((Get-Content -LiteralPath $_.FullName -Raw), $clientEndpointPattern) } |
    ForEach-Object { $_.Groups['name'].Value } |
    Sort-Object -Unique
if ($clientEndpoints.Count -ne 52) { throw "Expected 52 static legacy client endpoints, found $($clientEndpoints.Count)." }
foreach ($orphan in @('GetAllFormsTest', 'GetSeniorPlanningData', 'GetSeniorPlanningDataWithCurrency')) {
    if ($orphan -notin $clientEndpoints -or $matrix -notmatch [regex]::Escape($orphan)) {
        throw "Legacy client-only endpoint is not accounted for: $orphan"
    }
}

$expectedSqlCounts = @{ FUNCTION = 48; PROCEDURE = 30; TABLE = 36; VIEW = 77 }
foreach ($entry in $expectedSqlCounts.GetEnumerator()) {
    $actual = @($sql | Where-Object Type -eq $entry.Key).Count
    if ($actual -ne $entry.Value) { throw "Expected $($entry.Value) $($entry.Key) objects, found $actual." }
}
$allowedStatuses = @('Atvezetve', 'Reszleges', 'Hianyzik', 'Elhagyasra javasolt')
$invalidSql = @($sql | Where-Object { [string]::IsNullOrWhiteSpace($_.Target) -or $_.Status -notin $allowedStatuses })
if ($invalidSql.Count) { throw "SQL inventory contains $($invalidSql.Count) unclassified objects." }

$testIds = [regex]::Matches($tests, '(?m)^\| (PAR-\d{3}) \|') | ForEach-Object Value
if ($testIds.Count -lt 25 -or $testIds.Count -ne @($testIds | Select-Object -Unique).Count) {
    throw 'Parity test catalog must contain at least 25 unique PAR identifiers.'
}
$decisionIds = [regex]::Matches($decisions, '(?m)^\| (DEC-\d{3}) \|') | ForEach-Object Value
if ($decisionIds.Count -lt 10 -or $decisionIds.Count -ne @($decisionIds | Select-Object -Unique).Count) {
    throw 'Decision register must contain at least 10 unique DEC identifiers.'
}

$requiredTopics = @(
    'exportdátum', 'bármely job', 'minden job', 'névegyediség', 'Other',
    'Save As', 'fizetési kód', 'visszapótlás'
)
$allBr01Text = $matrix + "`n" + $tests + "`n" + $decisions
foreach ($topic in $requiredTopics) {
    if ($allBr01Text -notmatch [regex]::Escape($topic)) { throw "Required BR-01 topic is missing: $topic" }
}

Write-Output "BR-01 verified: 58 operations, 52 client endpoints, $($sql.Count) SQL objects, $($testIds.Count) parity cases, $($decisionIds.Count) decisions."
