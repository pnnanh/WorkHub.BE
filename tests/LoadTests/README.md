# Load Testing Guide

**Last Updated:** 26/01/2025  
**Version:** 1.0

---

## Overview

This guide explains how to run load tests against the WorkHub API to identify performance bottlenecks and ensure the system can handle expected traffic.

---

## Prerequisites

### Install K6

**Windows (Chocolatey):**
```powershell
choco install k6
```

**Windows (Winget):**
```powershell
winget install k6 --source winget
```

**macOS:**
```bash
brew install k6
```

**Linux:**
```bash
sudo apt-key adv --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys C5AD17C747E3415A3642D57D77C6C491D6AC1D69
echo "deb https://dl.k6.io/deb stable main" | sudo tee /etc/apt/sources.list.d/k6.list
sudo apt-get update
sudo apt-get install k6
```

**Verify Installation:**
```bash
k6 version
```

---

## Test Scenarios

### 1. Smoke Test (Quick Validation)

**Purpose:** Quick sanity check before longer tests  
**Duration:** 30 seconds  
**VUs:** 10  
**When to use:** After deployments, quick validation

**Run:**
```powershell
# PowerShell
.\run-tests.ps1 -TestType smoke

# Bash
./run-tests.sh
# Select option 4
```

---

### 2. Load Test (Standard)

**Purpose:** Simulate normal production load  
**Duration:** 25 minutes  
**Peak VUs:** 1000  
**When to use:** Performance baseline, before releases

**Stages:**
1. Ramp up to 100 users (2 min)
2. Stay at 100 users (5 min)
3. Ramp up to 500 users (2 min)
4. Stay at 500 users (5 min)
5. Spike to 1000 users (2 min)
6. Stay at 1000 users (3 min)
7. Ramp down (2 min)

**Run:**
```powershell
# PowerShell
.\run-tests.ps1 -TestType load

# Bash
./run-tests.sh
# Select option 1
```

**Thresholds:**
- P95 response time < 500ms
- P99 response time < 1000ms
- Error rate < 1%

---

### 3. Stress Test (Breaking Point)

**Purpose:** Find system limits  
**Duration:** 29 minutes  
**Peak VUs:** 3000  
**When to use:** Capacity planning, finding breaking point

**Stages:**
1. Warm up to 500 (2 min)
2. Normal load 1000 (5 min)
3. Approaching limit 2000 (2 min)
4. Maintain stress 2000 (5 min)
5. Beyond capacity 3000 (2 min)
6. Peak stress 3000 (5 min)
7. Recovery (5 min)

**Run:**
```powershell
# PowerShell
.\run-tests.ps1 -TestType stress

# Bash
./run-tests.sh
# Select option 2
```

**Expected:** System may degrade but shouldn't crash

---

### 4. Soak Test (Endurance)

**Purpose:** Find memory leaks, resource exhaustion  
**Duration:** 3+ hours  
**VUs:** 200 (sustained)  
**When to use:** Before major releases, quarterly

**Stages:**
1. Ramp up to 200 (5 min)
2. Sustained load at 200 (3 hours)
3. Ramp down (5 min)

**Run:**
```powershell
# PowerShell
.\run-tests.ps1 -TestType soak

# Bash
./run-tests.sh
# Select option 3
```

**Monitor:** Memory usage, connection pools, cache growth

---

## Test Data Setup

### Create Test Users

Before running load tests, create test users:

```sql
-- Create 5 test users for load testing
INSERT INTO Users (Id, Email, PasswordHash, EmailConfirmed, CreatedAt)
VALUES 
    (NEWID(), 'loadtest1@example.com', 'hashed_password', 1, GETUTCDATE()),
    (NEWID(), 'loadtest2@example.com', 'hashed_password', 1, GETUTCDATE()),
    (NEWID(), 'loadtest3@example.com', 'hashed_password', 1, GETUTCDATE()),
    (NEWID(), 'loadtest4@example.com', 'hashed_password', 1, GETUTCDATE()),
    (NEWID(), 'loadtest5@example.com', 'hashed_password', 1, GETUTCDATE());
```

**Or use API:**
```bash
curl -X POST https://localhost:7117/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "loadtest1@example.com",
    "password": "LoadTest123!",
    "fullName": "Load Test User 1"
  }'
```

---

## Running Tests

### PowerShell (Windows)

```powershell
# Navigate to tests directory
cd tests/LoadTests

# Run specific test
.\run-tests.ps1 -BaseUrl "https://localhost:7117" -TestType load

# Run all tests
.\run-tests.ps1 -TestType all
```

### Bash (Linux/macOS)

```bash
# Navigate to tests directory
cd tests/LoadTests

# Make script executable
chmod +x run-tests.sh

# Run specific test
BASE_URL=https://localhost:7117 ./run-tests.sh
```

### Direct K6 Command

```bash
# Run with custom VUs and duration
k6 run --vus 100 --duration 5m \
  -e BASE_URL=https://localhost:7117 \
  scenarios/workhub-load-test.js

# Run with output to InfluxDB
k6 run --out influxdb=http://localhost:8086/k6 \
  scenarios/workhub-load-test.js
```

---

## Interpreting Results

### Response Time Metrics

| Metric | Target | Status |
|--------|--------|--------|
| **P50** (Median) | < 100ms | ? Excellent |
| **P90** | < 300ms | ? Good |
| **P95** | < 500ms | ?? Acceptable |
| **P99** | < 1000ms | ?? Monitor |
| **Max** | < 3000ms | ? Investigate |

### Error Rate

| Rate | Status | Action |
|------|--------|--------|
| < 0.1% | ? Excellent | Continue |
| < 1% | ? Good | Monitor |
| < 5% | ?? Warning | Investigate |
| > 5% | ? Critical | Fix immediately |

### Throughput

| Requests/Second | Status |
|-----------------|--------|
| > 1000 | ? Excellent |
| > 500 | ? Good |
| > 100 | ?? Acceptable |
| < 100 | ? Investigate |

---

## Example Output

```
scenarios: (100.00%) 1 scenario, 1000 max VUs, 25m30s max duration

? login successful
? task list status is 200
? task list response time OK
? has pagination headers

checks.........................: 98.50% ? 98500 ? 1500
data_received..................: 1.2 GB  50 MB/s
data_sent......................: 890 MB  37 MB/s
http_req_blocked...............: avg=1.2ms   min=0s   med=1ms    max=50ms  p(90)=2ms    p(95)=3ms
http_req_connecting............: avg=500탎   min=0s   med=400탎  max=30ms  p(90)=800탎  p(95)=1.2ms
http_req_duration..............: avg=180ms   min=10ms med=150ms  max=2s    p(90)=350ms  p(95)=450ms
  { expected_response:true }...: avg=175ms   min=10ms med=148ms  max=1.8s  p(90)=340ms  p(95)=440ms
http_req_failed................: 1.50%  ? 1500  ? 98500
http_req_receiving.............: avg=2ms     min=0s   med=1.5ms  max=100ms p(90)=4ms    p(95)=6ms
http_req_sending...............: avg=500탎   min=0s   med=400탎  max=50ms  p(90)=1ms    p(95)=1.5ms
http_req_tls_handshaking.......: avg=600탎   min=0s   med=500탎  max=40ms  p(90)=1.2ms  p(95)=1.8ms
http_req_waiting...............: avg=177ms   min=9ms  med=148ms  max=1.9s  p(90)=345ms  p(95)=445ms
http_reqs......................: 100000 4166.67/s
iteration_duration.............: avg=5.2s    min=1s   med=4.8s   max=30s   p(90)=8s     p(95)=10s
iterations.....................: 19231  801.29/s
vus............................: 100    min=0    max=1000
vus_max........................: 1000   min=1000 max=1000
```

**Analysis:**
- ? **P95 response time:** 450ms (< 500ms target)
- ?? **Error rate:** 1.5% (slightly high, investigate)
- ? **Throughput:** 4166 req/s (excellent)
- ? **Max response time:** 2s (acceptable for load test)

---

## Monitoring During Tests

### Application Metrics

Monitor these during tests:

1. **CPU Usage** - Should stay < 80%
2. **Memory Usage** - Watch for leaks
3. **Database Connections** - Should not max out
4. **Cache Hit Rate** - Should be > 70%
5. **Thread Pool** - Check for starvation

**Tools:**
- Application Insights
- Prometheus + Grafana
- Windows Performance Monitor
- SQL Server Profiler

### Database Monitoring

Run concurrently:

```sql
-- Monitor active connections
SELECT 
    COUNT(*) AS connection_count,
    DB_NAME(database_id) AS database_name
FROM sys.dm_exec_sessions
WHERE database_id > 0
GROUP BY database_id;

-- Monitor query performance
SELECT TOP 10
    total_worker_time / execution_count AS avg_cpu,
    total_elapsed_time / execution_count AS avg_duration,
    execution_count,
    SUBSTRING(st.text, 1, 200) AS query
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
ORDER BY avg_duration DESC;
```

---

## Troubleshooting

### High Error Rate

1. Check API logs for errors
2. Verify database connection pool
3. Check for timeouts
4. Review rate limiting configuration

### Slow Response Times

1. Run database profiling script
2. Check for missing indexes
3. Review caching strategy
4. Analyze network latency

### Connection Errors

1. Increase connection pool size
2. Check firewall rules
3. Verify SSL certificates
4. Review timeout settings

---

## Performance Baselines

Document baseline performance for comparison:

| Metric | Baseline | Current | Status |
|--------|----------|---------|--------|
| P95 Response Time | 450ms | - | ? |
| Throughput | 4000 req/s | - | ? |
| Error Rate | 0.5% | - | ? |
| Max Concurrent Users | 1000 | - | ? |
| Database Query Time | 50ms | - | ? |
| Cache Hit Rate | 75% | - | ? |

---

## Best Practices

1. **Test in Staging First** - Never load test production
2. **Ramp Up Gradually** - Don't spike to max immediately
3. **Monitor Resources** - Watch CPU, memory, database
4. **Document Baselines** - Track improvements over time
5. **Test Regularly** - Before each major release
6. **Realistic Scenarios** - Match production user behavior

---

## Next Steps After Testing

1. ? Review results and identify bottlenecks
2. ? Run database profiling queries
3. ? Optimize slow queries
4. ? Add missing indexes
5. ? Tune caching strategy
6. ? Re-run tests to verify improvements
7. ? Document optimizations

---

## Resources

- **K6 Documentation:** https://k6.io/docs/
- **K6 Examples:** https://k6.io/docs/examples/
- **K6 Best Practices:** https://k6.io/docs/testing-guides/
- **Database Profiling:** `tests/DatabaseProfiling/query-profiling.sql`

---

**For Support:**
- K6 Community: https://community.k6.io/
- WorkHub Team: support@workhub.com
