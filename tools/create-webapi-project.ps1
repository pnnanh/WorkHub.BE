<#
=========================================================
 Script:   create-company-management-structure.ps1
 Author:   ChatGPT
 Purpose:  Generate .NET Modular Monolith Solution Structure
=========================================================
#>

param(
    [string]$SolutionName = "WorkHub.BE",
    [string]$BasePath = ".\"
)

# -----------------------------------------------------
# Helper Functions
# -----------------------------------------------------

function Write-Info($msg) { Write-Host "[INFO] $msg" -ForegroundColor Cyan }
function Write-Success($msg) { Write-Host "[SUCCESS] $msg" -ForegroundColor Green }
function Write-Step($msg) { Write-Host "`n==== $msg ====" -ForegroundColor Yellow }

function Create-Folder($path) {
    if (-Not (Test-Path $path)) {
        New-Item -ItemType Directory -Force -Path $path | Out-Null
        Write-Info "Created folder: $path"
    }
}

function Create-Project($folder, $name, $type = "classlib") {
    $full = "$folder/$name"
    dotnet new $type -n $name -o $full | Out-Null
    Write-Info "Created project: $name ($type)"
}

function Add-Ref($from, $to) {
    dotnet add "$from" reference "$to" | Out-Null
    Write-Info "Added reference: $from → $to"
}

# -----------------------------------------------------
# Create Solution
# -----------------------------------------------------

Write-Step "Creating solution"

$SolutionPath = Join-Path $BasePath $SolutionName
Create-Folder $SolutionPath
Set-Location $SolutionPath

dotnet new sln -n $SolutionName | Out-Null
Write-Success "Solution created."

# -----------------------------------------------------
# Create root folders
# -----------------------------------------------------

Write-Step "Creating root folders"

$rootFolders = @("src", "tests", "docs", "tools")

foreach ($f in $rootFolders) { Create-Folder $f }

# -----------------------------------------------------
# Create SharedKernel
# -----------------------------------------------------

Write-Step "Creating SharedKernel"

$sharedKernelPath = "src/SharedKernel"
Create-Project "src" "SharedKernel"

# subfolders
$sharedFolders = @(
    "Domain/Base",
    "Domain/Events",
    "Domain/Exceptions",
    "Domain/Interfaces",
    "Application/Behaviors",
    "Application/Interfaces",
    "Application/DTO",
    "Infrastructure/Messaging",
    "Infrastructure/Time",
    "Infrastructure/Logging"
)

foreach ($sf in $sharedFolders) { Create-Folder "$sharedKernelPath/$sf" }

dotnet sln add "$sharedKernelPath/SharedKernel.csproj" | Out-Null

# -----------------------------------------------------
# Create BuildingBlocks
# -----------------------------------------------------

Write-Step "Creating BuildingBlocks"

$bbPath = "src/BuildingBlocks"
Create-Project "src" "BuildingBlocks"

$bbFolders = @("Cqrs", "Domain", "Pagination", "Result", "Validation")
foreach ($folder in $bbFolders) { Create-Folder "$bbPath/$folder" }

dotnet sln add "$bbPath/BuildingBlocks.csproj" | Out-Null

# -----------------------------------------------------
# Create Infrastructure Root
# -----------------------------------------------------

Write-Step "Creating Infrastructure root"

$infraPath = "src/Infrastructure"
Create-Project "src" "Infrastructure"

$infraFolders = @("Database", "Caching", "Messaging", "FileStorage", "Email", "BackgroundJobs")
foreach ($f in $infraFolders) { Create-Folder "$infraPath/$f" }

dotnet sln add "$infraPath/Infrastructure.csproj" | Out-Null

# -----------------------------------------------------
# Create WebApi
# -----------------------------------------------------

Write-Step "Creating WebApi (entrypoint)"

Create-Project "src" "WebApi" "webapi"

$webApiPath = "src/WebApi"
$webFolders = @("Controllers", "Middlewares", "Extensions", "Filters", "Configurations")

foreach ($w in $webFolders) { Create-Folder "$webApiPath/$w" }

dotnet sln add "$webApiPath/WebApi.csproj" | Out-Null


# -----------------------------------------------------
# Create Modules
# -----------------------------------------------------

Write-Step "Creating Modules"

$modules = @(
    "Users",
    "Organization",
    "Teams",
    "Tasks",
    "Calendar",
    "Meetings",
    "Notifications",
    "FileStorage",
    "Chat",
    "AuditLog",
    "Auth"
)

foreach ($m in $modules) {

    Write-Step "Module: $m"
    $moduleBase = "src/Modules/$m"

    Create-Folder "src/Modules"
    Create-Folder $moduleBase

    # Domain
    Create-Project $moduleBase "$($m).Domain"
    $domainPath = "$moduleBase/$($m).Domain"
    $domainFolders = @("Entities", "ValueObjects", "Aggregates", "Events", "Repositories")
    foreach ($d in $domainFolders) { Create-Folder "$domainPath/$d" }

    # Application
    Create-Project $moduleBase "$($m).Application"
    $appPath = "$moduleBase/$($m).Application"
    $appFolders = @("Commands", "Queries", "DTOs", "Handlers")
    foreach ($a in $appFolders) { Create-Folder "$appPath/$a" }

    # Infrastructure
    Create-Project $moduleBase "$($m).Infrastructure"
    $infraModulePath = "$moduleBase/$($m).Infrastructure"
    $infraModuleFolders = @("EF", "Configurations", "Repositories", "Migrations")
    foreach ($i in $infraModuleFolders) { Create-Folder "$infraModulePath/$i" }

    # API
    Create-Project $moduleBase "$($m).API" "webapi"
    $apiPath = "$moduleBase/$($m).API"
    $apiFolders = @("Controllers", "Requests", "Responses")
    foreach ($api in $apiFolders) { Create-Folder "$apiPath/$api" }

    # Add projects to solution
    dotnet sln add "$domainPath/$($m).Domain.csproj" | Out-Null
    dotnet sln add "$appPath/$($m).Application.csproj" | Out-Null
    dotnet sln add "$infraModulePath/$($m).Infrastructure.csproj" | Out-Null
    dotnet sln add "$apiPath/$($m).API.csproj" | Out-Null

    # Add references
    Add-Ref "$appPath/$($m).Application.csproj" "$domainPath/$($m).Domain.csproj"
    Add-Ref "$appPath/$($m).Application.csproj" "src/SharedKernel/SharedKernel.csproj"
    Add-Ref "$appPath/$($m).Application.csproj" "src/BuildingBlocks/BuildingBlocks.csproj"

    Add-Ref "$infraModulePath/$($m).Infrastructure.csproj" "$domainPath/$($m).Domain.csproj"
    Add-Ref "$infraModulePath/$($m).Infrastructure.csproj" "src/SharedKernel/SharedKernel.csproj"

    Add-Ref "$apiPath/$($m).API.csproj" "$appPath/$($m).Application.csproj"
}

# -----------------------------------------------------
# Create Test Projects
# -----------------------------------------------------

Write-Step "Creating test projects"

$testProjects = @("UnitTests", "IntegrationTests", "EndToEndTests")

foreach ($tp in $testProjects) {
    Create-Project "tests" $tp "xunit"
    dotnet sln add "tests/$tp/$tp.csproj" | Out-Null
}

# -----------------------------------------------------
# Finish
# -----------------------------------------------------

Write-Success "`n====================================================="
Write-Success "Solution structure created successfully!"
Write-Success "Path: $SolutionPath"
Write-Success "=====================================================`n"
