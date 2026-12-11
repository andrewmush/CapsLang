param(
    [string]$TargetUser = "$env:USERDOMAIN\$env:USERNAME"
)

$ErrorActionPreference = "Stop"

# Verify administrator privileges
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator
)
if (-not $isAdmin) {
    Write-Error "Please run this script as Administrator."
    exit 1
}

$scriptDir = $PSScriptRoot
$src = Join-Path $scriptDir "CapsLang.cs"
$sourceUninstall = Join-Path $scriptDir "uninstall.ps1"

$installDir = "C:\Program Files\CapsLang"
$targetExe = Join-Path $installDir "CapsLang.exe"
$targetUninstall = Join-Path $installDir "uninstall.ps1"
$taskName = "CapsLang"
$uninstallRegPath = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\CapsLang"

# 1. Stop any running instance
Get-Process -Name "CapsLang" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

# 2. Compile CapsLang.cs directly into protected Program Files directory
New-Item -ItemType Directory -Path $installDir -Force | Out-Null

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    Write-Error ".NET Framework 4.x compiler (csc.exe) not found."
    exit 1
}

& $csc /nologo /target:winexe /optimize+ /out:$targetExe /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if (Test-Path $sourceUninstall) {
    Copy-Item -Path $sourceUninstall -Destination $targetUninstall -Force
}

# 3. Remove legacy non-elevated HKCU Run entry if present
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "CapsLang" -ErrorAction SilentlyContinue

# 4. Register in Windows Settings -> Apps -> Installed apps
New-Item -Path $uninstallRegPath -Force | Out-Null
$uninstallCmd = "powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$targetUninstall`""
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayName" -Value "CapsLang (CapsLock Layout Switcher)"
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $uninstallRegPath -Name "Publisher" -Value "CapsLang"
Set-ItemProperty -Path $uninstallRegPath -Name "InstallLocation" -Value $installDir
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayIcon" -Value $targetExe
Set-ItemProperty -Path $uninstallRegPath -Name "UninstallString" -Value $uninstallCmd
Set-ItemProperty -Path $uninstallRegPath -Name "QuietUninstallString" -Value $uninstallCmd
Set-ItemProperty -Path $uninstallRegPath -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallRegPath -Name "NoRepair" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallRegPath -Name "EstimatedSize" -Value 16 -Type DWord

# 5. Create Scheduled Task with Highest privileges (no UAC prompt at logon)
Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue

$action = New-ScheduledTaskAction -Execute $targetExe
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $TargetUser
$principal = New-ScheduledTaskPrincipal -UserId $TargetUser -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit ([TimeSpan]::Zero) `
    -MultipleInstances IgnoreNew

Register-ScheduledTask `
    -TaskName $taskName `
    -Action $action `
    -Trigger $trigger `
    -Principal $principal `
    -Settings $settings `
    -Description "Switch keyboard layout on CapsLock (Shift+CapsLock for Caps Lock)" | Out-Null

# 6. Start immediately via Task Scheduler
Start-ScheduledTask -TaskName $taskName
Write-Host "CapsLang installed to $targetExe, registered in Windows Apps, and started."
