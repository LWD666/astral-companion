# Offline checks for an existing link. Never load or write a desktop profile.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$oldOptions = $env:NODE_OPTIONS
function Assert-MigrationCase([bool]$Condition, [string]$Name) {
    if (!$Condition) { throw "Failed: $Name" }
    Write-Host "PASS $Name"
}
Push-Location -LiteralPath $root
try {
    $env:NODE_OPTIONS = '--preserve-symlinks --preserve-symlinks-main'
    $pkg = Get-Content -LiteralPath package.json -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-MigrationCase ($pkg.name -ceq 'dsh-firefly-companion' -and $pkg.version -ceq '2.3.1-rc.2' -and
        $pkg.exports.'.'.default -ceq './lib/index.js' -and $pkg.exports.'./client'.default -ceq './lib/client.js' -and
        $pkg.dsh.bundle.patch -ceq './cordis.patch.yml' -and !$pkg.dependencies) 'link contract and no runtime dependencies'
    $pins = @{
        'skin.js' = '5984bda38b3526ddca9ca0fb2fbed7059a654afd26fef5352eacde4fbb1335f8'
        'mark.png' = '92ace34e3d12d889e6d1bf6b5afee7c440536fa96393b9a8e503c24bf545ec5b'
    }
    foreach ($pin in $pins.GetEnumerator()) {
        $path = Join-Path '../../web' $pin.Key
        Assert-MigrationCase ((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -eq $pin.Value) $pin.Key
    }
    node tools/build.mjs --check
    Assert-MigrationCase ($LASTEXITCODE -eq 0) 'byte-for-byte rebuild check'
    foreach ($entry in 'lib/index.js','lib/client.js') {
        node --check $entry
        Assert-MigrationCase ($LASTEXITCODE -eq 0) "$entry syntax"
    }
    $src = [IO.File]::ReadAllText((Join-Path $root 'lib/client.js'))
    Assert-MigrationCase ([regex]::Matches($src,'data:image/(png|webp);base64,').Count -eq 6 -and
        !$src.Contains('globalThis.Firefly') -and !$src.Contains('chrome-extension:') -and !$src.Contains('file:///')) 'embedded assets and local scope'
    $code = [regex]::Replace($src,'data:image/(png|webp);base64,[a-zA-Z0-9+/=]+','')
    Assert-MigrationCase ($code -notmatch 'https?:|wss?:|\b(fetch|XMLHttpRequest|WebSocket|sendBeacon|sessionStorage|indexedDB|innerText|textContent|argumentsDelta|credentials)\b|\.text\b') 'static network and content API check'
    Assert-MigrationCase ([regex]::Matches($code,'\blocalStorage\b').Count -eq 2 -and $code.Contains('localStorage.getItem(prefKey)') -and $code.Contains('localStorage.setItem(prefKey,JSON.stringify(preferences(next)))')) 'only scoped UI preference storage'
} finally {
    $env:NODE_OPTIONS = $oldOptions
    Pop-Location
}
