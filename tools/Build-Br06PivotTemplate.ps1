param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\src\BillingRequest.Application\ReportTemplates\BillingFormReportPivot.xlsx')
)
$ErrorActionPreference = 'Stop'
$headers = @('ID','Form_Name','InvoiceSource','Customer_ID','Customer_Name','Periodic_settlement','Invoice_Date','ServicePeriod_StartDate','ServicePeriod_EndDate','PERIOD','Due_Date','VAT_Date','Payment_Term','H_Inv_Currency','Agreement_Currency','H_Currency_Rate','SendByPost','DateOfCompletition','NAVISION_Document_No_','VAT_Posting_Group','LineType','Job_No_','Resource_Code','Description','Measure','Inv_Currency','Currency_Rate','vatCode','Quantity','UnitPrice','NetAmount','ConvertedNetAmount')
$placeholder = @('0','Template','HU_PS','TEMPLATE','Template customer','False','2000-01-01','2000-01-01','2000-01-01','2000-01','2000-01-01','2000-01-01','0','HUF','HUF','1','False','2000-01-01','','','normal','TEMPLATE','1','Template row','O','HUF','1','0','1','0','0','0')
$excel=$null; $book=$null; $pivot=$null; $cache=$null
try {
    $output=[IO.Path]::GetFullPath($OutputPath); [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
    $excel=New-Object -ComObject Excel.Application; $excel.Visible=$false; $excel.DisplayAlerts=$false
    $book=$excel.Workbooks.Add(); $data=$book.Worksheets.Item(1); $data.Name='Data'; $pivotSheet=$book.Worksheets.Add($data); $pivotSheet.Name='Pivot'
    for($i=0;$i -lt $headers.Count;$i++){ $column=$i+1; $data.Cells.Item(1,$column).Value=($headers[$i]); $data.Cells.Item(2,$column).Value=($placeholder[$i]) }
    $data.Cells.Item(2,32).FormulaR1C1='=0'
    $data.Rows.Item(1).Font.Bold=$true; $data.Application.ActiveWindow.SplitRow=1; $data.Application.ActiveWindow.FreezePanes=$true
    foreach($column in @(7,8,9,11,12,18)){ $data.Columns.Item($column).NumberFormat='yyyy.mm.dd' }
    foreach($column in @(30,31,32)){ $data.Columns.Item($column).NumberFormat='#,##0' }
    $source="'Data'!R1C1:R2C32"; $cache=$book.PivotCaches().Create(1,$source,6)
    $pivot=$cache.CreatePivotTable("'Pivot'!R3C1",'PivotTable1')
    $pivot.PivotFields('Job_No_').Orientation=3; $pivot.PivotFields('Description').Orientation=1; $pivot.PivotFields('PERIOD').Orientation=2
    [void]$pivot.AddDataField($pivot.PivotFields('ConvertedNetAmount'),'Sum of ConvertedNetAmount',-4157)
    $pivot.TableStyle2='PivotStyleLight16'; $cache.RefreshOnFileOpen=$true; $cache.EnableRefresh=$true
    $book.SaveAs($output,51); $book.Close($false); $book=$null
} finally {
    if($book){$book.Close($false)}; if($excel){$excel.Quit()}
    foreach($item in @($pivot,$cache,$book,$excel)){ if($item){[void][Runtime.InteropServices.Marshal]::ReleaseComObject($item)} }
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
}

# Remove personal metadata and absolute save paths. All cache values are synthetic placeholders.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$temp="$output.clean"
$sourceZip=[IO.Compression.ZipFile]::OpenRead($output); $targetZip=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach($entry in $sourceZip.Entries){
        if($entry.FullName -like 'customXml/*' -or $entry.FullName -eq 'docProps/custom.xml'){ continue }
        $target=$targetZip.CreateEntry($entry.FullName,[IO.Compression.CompressionLevel]::Optimal)
        $input=$entry.Open(); $out=$target.Open()
        try {
            if($entry.FullName -eq 'docProps/core.xml'){
                $clean='<?xml version="1.0" encoding="UTF-8" standalone="yes"?><cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/"><dc:title>BillingRequest report</dc:title><dc:creator>BillingRequest</dc:creator></cp:coreProperties>'
                $bytes=[Text.Encoding]::UTF8.GetBytes($clean); $out.Write($bytes,0,$bytes.Length)
            } elseif($entry.FullName -eq 'xl/workbook.xml'){
                $reader=[IO.StreamReader]::new($input,[Text.Encoding]::UTF8); $content=$reader.ReadToEnd(); $reader.Dispose()
                $content=[regex]::Replace($content,'<mc:AlternateContent[\s\S]*?</mc:AlternateContent>','')
                $bytes=[Text.Encoding]::UTF8.GetBytes($content); $out.Write($bytes,0,$bytes.Length)
            } elseif($entry.FullName -eq 'xl/pivotCache/pivotCacheDefinition1.xml'){
                $reader=[IO.StreamReader]::new($input,[Text.Encoding]::UTF8); $content=$reader.ReadToEnd(); $reader.Dispose()
                $content=[regex]::Replace($content,' refreshedBy="[^"]*"',''); $content=[regex]::Replace($content,' refreshedDate="[^"]*"','')
                $bytes=[Text.Encoding]::UTF8.GetBytes($content); $out.Write($bytes,0,$bytes.Length)
            } elseif($entry.FullName -eq 'xl/styles.xml'){
                $reader=[IO.StreamReader]::new($input,[Text.Encoding]::UTF8); $content=$reader.ReadToEnd(); $reader.Dispose()
                $content=[regex]::Replace($content,'(<numFmt numFmtId="164" formatCode=")[^"]*(")','$1yyyy.mm.dd$2')
                $bytes=[Text.Encoding]::UTF8.GetBytes($content); $out.Write($bytes,0,$bytes.Length)
            } else { $input.CopyTo($out) }
        } finally { $input.Dispose(); $out.Dispose() }
    }
} finally { $sourceZip.Dispose(); $targetZip.Dispose() }
Move-Item -LiteralPath $temp -Destination $output -Force
Write-Output $output
