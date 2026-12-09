$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$testDir=Join-Path $projectDir '.test'
[void][IO.Directory]::CreateDirectory($testDir)
[IO.File]::WriteAllText((Join-Path $testDir 'config.json'),'{"server":".\\SQLEXPRESS","database":"StudentTransferTest_7Week","demo":true}',[Text.UTF8Encoding]::new($false))
$sql=[IO.File]::ReadAllText((Join-Path $projectDir 'sql/demo.sql')).Replace('StudentTransferDemo_7Week','StudentTransferTest_7Week')
$c=New-Object System.Data.SqlClient.SqlConnection 'Server=.\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=False;Connect Timeout=10'
try {$c.Open();foreach($batch in [regex]::Split($sql,'(?im)^GO\s*\r?$')) {if($batch.Trim()){$cmd=$c.CreateCommand();$cmd.CommandText=$batch;$cmd.CommandTimeout=60;[void]$cmd.ExecuteNonQuery();$cmd.Dispose()}}}finally{$c.Dispose()}
& (Join-Path $PSScriptRoot 'migrate.ps1') -ConfigPath (Join-Path $testDir 'config.json')
Write-Host 'Isolated SQL test database is ready.'
