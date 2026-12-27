param([Parameter(Mandatory=$true)][string]$Asar)
$ErrorActionPreference = 'Stop'
$previous = $env:DSH_ASAR
Push-Location -LiteralPath $PSScriptRoot
try {
    $env:DSH_ASAR = (Resolve-Path -LiteralPath $Asar).Path
    python build.py --check --zip
    if ($LASTEXITCODE -ne 0) { throw 'Pack verification failed' }
    node --test --test-reporter=spec tests/layout.test.mjs tests/plugin.test.mjs tests/host.test.mjs tests/scene.test.mjs tests/switch.test.mjs tests/renderer.test.mjs tests/premiere.test.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Test failure' }
} finally {
    $env:DSH_ASAR = $previous
    Pop-Location
}
