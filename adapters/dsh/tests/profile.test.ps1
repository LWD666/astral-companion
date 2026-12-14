# Execute isolated copies against synthetic data. The copied common module has no desktop path.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$id = '.fixture-' + [Guid]::NewGuid().ToString('N')
$fixture = Join-Path $root $id
$tools = Join-Path $fixture 'tools'
$previousHome = $env:DSH_HOME
$profilePath = Join-Path $fixture 'profiles\desktop'
$names = @('package.json','pnpm-lock.yaml','cordis.yml','cordis.patch.yml')
function Assert-Case([bool]$Check, [string]$Label) {
    if (!$Check) { throw "Failed: $Label" }
    Write-Host "PASS $Label"
}
try {
    $env:DSH_HOME = $fixture
    New-Item -ItemType Directory -Path $fixture | Out-Null
    New-Item -ItemType Directory -Path $tools,$profilePath | Out-Null
    foreach ($item in 'lib','package.json','cordis.patch.yml') {
        Copy-Item -LiteralPath (Join-Path $root $item) -Destination $fixture -Recurse
    }
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $root 'tools') -Filter '*.ps1') {
        $errors = $null
        $null = [Management.Automation.Language.Parser]::ParseFile($file.FullName,[ref]$null,[ref]$errors)
        if ($errors.Count) { throw 'PowerShell syntax check failed.' }
        $code = [IO.File]::ReadAllText($file.FullName)
        $code = $code.Replace("'DeepSeek Harness'", "'FireflySyntheticProcess'")
        $code = $code.Replace('& $DshCli ', 'Invoke-SyntheticDsh ')

        [IO.File]::WriteAllText((Join-Path $tools $file.Name),$code)
    }
    . (Join-Path $tools 'profile-common.ps1')
    Assert-Case ($DesktopDir -ceq $profilePath -and $ProjectDir -ceq $fixture) 'fixture paths and syntax'
    foreach ($name in $names) { [IO.File]::WriteAllText((Join-Path $profilePath $name), "original-$name") }
    & (Join-Path $tools 'install-local-plugin.ps1') 6>$null
    $snap = @(Get-ChildItem -LiteralPath $ArchiveDir -Directory)
    Assert-Case ($snap.Count -eq 1 -and (Get-VerifiedConfig $snap[0].Name).Count -eq 4) 'installation guide creates one verified backup'
    $target = Join-Path $profilePath 'cordis.yml'
    [IO.File]::WriteAllText($target,'dsh-firefly-companion')
    $refused = $false
    try { & (Join-Path $tools 'uninstall-local-plugin.ps1') -RestoreId $snap[0].Name -Confirm:$false 6>$null }
    catch { $refused = $_.Exception.Message -like 'Complete native*' }
    Assert-Case $refused 'restore blocked until native uninstall'
    [IO.File]::WriteAllText($target,('token: ' + [Guid]::NewGuid().ToString('N')))
    $refused = $false
    try { & (Join-Path $tools 'backup-dsh-profile.ps1') }
    catch { $refused = $_.Exception.Message -like 'Possible credential*' }
    Assert-Case ($refused -and @(Get-ChildItem $ArchiveDir).Count -eq 1) 'credential guard'
    foreach ($name in $names) { [IO.File]::WriteAllText((Join-Path $profilePath $name), "changed-$name") }
    & (Join-Path $tools 'uninstall-local-plugin.ps1') -RestoreId $snap[0].Name -Confirm:$false 6>$null
    foreach ($name in $names) {
        if ([IO.File]::ReadAllText((Join-Path $profilePath $name)) -cne "original-$name") { throw 'Restore mismatch.' }
    }
    Assert-Case (@(Get-ChildItem $ArchiveDir).Count -eq 2) 'four-file restore with safety snapshot'
    [IO.File]::WriteAllText((Join-Path $snap[0].FullName 'cordis.yml.dpapi.sha256'),'corrupt')
    $refused = $false
    try { & (Join-Path $tools 'uninstall-local-plugin.ps1') -RestoreId $snap[0].Name -Confirm:$false 6>$null }
    catch { $refused = $_.Exception.Message -like 'Integrity failure*' }
    Assert-Case $refused 'corrupt backup refused'
    function Invoke-SyntheticDsh {
        $global:LASTEXITCODE = 0
        if ("$args" -eq '--version') { return '0.2.2-rc.5' }
        if ("$args" -ne 'plugin --profile desktop remove dsh-firefly-companion --offline --ignore-scripts' -or
            $env:npm_config_offline -ne 'true' -or $env:npm_config_ignore_scripts -ne 'true') {
            throw 'Unexpected CLI call.'
        }
        [IO.File]::WriteAllText((Join-Path $profilePath 'package.json'),'{}')
    }
    $dummy = Join-Path $fixture 'dsh.exe'
    [IO.File]::WriteAllBytes($dummy,[byte[]]@())
    $previous = $env:DSH_HOME
    [IO.File]::WriteAllText((Join-Path $profilePath 'package.json'),'{"dependencies":{"dsh-firefly-companion":"link:example"}}')
    & (Join-Path $tools 'uninstall-local-plugin.ps1') -DshCli $dummy -Confirm:$false 6>$null
    Assert-Case (!(Test-PluginPresent) -and $env:DSH_HOME -eq $previous) 'simulated CLI removal and environment cleanup'
} finally {
    $env:DSH_HOME = $previousHome
    $actual = (Resolve-Path -LiteralPath $fixture).Path
    if ((Split-Path -Parent $actual) -ceq $root -and (Split-Path -Leaf $actual) -cmatch '^\.fixture-[0-9a-f]{32}$' -and $actual -ceq $fixture) {
        Remove-Item -LiteralPath $actual -Force -Recurse
    }
}
