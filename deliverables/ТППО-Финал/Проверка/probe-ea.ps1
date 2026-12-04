$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$repo=New-Object -ComObject EA.Repository
try {
 if(!$repo.OpenFile((Join-Path $root 'Landscape Studio.eapx'))){throw $repo.GetLastError()}
 $d=$repo.GetDiagramByID(40);$repo.OpenDiagram(40)
 $p=$repo.GetProjectInterface()
 $p.PutDiagramImageToFile($d.DiagramGUID,(Join-Path $PSScriptRoot 'manual.png'),1)
 Write-Output "$($repo.LibraryVersion) $($d.Name) $($d.DiagramObjects.Count)"
} finally {$repo.CloseFile();$repo.Exit()}
