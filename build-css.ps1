param(
    [string]$InputPath = "src/StripeMetadataManager.Web/Styles/app.css",
    [string]$OutputPath = "src/StripeMetadataManager.Web/wwwroot/css/app.css"
)

$tailwind = Join-Path $PSScriptRoot "tools/tailwind/tailwindcss.exe"
if (-not (Test-Path $tailwind)) {
    $tailwind = Join-Path $PSScriptRoot "tools/tailwind/tailwindcss"
}

if (-not (Test-Path $tailwind)) {
    Write-Error "Tailwind binary not found. See tools/tailwind/README.md"
    exit 1
}

$inputFull = Join-Path $PSScriptRoot $InputPath
$outputFull = Join-Path $PSScriptRoot $OutputPath

& $tailwind -i $inputFull -o $outputFull
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "Built CSS: $outputFull"
