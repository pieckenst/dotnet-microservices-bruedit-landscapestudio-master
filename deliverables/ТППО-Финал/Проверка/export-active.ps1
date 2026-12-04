$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo-active-'+[guid]::NewGuid())
$null=New-Item $stage -ItemType Directory
$model=Join-Path $stage 'studio.eapx';Copy-Item -LiteralPath (Join-Path $root 'LandscapeStudio.eapx') -Destination $model
$log=Join-Path $PSScriptRoot 'active.log'
$stage | Set-Content $log
$repo=New-Object -ComObject EA.Repository
try {
 $repo.SuppressEADialogs=$true
 if(!$repo.OpenFile($model)){throw $repo.GetLastError()}
 $project=$repo.GetProjectInterface()
 foreach($id in 47,48,49,41){
  "Opening $id" | Add-Content $log
  $repo.OpenDiagram($id);$repo.ActivateDiagram($id)
  $n=if($id -eq 41){'UML-01'}else{'class-'+($id-46)}
  foreach($ext in 'emf','png'){
   $f=Join-Path $stage "$n.$ext"
   "Export $f" | Add-Content $log
   $status=$project.SaveDiagramImageToFile($f);"$status" | Add-Content $log
   if(!(Test-Path -LiteralPath $f)){throw "No $f"}
   Copy-Item -LiteralPath $f -Destination (Join-Path $root "UML/$n.$ext") -Force
  }
  $repo.CloseDiagram($id)
 }
}finally{$repo.CloseFile();$repo.Exit()}
'Done' | Add-Content $log
