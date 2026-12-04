$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo4-'+[guid]::NewGuid())
$null=New-Item $stage -ItemType Directory
$model=Join-Path $stage 'studio.eapx'
Copy-Item -LiteralPath (Join-Path $root 'Резерв/TPPOUML-Печать.eapx') -Destination $model
$views=Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'layout.json') | ConvertFrom-Json
$log=Join-Path $PSScriptRoot 'build.log'
$stage | Set-Content $log
function Save($o){if(!$o.Update()){throw $o.GetLastError()}}
$repo=New-Object -ComObject EA.Repository
try {
 if(!$repo.OpenFile($model)){throw $repo.GetLastError()}
 $project=$repo.GetProjectInterface()
 $package=$repo.GetPackageByID(15)
 foreach($cid in 234,238){$c=$repo.GetConnectorByID($cid);$c.Direction='Source -> Destination';$c.Stereotype='use';Save $c}
 foreach($pair in @(@(232,'CatalogItemId'),@(233,'UnitSymbol'),@(235,'PositionId'))){
  $c=$repo.GetConnectorByID($pair[0]);$c.Name=$pair[1];$c.Stereotype='trace';$c.Direction='Unspecified';Save $c
 }
 $colors=@{Project=16179397;Organization=14084568;Identity=15521765;Procurement=13365236;Catalog=14611404}
 $index=0
 foreach($view in $views){
  $index++;$d=$package.Diagrams.AddNew($view.name,'Logical')
  $d.ShowDetails=0
  $alias=[int]($index -lt 3)
  $d.ExtendedStyle="HideRel=0;OpParams=0;UseAlias=$alias;ShowIcons=0;PSize=9;"
  $omit=@();foreach($s in $view.items){if($s.hide.Count){$omit+='S_'+$s.guid.Substring(1,6)+'='+($s.hide -join ',')}}
  $d.StyleEx='ShowOpRetType=0;HideQuals=0;VisibleAttributeDetail=0;SuppressBrackets=0;SPL='+($omit -join ':')+':;'
  Save $d
  $ids=@{};$conn=@{}
  foreach($s in $view.items){
   $el=$repo.GetElementByID($s.id)
   if(!$el.Alias -and $alias){$el.Alias=$el.Name.Split('.')[-1];Save $el}
   $ids[[int]$s.id]=1
   foreach($c in $el.Connectors){$conn[[int]$c.ConnectorID]=@([int]$c.ClientID,[int]$c.SupplierID)}
   $o=$d.DiagramObjects.AddNew("l=$($s.x);r=$($s.x+$s.w);t=-$($s.y);b=-$($s.y+$s.h);",'')
   $o.ElementID=$s.id;$o.fontName='Arial';$o.fontSize=10
   $o.BackgroundColor=$colors[$s.full.Split('.')[0]];$o.BorderColor=6046266;$o.FontColor=2955277;$o.BorderLineWidth=1
   Save $o
  }
  $repo.OpenDiagram($d.DiagramID);$repo.CloseDiagram($d.DiagramID)
  $d=$repo.GetDiagramByID($d.DiagramID);$links=@{}
  foreach($l in $d.DiagramLinks){$links[[int]$l.ConnectorID]=$l}
  foreach($cid in $conn.Keys){
   $ends=$conn[$cid];if(!$ids.ContainsKey($ends[0]) -or !$ids.ContainsKey($ends[1])){continue}
   $l=$links[$cid];if(!$l){$l=$d.DiagramLinks.AddNew('','');$l.ConnectorID=$cid}
   $l.IsHidden=$false;$l.LineStyle=1;$l.LineColor=6046266;$l.LineWidth=1
   if($cid -eq 240 -and $index -eq 3){$l.IsHidden=$true}
   Save $l
  }
  $repo.ReloadDiagram($d.DiagramID);$repo.OpenDiagram($d.DiagramID)
  foreach($ext in 'emf','png'){
   $f=Join-Path $stage "class-$index.$ext"
   if(!$project.PutDiagramImageToFile($d.DiagramGUID,$f,[int]($ext -eq 'png'))){throw "Export $f"}
   Copy-Item -LiteralPath $f -Destination (Join-Path $root "UML/class-$index.$ext") -Force
  }
  "$index $($d.DiagramID) $($d.DiagramGUID) $($d.Name)" | Add-Content $log
  $repo.CloseDiagram($d.DiagramID)
 }
} finally {$repo.CloseFile();$repo.Exit();[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($repo)}
Copy-Item -LiteralPath $model -Destination (Join-Path $root 'LandscapeStudio.eapx') -Force
'Complete' | Add-Content $log

