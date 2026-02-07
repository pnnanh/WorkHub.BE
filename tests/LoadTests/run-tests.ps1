# ============================================
# WorkHub Load Testing Runner (PowerShell)
# ============================================

param(
    [string]$BaseUrl = "https://localhost:7117",
    [ValidateSet("load", "stress", "soak", "smoke", "all")]
    [string]$TestType = "smoke"
)

$ErrorActionPreference = "Stop"

# Configuration
$ResultsDir = ".\test-results\$(Get-Date -Format 'yyyyMMdd_HHmmss')"

Write-Host "============================================" -ForegroundColor Green
Write-Host "WorkHub Load Testing Suite" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Green
Write-Host ""
Write-Host "Base URL: " -NoNewline -ForegroundColor Yellow
Write-Host $BaseUrl
Write-Host "Results Directory: " -NoNewline -ForegroundColor Yellow
Write-Host $ResultsDir
Write-Host ""

# Create results directory
New-Item -ItemType Directory -Force -Path $ResultsDir | Out-Null

# Check if K6 is installed
try {
    $k6Version = & k6 version 2>&1
    Write-Host "K6 Version: $k6Version" -ForegroundColor Green
} catch {
    Write-Host "Error: K6 is not installed" -ForegroundColor Red
    Write-Host "Install K6: https://k6.io/docs/getting-started/installation/" -ForegroundColor Yellow
    exit 1
}

# Check API health
Write-Host "Checking API health..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$BaseUrl/health" -Method Get -UseBasicParsing
    if ($response.StatusCode -eq 200) {
        Write-Host "? API is healthy" -ForegroundColor Green
    }
} catch {
    Write-Host "Error: API is not accessible" -ForegroundColor Red
    Write-Host "Make sure the API is running at $BaseUrl" -ForegroundColor Yellow
    exit 1
}

Write-Host ""

# Function to run test
function Run-Test {
    param(
        [string]$TestName,
        [string]$TestFile,
        [string]$Duration
    )
    
    Write-Host "Running $TestName..." -ForegroundColor Yellow
    Write-Host "Estimated duration: $Duration"
    Write-Host ""
    
    $outputFile = Join-Path $ResultsDir "$TestName-results.json"
    $summaryFile = Join-Path $ResultsDir "$TestName-summary.json"
    
    try {
        & k6 run `
            --out "json=$outputFile" `
            --summary-export="$summaryFile" `
            -e BASE_URL="$BaseUrl" `
            $TestFile
        
        Write-Host "? $TestName completed successfully" -ForegroundColor Green
        return $true
    } catch {
        Write-Host "? $TestName failed" -ForegroundColor Red
        Write-Host $_.Exception.Message -ForegroundColor Red
        return $false
    }
    
    Write-Host ""
}

# Run tests based on type
switch ($TestType) {
    "smoke" {
        Write-Host "Running smoke test..." -ForegroundColor Yellow
        & k6 run --vus 10 --duration 30s -e BASE_URL="$BaseUrl" "scenarios\workhub-load-test.js"
    }
    "load" {
        Run-Test "load-test" "scenarios\workhub-load-test.js" "25 minutes"
    }
    "stress" {
        Run-Test "stress-test" "scenarios\stress-test.js" "29 minutes"
    }
    "soak" {
        $confirm = Read-Host "Warning: Soak test will run for 3+ hours. Continue? (y/N)"
        if ($confirm -eq "y" -or $confirm -eq "Y") {
            Run-Test "soak-test" "scenarios\soak-test.js" "3+ hours"
        }
    }
    "all" {
        Write-Host "Running all tests sequentially..." -ForegroundColor Yellow
        Write-Host ""
        
        Run-Test "smoke-test" "scenarios\workhub-load-test.js" "30 seconds"
        Start-Sleep -Seconds 5
        
        Run-Test "load-test" "scenarios\workhub-load-test.js" "25 minutes"
        Start-Sleep -Seconds 10
        
        Run-Test "stress-test" "scenarios\stress-test.js" "29 minutes"
        
        Write-Host ""
        Write-Host "All tests completed!" -ForegroundColor Green
    }
}

# Generate HTML report
Write-Host ""
Write-Host "Generating test report..." -ForegroundColor Yellow

$reportHtml = @"
<!DOCTYPE html>
<html>
<head>
    <title>WorkHub Load Test Results</title>
    <style>
        body {
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            max-width: 1200px;
            margin: 0 auto;
            padding: 20px;
            background: #f5f5f5;
        }
        .header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 40px;
            border-radius: 10px;
            margin-bottom: 30px;
        }
        h1 { margin: 0; font-size: 32px; }
        .meta { opacity: 0.9; margin-top: 10px; }
        .card {
            background: white;
            padding: 30px;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
            margin-bottom: 20px;
        }
    </style>
</head>
<body>
    <div class="header">
        <h1>?? WorkHub Load Test Results</h1>
        <div class="meta">
            <p>Test Date: $(Get-Date)</p>
            <p>Base URL: $BaseUrl</p>
        </div>
    </div>
    
    <div class="card">
        <h2>Test Results</h2>
        <p>Check the JSON files in this directory for detailed results.</p>
    </div>
</body>
</html>
"@

$reportHtml | Out-File -FilePath (Join-Path $ResultsDir "index.html") -Encoding UTF8

Write-Host "? Test report generated: $ResultsDir\index.html" -ForegroundColor Green
Write-Host ""
Write-Host "============================================" -ForegroundColor Green
Write-Host "Load Testing Complete!" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Green
Write-Host ""
Write-Host "Results saved to: $ResultsDir"
Write-Host ""
Write-Host "Next steps:"
Write-Host "1. Review test results and identify bottlenecks"
Write-Host "2. Run database profiling: tests\DatabaseProfiling\query-profiling.sql"
Write-Host "3. Optimize slow queries and add missing indexes"
Write-Host "4. Re-run tests to verify improvements"
