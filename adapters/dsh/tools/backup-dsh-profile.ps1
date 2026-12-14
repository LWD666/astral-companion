[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'profile-common.ps1')
Assert-DesktopStopped
$encrypted = @{}
$hashes = @{}
$id = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
foreach ($name in $ConfigNames) {
    $source = Join-Path $DesktopDir $name
    Assert-RegularPath $source
    $bytes = [IO.File]::ReadAllBytes($source)
    $text = [Text.Encoding]::UTF8.GetString($bytes)
    if ($text -match '(?im)(?:password|_authToken|api[_-]?key|access[_-]?token|authorization|secret|credential|token)["'']?\s*[:=]\s*["'']?[^\s"''{}$]|://[^/\s]+:[^/\s]+@|-----BEGIN .*PRIVATE KEY|Bearer\s+\S+') {
        throw "Possible credential in $name. No backup written."
    }
    $salt = [Text.Encoding]::UTF8.GetBytes("$id/$name")
    $encrypted[$name] = [Security.Cryptography.ProtectedData]::Protect($bytes, $salt, 'CurrentUser')
    $hashes[$name] = Get-ConfigHash $bytes
}
if (Test-Path -LiteralPath $ArchiveDir) { Assert-RegularPath $ArchiveDir }
$folder = Join-Path $ArchiveDir $id
New-Item -Path $folder -ItemType Directory | Out-Null
foreach ($name in $ConfigNames) {
    $file = Join-Path $folder "$name.dpapi"
    [IO.File]::WriteAllBytes($file, $encrypted[$name])
    [IO.File]::WriteAllText("$file.sha256", $hashes[$name])
}
$null = Get-VerifiedConfig $id
Write-Host "Verified 4 encrypted files: $folder"
return $id
