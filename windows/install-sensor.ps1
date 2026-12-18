# Run elevated as the interactive user. Keep the privileged executable and all DLLs under Program Files.
$ErrorActionPreference='Stop'
$dest=Join-Path $env:ProgramFiles 'SD2Sensors'
$taskName='SD2 CPU Temperature'
if((Test-Path $dest) -and ((Get-Item $dest).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or (Get-ChildItem -Force $dest))){throw "SD2Sensors exists"}
if(Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue){throw 'Task already exists'}
if(-not (Get-Service PawnIO -ErrorAction SilentlyContinue)){throw 'Install the official PawnIO driver first.'}
$archive=Join-Path $PSScriptRoot 'LibreHardwareMonitor.zip'
if(-not (Test-Path -LiteralPath $archive)){
    Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip' -OutFile $archive
}
if((Get-FileHash $archive).Hash -ne '086d9f1b5a99e643edc2cfaaac16051685b551e4c5ac0b32a57c58c0e529c001'){throw 'LHM checksum'}
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Set-Location -LiteralPath $dest
Copy-Item -LiteralPath "$PSScriptRoot\LibreHardwareMonitor.zip" -Destination .\lhm.zip
Copy-Item -LiteralPath "$PSScriptRoot\CpuTemperature.cs" -Destination .\CpuTemperature.cs
if((Get-FileHash .\lhm.zip).Hash -ne '086d9f1b5a99e643edc2cfaaac16051685b551e4c5ac0b32a57c58c0e529c001'){throw 'LHM checksum'}
if((Get-FileHash .\CpuTemperature.cs).Hash -ne '0248B6C46BBD02875D1B7CAFA8AC2498EDCF5EE26935AB284DC50E22BA44CB22'){throw 'Source checksum'}
Expand-Archive -LiteralPath .\lhm.zip -DestinationPath $dest
Copy-Item .\LibreHardwareMonitor.exe.config .\CpuTemperature.exe.config
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /r:LibreHardwareMonitorLib.dll CpuTemperature.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
if((Get-Service PawnIO).Status -ne 'Running'){Start-Service PawnIO}
$user=[Security.Principal.WindowsIdentity]::GetCurrent().Name
$action=New-ScheduledTaskAction -Execute "$dest\CpuTemperature.exe" -WorkingDirectory $dest
$trigger=New-ScheduledTaskTrigger -AtLogOn -User $user
$principal=New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Highest
$settings=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1)
Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings | Out-Null
Start-ScheduledTask -TaskName $taskName
