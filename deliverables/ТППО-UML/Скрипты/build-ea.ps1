param([string]$Source,[string]$Destination)
$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot
if (!$Source) {$Source=Join-Path $base 'Исходники\TPPOUML.eapx'}
if (!$Destination) {$Destination=Join-Path $base 'TPPOUML-A4.eapx'}
if ([IO.Path]::GetFullPath($Source) -eq [IO.Path]::GetFullPath($Destination)) {throw 'Separate destination required'}
$plan=Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'views.json') | ConvertFrom-Json
$staging=Join-Path $base ('EA-'+[guid]::NewGuid().ToString('N')+'.eapx')
Copy-Item -LiteralPath $Source -Destination $staging
$repo=New-Object -ComObject EA.Repository
function Save-EaItem($item) {if (!$item.Update()) {throw $item.GetLastError()}}
try {
 if (!$repo.OpenFile($staging)) {throw 'EA could not open staging model'}
 $repo.EnableUIUpdates=$false
 $repo.BatchAppend=$true
 foreach ($actions in ($plan.changes | Group-Object id)) {
  $el=$repo.GetElementByID([int]$actions.Name)
  foreach ($a in $actions.Group) {
   $method=$el.Methods.AddNew($a.name,$a.type)
   $method.Visibility='Public'
   Save-EaItem $method
   $position=0
   foreach ($p in $a.params) {
    $param=$method.Parameters.AddNew($p.name,$p.type)
    $param.Position=$position++
    if ($p.default) {$param.Default=$p.default}
    Save-EaItem $param
   }
  }
  $old=@($actions.Group.old)
  for ($j=$el.Attributes.Count-1;$j -ge 0;$j--) {
   if ($old -contains $el.Attributes.GetAt([int16]$j).AttributeGUID) {$el.Attributes.DeleteAt([int16]$j,$false)}
  }
  $el.Attributes.Refresh()
  if ($el.Attributes.Count -ne 0) {throw "Controller attributes remaining: $($el.Name)"}
 }
 $pkg=$repo.GetPackageByID(15)
 $repo.BatchAppend=$false
 $diagrams=@()
 foreach ($v in $plan.views) {
  $name=('{0:D2}  {1}' -f [int]$v.number,$v.title)
  $d=$pkg.Diagrams.AddNew($name,'Logical')
  $d.Notes='Представление модели классов Landscape Studio. Печатный вариант с полными сигнатурами соответствует рисунку '+$v.number+'.'
  $d.ShowDetails=0
  $d.ShowPublic=$true
  $d.ShowPrivate=$true
  $d.ShowProtected=$true
  $d.ExtendedStyle='HideRel=0;OpParams=2;HideAtts=0;HideOps=0;ShowIcons=0;PSize=9;'
  $d.StyleEx='ShowOpRetType=1;HideQuals=0;VisibleAttributeDetail=0;SuppressBrackets=0;TConnectorNotation=UML 2.1;'
  Save-EaItem $d
  $priorY=-1
  $top=28
  $rowHeight=0
  foreach ($n in $v.nodes) {
   if ($priorY -ge 0 -and $n.y -ne $priorY) {$top+=$rowHeight+76;$rowHeight=0}
   $priorY=$n.y
   $el=$repo.GetElementByID([int]$n.id)
   $h=44
   if($n.full){$h=[math]::Max((62+16*($el.Attributes.Count+$el.Methods.Count)),[int]($n.h*1.65))}
   $rowHeight=[math]::Max($rowHeight,$h)
   $left=25+[int]($n.x*1.65)
   $right=$left+[int]($n.w*1.65)
   $shape=$d.DiagramObjects.AddNew("l=$left;r=$right;t=-$top;b=-$($top+$h);",'')
   $shape.ElementID=[int]$n.id
   $shape.Style=$shape.Style+'RzO=2;'
   $shape.fontName='Arial'
   $shape.fontSize=10
   $shape.BackgroundColor=16777215
   $shape.BorderColor=5131840
   $shape.FontColor=2368548
   foreach($scope in 'Public','Private','Protected','Package') {
    foreach ($kind in 'Attributes','Operations') {$shape.("Show"+$scope+$kind)=[bool]$n.full}
   }
   Save-EaItem $shape
  }
  $d.DiagramObjects.Refresh()
  $show=@($v.edges)
  $nodeIds=@($v.nodes.id)
  $all=@{}
  foreach ($id in $nodeIds) {
   $el=$repo.GetElementByID([int]$id)
   for ($i=0;$i -lt $el.Connectors.Count;$i++) {
    $c=$el.Connectors.GetAt([int16]$i)
    if ($nodeIds -contains $c.ClientID -and $nodeIds -contains $c.SupplierID){$all[$c.ConnectorID]=$true}
   }
  }
  $d.DiagramLinks.Refresh()
  foreach ($key in $all.Keys) {
   $link=$null
   for($k=0;$k -lt $d.DiagramLinks.Count;$k++){
    $candidate=$d.DiagramLinks.GetAt([int16]$k)
    if($candidate.ConnectorID -eq $key){$link=$candidate;break}
   }
   if(!$link) {$link=$d.DiagramLinks.AddNew('','');$link.ConnectorID=[int]$key}
   $link.IsHidden=($show -notcontains $key)
   $link.LineStyle=1
   Save-EaItem $link
  }
  $diagrams+=@([pscustomobject]@{number=$v.number;id=$d.DiagramID;guid=$d.DiagramGUID;title=$v.title})
  Write-Output "$($d.DiagramID) $name"
 }
 $repo.EnableUIUpdates=$true
 $repo.CloseFile()
 $diagrams | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $PSScriptRoot 'diagram-ids.json')
} finally {$repo.Exit();[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($repo)}
Move-Item -LiteralPath $staging -Destination $Destination -Force

