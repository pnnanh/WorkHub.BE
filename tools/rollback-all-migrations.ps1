# WorkHub Backend - Rollback All Migrations Script
# PowerShell script to remove all migrations (revert database to initial state)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  WorkHub - Rollback All Migrations" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "WARNING: This will remove ALL data from the database!" -ForegroundColor Red
Write-Host ""

# Prompt for confirmation
$confirmation = Read-Host "Are you sure you want to rollback all migrations? (yes/no)"
if ($confirmation -ne "yes") {
    Write-Host "Operation cancelled." -ForegroundColor Yellow
    exit 0
}

# Set error action preference
$ErrorActionPreference = "Stop"

# Get the script directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionRoot = Split-Path -Parent $scriptPath

# Set paths
$webApiProject = Join-Path $solutionRoot "src\WebApi\WebApi.csproj"

Write-Host "Rolling back migrations in reverse order..." -ForegroundColor Cyan
Write-Host ""

# Define all migrations in REVERSE order
$migrations = @(
    @{
        Name = "AuditLog"
        Project = "src\Modules\AuditLog\AuditLog.Infrastructure\AuditLog.Infrastructure.csproj"
        Context = "AuditLogDbContext"
    },
    @{
        Name = "FileStorage"
        Project = "src\Modules\FileStorage\FileStorage.Infrastructure\FileStorage.Infrastructure.csproj"
        Context = "FileStorageDbContext"
    },
    @{
        Name = "Notifications"
        Project = "src\Modules\Notifications\Notifications.Infrastructure\Notifications.Infrastructure.csproj"
        Context = "NotificationsDbContext"
    },
    @{
        Name = "Chat"
        Project = "src\Modules\Chat\Chat.Infrastructure\Chat.Infrastructure.csproj"
        Context = "ChatDbContext"
    },
    @{
        Name = "Meetings"
        Project = "src\Modules\Meetings\Meetings.Infrastructure\Meetings.Infrastructure.csproj"
        Context = "MeetingsDbContext"
    },
    @{
        Name = "Calendar"
        Project = "src\Modules\Calendar\Calendar.Infrastructure\Calendar.Infrastructure.csproj"
        Context = "CalendarDbContext"
    },
    @{
        Name = "Tasks"
        Project = "src\Modules\Tasks\Tasks.Infrastructure\Tasks.Infrastructure.csproj"
        Context = "TasksDbContext"
    },
    @{
        Name = "Teams"
        Project = "src\Modules\Teams\Teams.Infrastructure\Teams.Infrastructure.csproj"
        Context = "TeamsDbContext"
    },
    @{
        Name = "Organization"
        Project = "src\Modules\Organization\Organization.Infrastructure\Organization.Infrastructure.csproj"
        Context = "OrganizationDbContext"
    },
    @{
        Name = "Users"
        Project = "src\Modules\Users\Users.Infrastructure\Users.Infrastructure.csproj"
        Context = "UsersDbContext"
    },
    @{
        Name = "Auth"
        Project = "src\Modules\Auth\Auth.Infrastructure\Auth.Infrastructure.csproj"
        Context = "AuthDbContext"
    }
)

$successCount = 0
$failCount = 0

foreach ($migration in $migrations) {
    $moduleName = $migration.Name
    $projectPath = Join-Path $solutionRoot $migration.Project
    $contextName = $migration.Context
    
    Write-Host "Rolling back: $moduleName" -ForegroundColor Yellow
    
    try {
        dotnet ef database update 0 `
            --project $projectPath `
            --startup-project $webApiProject `
            --context $contextName `
            --force 2>&1 | Out-Null
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "  Status: SUCCESS" -ForegroundColor Green
            $successCount++
        } else {
            Write-Host "  Status: FAILED" -ForegroundColor Red
            $failCount++
        }
    }
    catch {
        Write-Host "  Status: EXCEPTION - $($_.Exception.Message)" -ForegroundColor Red
        $failCount++
    }
}

Write-Host ""
Write-Host "Rollback Summary:" -ForegroundColor Cyan
Write-Host "Successful: $successCount" -ForegroundColor Green
Write-Host "Failed: $failCount" -ForegroundColor $(if ($failCount -gt 0) { "Red" } else { "Green" })
Write-Host ""

if ($successCount -eq $migrations.Count) {
    Write-Host "All migrations rolled back successfully!" -ForegroundColor Green
} else {
    Write-Host "Some rollbacks failed." -ForegroundColor Red
}
