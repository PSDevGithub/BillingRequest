$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location $solutionRoot
try {
    dotnet build BillingRequest.sln --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw 'A fordítás sikertelen.' }
    $api = Start-Process dotnet -ArgumentList 'run --project src/BillingRequest.Api --no-build --launch-profile legacy-auth' -WorkingDirectory $solutionRoot -WindowStyle Hidden -PassThru
    $client = Start-Process powershell -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File tools/Start-StaticClient.ps1 -Port 4200' -WorkingDirectory $solutionRoot -WindowStyle Hidden -PassThru
    Write-Host 'API: http://localhost:5180 | BillingRequest: http://localhost:4200'
    Write-Host 'Hitelesítés: a régi inside2 IdentityServer / billingui kliens.'
    Write-Host 'Leállítás: Ctrl+C ebben az ablakban.'
    Wait-Process -Id $api.Id, $client.Id
}
finally {
    foreach ($process in @($api, $client)) {
        if ($process -and !$process.HasExited) { & taskkill /PID $process.Id /T /F 2>$null | Out-Null }
    }
    Pop-Location
}
