param([int]$Players=4)
$ErrorActionPreference='Stop'
if($Players -lt 2 -or $Players -gt 4) { throw 'Players must be 2..4' }
$projectRoot=Split-Path $PSScriptRoot -Parent
$exePath=Join-Path $projectRoot 'Builds/Windows/MeltAntarctica.exe'
$resultDir=Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Force $resultDir | Out-Null
$hostLog=Join-Path $resultDir "smoke-$Players-host.log"
$hostProcess=Start-Process -FilePath $exePath -ArgumentList "-batchmode -nographics -smokeHost -logFile `"$hostLog`"" -WindowStyle Hidden -PassThru
Start-Sleep -Milliseconds 1500
$clients=@()
for($i=1;$i -lt $Players;$i++) {
    $clientLog=Join-Path $resultDir "smoke-$Players-client-$i.log"
    $clients+=Start-Process -FilePath $exePath -ArgumentList "-batchmode -nographics -smokeClient -logFile `"$clientLog`"" -WindowStyle Hidden -PassThru
    Start-Sleep -Milliseconds 250
}
if(-not $hostProcess.WaitForExit(55000)) { throw "Host timeout; process $($hostProcess.Id) left for inspection" }
foreach($clientProcess in $clients) {
    if(-not $clientProcess.WaitForExit(10000)) { throw "Client timeout; process $($clientProcess.Id) left for inspection" }
    if($clientProcess.ExitCode -ne 0) { throw "Client failed: $($clientProcess.ExitCode)" }
}
if($hostProcess.ExitCode -ne 0) {throw "Host failed: $($hostProcess.ExitCode)"}
if(-not (Select-String -LiteralPath $hostLog -SimpleMatch "maxPlayers=$Players")) {throw 'Player count mismatch'}
"PASS: $Players independent Windows processes synchronized."
