#requires -Version 7.0
param([switch]$SkipClaude)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$target = Join-Path $env:LOCALAPPDATA 'AstraRPC'
$exe = Join-Path $target 'AstraRPC.exe'
if (Get-Process AstraRPC -ErrorAction SilentlyContinue) { throw 'Zakończ AstraRPC w zasobniku przed aktualizacją.' }
dotnet publish AstraRPC.csproj -c Release --no-self-contained -o bin/local
if ($LASTEXITCODE) { throw 'Błąd kompilacji' }
dotnet bin/local/AstraRPC.dll --test
if ($LASTEXITCODE) { throw 'Błąd testów' }
New-Item -ItemType Directory -Force $target | Out-Null
foreach ($file in 'AstraRPC.exe','AstraRPC.dll','AstraRPC.deps.json','AstraRPC.runtimeconfig.json') {
    Copy-Item -LiteralPath (Join-Path 'bin/local' $file) -Destination $target -Force
}
$settings = Join-Path $HOME '.claude/settings.json'
if (!$SkipClaude -and (Test-Path -LiteralPath $settings)) {
    $raw = [IO.File]::ReadAllText($settings)
    $cfg = ConvertFrom-Json -AsHashtable -InputObject $raw
    if (!$cfg.Contains('statusLine') -and $raw.TrimStart().StartsWith('{')) {
        $command = '"' + $exe.Replace('\','/') + '" --claude'
        $hook = ConvertTo-Json -Compress -InputObject @{ type='command'; command=$command }
        $comma = if ($cfg.Count) { ',' } else { '' }
        $updated = $raw.Insert($raw.IndexOf('{') + 1, "`n  ""statusLine"": $hook$comma")
        $null = ConvertFrom-Json -AsHashtable -InputObject $updated
        $backup = $settings + '.astrarpc-' + [DateTime]::UtcNow.Ticks + '.bak'
        $tmp = $backup + '.tmp'
        [IO.File]::WriteAllText($tmp,$updated)
        [IO.File]::Replace($tmp,$settings,$backup)
        Write-Output 'Claude Code statusLine configured'
    }
}
New-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name AstraRPC -Value ('"' + $exe + '"') -PropertyType String -Force | Out-Null
Start-Process -FilePath $exe -WindowStyle Hidden
