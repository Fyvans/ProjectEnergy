[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$OutputPath,
    [ValidateSet('win-x64','linux-x64','osx-x64','osx-arm64')][string]$RuntimeIdentifier = 'linux-x64'
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$targetPath = [IO.Path]::GetFullPath($OutputPath)
if (Test-Path -LiteralPath $targetPath) { throw 'Escolha uma pasta NOVA. Este script não substitui uma instalação nem a base de dados existente.' }
if (!$PSCmdlet.ShouldProcess($targetPath, 'Testar e publicar Release numa pasta nova')) { return }
Push-Location (Join-Path $repoRoot 'src/ProjectEnergy.Web')
try {
    & npm ci
    if ($LASTEXITCODE -ne 0) { throw 'npm ci falhou.' }
} finally { Pop-Location }
& dotnet test (Join-Path $repoRoot 'ProjectEnergy.slnx') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Testes falharam; publicação cancelada.' }
& dotnet publish (Join-Path $repoRoot 'src/ProjectEnergy.Web/ProjectEnergy.Web.csproj') -c Release -r $RuntimeIdentifier --self-contained false -o $targetPath --nologo
if ($LASTEXITCODE -ne 0) { throw 'Publicação falhou.' }
Write-Host "Release preparada em $targetPath. Ainda não foi instalada nem publicada na Internet."
