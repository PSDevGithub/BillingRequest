param([Parameter(Mandatory=$true)][string]$SourceDirectory)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$source = [IO.Path]::GetFullPath($SourceDirectory).TrimEnd('\')
$target = '\\10.0.0.12\data\PS\PSadmin\_Operation\DEVS\Publish\inside2\Default Web Site\BillingRequestTest'
if (!$source.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'A forrás a BillingRequest gyökér alatt legyen.' }
if (!(Test-Path -LiteralPath $target -PathType Container)) { throw 'A hálózati publikálási cél nem érhető el.' }
$resolvedTarget = (Resolve-Path -LiteralPath $target).ProviderPath.TrimEnd('\')
if (![string]::Equals($resolvedTarget, $target, [StringComparison]::OrdinalIgnoreCase)) { throw 'A hálózati publikálási cél váratlan helyre mutat.' }
$webroot = Join-Path $source 'wwwroot'
$index = Join-Path $webroot 'index.html'
$flatConfig = Join-Path $webroot 'web.config'
$config = Join-Path $source 'web.config'
if (!(Test-Path -LiteralPath $index -PathType Leaf) -or !(Test-Path -LiteralPath $config -PathType Leaf) -or !(Test-Path -LiteralPath $flatConfig -PathType Leaf)) { throw 'A PSAPPS szerkezetű csomag hiányos.' }
if (![IO.File]::ReadAllText($index).Contains('<base href="/BillingRequestTest/" />')) { throw 'A kliens alapútvonala nem /BillingRequestTest/.' }
$configText = [IO.File]::ReadAllText($config)
if (!$configText.Contains('https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/{R:0}') -or !$configText.Contains('wwwroot\{R:0}')) { throw 'A gyökér IIS-konfiguráció hibás.' }
$flatConfigText = [IO.File]::ReadAllText($flatConfig)
if (!$flatConfigText.Contains('https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/{R:0}')) { throw 'A wwwroot IIS-konfigurációból hiányzik az API proxy.' }
$names = @('wwwroot', 'dotnet.js', 'BillingRequest.Client.WebAssembly.runtimeconfig.json', 'BillingRequest.Client.WebAssembly.staticwebassets.endpoints.json', 'web.config')
foreach ($name in $names) { if (!(Test-Path -LiteralPath (Join-Path $source $name))) { throw ('Hiányzó SDK-publikációs elem: ' + $name) } }

$backup = Join-Path $root ('tmp/inside2-publish-backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $backup -Force | Out-Null
foreach ($item in Get-ChildItem -LiteralPath $target -Force) { Copy-Item -LiteralPath $item.FullName -Destination $backup -Recurse -Force }
function Get-Sha256([string]$path) {
    $hash = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    try { return [BitConverter]::ToString($hash.ComputeHash($stream)) }
    finally { $stream.Dispose(); $hash.Dispose() }
}
foreach ($name in $names) {
    $item = Get-Item -LiteralPath (Join-Path $source $name)
    if ($item.PSIsContainer) {
        foreach ($file in Get-ChildItem -LiteralPath $item.FullName -File -Recurse -Force) {
            $relative = $file.FullName.Substring($source.Length).TrimStart('\')
            $destination = Join-Path $target $relative
            $directory = Split-Path $destination -Parent
            if (!(Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory -Force | Out-Null }
            if ((Test-Path -LiteralPath $destination -PathType Leaf) -and $file.Length -eq (Get-Item -LiteralPath $destination).Length -and (Get-Sha256 $file.FullName) -eq (Get-Sha256 $destination)) { continue }
            for ($attempt = 1; $attempt -le 10; $attempt++) {
                try { Copy-Item -LiteralPath $file.FullName -Destination $destination -Force -ErrorAction Stop; break }
                catch { if ($attempt -eq 10) { throw }; Start-Sleep -Milliseconds 700 }
            }
        }
    } else {
        $destination = Join-Path $target $name
        if ((Test-Path -LiteralPath $destination -PathType Leaf) -and $item.Length -eq (Get-Item -LiteralPath $destination).Length -and (Get-Sha256 $item.FullName) -eq (Get-Sha256 $destination)) { continue }
        for ($attempt = 1; $attempt -le 10; $attempt++) {
            try { Copy-Item -LiteralPath $item.FullName -Destination $destination -Force -ErrorAction Stop; break }
            catch { if ($attempt -eq 10) { throw }; Start-Sleep -Milliseconds 700 }
        }
    }
}
foreach ($relative in @('wwwroot/index.html', 'wwwroot/web.config', 'wwwroot/legacy.css', 'wwwroot/_framework/blazor.webassembly.js', 'web.config', 'dotnet.js')) {
    $from = Join-Path $source $relative
    $to = Join-Path $target $relative
    if (!(Test-Path -LiteralPath $to -PathType Leaf) -or (Get-Sha256 $from) -ne (Get-Sha256 $to)) { throw ('A hálózati másolás ellenőrzése sikertelen: ' + $relative + '. Mentés: ' + $backup) }
}
# Remove only files that are no longer part of the prepared package.
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $target 'wwwroot') -File -Recurse -Force) {
    $relative = $file.FullName.Substring($target.Length).TrimStart('\')
    if (!(Test-Path -LiteralPath (Join-Path $source $relative))) {
        if (!$file.FullName.StartsWith((Join-Path $target 'wwwroot') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Váratlan wwwroot törlési cél.' }
        Remove-Item -LiteralPath $file.FullName -Force
    }
}
# Remove the previous flat layout only after the wrapper is copied and checked.
foreach ($item in Get-ChildItem -LiteralPath $target -Force) {
    if ($names -contains $item.Name) { continue }
    $expected = Join-Path $target $item.Name
    if (![string]::Equals($item.FullName.TrimEnd('\'), $expected, [StringComparison]::OrdinalIgnoreCase)) { throw 'Váratlan törlési cél.' }
    for ($attempt = 1; $attempt -le 10; $attempt++) {
        try { Remove-Item -LiteralPath $item.FullName -Recurse -Force -ErrorAction Stop; break }
        catch { if ($attempt -eq 10) { throw }; Start-Sleep -Milliseconds 700 }
    }
}
$actualNames = @(Get-ChildItem -LiteralPath $target -Force | ForEach-Object Name)
if (@(Compare-Object $names $actualNames).Count -ne 0) { throw ('A célmappa szerkezete eltér. Mentés: ' + $backup) }
Write-Host ('PSAPPS szerkezetű klienscsomag publikálva: ' + $target)
Write-Host ('Korábbi csomag biztonsági másolata: ' + $backup)
