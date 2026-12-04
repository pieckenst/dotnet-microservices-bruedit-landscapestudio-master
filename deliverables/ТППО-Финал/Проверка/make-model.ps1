$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo-final-'+[guid]::NewGuid())
$null=New-Item $stage -ItemType Directory
$model=Join-Path $stage 'studio.eapx'
Copy-Item -LiteralPath (Join-Path $root 'Резерв/TPPOUML-Печать.eapx') -Destination $model
$views=Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'layout.json') | ConvertFrom-Json
$db=New-Object System.Data.OleDb.OleDbConnection
$db.ConnectionString='Provider=Microsoft.Jet.OLEDB.4.0;Data Source='+$model
$db.Open();$txn=$db.BeginTransaction()
function Execute([string]$sql){ $cmd=$db.CreateCommand();$cmd.Transaction=$txn;$cmd.CommandText=$sql;[void]$cmd.ExecuteNonQuery() }
function Quote([string]$s){return "'"+$s.Replace("'","''")+"'"}
try {
 $ids=Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'model-before.json') | ConvertFrom-Json
 foreach($cid in 234,238){Execute "UPDATE t_connector SET Direction='Source -> Destination',Stereotype='use',SourceIsNavigable=0,DestIsNavigable=1 WHERE Connector_ID=$cid"}
 foreach($p in @(@(232,'CatalogItemId'),@(233,'UnitSymbol'),@(235,'PositionId'))){Execute "UPDATE t_connector SET [Name]='$($p[1])',Stereotype='trace',Direction='Unspecified',SourceIsNavigable=0,DestIsNavigable=0 WHERE Connector_ID=$($p[0])"}
 $colors=@{Project=16179397;Organization=14084568;Identity=15521765;Procurement=13365236;Catalog=14611404}
 $index=0
 foreach($view in $views){
  $index++;$did=46+$index;$alias=[int]($index -lt 3)
  $name=Quote $view.name;$guid=Quote ('{'+[guid]::NewGuid().ToString().ToUpper()+'}')
  $omit=@();foreach($s in $view.items){if($s.hide.Count){$omit+='S_'+$s.guid.Substring(1,6)+'='+($s.hide -join ',')}}
  $styles=Quote ('ShowOpRetType=0;HideQuals=0;VisibleAttributeDetail=0;SuppressBrackets=0;SPL='+($omit -join ':')+':;')
  $pd=Quote "HideRel=0;OpParams=0;UseAlias=$alias;ShowIcons=0;PSize=9;"
  Execute "INSERT INTO t_diagram (Diagram_ID,Package_ID,ParentID,Diagram_Type,[Name],Version,ShowDetails,AttPub,AttPri,AttPro,Orientation,cx,cy,Scale,CreatedDate,ModifiedDate,ShowForeign,ShowBorder,ShowPackageContents,PDATA,Locked,ea_guid,TPos,StyleEx) VALUES ($did,15,0,'Logical',$name,'1.0',0,True,True,True,'P',827,1169,100,Now(),Now(),False,True,True,$pd,False,$guid,0,$styles)"
  $members=@()
  foreach($s in $view.items){
   $short=$s.full.Split('.')[-1]
   if($alias -and $short -like '*Controller'){Execute "UPDATE t_object SET Alias='$short' WHERE Object_ID=$($s.id)"}
   $members+=[int]$s.id
   $style=Quote ("font=Arial;fontsz=100;BCol="+$colors[$s.full.Split('.')[0]]+";BFol=2955277;LCol=6046266;LWth=1;")
   Execute "INSERT INTO t_diagramobjects (Diagram_ID,Object_ID,RectTop,RectLeft,RectRight,RectBottom,[Sequence],ObjectStyle) VALUES ($did,$($s.id),$(-$s.y),$($s.x),$($s.x+$s.w),$(-$s.y-$s.h),999999,$style)"
  }
  foreach($c in $ids.t_connector){
   if($c.Start_Object_ID -notin $members -or $c.End_Object_ID -notin $members){continue}
   $hide=if($c.Connector_ID -eq 240 -and $index -eq 3){'True'}else{'False'}
   $geo='EDGE=0;$LLB=;LLT=;LMT=;LMB=HDN=1;LRT=;LRB=;IRHS=;ILHS=;'
   if(($index -eq 1 -and $c.Connector_ID -in 164,171,239,240) -or ($index -eq 2 -and $c.Connector_ID -eq 168)){$geo=$geo.Replace('LMT=;','LMT=HDN=1;')}
   Execute "INSERT INTO t_diagramlinks (DiagramID,ConnectorID,Geometry,Style,Hidden) VALUES ($did,$($c.Connector_ID),'$geo','Mode=1;Color=6046266;LWidth=1;',$hide)"
  }
 }
 # Lower the route to project creation below the neighbouring estimate use case.
 Execute "UPDATE t_diagramlinks SET [Path]='187:-304;' WHERE DiagramID=41 AND ConnectorID=187"
 $txn.Commit()
} catch {$txn.Rollback();throw} finally {$db.Close()}
Copy-Item -LiteralPath $model -Destination (Join-Path $root 'LandscapeStudio.eapx') -Force
$stage | Set-Content -Encoding utf8 (Join-Path $PSScriptRoot 'export-stage.txt')

