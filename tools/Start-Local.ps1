param([ValidateSet('Sqlite','Dev2')][string]$DatabaseProfile = 'Dev2')
$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location $solutionRoot
try {
    dotnet build BillingRequest.sln --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw 'A fordítás sikertelen.' }
    $apiProfile = if ($DatabaseProfile -eq 'Sqlite') { 'sqlite' } else { 'http' }
    $api = Start-Process dotnet -ArgumentList "run --project src/BillingRequest.Api --no-build --launch-profile $apiProfile" -WorkingDirectory $solutionRoot -WindowStyle Hidden -PassThru
    $client = Start-Process powershell -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File tools/Start-StaticClient.ps1 -Port 5181 -Environment Local' -WorkingDirectory $solutionRoot -WindowStyle Hidden -PassThru
    Write-Host 'API: http://localhost:5180 | Blazor: http://localhost:5181'
    Write-Host ('Adatbázisprofil: ' + $DatabaseProfile)
    Write-Host 'Leállítás: Ctrl+C ebben az ablakban. Mindkét alkalmazás kizárólag localhoston figyel.'
    Wait-Process -Id $api.Id, $client.Id
}
finally {
    foreach ($process in @($api, $client)) {
        if ($process -and !$process.HasExited) {
            # Kill only the process trees started by this script.
            & taskkill /PID $process.Id /T /F 2>$null | Out-Null
        }
    }
    Pop-Location
}
