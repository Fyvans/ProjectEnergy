[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$AppRoot,
    [Parameter(Mandatory)][string]$ConfigPath,
    [ValidateRange(1024,65535)][int]$Port = 5134,
    [string]$TaskName = 'ProjectEnergy.Web'
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Este instalador é apenas para Windows com PowerShell 7.' }
$appDirectory = (Resolve-Path -LiteralPath $AppRoot).Path
$settingsFile = (Resolve-Path -LiteralPath $ConfigPath).Path
$startScript = Join-Path $PSScriptRoot 'Start-ProjectEnergy.ps1'
$pwsh = (Get-Command pwsh -ErrorAction Stop).Source
foreach ($value in @($appDirectory, $settingsFile, $startScript)) {
    if ($value.Contains('"')) { throw 'Aspas não são permitidas nos caminhos.' }
}
if (Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue) { throw 'A tarefa já existe; não será substituída.' }
if (!$PSCmdlet.ShouldProcess($TaskName, 'Registar arranque automático como LOCAL SERVICE (requer administrador)')) { return }
$arguments = '-NoProfile -NonInteractive -WindowStyle Hidden -File "{0}" -AppRoot "{1}" -ConfigPath "{2}" -Port {3}' -f $startScript,$appDirectory,$settingsFile,$Port
$action = New-ScheduledTaskAction -Execute $pwsh -Argument $arguments -WorkingDirectory $appDirectory
$trigger = New-ScheduledTaskTrigger -AtStartup
$principal = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\LOCAL SERVICE' -LogonType ServiceAccount -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -RestartCount 10 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings | Out-Null
Write-Host 'Tarefa registada mas não iniciada. Conceda as permissões descritas em docs/PC-HOSTING.md e inicie após testar.'
