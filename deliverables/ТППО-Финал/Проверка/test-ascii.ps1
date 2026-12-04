$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo4-'+[guid]::NewGuid()+'.eapx')
Copy-Item -LiteralPath (Join-Path $root 'Резерв/TPPOUML-Печать.eapx') -Destination $stage
$log=Join-Path $PSScriptRoot 'ea-probe.txt'
'Creating COM' | Set-Content $log
$repo=New-Object -ComObject EA.Repository
try {
 "Open $stage" | Add-Content $log
 if(!$repo.OpenFile($stage)){throw $repo.GetLastError()}
 'opened' | Add-Content $log
 $d=$repo.GetDiagramByID(40);'getting interface' | Add-Content $log
 $p=$repo.GetProjectInterface();'opening diagram' | Add-Content $log
 $repo.OpenDiagram(40);'exporting' | Add-Content $log
 $png=[IO.Path]::ChangeExtension($stage,'png')
 $p.PutDiagramImageToFile($d.DiagramGUID,$png,1)
 Copy-Item -LiteralPath $png -Destination (Join-Path $PSScriptRoot 'manual-native.png')
 'ok' | Add-Content $log
} finally {$repo.CloseFile();$repo.Exit()}
