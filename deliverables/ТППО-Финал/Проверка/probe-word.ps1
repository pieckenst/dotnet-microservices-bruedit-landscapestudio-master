$ErrorActionPreference='Stop'
$word=New-Object -ComObject Word.Application
try {$word.Visible=$false;$word.DisplayAlerts=0
 $p=(Resolve-Path 'Титульник  -  тппо КУРСОВАЯ.docx').Path
 $d=$word.Documents.Open($p,$false,$true,$false)
 $d.Content.Text
 Write-Output "Word $($word.Version) $($d.ComputeStatistics(2)) pages"
 $d.Close(0)
} finally {$word.Quit()}
