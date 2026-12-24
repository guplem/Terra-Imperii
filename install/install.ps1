# Installs Terra Imperii for this user: irm https://github.com/guplem/Terra-Imperii/releases/latest/download/install.ps1 | iex
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
# Plain .NET, because Windows PowerShell loses Get-FileHash and Expand-Archive when PowerShell 7 starts it.
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Get-Sha256($path) {
    $file = [IO.File]::OpenRead($path)
    try { [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($file)).Replace('-', '').ToLower() }
    finally { $file.Dispose() }
}
$from = if ($env:TERRA_RELEASE_URL) { $env:TERRA_RELEASE_URL } else { 'https://github.com/guplem/Terra-Imperii/releases/latest/download' }
$root = if ($env:TERRA_INSTALL_DIR) { $env:TERRA_INSTALL_DIR } else { Join-Path $env:LOCALAPPDATA 'Programs\TerraImperii' }
$zip = 'terra-imperii-windows-x64.zip'
$launcher = 'terra-imperii-launcher-windows-x64.exe'
$work = Join-Path ([IO.Path]::GetTempPath()) ('terra-' + [guid]::NewGuid())
New-Item -ItemType Directory -Force $work, (Join-Path $root 'versions') | Out-Null
try {
    Write-Host 'Downloading Terra Imperii...'
    foreach ($name in 'SHA256SUMS', $zip, $launcher) {
        Invoke-WebRequest -UseBasicParsing "$from/$name" -OutFile (Join-Path $work $name)
    }
    $sums = Get-Content (Join-Path $work 'SHA256SUMS')
    if ($sums[0] -notmatch '^# version (\d+\.\d+\.\d+)$') { throw 'The release has no version.' }
    $version = $Matches[1]
    foreach ($name in $zip, $launcher) {
        $hash = Get-Sha256 (Join-Path $work $name)
        if ($sums -notcontains "$hash  $name") { throw "$name is damaged. Try again." }
    }
    $target = Join-Path $root "versions\$version"
    # Always a fresh copy, so this command also repairs a damaged game.
    $fresh = "$target.$([guid]::NewGuid().ToString('N')).tmp"
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $work $zip), $fresh)
    if (Test-Path $target) {
        try { Remove-Item -Recurse -Force $target }
        catch { Remove-Item -Recurse -Force $fresh; throw 'Close Terra Imperii, then run this command again.' }
    }
    Move-Item $fresh $target
    $program = Join-Path $root 'TerraImperii.exe'
    Copy-Item (Join-Path $work $launcher) $program -Force
    if (-not $env:TERRA_NO_SHORTCUT) {
        $menu = if ($env:TERRA_SHORTCUT_DIR) { $env:TERRA_SHORTCUT_DIR } else { [Environment]::GetFolderPath('Programs') }
        $link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $menu 'Terra Imperii.lnk'))
        $link.TargetPath = $program
        $link.WorkingDirectory = $root
        # The launcher stays in its place. An update deletes the folder of an old version.
        $link.IconLocation = "$program,0"
        $link.Save()
    }
    Write-Host "Terra Imperii $version is ready. Open it from the Start menu."
}
finally { Remove-Item -Recurse -Force $work }
