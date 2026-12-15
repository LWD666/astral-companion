$ErrorActionPreference = 'Stop'
$src = (Resolve-Path "$PSScriptRoot\..\src\windows").Path
$folder = New-Item -Path "$PSScriptRoot\..\build\session-$([guid]::NewGuid().ToString('N'))" -ItemType Directory -Force
$exe = Join-Path $folder.FullName 'SessionTest.exe'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 /define:SESSION_TEST "/out:$exe" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "$PSScriptRoot\SessionTest.cs" "$src\Standby.cs" "$src\Recovery.cs"
if ($LASTEXITCODE) { throw 'Session test compilation failed' }
$proc = Start-Process -FilePath $exe -WorkingDirectory $folder.FullName -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput "$folder\report.txt" -RedirectStandardError "$folder\err.txt"
if (!$proc.WaitForExit(24000)) {
    $proc.Kill()
    throw 'Session test timeout'
}
$proc.WaitForExit()
Get-Content -LiteralPath "$folder\report.txt","$folder\err.txt" -Encoding utf8
if ($proc.ExitCode -or !(Select-String -LiteralPath "$folder\report.txt" -SimpleMatch 'PASS session')) {
    throw 'Session test failed'
}
