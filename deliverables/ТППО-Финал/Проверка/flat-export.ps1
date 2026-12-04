param([string]$Selection='47,48,49,41')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo4-'+[guid]::NewGuid()+'.eapx')
Copy-Item -LiteralPath (Join-Path $root 'LandscapeStudio.eapx') -Destination $stage
$log=Join-Path $PSScriptRoot 'flat.log'
$stage | Set-Content $log
$repo=New-Object -ComObject EA.Repository
try {
 if(!$repo.OpenFile($stage)){throw $repo.GetLastError()}
 $project=$repo.GetProjectInterface()
 foreach($item in $Selection.Split(',')){
  $id=[int]$item
  $name=if($id -eq 41){'UML-01'}else{'class-'+($id-46)}
  $d=$repo.GetDiagramByID($id);$repo.OpenDiagram($id)
  "$id png" | Add-Content $log
  $png=[IO.Path]::ChangeExtension($stage,"$id.png")
  $project.PutDiagramImageToFile($d.DiagramGUID,$png,1)
  Copy-Item -LiteralPath $png -Destination (Join-Path $root "UML/$name.png") -Force
  "$id emf" | Add-Content $log
  $emf=[IO.Path]::ChangeExtension($stage,"$id.emf")
  $project.PutDiagramImageToFile($d.DiagramGUID,$emf,0)
  Copy-Item -LiteralPath $emf -Destination (Join-Path $root "UML/$name.emf") -Force
  $repo.CloseDiagram($id)
 }
}finally{$repo.CloseFile();$repo.Exit()}
'Done'|Add-Content $log
