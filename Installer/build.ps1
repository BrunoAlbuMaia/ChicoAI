# Testa, publica e gera o instalador em Installer\output.
# Uso: powershell -ExecutionPolicy Bypass -File Installer\build.ps1
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot
$output = Join-Path $PSScriptRoot 'output'
$published = Join-Path $output 'app'

function Assert-Success([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "Falhou: $step" }
}

$compiler = @("$env:LOCALAPPDATA\Programs", ${env:ProgramFiles(x86)}, $env:ProgramFiles) |
    ForEach-Object { Join-Path $_ 'Inno Setup 6\ISCC.exe' } |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1
if (-not $compiler) { throw 'Inno Setup 6 não encontrado. Instale com: winget install JRSoftware.InnoSetup' }

# Sobras de uma versão anterior não podem entrar no instalador.
if (Test-Path $published) { Remove-Item $published -Recurse -Force }

dotnet test (Join-Path $root 'ChicoAI.slnx') -c Release --nologo
Assert-Success 'testes'

# O .NET vai junto, para instalar em qualquer computador.
dotnet publish (Join-Path $root 'ChicoAI.App\ChicoAI.App.csproj') -c Release -r win-x64 --self-contained true `
    -p:SatelliteResourceLanguages=pt-BR -o $published --nologo
Assert-Success 'publicação'

& $compiler /Qp (Join-Path $PSScriptRoot 'ChicoAI.iss')
Assert-Success 'instalador'

$installer = Get-Item (Join-Path $output 'ChicoAI-Instalador.exe')
Write-Host ('Pronto: {0} ({1:N0} MB)' -f $installer.FullName, ($installer.Length / 1MB))
