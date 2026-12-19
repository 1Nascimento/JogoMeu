$projectRoot = Split-Path -Parent $PSScriptRoot
$gamePath = Join-Path $projectRoot 'Builds/ExosuitTest/MeltAntarctica.exe'
if (-not (Test-Path -LiteralPath $gamePath)) {
    throw 'A versão de teste dos exoesqueletos ainda não foi gerada em Builds/ExosuitTest.'
}
$testLog = Join-Path $projectRoot 'Logs/exosuit-spectator-player.log'
Start-Process -FilePath $gamePath -ArgumentList @('-exosuitLiveTest', '-screen-fullscreen', '0', '-screen-width', '800', '-screen-height', '450', '-logFile', ('"{0}"' -f $testLog)) -WindowStyle Normal
