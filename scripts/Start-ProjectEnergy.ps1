[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$AppRoot,
    [Parameter(Mandatory)][string]$ConfigPath,
    [ValidateRange(1024,65535)][int]$Port = 5134
)
$ErrorActionPreference = 'Stop'
$appDirectory = (Resolve-Path -LiteralPath $AppRoot).Path
$settingsFile = (Resolve-Path -LiteralPath $ConfigPath).Path
$dll = Join-Path $appDirectory 'ProjectEnergy.Web.dll'
if (!(Test-Path -LiteralPath $dll)) { throw 'Não foi encontrada uma publicação de ProjectEnergy.Web.' }
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
$env:PROJECTENERGY_CONFIG = $settingsFile
# cloudflared corre nesta mesma máquina. Não expor Kestrel em 0.0.0.0.
Push-Location $appDirectory
try {
    & dotnet $dll
    if ($LASTEXITCODE -ne 0) { throw "A aplicação terminou com código $LASTEXITCODE." }
} finally { Pop-Location }
