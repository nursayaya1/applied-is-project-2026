param(
    [string]$ReportPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'reports\Qadam_AZHO_Nursaya.docx'),
    [string]$PdfPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'reports\Qadam_AZHO_Nursaya.pdf')
)
$ErrorActionPreference = 'Stop'
$wordReport = New-Object -ComObject Word.Application
$wordReport.Visible = $false
$wordReport.DisplayAlerts = 0
try {
    $reportDocument = $wordReport.Documents.Open($ReportPath, $false, $false)
    [void]$reportDocument.Fields.Update()
    $reportDocument.Repaginate()
    [void]$reportDocument.Fields.Update()
    foreach ($story in $reportDocument.StoryRanges) {
        $range = $story
        while ($null -ne $range) {
            [void]$range.Fields.Update()
            $range = $range.NextStoryRange
        }
    }
    $reportDocument.Save()
    $reportDocument.ExportAsFixedFormat($PdfPath, 17)
    $reportDocument.Close(0)
} finally {
    try { $wordReport.Quit() } catch {}
}
Get-Item -LiteralPath $ReportPath, $PdfPath | Select-Object FullName, Length
