$ErrorActionPreference='Stop'
if ((git branch --show-current) -ne 'docs/project-setup') {throw 'Check branch'}
if (git status --porcelain) {throw 'Commit or stash pending changes first'}
if (!(Test-Path .\CONTRIBUTING.md) -or !(Test-Path .\QuizSync_Overview.md)) {throw 'Run from QuizSync root'}
$root=(Get-Item "$PSScriptRoot/..").FullName
$files=Get-ChildItem -LiteralPath $root -File -Recurse -Force
if ($files.Count -ne 35) {throw 'Extract the original archive into a separate empty folder'}
foreach ($f in $files) {
    $rel=$f.FullName.Substring($root.Length+1)
    if (Test-Path -LiteralPath $rel) {throw "Already exists: $rel"}
}
foreach ($f in $files) {
    $rel=$f.FullName.Substring($root.Length+1)
    $dir=Split-Path $rel
    if ($dir) {New-Item -ItemType Directory -Force -Path $dir | Out-Null}
    Copy-Item -LiteralPath $f.FullName -Destination $rel
}
git status --short
