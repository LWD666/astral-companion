$ErrorActionPreference = 'Stop'
$ProjectDir = Split-Path -Parent $PSScriptRoot
$HomeDir = if ($env:DSH_HOME) { $env:DSH_HOME } else { Join-Path $HOME '.dsh' }
if ($HomeDir -notmatch '^[A-Za-z]:[\\/]') { throw 'Set DSH_HOME to an absolute local directory.' }
$HomeDir = [IO.Path]::GetFullPath($HomeDir)
$DesktopDir = Join-Path $HomeDir 'profiles\desktop'
$ArchiveDir = Join-Path $HomeDir 'astral-companion-snapshots'
$PluginName = 'dsh-firefly-companion'
$ConfigNames = @('package.json', 'cordis.yml', 'cordis.patch.yml', 'pnpm-lock.yaml')
Add-Type -AssemblyName System.Security

function Assert-RegularPath([string]$Path) {
    $item = Get-Item -Force -LiteralPath $Path
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing a linked file or directory.' }
}
function Assert-DesktopStopped {
    if (Get-Process -Name 'DeepSeek Harness' -ErrorAction SilentlyContinue) {
        throw 'Exit DeepSeek Harness completely, including its tray icon, then retry.'
    }
    Assert-RegularPath $DesktopDir
}
function Get-ConfigHash([byte[]]$Bytes) {
    $hash = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($hash.ComputeHash($Bytes)).Replace('-', '') }
    finally { $hash.Dispose() }
}
function Test-PluginPresent {
    if (Test-Path -LiteralPath (Join-Path $DesktopDir "node_modules\$PluginName")) { return $true }
    foreach ($name in $ConfigNames) {
        $path = Join-Path $DesktopDir $name
        if ((Test-Path -LiteralPath $path) -and [IO.File]::ReadAllText($path).Contains($PluginName)) { return $true }
    }
    return $false
}
function Get-VerifiedConfig([string]$Id) {
    if ($Id -notmatch '^\d{8}-\d{6}-\d{3}$') { throw 'Invalid backup ID.' }
    Assert-RegularPath $ArchiveDir
    $folder = Join-Path $ArchiveDir $Id
    Assert-RegularPath $folder
    $result = @{}
    foreach ($name in $ConfigNames) {
        $path = Join-Path $folder "$name.dpapi"
        Assert-RegularPath $path
        $salt = [Text.Encoding]::UTF8.GetBytes("$Id/$name")
        $bytes = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($path), $salt, 'CurrentUser')
        if ((Get-ConfigHash $bytes) -ne [IO.File]::ReadAllText("$path.sha256")) { throw "Integrity failure: $name" }
        $result[$name] = $bytes
    }
    return $result
}
