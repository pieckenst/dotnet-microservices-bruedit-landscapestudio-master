param([Parameter(Mandatory=$true)][string]$Document,[Parameter(Mandatory=$true)][string]$Pdf)
$ErrorActionPreference='Stop'
$word=New-Object -ComObject Word.Application
try {
 $word.Visible=$false
 $word.DisplayAlerts=0
 $doc=$word.Documents.Open((Resolve-Path -LiteralPath $Document).Path,$false,$true,$false)
 try {
  $doc.Repaginate()
  $target=[IO.Path]::GetFullPath($Pdf)
  $doc.ExportAsFixedFormat($target,17)
  Write-Output "Word $($word.Version), pages $($doc.ComputeStatistics(2)), TOC $($doc.TablesOfContents.Count), sections $($doc.Sections.Count); $target"
 } finally {$doc.Close(0)}
} finally {$word.Quit()}

