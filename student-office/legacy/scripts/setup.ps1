$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $PSScriptRoot
$connection = New-Object System.Data.SqlClient.SqlConnection 'Server=.\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=False;Connect Timeout=10'
try {
    $connection.Open()
    $sql = [IO.File]::ReadAllText((Join-Path $projectDir 'sql/demo.sql'))
    foreach ($batch in [regex]::Split($sql, '(?im)^GO\s*\r?$')) {
        if ($batch.Trim()) {
            $command = $connection.CreateCommand()
            $command.CommandText = $batch
            $command.CommandTimeout = 60
            [void]$command.ExecuteNonQuery()
            $command.Dispose()
        }
    }
    Write-Host 'SQL Server demo database is ready.'
} finally { $connection.Dispose() }
