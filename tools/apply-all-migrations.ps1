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
$dockerConnectionString = if ($env:ConnectionStrings__DefaultConnection) {
    $env:ConnectionStrings__DefaultConnection
} else {
    "Server=localhost,1433;Database=WorkHub;User Id=sa;Password=WorkHub@2025!;TrustServerCertificate=True;MultipleActiveResultSets=true"
}

# Check if WebApi project exists
if (-not (Test-Path $webApiProject)) {
    Write-Host "Error: WebApi project not found at: $webApiProject" -ForegroundColor Red
    exit 1
}

Write-Host "Solution Root: $solutionRoot" -ForegroundColor Green
Write-Host "Startup Project: $webApiProject" -ForegroundColor Green
Write-Host "Target Database: $dockerConnectionString" -ForegroundColor Green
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
    
    try {
        # Apply migration
        Write-Host "  Applying migration..." -ForegroundColor Cyan
        
        $output = dotnet ef database update `
            --project $projectPath `
            --startup-project $webApiProject `
            --context $contextName `
            --connection $dockerConnectionString `
            --verbose 2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "  Status: SUCCESS" -ForegroundColor Green
            $successCount++
        } else {
            Write-Host "  Status: FAILED" -ForegroundColor Red
            Write-Host "  Error Output:" -ForegroundColor Red
            Write-Host $output -ForegroundColor Red
            $failCount++
            $failedMigrations += $moduleName
        }
    }
    catch {
        Write-Host "  Status: EXCEPTION - $($_.Exception.Message)" -ForegroundColor Red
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
