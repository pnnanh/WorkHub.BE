# WorkHub Backend - Apply All Migrations Script
# PowerShell script to apply all Entity Framework migrations across all modules

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  WorkHub - Apply All Migrations" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Set error action preference
$ErrorActionPreference = "Stop"

# Get the script directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionRoot = Split-Path -Parent $scriptPath

# Set paths
$webApiProject = Join-Path $solutionRoot "src\WebApi\WebApi.csproj"
$dockerConnectionString = "Server=localhost,1433;Database=WorkHub;User Id=sa;Password=WorkHub@2025!;TrustServerCertificate=True;MultipleActiveResultSets=true"
$localDbConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True;MultipleActiveResultSets=true"

$connectionStringToUse = if ($env:ConnectionStrings__DefaultConnection) {
    $env:ConnectionStrings__DefaultConnection
} else {
    try {
        $sqlReachable = (Test-NetConnection -ComputerName "localhost" -Port 1433 -WarningAction SilentlyContinue).TcpTestSucceeded
    }
    catch {
        $sqlReachable = $false
    }

    if ($sqlReachable) {
        $dockerConnectionString
    } else {
        Write-Host "Docker SQL endpoint localhost:1433 not reachable. Falling back to LocalDB." -ForegroundColor Yellow
        $localDbConnectionString
    }
}

# Check if WebApi project exists
if (-not (Test-Path $webApiProject)) {
    Write-Host "Error: WebApi project not found at: $webApiProject" -ForegroundColor Red
    exit 1
}

Write-Host "Solution Root: $solutionRoot" -ForegroundColor Green
Write-Host "Startup Project: $webApiProject" -ForegroundColor Green
Write-Host "Target Database: $connectionStringToUse" -ForegroundColor Green
Write-Host ""

# Define all migrations to apply
$migrations = @(
    @{
        Name = "BuildingBlocks"
        Project = "src\BuildingBlocks\BuildingBlocks.csproj"
        Context = "OutboxDbContext"
    },
    @{
        Name = "Auth"
        Project = "src\Modules\Auth\Auth.Infrastructure\Auth.Infrastructure.csproj"
        Context = "AuthDbContext"
    },
    @{
        Name = "Users"
        Project = "src\Modules\Users\Users.Infrastructure\Users.Infrastructure.csproj"
        Context = "UsersDbContext"
    },
    @{
        Name = "Organization"
        Project = "src\Modules\Organization\Organization.Infrastructure\Organization.Infrastructure.csproj"
        Context = "OrganizationDbContext"
    },
    @{
        Name = "Teams"
        Project = "src\Modules\Teams\Teams.Infrastructure\Teams.Infrastructure.csproj"
        Context = "TeamsDbContext"
    },
    @{
        Name = "Tasks"
        Project = "src\Modules\Tasks\Tasks.Infrastructure\Tasks.Infrastructure.csproj"
        Context = "TasksDbContext"
    },
    @{
        Name = "Calendar"
        Project = "src\Modules\Calendar\Calendar.Infrastructure\Calendar.Infrastructure.csproj"
        Context = "CalendarDbContext"
    },
    @{
        Name = "Meetings"
        Project = "src\Modules\Meetings\Meetings.Infrastructure\Meetings.Infrastructure.csproj"
        Context = "MeetingsDbContext"
    },
    @{
        Name = "Chat"
        Project = "src\Modules\Chat\Chat.Infrastructure\Chat.Infrastructure.csproj"
        Context = "ChatDbContext"
    },
    @{
        Name = "Notifications"
        Project = "src\Modules\Notifications\Notifications.Infrastructure\Notifications.Infrastructure.csproj"
        Context = "NotificationsDbContext"
    },
    @{
        Name = "FileStorage"
        Project = "src\Modules\FileStorage\FileStorage.Infrastructure\FileStorage.Infrastructure.csproj"
        Context = "FileStorageDbContext"
    },
    @{
        Name = "AuditLog"
        Project = "src\Modules\AuditLog\AuditLog.Infrastructure\AuditLog.Infrastructure.csproj"
        Context = "AuditLogDbContext"
    }
)

Write-Host "Total migrations to apply: $($migrations.Count)" -ForegroundColor Cyan
Write-Host ""

# Counters
$successCount = 0
$failCount = 0
$failedMigrations = @()

# Apply each migration
foreach ($migration in $migrations) {
    $moduleName = $migration.Name
    $projectPath = Join-Path $solutionRoot $migration.Project
    $contextName = $migration.Context
    
    Write-Host "[$($migrations.IndexOf($migration) + 1)/$($migrations.Count)] Processing: $moduleName" -ForegroundColor Yellow
    Write-Host "  Project: $($migration.Project)" -ForegroundColor Gray
    Write-Host "  Context: $contextName" -ForegroundColor Gray
    
    # Check if project exists
    if (-not (Test-Path $projectPath)) {
        Write-Host "  Status: FAILED - Project not found" -ForegroundColor Red
        $failCount++
        $failedMigrations += $moduleName
        Write-Host ""
        continue
    }
    
    # Apply migration
    Write-Host "  Applying migration..." -ForegroundColor Cyan

    $previousErrorActionPreference = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    $output = & dotnet ef database update `
        --project $projectPath `
        --startup-project $webApiProject `
        --context $contextName `
        --connection $connectionStringToUse `
        --verbose 2>&1
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = $previousErrorActionPreference

    if ($exitCode -eq 0) {
        Write-Host "  Status: SUCCESS" -ForegroundColor Green
        $successCount++
    } else {
        Write-Host "  Status: FAILED (exit code $exitCode)" -ForegroundColor Red
        Write-Host "  Error Output:" -ForegroundColor Red
        Write-Host ($output | Out-String) -ForegroundColor Red
        $failCount++
        $failedMigrations += $moduleName
    }
    
    Write-Host ""
}

# Summary
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Migration Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Total Migrations: $($migrations.Count)" -ForegroundColor White
Write-Host "Successful: $successCount" -ForegroundColor Green
Write-Host "Failed: $failCount" -ForegroundColor $(if ($failCount -gt 0) { "Red" } else { "Green" })

if ($failedMigrations.Count -gt 0) {
    Write-Host ""
    Write-Host "Failed Migrations:" -ForegroundColor Red
    foreach ($failed in $failedMigrations) {
        Write-Host "  - $failed" -ForegroundColor Red
    }
}

Write-Host ""

if ($successCount -eq $migrations.Count) {
    Write-Host "All migrations applied successfully!" -ForegroundColor Green
    exit 0
} else {
    Write-Host "Some migrations failed. Please review the errors above." -ForegroundColor Red
    exit 1
}
