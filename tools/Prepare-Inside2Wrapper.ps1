param([Parameter(Mandatory=$true)][string]$SourceDirectory)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$source = [IO.Path]::GetFullPath($SourceDirectory)
if (!$source.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'A publikált csomag a BillingRequest gyökér alatt legyen.' }
$webroot = Join-Path $source 'wwwroot'
$configPath = Join-Path $source 'web.config'
foreach ($path in @((Join-Path $webroot 'index.html'), (Join-Path $webroot 'web.config'), $configPath)) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw ('Hiányzó publikált fájl: ' + $path) }
}
& (Join-Path $PSScriptRoot 'Prepare-StaticClient.ps1') -SourceDirectory $webroot -OutputDirectory $webroot -Profile Inside2Test
if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw 'A wwwroot előkészítése sikertelen.' }

# Keep the WebAssembly SDK's PSAPPS-style wrapper. IIS serves assets from wwwroot;
# BFF and OIDC requests must be forwarded before the static rewrite.
[xml]$config = [IO.File]::ReadAllText($configPath)
$rewrite = $config.configuration.'system.webServer'.rewrite
if ($null -eq $rewrite) { throw 'A publikált gyökér web.config fájljában nincs rewrite elem.' }
$rules = $rewrite.rules
if ($null -eq $rules) { throw 'A publikált gyökér web.config fájljában nincs rules elem.' }
$rules.RemoveAll()
foreach ($definition in @(
    @('BillingRequest API and authentication', '<match url="^(bff(/.*)?|downloads(/.*)?|login|logout|auth-callback|signin-oidc|signout-callback-oidc|signout-oidc)$" /><action type="Rewrite" url="https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/{R:0}" appendQueryString="true" />'),
    @('Application trailing slash', '<match url="^$" /><conditions><add input="{URL}" pattern="^/BillingRequestTest$" /></conditions><action type="Redirect" url="/BillingRequestTest/" redirectType="Found" appendQueryString="true" />'),
    @('Serve subdir', '<match url=".*" /><action type="Rewrite" url="wwwroot\{R:0}" />'),
    @('SPA fallback routing', '<match url=".*" /><conditions logicalGrouping="MatchAll"><add input="{REQUEST_FILENAME}" matchType="IsFile" negate="true" /><add input="{URL}" pattern="^/BillingRequestTest/(_framework|api|health)(/|$)|\.[^/]+$" negate="true" /></conditions><action type="Rewrite" url="wwwroot\" />')
)) {
    $rule = $config.CreateElement('rule')
    $rule.SetAttribute('name', $definition[0])
    if ($definition[0] -ne 'Serve subdir') { $rule.SetAttribute('stopProcessing', 'true') }
    $rule.InnerXml = $definition[1]
    $null = $rules.AppendChild($rule)
}
$config.Save($configPath)
# Operations may deploy only wwwroot contents, as with PSAPPS. Keep the
# prepared flat-site config so BFF/OIDC proxying works in that layout too.
Write-Host ('PSAPPS szerkezetű IIS-csomag elkészült: ' + $source)
