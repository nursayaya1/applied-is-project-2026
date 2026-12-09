$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $projectDir
try {
 [void][IO.Directory]::CreateDirectory((Join-Path $projectDir 'bin'))
 $common = @('/nologo','/codepage:65001','/optimize+','/r:System.Data.dll','/r:System.Web.Extensions.dll','/r:System.Core.dll')
 & $compiler @common /target:library /out:bin\StudentOffice.Core.dll src\Core.cs src\Applications.cs
 if ($LASTEXITCODE -ne 0) { throw 'Core build failed' }
 & $compiler @common /target:exe /r:bin\StudentOffice.Core.dll /out:bin\StudentOffice.Api.exe src\Api.cs
 if ($LASTEXITCODE -ne 0) { throw 'API build failed' }
 & $compiler @common /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:bin\StudentOffice.Core.dll /out:bin\StudentOffice.exe src\Desktop.cs src\ApplicationForms.cs
 if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed' }
 Write-Host 'Both applications built successfully.'
} finally { Pop-Location }
