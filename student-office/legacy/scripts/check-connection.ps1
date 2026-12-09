$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$config=Get-Content -LiteralPath (Join-Path $projectDir 'config.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$builder=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$builder['Data Source']=$config.server;$builder['Initial Catalog']=$config.database;$builder['Integrated Security']=$true;$builder['Encrypt']=$false;$builder['Connect Timeout']=8
$c=New-Object System.Data.SqlClient.SqlConnection $builder.ConnectionString
try{$c.Open();Write-Host ('Connected: '+$config.database)}finally{$c.Dispose()}
