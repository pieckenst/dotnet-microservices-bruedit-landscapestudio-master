$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$log=Join-Path $PSScriptRoot 'word.log'
'Starting Word'|Set-Content $log
$word=New-Object -ComObject Word.Application
try {
 $word.Visible=$false;$word.DisplayAlerts=0;$word.Options.Pagination=$true
 $doc=$word.Documents.Open((Join-Path $root 'Пояснительная записка.docx'),$false,$false,$false)
 try {
  $doc.ActiveWindow.View.Type=3;$doc.Repaginate()
  $n=$doc.ComputeStatistics(2);"$n physical pages" | Add-Content $log
  $adjust=$doc.Range($doc.Content.End-1,$doc.Content.End-1).Information(1)
  $fields=$doc.Fields.Update();foreach($toc in $doc.TablesOfContents){$toc.Update()}
  $rows=@();foreach($i in 1..13){
    $mark='TPPOHeading'+$i
    if($doc.Bookmarks.Exists($mark)){$r=$doc.Bookmarks.Item($mark).Range;$rows+=@{key=$mark;page=$r.Information(1);physical=$r.Information(3);heading=$r.Text.Trim()}}
  }
  $rows|ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'contents.json')
  foreach($sec in $doc.Sections){
   foreach($h in $sec.Headers){if(!$h.Exists){continue};[void]$h.Range.Fields.Update()
    foreach($shape in $h.Shapes){
     try {if($shape.TextFrame.HasText){
      $r=$shape.TextFrame.TextRange
      if($r.Text.Trim() -eq '86'){$r.Text=[string]$adjust}
      [void]$r.Fields.Update()
     }}catch{}
    }
   }
   foreach($f in $sec.Footers){if($f.Exists){[void]$f.Range.Fields.Update()}}
  }
  $doc.Repaginate();$doc.Save()
  "Fields update $fields; last $adjust; TOC $($doc.TablesOfContents.Count); sections $($doc.Sections.Count); pages $($doc.ComputeStatistics(2))" | Add-Content $log
  $doc.ExportAsFixedFormat((Join-Path $root 'Пояснительная записка.pdf'),17)
  'PDF saved'|Add-Content $log
 } finally {$doc.Close(0)}
} finally {$word.Quit()}
