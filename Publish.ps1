param(
    [ValidateSet('All','Bicycles','Toys','Materials')]
    [string]$Project = 'All',
    [ValidateSet('win-x64','win-arm64')]
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$solutionRoot = $PSScriptRoot
$projects = @('Bicycles','Toys','Materials') | Where-Object {
    Test-Path (Join-Path $solutionRoot "src/$_/$_.csproj")
}
if ($Project -ne 'All') {
    $projects = @($projects | Where-Object { $_ -eq $Project })
}
if (-not $projects) {
    throw 'No requested projects exist in this branch.'
}
foreach ($name in $projects) {
    $projectFile = Join-Path $solutionRoot "src/$name/$name.csproj"
    $publishFolder = Join-Path $solutionRoot "publish/$name/$Runtime"
    dotnet publish $projectFile -c Release -r $Runtime --self-contained false -o $publishFolder
    if ($LASTEXITCODE -ne 0) {
        throw "Build or publish failed for $name."
    }
    Write-Output (Join-Path $publishFolder "$name.exe")
}
