$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('tppo4-'+[guid]::NewGuid()+'.eapx')
Copy-Item -LiteralPath (Join-Path $root 'LandscapeStudio.eapx') -Destination $stage
$log=Join-Path $PSScriptRoot 'single.log'
'Creating COM' | Set-Content $log
$repo=New-Object -ComObject EA.Repository
try {
 "Open $stage" | Add-Content $log
 if(!$repo.OpenFile($stage)){throw $repo.GetLastError()}
 'opened' | Add-Content $log
 $d=$repo.GetDiagramByID(47);'getting interface' | Add-Content $log
 $p=$repo.GetProjectInterface();'opening diagram' | Add-Content $log
 $repo.OpenDiagram(47);'exporting' | Add-Content $log
 $png=[IO.Path]::ChangeExtension($stage,'png')
 $p.PutDiagramImageToFile($d.DiagramGUID,$png,1)
 Copy-Item -LiteralPath $png -Destination (Join-Path $PSScriptRoot 'single.png')
 'ok' | Add-Content $log
} finally {$repo.CloseFile();$repo.Exit()}

