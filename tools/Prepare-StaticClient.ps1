param(
    [Parameter(Mandatory=$true)][string]$SourceDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('Local', 'Inside2Test')][string]$Profile = 'Local'
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$source = [IO.Path]::GetFullPath($SourceDirectory)
$target = [IO.Path]::GetFullPath($OutputDirectory)
foreach ($candidate in @($source, $target)) {
    if (!$candidate.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'A forrás és a csomag is a BillingRequest gyökér alatt legyen.'
    }
}
if (!(Test-Path -LiteralPath (Join-Path $source 'index.html'))) { throw 'A forrás a publikált wwwroot könyvtár legyen.' }
$inPlace = [string]::Equals($source, $target, [StringComparison]::OrdinalIgnoreCase)
if (!$inPlace -and (Test-Path -LiteralPath $target)) { throw 'Új, még nem létező csomagkönyvtárat adj meg.' }
$basePath = '/'
$backend = 'http://localhost:5180/'
if ($Profile -eq 'Inside2Test') {
    $basePath = '/BillingRequestTest/'
    $backend = 'https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/'
}
if (!$inPlace) {
    New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $target -Recurse
}
$encoding = New-Object System.Text.UTF8Encoding($false)
$indexPath = Join-Path $target 'index.html'
$html = [IO.File]::ReadAllText($indexPath)
if ([regex]::Matches($html, '<base\s+href="[^"]*"\s*/?>').Count -ne 1) { throw 'Pontosan egy base elem szükséges.' }
$html = [regex]::Replace($html, '<base\s+href="[^"]*"\s*/?>', '<base href="' + $basePath + '" />')
[IO.File]::WriteAllText($indexPath, $html, $encoding)
# The SDK may precompress index.html. Do not ship a stale root-based copy.
foreach ($extension in @('.br', '.gz')) {
    $compressed = $indexPath + $extension
    if (Test-Path -LiteralPath $compressed) { Remove-Item -LiteralPath $compressed }
}
$configPath = Join-Path $target 'web.config'
[xml]$config = [IO.File]::ReadAllText($configPath)
$rules = $config.configuration.'system.webServer'.rewrite.rules
($rules.rule | Where-Object name -eq 'BillingRequest API and authentication').action.url = $backend + '{R:0}'
if ($basePath -ne '/' -and !($rules.rule | Where-Object name -eq 'Application trailing slash')) {
    $redirect = $config.CreateElement('rule')
    $redirect.SetAttribute('name', 'Application trailing slash')
    $redirect.SetAttribute('stopProcessing', 'true')
    $redirect.InnerXml = '<match url="^$" /><conditions><add input="{URL}" pattern="^' + [regex]::Escape($basePath.TrimEnd('/')) + '$" /></conditions><action type="Redirect" url="' + $basePath + '" redirectType="Found" appendQueryString="true" />'
    $clear = $rules.SelectSingleNode('clear')
    if ($null -ne $clear) { $null = $rules.InsertAfter($redirect, $clear) }
    else { $null = $rules.PrependChild($redirect) }
}
$fallback = $rules.rule | Where-Object name -eq 'Blazor routes'
($fallback.conditions.add | Where-Object input -eq '{URL}').pattern = '^' + [regex]::Escape($basePath) + '(_framework|api|health)(/|$)|\.[^/]+$'
$config.Save($configPath)
Write-Host ('Telepítendő statikus webgyökér: ' + $target)
Write-Host ('Alapútvonal: ' + $basePath + '; API proxy: ' + $backend)
Write-Host 'Ennek a mappának a TARTALMA kerül a webhely gyökerébe. Szerverre másolás nem történt.'
