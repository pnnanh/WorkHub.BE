param(
    [Parameter(Mandatory=$true)]
    [string]$Module,

    [Parameter(Mandatory=$true)]
    [string]$Migration
)

Write-Host "🔧 Running migration for module: $Module ..."

$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$infra = "$root/../../src/Modules/$Module/$Module.Infrastructure"
$startup = "$root/../../src/WebApi/WebApi.csproj"

if (!(Test-Path $infra)) {
    Write-Host "❌ Module Infrastructure not found: $infra"
    exit 1
}

Write-Host "📁 Using Infrastructure: $infra"
Write-Host "🚀 Running: dotnet ef migrations add $Migration"

dotnet ef migrations add $Migration -p "$infra" -s "$startup"

Write-Host "📀 Updating database..."

dotnet ef database update -p "$infra" -s "$startup"

Write-Host "✅ Migration completed!"
