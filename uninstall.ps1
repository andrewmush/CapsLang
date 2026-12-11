$ErrorActionPreference = "SilentlyContinue"

Set-Location $env:TEMP

Get-Process -Name "CapsLang" | Stop-Process -Force
Start-Sleep -Milliseconds 300

Unregister-ScheduledTask -TaskName "CapsLang" -Confirm:$false
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "CapsLang"
Remove-Item -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\CapsLang" -Recurse -Force
Remove-Item -Path "C:\Program Files\CapsLang" -Recurse -Force
Remove-Item -Path "$env:LocalAppData\CapsLang" -Recurse -Force
