param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$repo = 'dangkhoatran669-prog/QuizSync-AI'
$items = Get-Content "$PSScriptRoot/tasks.json" -Encoding UTF8 -Raw | ConvertFrom-Json
if (!$Apply) { $items | Format-Table m,title; return }
function CallGh {
    & gh @args
    if ($LASTEXITCODE -ne 0) { throw 'GitHub CLI failed. Check access and retry.' }
}
$known = @(CallGh api "repos/$repo/milestones?state=all&per_page=100" --paginate --jq '.[].title')
$existing = @(CallGh api "repos/$repo/issues?state=all&per_page=100" --paginate --jq '.[].title')
$dates = @('2026-12-27','2027-01-03','2027-01-10','2027-01-17','2027-01-24','2027-01-29')
for ($i=0; $i -lt $dates.Count; $i++) {
    $m = 'M' + ($i+1)
    if ($known -notcontains $m) {
        $due = $dates[$i] + 'T16:59:00Z'
        CallGh api "repos/$repo/milestones" -X POST -f "title=$m" -f "due_on=$due" --silent
    }
}
foreach ($item in $items) {
    if ($existing -notcontains $item.title) {
        CallGh issue create --repo $repo --title $item.title --body $item.body --milestone $item.m
    }
}
