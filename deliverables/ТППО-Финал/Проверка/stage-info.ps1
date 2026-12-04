$ErrorActionPreference='Stop'
$workingDir=Get-Content (Join-Path $PSScriptRoot 'build.log') -TotalCount 1
$conn=New-Object System.Data.OleDb.OleDbConnection
$conn.ConnectionString='Provider=Microsoft.Jet.OLEDB.4.0;Data Source='+(Join-Path $workingDir 'studio.eapx')+';Mode=Read'
$conn.Open()
foreach($sql in @('SELECT Diagram_ID,Name FROM t_diagram where Diagram_ID>46','SELECT Diagram_ID,Object_ID FROM t_diagramobjects where Diagram_ID>46','SELECT ConnectorID,Hidden FROM t_diagramlinks where DiagramID>46')){
 $q=$conn.CreateCommand();$q.CommandText=$sql;$r=$q.ExecuteReader();while($r.Read()){Write-Output ("{0} {1}" -f $r.GetValue(0),$r.GetValue(1))};$r.Close()
}
$conn.Close()
