param([int]$Port = 4200, [string]$NodePath = 'node', [switch]$NoPublish, [ValidateSet('Development','Local')][string]$Environment = 'Development')
$ErrorActionPreference = 'Stop'
$solutionRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$publishRoot = Join-Path $solutionRoot 'tmp/client-static-dev'
if (-not (Get-Command $NodePath -ErrorAction SilentlyContinue)) { throw 'A helyi statikus szerverhez Node.js szükséges a PATH-ban (vagy -NodePath). Az éles statikus telepítéshez nem kell Node.js.' }
if (-not $NoPublish) {
    dotnet publish (Join-Path $solutionRoot 'src/BillingRequest.Client.WebAssembly') -c Debug -p:WasmApplicationEnvironmentName=$Environment -o $publishRoot --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw 'A WebAssembly publikálás sikertelen.' }
}
& $NodePath (Join-Path $PSScriptRoot 'static-client.mjs') --root (Join-Path $publishRoot 'wwwroot') --port $Port
if ($LASTEXITCODE -ne 0) { throw 'A statikus kliens leállt.' }
