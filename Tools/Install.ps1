[CmdletBinding(SupportsShouldProcess=$true)]
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$name = 'NovogodniyRabochiyStol'
$folder = Join-Path $env:LOCALAPPDATA "Programs\$name"
$exe = Join-Path $folder "$name.exe"
$source = Join-Path (Split-Path -Parent $PSScriptRoot) "Release_Build\$name.exe"
$link = Join-Path ([Environment]::GetFolderPath('Programs')) 'Winter Desktop 100.0.lnk'
$receipt = Join-Path $folder 'Winter-100.0.sha256'
$oldReceipt = Join-Path $folder 'Winter-4.1.sha256'
$previousReceipt = Join-Path $folder 'Winter-4.2.sha256'
$signatureReceipt = Join-Path $folder 'Winter-5.0.sha256'
$studioReceipt = Join-Path $folder 'Winter-5.1.sha256'
$stabilityReceipt = Join-Path $folder 'Winter-5.2.sha256'
$diamondReceipt = Join-Path $folder 'Winter-6.0.sha256'
$clockReceipt = Join-Path $folder 'Winter-6.1.sha256'
$recoveryReceipt = Join-Path $folder 'Winter-6.2.sha256'
$performanceReceipt = Join-Path $folder 'Winter-6.3.sha256'
if (((Test-Path -LiteralPath $performanceReceipt) -or (Test-Path -LiteralPath $recoveryReceipt) -or (Test-Path -LiteralPath $clockReceipt) -or (Test-Path -LiteralPath $diamondReceipt) -or (Test-Path -LiteralPath $stabilityReceipt) -or (Test-Path -LiteralPath $studioReceipt) -or (Test-Path -LiteralPath $signatureReceipt) -or (Test-Path -LiteralPath $oldReceipt) -or (Test-Path -LiteralPath $previousReceipt)) -and !(Test-Path -LiteralPath $receipt)) {
    throw 'The earlier installation is preserved. Use the portable 100.0 EXE or uninstall the previous version first with its own installer.'
}
if (Get-Process -Name $name -ErrorAction SilentlyContinue) { throw 'Close Winter Desktop before continuing.' }
if ((Test-Path -LiteralPath $folder) -and ((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'Unexpected installation directory.'
}
if (Test-Path -LiteralPath $exe) {
    if (!(Test-Path -LiteralPath $receipt) -or (Get-Content -LiteralPath $receipt -Raw).Trim() -ne (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash) {
        throw 'Existing application does not match the installation receipt.'
    }
}
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($link)
if ((Test-Path -LiteralPath $link) -and $shortcut.TargetPath -ne $exe) { throw 'A different shortcut uses this name.' }
if ($Uninstall) {
    if (!(Test-Path -LiteralPath $receipt)) { throw 'Installation receipt missing.' }
    if (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA "$name\Backup\backup.json")) {
        throw 'Restore the original wallpaper from the application before removing it.'
    }
    $startup = Get-ItemPropertyValue -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $name -ErrorAction SilentlyContinue
    if ($startup -and $startup.Contains($exe)) { throw 'Turn off automatic startup in the application first.' }
    if ($PSCmdlet.ShouldProcess($folder, 'Remove Winter Desktop, preserve projects and backups')) {
        foreach ($item in @($link,$exe,$receipt)) {
            if (Test-Path -LiteralPath $item) { Remove-Item -LiteralPath $item }
        }
        if (!(Get-ChildItem -LiteralPath $folder -Force)) { [IO.Directory]::Delete($folder) }
    }
} else {
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw 'Run Build-Release.cmd first.' }
    if ($PSCmdlet.ShouldProcess($folder, 'Install Winter Desktop for this user')) {
        [IO.Directory]::CreateDirectory($folder) | Out-Null
        $expected = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
        Copy-Item -LiteralPath $source -Destination $exe -Force
        if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $expected) { throw 'Copy verification failed.' }
        Set-Content -LiteralPath $receipt -Value $expected -Encoding ASCII
        $shortcut.TargetPath = $exe
        $shortcut.WorkingDirectory = $folder
        $shortcut.Save()
    }
}
