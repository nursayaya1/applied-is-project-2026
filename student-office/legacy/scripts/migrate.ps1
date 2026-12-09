param([string]$ConfigPath,[switch]$Backup)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
if(!$ConfigPath){$ConfigPath=Join-Path $projectDir 'config.json'}
$config=Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
$cs=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$cs['Data Source']=$config.server;$cs['Initial Catalog']=$config.database;$cs['Integrated Security']=$true;$cs['Encrypt']=$false;$cs['Connect Timeout']=10
$c=New-Object System.Data.SqlClient.SqlConnection $cs.ConnectionString
try {
 $c.Open()
 if($Backup){
  $dir=Join-Path $projectDir 'backups';[void][IO.Directory]::CreateDirectory($dir)
  $copy=[ordered]@{Database=$config.database;CreatedAt=[DateTime]::UtcNow.ToString('o');Tables=[ordered]@{}}
  $q=$c.CreateCommand();$q.CommandText="SELECT name FROM sys.tables WHERE name<>'sysdiagrams' ORDER BY name";$r=$q.ExecuteReader();$names=@();while($r.Read()){$names+=$r.GetString(0)};$r.Close()
  foreach($name in $names){
   $q=$c.CreateCommand();$q.CommandText='SELECT * FROM dbo.['+$name.Replace(']',']]')+']';$r=$q.ExecuteReader();$items=@()
   while($r.Read()){$record=[ordered]@{};for($i=0;$i -lt $r.FieldCount;$i++){$v=$r.GetValue($i);if($v -is [DBNull]){$v=$null}elseif($v -is [byte[]]){$v=[Convert]::ToBase64String($v)};$record[$r.GetName($i)]=$v};$items+=$record};$r.Close();$copy.Tables[$name]=$items
  }
  $file=Join-Path $dir ($config.database+'-before-v08-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.json')
  [IO.File]::WriteAllText($file,($copy|ConvertTo-Json -Depth 12),[Text.UTF8Encoding]::new($false))
  Write-Host 'Local data snapshot saved in backups/.'
 }
 $transaction=$c.BeginTransaction()
 try {
  foreach($migration in @('sql/002-office.sql','sql/003-application-details.sql')){
   $sql=[IO.File]::ReadAllText((Join-Path $projectDir $migration))
   foreach($batch in [regex]::Split($sql,'(?im)^GO\s*\r?$')){if($batch.Trim()){$q=$c.CreateCommand();$q.Transaction=$transaction;$q.CommandText=$batch;$q.CommandTimeout=60;[void]$q.ExecuteNonQuery();$q.Dispose()}}
  }
  $transaction.Commit();Write-Host ('Migration applied: '+$config.database)
 }catch{$transaction.Rollback();throw}finally{$transaction.Dispose()}
}finally{$c.Dispose()}
