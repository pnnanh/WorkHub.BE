#!/bin/bash

# ============================================
# WorkHub Load Testing Runner
# ============================================

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Configuration
BASE_URL="${BASE_URL:-https://localhost:7117}"
RESULTS_DIR="./test-results/$(date +%Y%m%d_%H%M%S)"

echo -e "${GREEN}============================================${NC}"
echo -e "${GREEN}WorkHub Load Testing Suite${NC}"
echo -e "${GREEN}============================================${NC}"
echo ""
echo -e "${YELLOW}Base URL:${NC} $BASE_URL"
echo -e "${YELLOW}Results Directory:${NC} $RESULTS_DIR"
echo ""

# Create results directory
mkdir -p "$RESULTS_DIR"

# Check if K6 is installed
if ! command -v k6 &> /dev/null; then
    echo -e "${RED}Error: K6 is not installed${NC}"
    echo "Install K6: https://k6.io/docs/getting-started/installation/"
    exit 1
fi

# Check if API is accessible
echo -e "${YELLOW}Checking API health...${NC}"
HTTP_CODE=$(curl -s -o /dev/null -w "%{http_code}" "$BASE_URL/health" || echo "000")

if [ "$HTTP_CODE" != "200" ]; then
    echo -e "${RED}Error: API is not accessible (HTTP $HTTP_CODE)${NC}"
    echo "Make sure the API is running at $BASE_URL"
    exit 1
fi

echo -e "${GREEN}? API is healthy${NC}"
echo ""

# Function to run test
run_test() {
    local test_name=$1
    local test_file=$2
    local duration=$3
    
    echo -e "${YELLOW}Running $test_name...${NC}"
    echo "Estimated duration: $duration"
    echo ""
    
    k6 run \
        --out json="$RESULTS_DIR/${test_name}-results.json" \
        --summary-export="$RESULTS_DIR/${test_name}-summary.json" \
        -e BASE_URL="$BASE_URL" \
        "$test_file"
    
    local exit_code=$?
    
    if [ $exit_code -eq 0 ]; then
        echo -e "${GREEN}? $test_name completed successfully${NC}"
    else
        echo -e "${RED}? $test_name failed${NC}"
    fi
    
    echo ""
    return $exit_code
}

# Menu
echo "Select test scenario:"
echo "1. Full Load Test (25 minutes)"
echo "2. Stress Test (29 minutes)"
echo "3. Soak Test (3+ hours)"
echo "4. Smoke Test (Quick validation)"
echo "5. Run All Tests (Sequential)"
echo ""
read -p "Enter choice [1-5]: " choice

case $choice in
    1)
        run_test "load-test" "scenarios/workhub-load-test.js" "25 minutes"
        ;;
    2)
        run_test "stress-test" "scenarios/stress-test.js" "29 minutes"
        ;;
    3)
        echo -e "${YELLOW}Warning: Soak test will run for 3+ hours${NC}"
        read -p "Continue? (y/N): " confirm
        if [[ $confirm == [yY] ]]; then
            run_test "soak-test" "scenarios/soak-test.js" "3+ hours"
        fi
        ;;
    4)
        echo -e "${YELLOW}Running smoke test...${NC}"
        k6 run --vus 10 --duration 30s -e BASE_URL="$BASE_URL" scenarios/workhub-load-test.js
        ;;
    5)
        echo -e "${YELLOW}Running all tests sequentially...${NC}"
        echo ""
        
        run_test "smoke-test" "scenarios/workhub-load-test.js" "30 seconds" || true
        sleep 5
        
        run_test "load-test" "scenarios/workhub-load-test.js" "25 minutes" || true
        sleep 10
        
        run_test "stress-test" "scenarios/stress-test.js" "29 minutes" || true
        
        echo ""
        echo -e "${GREEN}All tests completed!${NC}"
        ;;
    *)
        echo -e "${RED}Invalid choice${NC}"
        exit 1
        ;;
esac

# Generate HTML report
echo ""
echo -e "${YELLOW}Generating test report...${NC}"

cat > "$RESULTS_DIR/index.html" << EOF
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
        .metric {
            display: inline-block;
            margin: 10px 20px 10px 0;
        }
        .metric-label {
            color: #666;
            font-size: 12px;
            text-transform: uppercase;
            letter-spacing: 1px;
        }
        .metric-value {
            font-size: 28px;
            font-weight: bold;
            color: #333;
        }
        .success { color: #10b981; }
        .warning { color: #f59e0b; }
        .danger { color: #ef4444; }
    </style>
</head>
<body>
    <div class="header">
        <h1>?? WorkHub Load Test Results</h1>
        <div class="meta">
            <p>Test Date: $(date)</p>
            <p>Base URL: $BASE_URL</p>
        </div>
    </div>
    
    <div class="card">
        <h2>Test Results</h2>
        <p>Check the JSON files in this directory for detailed results:</p>
        <ul>
            <li><a href="load-test-summary.json">Load Test Summary</a></li>
            <li><a href="stress-test-summary.json">Stress Test Summary</a></li>
            <li><a href="soak-test-summary.json">Soak Test Summary</a></li>
        </ul>
    </div>
    
    <div class="card">
        <h2>Recommendations</h2>
        <ul>
            <li>Review P95 and P99 response times</li>
            <li>Check error rate (should be < 1%)</li>
            <li>Monitor database query performance</li>
            <li>Verify cache hit rates</li>
            <li>Check resource utilization (CPU, Memory, Network)</li>
        </ul>
    </div>
</body>
</html>
EOF

echo -e "${GREEN}? Test report generated: $RESULTS_DIR/index.html${NC}"
echo ""
echo -e "${GREEN}============================================${NC}"
echo -e "${GREEN}Load Testing Complete!${NC}"
echo -e "${GREEN}============================================${NC}"
echo ""
echo "Results saved to: $RESULTS_DIR"
echo ""
echo "Next steps:"
echo "1. Review test results and identify bottlenecks"
echo "2. Run database profiling: tests/DatabaseProfiling/query-profiling.sql"
echo "3. Optimize slow queries and add missing indexes"
echo "4. Re-run tests to verify improvements"
