param([string]$ModelPath=(Join-Path $PSScriptRoot '../Исходники/TPPOUML.eapx'),[string]$OutputPath=(Join-Path $PSScriptRoot 'model.json'))
$db = New-Object System.Data.OleDb.OleDbConnection
$db.ConnectionString = 'Provider=Microsoft.Jet.OLEDB.4.0;Data Source=' + (Resolve-Path $ModelPath).Path + ';Mode=Read'
$db.Open()
$set = [ordered]@{}
foreach ($tab in ('t_package','t_diagram','t_diagramobjects','t_diagramlinks','t_object','t_attribute','t_operation','t_operationparams','t_connector')) {
 $query=$db.CreateCommand()
 $query.CommandText="SELECT * FROM $tab"
 $rd=$query.ExecuteReader()
 $rows=@(while ($rd.Read()) {
  $rec=[ordered]@{}
  for ($i=0; $i -lt $rd.FieldCount; $i++) {
    if (!$rd.IsDBNull($i) -and $rd.GetFieldType($i) -ne [byte[]]) {$rec[$rd.GetName($i)]=$rd.GetValue($i)}
  }
  $rec
 })
 $set[$tab]=$rows
 Write-Output "$tab $($rows.Count)"
 $rd.Close()
}
$db.Close()
$set | ConvertTo-Json -Depth 6 -Compress | Set-Content -LiteralPath $OutputPath -Encoding UTF8


