#requires -Version 5.1
param([switch]$SkipClaude)
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'AstraRPC'
$exe = Join-Path $target 'AstraRPC.exe'
$bundle = Join-Path $PSScriptRoot 'AstraRPC.exe'
if (Test-Path -LiteralPath $bundle) {
    $test = Start-Process -FilePath $bundle -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
    if ($test.ExitCode) { throw 'Package test failed.' }
} else {
    $build = Join-Path $PSScriptRoot 'bin/local'
    dotnet publish (Join-Path $PSScriptRoot 'AstraRPC.csproj') -c Release --no-self-contained -o $build
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet (Join-Path $build 'AstraRPC.dll') --test
    if ($LASTEXITCODE) { throw 'Tests failed.' }
}
$staged = Test-Path -LiteralPath $bundle
$wizard = if ($staged) { $bundle } else { Join-Path $build 'AstraRPC.exe' }
$response = Join-Path ([IO.Path]::GetTempPath()) ('AstraRPC-' + [guid]::NewGuid().ToString('N') + '.json')
try {
    $process = Start-Process -FilePath $wizard -ArgumentList ('--install "' + $response + '"') -Wait -PassThru -WindowStyle Normal
    if ($process.ExitCode -eq 2) { Write-Host 'Setup cancelled. No changes were made.'; return }
    if ($process.ExitCode -ne 0) { throw 'The setup window could not complete.' }
    $choice = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($response))
    if ($choice.StartAtLogin -isnot [bool] -or !$choice.Settings) {throw 'Invalid installer selection.'}
} finally {
    if (Test-Path -LiteralPath $response) {Remove-Item -LiteralPath $response}
}
New-Item -ItemType Directory -Force $target | Out-Null
Get-Process AstraRPC -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object {
    Stop-Process -Id $_.Id
    $_.WaitForExit(5000) | Out-Null
}
if (Test-Path -LiteralPath $bundle) {
    Copy-Item -LiteralPath $bundle -Destination $exe -Force
} else {
    foreach ($file in 'AstraRPC.exe','AstraRPC.dll','AstraRPC.deps.json','AstraRPC.runtimeconfig.json') {
        Copy-Item -LiteralPath (Join-Path $build $file) -Destination $target -Force
    }
}
$settings = Join-Path $HOME '.claude/settings.json'
if (!$SkipClaude -and (Test-Path -LiteralPath $settings)) {
    $raw = [IO.File]::ReadAllText($settings)
    $cfg = ConvertFrom-Json -InputObject $raw
    if (!($cfg.PSObject.Properties.Name -contains 'statusLine') -and $raw.TrimStart().StartsWith('{')) {
        $command = '"' + $exe.Replace('\','/') + '" --claude'
        $hook = ConvertTo-Json -Compress -InputObject @{ type='command'; command=$command }
        $comma = if (@($cfg.PSObject.Properties).Count) { ',' } else { '' }
        $updated = $raw.Insert($raw.IndexOf('{') + 1, "`n  ""statusLine"": $hook$comma")
        $null = ConvertFrom-Json -InputObject $updated
        $backup = $settings + '.astrarpc-' + [DateTime]::UtcNow.Ticks + '.bak'
        $tmp = $backup + '.tmp'
        [IO.File]::WriteAllText($tmp,$updated)
        [IO.File]::Replace($tmp,$settings,$backup)
        Write-Output 'Claude Code statusLine configured'
    }
}
[IO.File]::WriteAllText((Join-Path $target 'settings.json'),$choice.Settings)
$pending = Join-Path $target 'setup-pending'
if (Test-Path -LiteralPath $pending) {Remove-Item -LiteralPath $pending}
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ($choice.StartAtLogin) {
    if (!(Test-Path $run)) {New-Item -Path $run -Force | Out-Null}
    New-ItemProperty -Path $run -Name AstraRPC -Value ('"' + $exe + '"') -PropertyType String -Force | Out-Null
} elseif (Get-ItemProperty -Path $run -Name AstraRPC -ErrorAction SilentlyContinue) {
    Remove-ItemProperty -Path $run -Name AstraRPC
}
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'AstraRPC.lnk'))
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $target
$shortcut.Arguments = '--settings'
$shortcut.Save()
Start-Process -FilePath $exe -WorkingDirectory $target -WindowStyle Hidden
Write-Host 'AstraRPC is running. Open Activity studio from Start or the purple tray icon.'
