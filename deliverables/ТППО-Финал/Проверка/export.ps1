param([int[]]$DiagramIDs=@(47,48,49,41))
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=(Get-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'export-stage.txt') -TotalCount 1).Trim()
$log=Join-Path $PSScriptRoot 'export.log'
'Starting' | Set-Content $log
$repo=New-Object -ComObject EA.Repository
try {
 $repo.SuppressEADialogs=$true
 if(!$repo.OpenFile((Join-Path $stage 'studio.eapx'))){throw $repo.GetLastError()}
 $project=$repo.GetProjectInterface()
 foreach($id in $DiagramIDs){
  "Opening $id" | Add-Content $log
  $d=$repo.GetDiagramByID($id);$repo.OpenDiagram($id)
  $n=if($id -eq 41){'UML-01'}else{'class-'+($id-46)}
  foreach($ext in 'png','emf'){
   "Export $id $ext" | Add-Content $log
   $file=Join-Path $stage "$n.$ext"
   if(!$project.PutDiagramImageToFile($d.DiagramGUID,$file,[int]($ext -eq 'png'))){throw "Export $file"}
   Copy-Item -LiteralPath $file -Destination (Join-Path $root "UML/$n.$ext") -Force
  }
  $repo.CloseDiagram($id)
 }
}finally{$repo.CloseFile();$repo.Exit()}
'Done' | Add-Content $log
