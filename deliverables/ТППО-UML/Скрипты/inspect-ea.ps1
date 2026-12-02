param([Parameter(Mandatory=$true)][string]$ReviewDir,[switch]$Interactive)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$review=(New-Item -ItemType Directory -Force $ReviewDir).FullName
$meta=Get-Content -Raw -Encoding utf8 (Join-Path $PSScriptRoot 'diagram-ids.json') | ConvertFrom-Json
$repo=New-Object -ComObject EA.Repository
try {
 if(!$repo.OpenFile((Join-Path $root 'TPPOUML-A4.eapx'))) {throw 'OpenFile failed'}
 $project=$repo.GetProjectInterface()
 if($Interactive){$repo.App.Visible=$true;$repo.ShowWindow(3)}
 foreach($v in $meta){
  $repo.OpenDiagram([int]$v.id)
  $repo.ActivateDiagram([int]$v.id)
  $image=Join-Path $review ("EA-{0:D2}.png" -f [int]$v.number)
  [void]$project.PutDiagramImageToFile($v.guid,$image,1)
  if(!(Test-Path -LiteralPath $image)){throw "No image: $image"}
 }
 if($Interactive) {
  $last=0
  $until=(Get-Date).AddMinutes(45)
  while((Get-Date) -lt $until){
   $request=Join-Path $review 'show.txt'
   if(Test-Path $request){
    $number=[int](Get-Content $request -ErrorAction SilentlyContinue)
    if($number -eq -1){break}
    if($number -ne $last -and $number -in $meta.number){
     $selected=$meta | Where-Object number -eq $number
     $repo.ActivateDiagram([int]$selected.id)
     $last=$number
     Set-Content (Join-Path $review 'shown.txt') $number
    }
   }
   Start-Sleep -Milliseconds 250
  }
 }
 $repo.CloseFile()
} finally {$repo.Exit()}

