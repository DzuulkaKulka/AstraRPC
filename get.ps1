# Windows quick install. Run in PowerShell as your normal user.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    if (![Environment]::Is64BitOperatingSystem -or $env:OS -ne 'Windows_NT') {
        throw 'AstraRPC needs 64-bit Windows.'
    }
    $version = 'v1.0.0'
    $expected = '05eab0be0dd84ce07faa43d34f0c5e92c203a08e64c9446373edffd1e842a372'
    $folder = Join-Path ([IO.Path]::GetTempPath()) ('AstraRPC-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $folder | Out-Null
    $archive = Join-Path $folder 'AstraRPC-win-x64.zip'
    Write-Host "Downloading AstraRPC $version for Windows..."
    Invoke-WebRequest "https://github.com/DzuulkaKulka/AstraRPC/releases/download/$version/AstraRPC-win-x64.zip" -UseBasicParsing -OutFile $archive
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) {
        throw 'Download failed SHA-256 verification. Nothing was installed.'
    }
    Expand-Archive -LiteralPath $archive -DestinationPath $folder
    Push-Location
    try { & (Join-Path $folder 'Install.ps1') }
    finally { Pop-Location }
    Write-Host 'Open Activity studio from the purple star in the system tray.'
    foreach ($name in 'AstraRPC-win-x64.zip','AstraRPC.exe','Install.ps1') {
        Remove-Item -LiteralPath (Join-Path $folder $name)
    }
    # Windows may retain the empty working directory until the new app exits.
    try { [IO.Directory]::Delete($folder) } catch [IO.IOException] { }
}
