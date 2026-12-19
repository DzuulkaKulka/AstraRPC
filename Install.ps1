#requires -Version 5.1
param([switch]$SkipClaude)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$target = Join-Path $env:LOCALAPPDATA 'AstraRPC'
$exe = Join-Path $target 'AstraRPC.exe'
$bundle = Join-Path $PSScriptRoot 'AstraRPC.exe'
if (Test-Path -LiteralPath $bundle) {
    $test = Start-Process -FilePath $bundle -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
    if ($test.ExitCode) { throw 'Package test failed.' }
} else {
    dotnet publish AstraRPC.csproj -c Release --no-self-contained -o bin/local
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet bin/local/AstraRPC.dll --test
    if ($LASTEXITCODE) { throw 'Tests failed.' }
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
        Copy-Item -LiteralPath (Join-Path 'bin/local' $file) -Destination $target -Force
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
New-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name AstraRPC -Value ('"' + $exe + '"') -PropertyType String -Force | Out-Null
if (!(Test-Path (Join-Path $target 'settings.json'))) {
    New-Item -ItemType File -Path (Join-Path $target 'setup-pending') -Force | Out-Null
}
Start-Process -FilePath $exe -WindowStyle Hidden
Start-Process -FilePath $exe -ArgumentList '--settings' -WindowStyle Hidden
