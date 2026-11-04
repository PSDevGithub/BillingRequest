param([string]$OutputDirectory, [ValidateSet('Local', 'Inside2Test')][string]$Profile = 'Local')
$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$OutputDirectory) { $OutputDirectory = Join-Path $solutionRoot ('artifacts/release-' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
$target = [IO.Path]::GetFullPath($OutputDirectory)
if (!$target.StartsWith($solutionRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'A kiadási mappa a BillingRequest gyökér alatt legyen.' }
if (Test-Path -LiteralPath $target) { throw 'Új, még nem létező kiadási mappát adj meg.' }
$staging = Join-Path $solutionRoot ('tmp/wasm-publish-' + [guid]::NewGuid().ToString('N'))
dotnet publish (Join-Path $solutionRoot 'src/BillingRequest.Client.WebAssembly') -c Release -o $staging --nologo
if ($LASTEXITCODE -ne 0) { throw 'A statikus kliens publikálása sikertelen.' }
New-Item -ItemType Directory -Path $target | Out-Null
& (Join-Path $PSScriptRoot 'Prepare-StaticClient.ps1') -SourceDirectory (Join-Path $staging 'wwwroot') -OutputDirectory (Join-Path $target 'client') -Profile $Profile
dotnet publish (Join-Path $solutionRoot 'src/BillingRequest.Api') -c Release -o (Join-Path $target 'api') --nologo
if ($LASTEXITCODE -ne 0) { throw 'Az API publikálása sikertelen; ez a mappa nem teljes kiadás.' }
Write-Host ('Statikus webhely (nincs szerveroldali .NET): ' + (Join-Path $target 'client'))
Write-Host ('Külön .NET 10 API: ' + (Join-Path $target 'api'))
Write-Host 'Telepítési útmutató: docs/STATIC-CLIENT-DEPLOYMENT.md. Telepítés nem történt.'
