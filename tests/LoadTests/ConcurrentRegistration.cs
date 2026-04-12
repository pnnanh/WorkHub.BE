// Scenario template for concurrent same-email registration verification.
// Execute via your preferred load runner or convert to k6 scenario if needed.

namespace LoadTests;

public static class ConcurrentRegistration
{
    public const int ParallelAttempts = 20;
}
