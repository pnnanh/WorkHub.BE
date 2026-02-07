import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate } from 'k6/metrics';

const errorRate = new Rate('errors');

// Stress test configuration - push system to its limits
export const options = {
    stages: [
        { duration: '2m', target: 500 },   // Warm up
        { duration: '5m', target: 1000 },  // Normal load
        { duration: '2m', target: 2000 },  // Approaching breaking point
        { duration: '5m', target: 2000 },  // Maintain stress
        { duration: '2m', target: 3000 },  // Beyond capacity
        { duration: '5m', target: 3000 },  // Peak stress
        { duration: '5m', target: 0 },     // Recovery
    ],
    thresholds: {
        http_req_duration: ['p(99)<2000'], // Relaxed threshold for stress test
        errors: ['rate<0.1'], // Allow up to 10% error rate
    },
};

const BASE_URL = __ENV.BASE_URL || 'https://localhost:7117';

export default function () {
    const user = {
        email: `stress_${Math.random().toString(36).substring(7)}@example.com`,
        password: 'StressTest123!',
    };
    
    // Rapid-fire requests to stress the system
    const responses = http.batch([
        ['GET', `${BASE_URL}/health`],
        ['GET', `${BASE_URL}/api/tasks/my-tasks`],
        ['GET', `${BASE_URL}/api/meetings/upcoming`],
        ['GET', `${BASE_URL}/api/notifications/unread`],
    ]);
    
    responses.forEach((response) => {
        check(response, {
            'status is 200 or 401': (r) => r.status === 200 || r.status === 401,
        }) || errorRate.add(1);
    });
    
    sleep(0.1); // Minimal sleep - stress the system
}
