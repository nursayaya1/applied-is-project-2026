param([switch]$NoBrowser)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$address='http://127.0.0.1:4173'
$health=$null
try { $health=Invoke-RestMethod -Uri ($address+'/health') -TimeoutSec 2 } catch {}
if($health -and ($health.service -ne 'student-office' -or $health.version -ne '0.8.0')){throw 'Port 4173 has another version. Restart the local web server.'}
if(!$health){
 $listener=Get-NetTCPConnection -LocalPort 4173 -State Listen -ErrorAction SilentlyContinue
 if($listener){throw 'Port 4173 is occupied. Close the old local web server and retry.'}
 $node=(Get-Command node -ErrorAction Stop).Source
 if(!(Test-Path -LiteralPath (Join-Path $projectDir 'bin/StudentOffice.Api.exe'))){& (Join-Path $PSScriptRoot 'build.ps1')}
 $logDir=Join-Path $projectDir 'logs';[void][IO.Directory]::CreateDirectory($logDir)
 $process=Start-Process -FilePath $node -ArgumentList ('"'+(Join-Path $projectDir 'server.js')+'"') -WorkingDirectory $projectDir -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logDir 'web.log') -RedirectStandardError (Join-Path $logDir 'web-error.log') -PassThru
 $process.Id | Set-Content -LiteralPath (Join-Path $logDir 'web.pid')
 $ready=$false
 for($i=0;$i -lt 30;$i++){try{$r=Invoke-RestMethod -Uri ($address+'/health') -TimeoutSec 2;if($r.service -eq 'student-office' -and $r.version -eq '0.8.0'){$ready=$true;break}}catch{};Start-Sleep -Milliseconds 200}
 if(!$ready){throw 'Local web server did not start. Check logs/web-error.log.'}
}
if(!$NoBrowser){Start-Process $address}
