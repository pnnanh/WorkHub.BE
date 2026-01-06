param(
    [Parameter(Mandatory=$true)]
    [string]$Module,

    [Parameter(Mandatory=$true)]
    [string]$Migration
)

Write-Host "Running migration for module: $Module ..."

$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$infra = Join-Path $root "..\src\Modules\$Module\$Module.Infrastructure"
$startup = Join-Path $root "..\src\WebApi\WebApi.csproj"

Write-Host "Using Infrastructure: $infra"
Write-Host "Using Startup: $startup"

if (!(Test-Path $infra)) {
    Write-Host "Module Infrastructure not found: $infra"
    exit 1
}

if (!(Test-Path $startup)) {
    Write-Host "WebApi startup project not found: $startup"
    exit 1
}

Write-Host "Running: dotnet ef migrations add $Migration"

dotnet ef migrations add $Migration -p "$infra" -s "$startup"

Write-Host "Updating database..."

dotnet ef database update -p "$infra" -s "$startup"

Write-Host "Migration completed!"
