[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$AppRoot,
    [Parameter(Mandatory)][string]$BackupRoot,
    [Parameter(Mandatory)][string]$ConfigPath,
    [Parameter(Mandatory)][switch]$AppStopped
)
$ErrorActionPreference = 'Stop'
if (!$AppStopped) { throw 'Pare a aplicação antes de copiar SQLite e confirme com -AppStopped.' }
$appDirectory = (Resolve-Path -LiteralPath $AppRoot).Path
$backupDirectory = [IO.Path]::GetFullPath($BackupRoot)
if ($backupDirectory.TrimEnd('\','/').Equals($appDirectory.TrimEnd('\','/'), [StringComparison]::OrdinalIgnoreCase) -or
    $backupDirectory.StartsWith($appDirectory.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'O destino do backup tem de estar fora da instalação.'
}
$settingsFile = (Resolve-Path -LiteralPath $ConfigPath).Path
$dataPath = Join-Path $appDirectory 'umbraco/Data'
if (!(Test-Path -LiteralPath (Join-Path $dataPath 'Umbraco.sqlite.db'))) {
    throw 'Este script suporta apenas SQLite local em umbraco/Data. SQL Server requer backup próprio.'
}
# Confirmar que a BD não está aberta por outro processo; incluir WAL/SHM na cópia offline.
$dbLock = [IO.File]::Open((Join-Path $dataPath 'Umbraco.sqlite.db'), 'Open', 'Read', 'None')
$dbLock.Dispose()
$targetPath = Join-Path $backupDirectory (Get-Date -Format 'yyyyMMdd-HHmmss-ffff')
if (!$PSCmdlet.ShouldProcess($targetPath, 'Copiar SQLite, media e configuração PRIVADA com a aplicação parada')) { return }
New-Item -ItemType Directory -Path $targetPath | Out-Null
Copy-Item -LiteralPath $dataPath -Destination (Join-Path $targetPath 'Data') -Recurse
$mediaPath = Join-Path $appDirectory 'wwwroot/media'
if (Test-Path -LiteralPath $mediaPath) { Copy-Item -LiteralPath $mediaPath -Destination (Join-Path $targetPath 'media') -Recurse }
Copy-Item -LiteralPath $settingsFile -Destination (Join-Path $targetPath 'host-settings.json')
Get-ChildItem -LiteralPath $targetPath -Recurse -File | ForEach-Object {
    [PSCustomObject]@{ File = [IO.Path]::GetRelativePath($targetPath, $_.FullName); SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $targetPath 'manifest.json') -Encoding utf8
Write-Host "Backup privado concluído: $targetPath. Reinicie a aplicação e copie o backup para outro equipamento protegido."
