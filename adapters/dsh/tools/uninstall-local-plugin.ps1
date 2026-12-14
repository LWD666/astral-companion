[CmdletBinding(SupportsShouldProcess=$true, ConfirmImpact='High')]
param(
    [Parameter(ParameterSetName='Restore')][string]$RestoreId,
    [Parameter(ParameterSetName='Remove')][string]$DshCli
)
. (Join-Path $PSScriptRoot 'profile-common.ps1')
if ($DshCli) {
    Assert-DesktopStopped
    if (!(Test-PluginPresent)) { Write-Host 'Plugin already absent.'; return }
    if ($DshCli -notmatch '^[A-Za-z]:[\\/]' -or (Split-Path -Leaf $DshCli) -notin 'dsh.exe','dsh.cmd') {
        throw 'Supply an absolute path to the trusted matching DSH CLI.'
    }
    Assert-RegularPath $DshCli
    $manifest = [IO.File]::ReadAllText((Join-Path $DesktopDir 'package.json')) | ConvertFrom-Json
    if (!$manifest.dependencies.$PluginName) { throw 'No direct dependency. Use native Plugin Manager.' }
    if (!$PSCmdlet.ShouldProcess($DesktopDir, "Back up and uninstall the disabled $PluginName via DSH CLI")) { return }
    $undoId = & (Join-Path $PSScriptRoot 'backup-dsh-profile.ps1')
    $previousHome = $env:DSH_HOME
    $previousOffline = $env:npm_config_offline
    $previousScripts = $env:npm_config_ignore_scripts
    try {
        $env:DSH_HOME = Split-Path -Parent (Split-Path -Parent $DesktopDir)
        $env:npm_config_offline = 'true'
        $env:npm_config_ignore_scripts = 'true'
        $version = & $DshCli --version 2>$null
        if ($LASTEXITCODE -ne 0 -or "$version".Trim() -ne '0.2.2-rc.5') { throw 'DSH CLI version mismatch.' }
        Assert-DesktopStopped
        & $DshCli plugin --profile desktop remove dsh-firefly-companion --offline --ignore-scripts *> $null
        if ($LASTEXITCODE -ne 0 -or (Test-PluginPresent)) { throw "Removal incomplete. Check Plugin Manager and snapshot $undoId." }
    } finally {
        $env:DSH_HOME = $previousHome
        $env:npm_config_offline = $previousOffline
        $env:npm_config_ignore_scripts = $previousScripts
    }
}
if (Test-PluginPresent) {
    Write-Host "DSH Desktop > Settings > Plugins > $PluginName > Disable > Uninstall."
    Write-Host 'After the manager finishes, exit DSH completely and rerun to verify. No files changed.'
    if ($RestoreId) { throw 'Complete native uninstall before restoring.' }
    return
}
Write-Host 'No plugin package name found in the four configs or node_modules.'
if ((Test-Path -LiteralPath (Join-Path $DesktopDir 'cordis.patch.yml')) -and
    [IO.File]::ReadAllText((Join-Path $DesktopDir 'cordis.patch.yml')).Contains('firefly-companion')) {
    Write-Warning 'An entry ID remains in cordis.patch.yml. Review before claiming a clean removal.'
}
if (!$RestoreId) { return }
Assert-DesktopStopped
$backup = Get-VerifiedConfig $RestoreId
foreach ($name in $ConfigNames) {
    Assert-RegularPath (Join-Path $DesktopDir $name)
    if ([Text.Encoding]::UTF8.GetString($backup[$name]).Contains($PluginName)) { throw 'Not a pre-install backup.' }
}
if (!$PSCmdlet.ShouldProcess($DesktopDir, "Overwrite all four settings files from $RestoreId, including intervening changes")) { return }
$undoId = & (Join-Path $PSScriptRoot 'backup-dsh-profile.ps1')
$undo = Get-VerifiedConfig $undoId
Write-Host "Recovery snapshot: $undoId"
function Set-ConfigBytes([string]$Name, [byte[]]$Data) {
    $dest = Join-Path $DesktopDir $Name
    $temp = Join-Path $DesktopDir ([Guid]::NewGuid().ToString() + '.tmp')
    try {
        [IO.File]::WriteAllBytes($temp, $Data)
        [IO.File]::Replace($temp, $dest, [NullString]::Value)
    } finally {
        if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
    }
}
$changed = @()
try {
    Assert-DesktopStopped
    foreach ($name in $ConfigNames) {
        $dest = Join-Path $DesktopDir $name
        if ((Get-ConfigHash ([IO.File]::ReadAllBytes($dest))) -ne (Get-ConfigHash $undo[$name])) { throw 'Profile changed during restore.' }
        Set-ConfigBytes $name $backup[$name]
        $changed += $name
        if ((Get-ConfigHash ([IO.File]::ReadAllBytes($dest))) -ne (Get-ConfigHash $backup[$name])) { throw 'Restore verification failed.' }
    }
} catch {
    foreach ($name in $changed) { Set-ConfigBytes $name $undo[$name] }
    throw "Restore failed. Check recovery snapshot $undoId."
}
Write-Host "Restored and verified four files from $RestoreId."
