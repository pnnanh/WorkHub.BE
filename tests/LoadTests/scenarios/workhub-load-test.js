import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate, Trend, Counter } from 'k6/metrics';

// Custom metrics
const errorRate = new Rate('errors');
const loginDuration = new Trend('login_duration');
const taskListDuration = new Trend('task_list_duration');
const taskCreateDuration = new Trend('task_create_duration');
const successfulLogins = new Counter('successful_logins');
const failedLogins = new Counter('failed_logins');

// Test configuration
export const options = {
    stages: [
        { duration: '2m', target: 100 },   // Ramp up to 100 users
        { duration: '5m', target: 100 },   // Stay at 100 users
        { duration: '2m', target: 500 },   // Ramp up to 500 users
        { duration: '5m', target: 500 },   // Stay at 500 users
        { duration: '2m', target: 1000 },  // Spike to 1000 users
        { duration: '3m', target: 1000 },  // Stay at 1000 users
        { duration: '2m', target: 0 },     // Ramp down to 0
    ],
    thresholds: {
        // 95% of requests should be below 500ms
        http_req_duration: ['p(95)<500'],
        // 99% of requests should be below 1000ms
        'http_req_duration{name:TaskList}': ['p(99)<1000'],
        // Error rate should be below 1%
        http_req_failed: ['rate<0.01'],
        // Custom error rate should be below 5%
        errors: ['rate<0.05'],
        // Login duration threshold
        login_duration: ['p(95)<300'],
        // Task operations threshold
        task_list_duration: ['p(95)<400'],
        task_create_duration: ['p(95)<600'],
    },
    // Stop test if thresholds are breached
    abortOnFail: false,
};

// Base URL from environment or default
const BASE_URL = __ENV.BASE_URL || 'https://localhost:7117';

// Test data
const TEST_USERS = [
    { email: 'loadtest1@example.com', password: 'LoadTest123!' },
    { email: 'loadtest2@example.com', password: 'LoadTest123!' },
    { email: 'loadtest3@example.com', password: 'LoadTest123!' },
    { email: 'loadtest4@example.com', password: 'LoadTest123!' },
    { email: 'loadtest5@example.com', password: 'LoadTest123!' },
];

// Setup function - runs once before all VUs
export function setup() {
    console.log('Starting load test against:', BASE_URL);
    
    // Verify API is accessible
    const healthCheck = http.get(`${BASE_URL}/health`);
    if (healthCheck.status !== 200) {
        throw new Error('API health check failed');
    }
    
    console.log('API is healthy. Starting test...');
    return { baseUrl: BASE_URL };
}

// Main test function
export default function (data) {
    // Select random test user
    const user = TEST_USERS[Math.floor(Math.random() * TEST_USERS.length)];
    
    // 1. Login
    const loginResponse = login(user.email, user.password);
    
    if (!loginResponse.token) {
        errorRate.add(1);
        failedLogins.add(1);
        return;
    }
    
    successfulLogins.add(1);
    const token = loginResponse.token;
    
    // 2. Get user tasks (most common operation)
    getUserTasks(token);
    
    sleep(1); // 1 second think time
    
    // 3. Create new task (25% probability)
    if (Math.random() < 0.25) {
        createTask(token);
        sleep(0.5);
    }
    
    // 4. Get task details (50% probability)
    if (Math.random() < 0.5) {
        getTaskDetails(token, loginResponse.sampleTaskId);
        sleep(0.5);
    }
    
    // 5. Update task (10% probability)
    if (Math.random() < 0.1) {
        updateTask(token, loginResponse.sampleTaskId);
        sleep(0.5);
    }
    
    // Realistic user think time
    sleep(Math.random() * 3 + 1); // 1-4 seconds
}

// Login function
function login(email, password) {
    const startTime = Date.now();
    
    const payload = JSON.stringify({
        email: email,
        password: password,
    });
    
    const params = {
        headers: {
            'Content-Type': 'application/json',
        },
        tags: { name: 'Login' },
    };
    
    const response = http.post(
        `${BASE_URL}/api/auth/login`,
        payload,
        params
    );
    
    const duration = Date.now() - startTime;
    loginDuration.add(duration);
    
    const success = check(response, {
        'login status is 200': (r) => r.status === 200,
        'login response has token': (r) => {
            try {
                const body = JSON.parse(r.body);
                return body.accessToken !== undefined;
            } catch {
                return false;
            }
        },
    });
    
    if (!success) {
        errorRate.add(1);
        console.error(`Login failed: ${response.status} - ${response.body}`);
        return { token: null };
    }
    
    const body = JSON.parse(response.body);
    return {
        token: body.accessToken,
        sampleTaskId: 'sample-task-id', // In real scenario, get from previous requests
    };
}

// Get user tasks
function getUserTasks(token) {
    const startTime = Date.now();
    
    const params = {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        tags: { name: 'TaskList' },
    };
    
    const response = http.get(
        `${BASE_URL}/api/tasks/my-tasks?pageNumber=1&pageSize=20`,
        params
    );
    
    const duration = Date.now() - startTime;
    taskListDuration.add(duration);
    
    const success = check(response, {
        'task list status is 200': (r) => r.status === 200,
        'task list has items': (r) => {
            try {
                const body = JSON.parse(r.body);
                return Array.isArray(body.items);
            } catch {
                return false;
            }
        },
        'task list response time OK': (r) => r.timings.duration < 500,
        'has pagination headers': (r) => 
            r.headers['X-Total-Count'] !== undefined &&
            r.headers['X-Page-Number'] !== undefined,
    });
    
    if (!success) {
        errorRate.add(1);
    }
}

// Create task
function createTask(token) {
    const startTime = Date.now();
    
    const payload = JSON.stringify({
        organizationId: '00000000-0000-0000-0000-000000000001',
        title: `Load Test Task ${Date.now()}`,
        description: 'Created during load testing',
        priority: 'Medium',
        dueDate: new Date(Date.now() + 7 * 24 * 60 * 60 * 1000).toISOString(),
    });
    
    const params = {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        tags: { name: 'TaskCreate' },
    };
    
    const response = http.post(
        `${BASE_URL}/api/tasks`,
        payload,
        params
    );
    
    const duration = Date.now() - startTime;
    taskCreateDuration.add(duration);
    
    const success = check(response, {
        'task create status is 201': (r) => r.status === 201,
        'task create response time OK': (r) => r.timings.duration < 800,
    });
    
    if (!success) {
        errorRate.add(1);
    }
}

// Get task details
function getTaskDetails(token, taskId) {
    const params = {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        tags: { name: 'TaskDetails' },
    };
    
    const response = http.get(
        `${BASE_URL}/api/tasks/${taskId}`,
        params
    );
    
    check(response, {
        'task details status is 200 or 404': (r) => 
            r.status === 200 || r.status === 404,
    });
}

// Update task
function updateTask(token, taskId) {
    const payload = JSON.stringify({
        status: 'InProgress',
    });
    
    const params = {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        tags: { name: 'TaskUpdate' },
    };
    
    const response = http.put(
        `${BASE_URL}/api/tasks/${taskId}/status`,
        payload,
        params
    );
    
    check(response, {
        'task update status is 200 or 404': (r) => 
            r.status === 200 || r.status === 404,
    });
}

// Teardown function - runs once after all VUs complete
export function teardown(data) {
    console.log('Load test completed');
    console.log('Base URL:', data.baseUrl);
}

// Handle summary at the end
export function handleSummary(data) {
    return {
        'summary.json': JSON.stringify(data),
        stdout: textSummary(data, { indent: ' ', enableColors: true }),
    };
}

function textSummary(data, options) {
    const indent = options.indent || '';
    const enableColors = options.enableColors || false;
    
    let summary = '\n';
    summary += `${indent}? Test Duration: ${data.state.testRunDurationMs}ms\n`;
    summary += `${indent}? VUs: ${data.metrics.vus.values.max}\n`;
    summary += `${indent}? Iterations: ${data.metrics.iterations.values.count}\n`;
    summary += `${indent}? HTTP Requests: ${data.metrics.http_reqs.values.count}\n`;
    summary += `${indent}? Success Rate: ${((1 - data.metrics.http_req_failed.values.rate) * 100).toFixed(2)}%\n`;
    summary += `${indent}? Avg Response Time: ${data.metrics.http_req_duration.values.avg.toFixed(2)}ms\n`;
    summary += `${indent}? P95 Response Time: ${data.metrics.http_req_duration.values['p(95)'].toFixed(2)}ms\n`;
    summary += `${indent}? P99 Response Time: ${data.metrics.http_req_duration.values['p(99)'].toFixed(2)}ms\n`;
    
    return summary;
}
