param([string]$Source,[string]$Destination,[string]$DomainFile=(Join-Path $PSScriptRoot "domain-print.json"))
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if (!$Source){$Source=Join-Path $root 'TPPOUML-A4.eapx'}
if (!$Destination){$Destination=Join-Path $root 'TPPOUML-Печать.eapx'}
if ([IO.Path]::GetFullPath($Source) -eq [IO.Path]::GetFullPath($Destination)){throw 'Use a separate print project'}
$out=(New-Item -ItemType Directory -Force (Join-Path $root 'Диаграммы/Для печати')).FullName
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo-'+[guid]::NewGuid()+'.eapx')
Copy-Item -LiteralPath $Source -Destination $stage
$repo=New-Object -ComObject EA.Repository
function Save($o){if(!$o.Update()){throw $o.GetLastError()}}
function Shape($d,$el,$x,$y,$w,$h,$size){
 $s=$d.DiagramObjects.AddNew("l=$x;r=$($x+$w);t=-$y;b=-$($y+$h);",'')
 $s.ElementID=$el.ElementID
 $s.fontName='Arial';$s.fontSize=$size
 Save $s
 return $s
}
function ExportView($d,$n){
 $repo.ReloadDiagram($d.DiagramID);$repo.OpenDiagram($d.DiagramID)
 foreach($ext in 'png','emf'){
  $file=Join-Path $out ("UML-{0:D2}.$ext" -f $n)
  if(!$project.PutDiagramImageToFile($d.DiagramGUID,$file,[int]($ext -eq 'png'))){throw "Export $file"}
  if(!(Test-Path -LiteralPath $file)){throw "Missing $file"}
 }
 $repo.CloseDiagram($d.DiagramID)
 Write-Output "$n $($d.Name)"
}
function Classifier($name){
 if ($classes.ContainsKey($name)){return $classes[$name]}
 $src=$domain.$name
 if(!$src){throw "No C# class $name"}
 $full=$src.service+'.Domain.'+$name
 $el=$null
 foreach($candidate in $classPackage.Elements){if($candidate.Name -eq $full){$el=$candidate;break}}
 if(!$el){
  $el=$classPackage.Elements.AddNew($full,'Class');$el.Notes=$src.source;Save $el
  foreach($feature in $src.attributes){
   $a=$el.Attributes.AddNew($feature.name,$feature.type);$a.Visibility='Public';Save $a
  }
  foreach($feature in $src.operations){
   $m=$el.Methods.AddNew($feature.name,$feature.type);$m.Visibility='Public';Save $m
   $idx=0
   foreach($arg in $feature.params){$par=$m.Parameters.AddNew($arg.name,$arg.type);$par.Position=$idx++;Save $par}
  }
 }
 $el=$repo.GetElementByID($el.ElementID)
 $el.Attributes.Refresh();$el.Methods.Refresh()
 $el.Alias=$name;Save $el
 $classes[$name]=$el
 return $el
}
function ClassLink($a,$b,$from,$to,$kind){
 $left=Classifier $a;$right=Classifier $b
 foreach($c in $left.Connectors){
  if($c.ClientID -eq $left.ElementID -and $c.SupplierID -eq $right.ElementID){$conn=$c;break}
 }
 if(!$conn){$conn=$left.Connectors.AddNew('',$kind);$conn.SupplierID=$right.ElementID;Save $conn}
 if($from){$conn.ClientEnd.Cardinality=$from}
 if($to){$conn.SupplierEnd.Cardinality=$to}
 if($kind -eq 'Dependency'){$conn.Direction='Source -> Destination'}
 Save $conn
 return [int]$conn.ConnectorID
}
function NewClassView($name,$rows,$edges,$n){
 $d=$classPackage.Diagrams.AddNew($name,'Logical')
 $d.ShowDetails=0;$d.HighlightImports=$false
 $d.ExtendedStyle='HideRel=0;OpParams=0;UseAlias=1;ShowIcons=0;PSize=9;'
 Save $d
 $hidden=@();$members=@{}
 foreach($row in $rows){
  $key,$col,$r,$features=$row
  $el=Classifier $key;$members[[int]$el.ElementID]=$true
  $x=16+254*$col;$y=22+163*$r
  $s=Shape $d $el $x $y 210 88 11
  $s.BackgroundColor=$colors[$domain.$key.service];$s.FontColor=1775892;$s.BorderColor=4998461;$s.BorderLineWidth=1
  $s.Style+='RzO=2;';Save $s
  $omit=@()
  $show=$features.Split(' ')
  foreach($a in $el.Attributes){if ($a.Name -notin $show){$omit+=$a.AttributeGUID.Substring(1,6)}}
  foreach($m in $el.Methods){if ($m.Name -notin $show){$omit+=$m.MethodGUID.Substring(1,6)}}
  if($omit){$hidden+='S_'+$el.ElementGUID.Substring(1,6)+'='+($omit -join ',')}
 }
 $d.StyleEx='ShowOpRetType=0;HideQuals=0;VisibleAttributeDetail=0;SuppressBrackets=0;SPL='+($hidden -join ':')+':;'
 Save $d
 $showIds=@{}
 foreach($edge in $edges){
  $a,$b,$from,$to,$kind=$edge
  if(!$kind){$kind='Association'}
  $cid=ClassLink $a $b $from $to $kind
  $showIds[$cid]=$true
 }
 $repo.OpenDiagram($d.DiagramID);$repo.CloseDiagram($d.DiagramID)
 $d=$repo.GetDiagramByID($d.DiagramID)
 $links=@{};foreach($l in $d.DiagramLinks){$links[[int]$l.ConnectorID]=$l}
 $all=@{}
 foreach($eid in $members.Keys){foreach($c in $repo.GetElementByID($eid).Connectors){
  if($members.ContainsKey([int]$c.ClientID) -and $members.ContainsKey([int]$c.SupplierID)){$all[[int]$c.ConnectorID]=$true}
 }}
 foreach($cid in $all.Keys){
  $link=$links[$cid]
  if(!$link){$link=$d.DiagramLinks.AddNew('','');$link.ConnectorID=$cid}
  $link.IsHidden=!$showIds.ContainsKey($cid);$link.LineStyle=1;$link.LineColor=5590057;$link.LineWidth=1
  $link.Geometry='EDGE=0;$LLB=;LLT=;LMT=HDN=1;LMB=HDN=1;LRT=;LRB=;IRHS=;ILHS=;'
  Save $link
 }
 ExportView $d $n
}


function SequenceView($name,$names,$messages,$n,$sourceId){
 $d=$pkg.Diagrams.AddNew($name,'Sequence')
 $d.Notes='Печатное представление сценария «'+$repo.GetDiagramByID($sourceId).Name+'».'
 $d.ShowDetails=0;Save $d
 $els=@();$k=0
 foreach($label in $names){
  $type=if($k -eq 0){'Actor'}else{'Object'}
  $el=$pkg.Elements.AddNew($label,$type);Save $el;$els+=,$el
  $null=Shape $d $el (15+172*$k) 30 134 (127+48*$messages.Count) 12
  $k++
 }
 $k=1
 foreach($msg in $messages){
  $a,$b,$label,$reply=$msg
  $c=$els[$a].Connectors.AddNew($label,'Sequence')
  $c.SupplierID=$els[$b].ElementID;$c.DiagramID=$d.DiagramID;$c.SequenceNo=$k
  $c.Direction='Source -> Destination'
  $c.StartPointX=82+172*$a;$c.EndPointX=82+172*$b
  $c.StartPointY=-(115+48*$k);$c.EndPointY=$c.StartPointY
  if($reply){$c.Subtype='Return'}
  Save $c;$k++
 }
 ExportView $d $n
}
try {
 if(!$repo.OpenFile($stage)){throw 'Cannot open working copy'}
 $project=$repo.GetProjectInterface()
 $pkg=$repo.GetPackageByID(16).Packages.AddNew('Печатные диаграммы А4','');Save $pkg
 $d=$repo.GetPackageByID(17).Diagrams.AddNew('Варианты использования Landscape Studio','Use Case');Save $d
 $system=$pkg.Elements.AddNew('Landscape Studio','Boundary');Save $system
 $s=Shape $d $system 160 25 506 610 11
 $s.Sequence=100;$s.BackgroundColor=16316664;$s.BorderColor=5128260;Save $s
 $general=$repo.GetPackageByID(17).Elements.AddNew('Пользователь','Actor');Save $general
 $generalId=[int]$general.ElementID
 $login=$general.Connectors.AddNew('','Association');$login.SupplierID=242;Save $login
 $coords=@{238=@(65,332);239=@(761,332);240=@(761,566);241=@(761,96);242=@(283,102);243=@(548,210);244=@(414,282);245=@(414,392);246=@(259,253);247=@(258,175);248=@(261,459);249=@(293,556);250=@(548,556);251=@(543,102)}
 $coords[$generalId]=@(65,96)
 foreach($id in $coords.Keys){
  $x,$y=$coords[$id]
  $actor=($id -lt 242 -or $id -eq $generalId)
  $w,$h=if($actor){48,68}else{162,56}
  $s=Shape $d ($repo.GetElementByID($id)) ($x-[int]($w/2)) ($y-[int]($h/2)) $w $h 11
  $s.FontColor=1512470;$s.BorderColor=4406324
  if(!$actor){$s.BackgroundColor=if($id -in 249,250){14281950}elseif($id -in 242,251){16244962}else{14150655}}
  Save $s
 }
 $repo.OpenDiagram($d.DiagramID);$repo.CloseDiagram($d.DiagramID)
 $d=$repo.GetDiagramByID($d.DiagramID)
 $links=@{};foreach($l in $d.DiagramLinks){$links[[int]$l.ConnectorID]=$l}
 $route=@{187='187:-290;';188='182:-389;';189='155:-263;';190='142:-188;';191='157:-452;';193='682:-211;';194='650:-285;';195='653:-398;';197='678:-616;293:-616;';198='';200=''}
 $route[[int]$login.ConnectorID]=''
 foreach($cid in @(186..204)+@([int]$login.ConnectorID)){
  $l=$links[$cid];if(!$l){$l=$d.DiagramLinks.AddNew('','');$l.ConnectorID=$cid}
  $l.IsHidden=!$route.ContainsKey($cid);$l.LineColor=4994594;$l.LineWidth=1
  $l.LineStyle=1
  if($route[$cid]){$l.LineStyle=3;$l.Path=$route[$cid]}
  Save $l
 }
 ExportView $d 1

 $classPackage=$repo.GetPackageByID(15);$classes=@{}
 $domain=Get-Content -Raw -Encoding utf8 -LiteralPath $DomainFile | ConvertFrom-Json
 $colors=@{Project=13559807;Procurement=13232114;Catalog=14544349;Organization=14937303;Account=16248279;Identity=15983333}
 NewClassView 'Проекты, сметы и материальное обеспечение' @(
 @('Client',0,0,'DisplayName Email Update Archive'),@('LandPlot',1,0,'Name Address SoilType Update'),@('ProjectTask',2,0,'Title DueDate ChangeStatus'),
 @('Estimate',0,1,'Version EstimatedTotal Submit Approve'),@('LandscapeProject',1,1,'ProjectNumber Name ChangeStatus'),@('ProjectStage',2,1,'Name Sequence ChangeStatus'),
 @('EstimateLineItem',0,2,'CatalogItemId Quantity UnitPrice LineTotal'),@('PurchaseOrder',1,2,'OrderNumber OrderTotal Approve ReceiveLine'),@('Supplier',2,2,'Code Name SetActive'),
 @('SupplierDelivery',0,3,'DeliveryNumber ActualDate ChangeStatus'),@('PurchaseOrderLine',1,3,'CatalogItemId Quantity ReceivedQuantity Receive'),@('StockItem',2,3,'Sku QuantityOnHand ApplyMovement'),
 @('Plant',0,4,'Name LatinName UnitPrice Update'),@('Material',1,4,'Sku Name UnitPrice Update'),@('StockMovement',2,4,'Quantity SourceDocument ProjectId'),
 @('WorkType',0,5,'Name BasePrice Update'),@('MeasurementUnit',1,5,'Name Symbol Update')
 ) @(
 @('Client','LandscapeProject','1','0..*'),@('LandPlot','LandscapeProject','1','0..*'),@('LandscapeProject','ProjectStage','1','0..*'),@('ProjectStage','ProjectTask','1','0..*'),
 @('LandscapeProject','Estimate','1','0..*'),@('Estimate','EstimateLineItem','1','0..*'),@('PurchaseOrder','LandscapeProject','0..*','0..1'),
 @('PurchaseOrder','Supplier','0..*','1'),@('PurchaseOrder','PurchaseOrderLine','1','0..*'),@('SupplierDelivery','PurchaseOrder','0..*','1'),
 @('PurchaseOrderLine','StockItem','','','Dependency'),@('StockItem','StockMovement','1','0..*'),
 @('Material','MeasurementUnit','0..*','1'),@('Plant','MeasurementUnit','0..*','1'),@('WorkType','MeasurementUnit','0..*','1'),
 @('PurchaseOrderLine','Material','','','Dependency'),@('PurchaseOrderLine','Plant','','','Dependency')
 ) 2
 NewClassView 'Доступ пользователей и назначение исполнителей' @(
 @('Permission',0,0,'Name IsActive SetActive'),@('RolePermission',1,0,'RoleId PermissionId'),@('Role',2,0,'Name IsSystemRole SetActive'),
 @('AccountAddress',0,1,'Label City IsDefault Update'),@('AccountProfile',1,1,'DisplayName Email SetDisplayName'),@('UserCredential',2,1,'UserName RoleId IsActive ChangeRole'),
 @('AccountPreference',0,2,'Theme Language TimeZone Update'),@('Position',1,2,'Code Title Rank SetActive'),@('Employee',2,2,'FullName PositionId IdentityUserId ChangeStatus'),
 @('LandscapeProject',0,3,'ProjectNumber Name ChangeStatus'),@('WorkAssignment',1,3,'Title ProjectId StartDate ChangeStatus'),@('BrigadeMember',2,3,'JoinedDate LeftDate ChangeRole Leave'),
 @('ProjectStage',0,4,'Name Sequence ChangeStatus'),@('ProjectTask',1,4,'Title DueDate ChangeStatus'),@('Brigade',2,4,'Code Name AddMember RemoveMember')
 ) @(
 @('RolePermission','Permission','0..*','1'),@('RolePermission','Role','0..*','1'),@('UserCredential','Role','0..*','1'),
 @('UserCredential','AccountProfile','1','0..1'),@('AccountProfile','AccountAddress','1','0..*'),@('AccountProfile','AccountPreference','1','0..1'),
 @('Employee','UserCredential','0..1','0..1'),@('Position','Employee','1','0..*'),@('Employee','BrigadeMember','1','0..*'),@('Brigade','BrigadeMember','1','0..*'),
 @('Employee','WorkAssignment','0..1','0..*'),@('Brigade','WorkAssignment','0..1','0..*'),
 @('WorkAssignment','LandscapeProject','0..*','1'),@('ProjectTask','WorkAssignment','0..1','0..*'),@('LandscapeProject','ProjectStage','1','0..*'),@('ProjectStage','ProjectTask','1','0..*')
 ) 3

 SequenceView 'Создание ландшафтного проекта' @('Менеджер','Веб-клиент','Сервис проектов','Хранилище проектов') @(
 @(0,1,'Выбрать клиента и участок'),@(0,1,'Сохранить проект'),@(1,2,'Передать реквизиты'),@(2,2,'Проверить данные'),@(2,3,'Записать проект'),@(3,2,'Идентификатор проекта',1),@(2,1,'Карточка проекта',1),@(1,0,'Показать результат',1)) 4 22
 SequenceView 'Утверждение сметы' @('Руководитель','Веб-клиент','Сервис проектов','Хранилище смет') @(
 @(0,1,'Открыть смету'),@(1,2,'Запросить смету'),@(2,3,'Прочитать позиции'),@(3,2,'Сумма и статус',1),@(2,1,'Сведения о смете',1),@(0,1,'Утвердить смету'),@(1,2,'Передать решение'),@(2,2,'Проверить статус'),@(2,3,'Сохранить утверждение'),@(2,1,'Новый статус',1),@(1,0,'Показать результат',1)) 5 23
 SequenceView 'Приёмка материалов на склад' @('Снабженец','Веб-клиент','Сервис закупок','Складской учёт') @(
 @(0,1,'Открыть поставку'),@(1,2,'Запросить заказ'),@(2,1,'Ожидаемые позиции',1),@(0,1,'Указать количества'),@(1,2,'Оформить приёмку'),@(2,2,'Сверить с заказом'),@(2,3,'Записать приход'),@(3,2,'Новые остатки',1),@(2,1,'Данные о приёмке',1),@(1,0,'Показать результат',1)) 6 24
} finally {$repo.CloseFile();$repo.Exit();[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($repo)}
Copy-Item -LiteralPath $stage -Destination $Destination -Force
Remove-Item -LiteralPath $stage

