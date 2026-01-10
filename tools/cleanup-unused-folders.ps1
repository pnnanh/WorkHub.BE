# WorkHub Project Cleanup Script
# Removes unused folders created during initial scaffolding

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  WorkHub - Project Cleanup Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "??  WARNING: This will permanently delete empty/unused folders!" -ForegroundColor Yellow
Write-Host ""

$confirmation = Read-Host "Do you want to proceed? (yes/no)"
if ($confirmation -ne "yes") {
    Write-Host "Cleanup cancelled." -ForegroundColor Yellow
    exit 0
}

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionRoot = Split-Path -Parent $scriptPath

Write-Host ""
Write-Host "Solution Root: $solutionRoot" -ForegroundColor Green
Write-Host ""

$removedCount = 0
$failedCount = 0

# Function to safely remove folder
function Remove-FolderSafely {
    param([string]$path, [string]$description)
    
    if (Test-Path $path) {
        try {
            Remove-Item -Recurse -Force $path -ErrorAction Stop
            Write-Host "? Removed: $description" -ForegroundColor Green
            return $true
        }
        catch {
            Write-Host "? Failed: $description - $($_.Exception.Message)" -ForegroundColor Red
            return $false
        }
    }
    else {
        Write-Host "- Skipped: $description (not found)" -ForegroundColor Gray
        return $null
    }
}

Write-Host "Cleaning up WebApi..." -ForegroundColor Cyan

$result = Remove-FolderSafely "$solutionRoot\src\WebApi\Controllers" "WebApi/Controllers"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

$result = Remove-FolderSafely "$solutionRoot\src\WebApi\Filters" "WebApi/Filters"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

Write-Host ""
Write-Host "Cleaning up Infrastructure..." -ForegroundColor Cyan

$result = Remove-FolderSafely "$solutionRoot\src\Infrastructure\Database" "Infrastructure/Database"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

$result = Remove-FolderSafely "$solutionRoot\src\Infrastructure\BackgroundJobs" "Infrastructure/BackgroundJobs"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

$result = Remove-FolderSafely "$solutionRoot\src\Infrastructure\FileStorage" "Infrastructure/FileStorage"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

$result = Remove-FolderSafely "$solutionRoot\src\Infrastructure\Messaging" "Infrastructure/Messaging"
if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }

Write-Host ""
Write-Host "Cleaning up Module folders..." -ForegroundColor Cyan

$modules = @("Auth", "Users", "Organization", "Teams", "Tasks", "Calendar", "Meetings", "Chat", "Notifications", "FileStorage", "AuditLog")

foreach ($module in $modules) {
    Write-Host "  Processing $module..." -ForegroundColor Yellow
    
    # API folders
    $result = Remove-FolderSafely "$solutionRoot\src\Modules\$module\$module.API\Requests" "$module.API/Requests"
    if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }
    
    $result = Remove-FolderSafely "$solutionRoot\src\Modules\$module\$module.API\Responses" "$module.API/Responses"
    if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }
    
    # Application folders
    $result = Remove-FolderSafely "$solutionRoot\src\Modules\$module\$module.Application\DTOs" "$module.Application/DTOs"
    if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }
    
    $result = Remove-FolderSafely "$solutionRoot\src\Modules\$module\$module.Application\Handlers" "$module.Application/Handlers"
    if ($result -eq $true) { $removedCount++ } elseif ($result -eq $false) { $failedCount++ }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Cleanup Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Folders removed: $removedCount" -ForegroundColor Green
Write-Host "Failed: $failedCount" -ForegroundColor $(if ($failedCount -gt 0) { "Red" } else { "Green" })

Write-Host ""

if ($removedCount -gt 0) {
    Write-Host "? Cleanup completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Recommended next steps:" -ForegroundColor Cyan
    Write-Host "1. Review the changes in Git" -ForegroundColor White
    Write-Host "2. Ensure solution still builds (dotnet build)" -ForegroundColor White
    Write-Host "3. Commit changes if satisfied" -ForegroundColor White
}
else {
    Write-Host "No folders were removed (already clean or all failed)." -ForegroundColor Yellow
}

Write-Host ""
