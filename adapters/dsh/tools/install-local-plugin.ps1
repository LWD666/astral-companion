[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'profile-common.ps1')
Assert-DesktopStopped
if (Test-PluginPresent) { throw 'Already present or incomplete install. Check Plugin Manager first.' }
foreach ($file in 'package.json','lib\client.js','lib\index.js','cordis.patch.yml') {
    Assert-RegularPath (Join-Path $ProjectDir $file)
}
$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $ProjectDir 'package.json') | ConvertFrom-Json
if ($manifest.name -ne $PluginName -or $manifest.version -ne '2.3.1-rc.2') { throw 'Unexpected plugin build.' }
$id = & (Join-Path $PSScriptRoot 'backup-dsh-profile.ps1')
Write-Host "Keep backup ID $id. Desktop configuration unchanged."
Write-Host 'Start DSH Desktop > Settings > Plugins > Add plugin. Paste the local directory below:'
Write-Host $ProjectDir
Write-Host "Check $PluginName $($manifest.version), install, enable and restart. Do not use a registry name."
