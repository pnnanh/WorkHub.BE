# WorkHub Backend - Check Migration Status
# PowerShell script to check which migrations have been applied

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  WorkHub - Migration Status Checker" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Get the script directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionRoot = Split-Path -Parent $scriptPath

# Set paths
$webApiProject = Join-Path $solutionRoot "src\WebApi\WebApi.csproj"

# Define all migrations
$migrations = @(
    @{
        Name = "Auth"
        Project = "src\Modules\Auth\Auth.Infrastructure\Auth.Infrastructure.csproj"
        Context = "AuthDbContext"
        Schema = "auth"
    },
    @{
        Name = "Users"
        Project = "src\Modules\Users\Users.Infrastructure\Users.Infrastructure.csproj"
        Context = "UsersDbContext"
        Schema = "users"
    },
    @{
        Name = "Organization"
        Project = "src\Modules\Organization\Organization.Infrastructure\Organization.Infrastructure.csproj"
        Context = "OrganizationDbContext"
        Schema = "organization"
    },
    @{
        Name = "Teams"
        Project = "src\Modules\Teams\Teams.Infrastructure\Teams.Infrastructure.csproj"
        Context = "TeamsDbContext"
        Schema = "teams"
    },
    @{
        Name = "Tasks"
        Project = "src\Modules\Tasks\Tasks.Infrastructure\Tasks.Infrastructure.csproj"
        Context = "TasksDbContext"
        Schema = "tasks"
    },
    @{
        Name = "Calendar"
        Project = "src\Modules\Calendar\Calendar.Infrastructure\Calendar.Infrastructure.csproj"
        Context = "CalendarDbContext"
        Schema = "calendar"
    },
    @{
        Name = "Meetings"
        Project = "src\Modules\Meetings\Meetings.Infrastructure\Meetings.Infrastructure.csproj"
        Context = "MeetingsDbContext"
        Schema = "meetings"
    },
    @{
        Name = "Chat"
        Project = "src\Modules\Chat\Chat.Infrastructure\Chat.Infrastructure.csproj"
        Context = "ChatDbContext"
        Schema = "chat"
    },
    @{
        Name = "Notifications"
        Project = "src\Modules\Notifications\Notifications.Infrastructure\Notifications.Infrastructure.csproj"
        Context = "NotificationsDbContext"
        Schema = "notifications"
    },
    @{
        Name = "FileStorage"
        Project = "src\Modules\FileStorage\FileStorage.Infrastructure\FileStorage.Infrastructure.csproj"
        Context = "FileStorageDbContext"
        Schema = "filestorage"
    },
    @{
        Name = "AuditLog"
        Project = "src\Modules\AuditLog\AuditLog.Infrastructure\AuditLog.Infrastructure.csproj"
        Context = "AuditLogDbContext"
        Schema = "auditlog"
    }
)

Write-Host "Checking migration status for all modules..." -ForegroundColor Cyan
Write-Host ""

$appliedCount = 0
$pendingCount = 0
$results = @()

foreach ($migration in $migrations) {
    $moduleName = $migration.Name
    $projectPath = Join-Path $solutionRoot $migration.Project
    $contextName = $migration.Context
    $schema = $migration.Schema
    
    Write-Host "Checking: $moduleName ($schema)" -ForegroundColor Yellow
    
    try {
        # Get migration list
        $output = dotnet ef migrations list `
            --project $projectPath `
            --startup-project $webApiProject `
            --context $contextName `
            --no-build 2>&1
        
        # Parse output to determine status
        $applied = $false
        $pending = $false
        
        if ($output -match "Applied") {
            $applied = $true
            $appliedCount++
            $status = "APPLIED"
            $statusColor = "Green"
        } elseif ($output -match "Pending") {
            $pending = $true
            $pendingCount++
            $status = "PENDING"
            $statusColor = "Yellow"
        } else {
            $status = "NO MIGRATIONS"
            $statusColor = "Gray"
        }
        
        Write-Host "  Status: $status" -ForegroundColor $statusColor
        
        $results += [PSCustomObject]@{
            Module = $moduleName
            Schema = $schema
            Context = $contextName
            Status = $status
        }
    }
    catch {
        Write-Host "  Status: ERROR" -ForegroundColor Red
        $results += [PSCustomObject]@{
            Module = $moduleName
            Schema = $schema
            Context = $contextName
            Status = "ERROR"
        }
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Display results in table format
$results | Format-Table -AutoSize

Write-Host ""
Write-Host "Total Modules: $($migrations.Count)" -ForegroundColor White
Write-Host "Applied: $appliedCount" -ForegroundColor Green
Write-Host "Pending: $pendingCount" -ForegroundColor Yellow

if ($appliedCount -eq $migrations.Count) {
    Write-Host ""
    Write-Host "All migrations are applied!" -ForegroundColor Green
} elseif ($pendingCount -gt 0) {
    Write-Host ""
    Write-Host "Some migrations are pending. Run apply-all-migrations.ps1 to apply them." -ForegroundColor Yellow
}

Write-Host ""
