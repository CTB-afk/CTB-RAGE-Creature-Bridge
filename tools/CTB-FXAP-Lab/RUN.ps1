param(
    [Parameter(ValueFromRemainingArguments=$true)]
    [string[]]$Arguments
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'CTB-FXAP-Lab.csproj'

& dotnet run --project $project -c Release -- @Arguments
exit $LASTEXITCODE
