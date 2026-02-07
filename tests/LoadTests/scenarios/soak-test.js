import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate, Trend } from 'k6/metrics';

const errorRate = new Rate('errors');
const responseDuration = new Trend('response_duration');

// Soak test - sustained load over extended period
export const options = {
    stages: [
        { duration: '5m', target: 200 },    // Ramp up
        { duration: '3h', target: 200 },    // Sustained load for 3 hours
        { duration: '5m', target: 0 },      // Ramp down
    ],
    thresholds: {
        http_req_duration: ['p(95)<600'],
        http_req_failed: ['rate<0.01'],
        errors: ['rate<0.05'],
    },
};

const BASE_URL = __ENV.BASE_URL || 'https://localhost:7117';

const TEST_USER = {
    email: 'soaktest@example.com',
    password: 'SoakTest123!',
};

export default function () {
    // Login
    const loginResponse = http.post(
        `${BASE_URL}/api/auth/login`,
        JSON.stringify(TEST_USER),
        {
            headers: { 'Content-Type': 'application/json' },
        }
    );
    
    const loginSuccess = check(loginResponse, {
        'login successful': (r) => r.status === 200,
    });
    
    if (!loginSuccess) {
        errorRate.add(1);
        sleep(5);
        return;
    }
    
    const token = JSON.parse(loginResponse.body).accessToken;
    
    // Realistic user workflow
    const workflows = [
        () => checkTasks(token),
        () => checkNotifications(token),
        () => checkMeetings(token),
        () => checkCalendar(token),
    ];
    
    // Execute random workflow
    const workflow = workflows[Math.floor(Math.random() * workflows.length)];
    workflow();
    
    // Realistic user think time
    sleep(Math.random() * 10 + 5); // 5-15 seconds
}

function checkTasks(token) {
    const response = http.get(`${BASE_URL}/api/tasks/my-tasks`, {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
    });
    
    responseDuration.add(response.timings.duration);
    
    check(response, {
        'task list OK': (r) => r.status === 200,
    }) || errorRate.add(1);
}

function checkNotifications(token) {
    const response = http.get(`${BASE_URL}/api/notifications/unread`, {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
    });
    
    responseDuration.add(response.timings.duration);
    
    check(response, {
        'notifications OK': (r) => r.status === 200,
    }) || errorRate.add(1);
}

function checkMeetings(token) {
    const response = http.get(`${BASE_URL}/api/meetings/upcoming`, {
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
    });
    
    responseDuration.add(response.timings.duration);
    
    check(response, {
        'meetings OK': (r) => r.status === 200,
    }) || errorRate.add(1);
}

function checkCalendar(token) {
    const today = new Date();
    const nextWeek = new Date(today.getTime() + 7 * 24 * 60 * 60 * 1000);
    
    const response = http.get(
        `${BASE_URL}/api/calendar/events?start=${today.toISOString()}&end=${nextWeek.toISOString()}`,
        {
            headers: {
                'Authorization': `Bearer ${token}`,
                'Content-Type': 'application/json',
            },
        }
    );
    
    responseDuration.add(response.timings.duration);
    
    check(response, {
        'calendar OK': (r) => r.status === 200,
    }) || errorRate.add(1);
}
