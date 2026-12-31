# Baixa a biblioteca de voz e o modelo, e confere se são exatamente os esperados.
# A compilação chama este roteiro sozinha, só quando os arquivos ainda não estão aqui.
param(
    [Parameter(Mandatory)] [string]$Release,
    [Parameter(Mandatory)] [string]$Sha256,
    [Parameter(Mandatory)] [string]$Destination
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

# Chamado a partir do PowerShell 7, como no GitHub, este herdaria os módulos dele, que não funcionam aqui.
$env:PSModulePath = Join-Path $PSHOME 'Modules'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$url = "https://github.com/BrunoAlbuMaia/ChicoAI/releases/download/$Release/tinyasr-win-x64.zip"
$work = Join-Path ([IO.Path]::GetTempPath()) ('chico-voz-' + [guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null

try {
    $zip = Join-Path $work 'voz.zip'
    Write-Host "Baixando a biblioteca de voz: $url"
    Invoke-WebRequest $url -OutFile $zip -UseBasicParsing

    $found = (Get-FileHash $zip -Algorithm SHA256).Hash
    if ($found -ne $Sha256) { throw "A biblioteca de voz não é a esperada. SHA-256 recebido: $found" }

    # Só chega ao destino depois de conferida e completa.
    $files = Join-Path $work 'arquivos'
    Expand-Archive $zip $files
    New-Item -ItemType Directory -Force $Destination | Out-Null
    Copy-Item (Join-Path $files '*') $Destination -Force
}
finally {
    Remove-Item $work -Recurse -Force
}
