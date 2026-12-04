param([Parameter(Mandatory=$true)][string]$Model,[Parameter(Mandatory=$true)][string]$Layout,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Model).Path
$out=(Resolve-Path -LiteralPath $Output).Path
$views=Get-Content -Raw -Encoding UTF8 -LiteralPath $Layout | ConvertFrom-Json
$repo=New-Object -ComObject EA.Repository
function SaveObject($object){if(!$object.Update()){throw $object.GetLastError()}}
try {
 if(!$repo.OpenFile($file)){throw "Cannot open $file"}
 foreach($view in $views){
  $d=$repo.GetDiagramByID($view.id)
  $locations=@{}
  foreach($b in $view.boxes){$locations[[int]$b.id]=$b}
  foreach($o in $d.DiagramObjects){
   $b=$locations[[int]$o.ElementID]
   $o.Left=$b.x; $o.Right=$b.x+$b.w; $o.Top=-$b.y; $o.Bottom=-($b.y+$b.h)
   if($view.id -eq 41 -and $o.ElementID -ge 242 -and $o.ElementID -le 251){
    if($o.Style -notmatch 'RzO='){$o.Style+='RzO=2;'}
   }
   SaveObject $o
  }
  if($view.id -eq 41){
   foreach($link in $d.DiagramLinks){
    if(!$link.IsHidden){$link.LineStyle=1; $link.Path='';SaveObject $link}
   }
  }
  if($view.id -eq 42){
   foreach($cid in @(166,169,311)){
    $c=$repo.GetConnectorByID($cid);$c.ClientEnd.Aggregation=2;SaveObject $c
   }
  }
  $repo.ReloadDiagram($d.DiagramID);$repo.OpenDiagram($d.DiagramID);$repo.CloseDiagram($d.DiagramID)
 }
 $repo.CloseFile()
 if(!$repo.OpenFile($file)){throw 'Cannot reopen saved repository'}
 $project=$repo.GetProjectInterface()
 $actual=@()
 foreach($v in $views){
  $d=$repo.GetDiagramByID($v.id);$repo.OpenDiagram($v.id)
  foreach($o in $d.DiagramObjects){$actual+=@{diagram=$v.id;id=$o.ElementID;x=$o.Left;y=-$o.Top;w=$o.Right-$o.Left;h=$o.Top-$o.Bottom}}
  foreach($ext in 'png','emf'){
   $path=Join-Path $out ('UML-{0:D2}.{1}' -f ($v.id-40),$ext)
   if(!$project.PutDiagramImageToFile($d.DiagramGUID,$path,[int]($ext -eq 'png'))){throw "EA export failed: $path"}
  }
  $repo.CloseDiagram($v.id)
 }
 ConvertTo-Json -InputObject $actual | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $out 'geometry.json')
} finally {$repo.CloseFile();$repo.Exit();[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($repo)}
