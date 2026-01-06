# ==========================================================================================
#  SETUP DEV ENVIRONMENT FOR CompanyManagement (Modular Monolith / Microservices-ready)
#  Author: ChatGPT
# ==========================================================================================

Write-Host "🔧 Setting up Development Environment..."

$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
Write-Host "📁 Working directory: $root"

# ==========================================================================================
# CONFIG
# ==========================================================================================

$ports = @{
    "WebApi" = @{ http = 5000; https = 7000 };
    "Users.API" = @{ http = 5101; https = 7101 };
    "Teams.API" = @{ http = 5102; https = 7102 };
    "Tasks.API" = @{ http = 5103; https = 7103 };
    "Calendar.API" = @{ http = 5104; https = 7104 };
    "Meetings.API" = @{ http = 5105; https = 7105 };
    "Notifications.API" = @{ http = 5106; https = 7106 };
    "FileStorage.API" = @{ http = 5107; https = 7107 };
    "Chat.API" = @{ http = 5108; https = 7108 };
    "AuditLog.API" = @{ http = 5109; https = 7109 };
}

$gatewayPortHttp = 5200
$gatewayPortHttps = 7200

$solution = "CompanyManagement.BE.sln"


# ==========================================================================================
# GENERATE launchSettings.json FOR ALL PROJECTS
# ==========================================================================================

function Generate-LaunchSettings {
    param(
        [string]$projectPath,
        [string]$projectName,
        [int]$httpPort,
        [int]$httpsPort
    )

    $launchFolder = "$projectPath\Properties"
    if (!(Test-Path $launchFolder)) { New-Item -ItemType Directory -Path $launchFolder | Out-Null }

    $json = @"
{
  "profiles": {
    "$projectName": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://localhost:$httpPort;https://localhost:$httpsPort",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
"@

    Set-Content -Path "$launchFolder\launchSettings.json" -Value $json -Encoding utf8
    Write-Host "✔ launchSettings.json generated for $projectName"
}

Write-Host ""
Write-Host "📌 Generating launchSettings.json for all projects..."

foreach ($proj in $ports.Keys) {
    $p = Join-Path $root "src\Modules\$($proj.Split('.')[0])\$proj"
    if ($proj -eq "WebApi") {
        $p = Join-Path $root "src\WebApi"
    }
    if (Test-Path $p) {
        Generate-LaunchSettings -projectPath $p -projectName $proj `
            -httpPort $ports[$proj].http -httpsPort $ports[$proj].https
    }
}

# ==========================================================================================
# GENERATE ApiGateway CONFIG
# ==========================================================================================

Write-Host ""
Write-Host "📁 Generating ApiGateway/appsettings.json ..."

$gatewayConfig = @"
{
  "ReverseProxy": {
    "Routes": {
      "users-route": { "ClusterId": "users", "Match": { "Path": "/users/{**catch-all}" } },
      "teams-route": { "ClusterId": "teams", "Match": { "Path": "/teams/{**catch-all}" } },
      "tasks-route": { "ClusterId": "tasks", "Match": { "Path": "/tasks/{**catch-all}" } },
      "calendar-route": { "ClusterId": "calendar", "Match": { "Path": "/calendar/{**catch-all}" } },
      "meetings-route": { "ClusterId": "meetings", "Match": { "Path": "/meetings/{**catch-all}" } },
      "notifications-route": { "ClusterId": "notifications", "Match": { "Path": "/notifications/{**catch-all}" } },
      "filestorage-route": { "ClusterId": "filestorage", "Match": { "Path": "/files/{**catch-all}" } },
      "chat-route": { "ClusterId": "chat", "Match": { "Path": "/chat/{**catch-all}" } },
      "auditlog-route": { "ClusterId": "auditlog", "Match": { "Path": "/auditlog/{**catch-all}" } }
    },
    "Clusters": {
      "users": { "Destinations": { "d1": { "Address": "http://localhost:5101" } } },
      "teams": { "Destinations": { "d1": { "Address": "http://localhost:5102" } } },
      "tasks": { "Destinations": { "d1": { "Address": "http://localhost:5103" } } },
      "calendar": { "Destinations": { "d1": { "Address": "http://localhost:5104" } } },
      "meetings": { "Destinations": { "d1": { "Address": "http://localhost:5105" } } },
      "notifications": { "Destinations": { "d1": { "Address": "http://localhost:5106" } } },
      "filestorage": { "Destinations": { "d1": { "Address": "http://localhost:5107" } } },
      "chat": { "Destinations": { "d1": { "Address": "http://localhost:5108" } } },
      "auditlog": { "Destinations": { "d1": { "Address": "http://localhost:5109" } } }
    }
  }
}
"@

$gatewayPath = Join-Path $root "src\ApiGateway"
Set-Content -Path "$gatewayPath\appsettings.json" -Value $gatewayConfig -Encoding utf8

Write-Host "✔ ApiGateway routing generated."

# ==========================================================================================
# MULTIPLE STARTUP PROJECTS INFO
# ==========================================================================================

Write-Host ""
Write-Host "📌 Final Step: Open Visual Studio → Solution Properties → Startup Project"
Write-Host "   → Select: Multiple Startup Projects"
Write-Host ""
Write-Host "   ✔ Start: ApiGateway"
Write-Host "   ✔ Start: WebApi"
Write-Host "   ✔ Start: (Any module you're developing)"
Write-Host ""
Write-Host "🔥 Setup completed!"
Write-Host ""
Write-Host "👉 You can now run the system with F5 (without Docker)."
