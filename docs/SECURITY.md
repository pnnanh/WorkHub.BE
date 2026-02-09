# Security Policy

**WorkHub Backend Security Policy and Vulnerability Reporting**

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Supported Versions

We release security updates for the following versions:

| Version | Supported          |
|---------|--------------------|
| 3.x     | ? Fully supported |
| 2.x     | ?? Security fixes only |
| < 2.0   | ? No longer supported |

**Recommendation:** Always use the latest stable version.

---

## ?? Reporting a Vulnerability

**IMPORTANT:** Please **DO NOT** report security vulnerabilities through public GitHub issues!

### Reporting Process

1. **Email Security Team**
   - Send to: `security@workhub.com` (replace with actual email)
   - Subject: `[SECURITY] Brief description`
   - Include: Detailed description (see template below)

2. **Expected Response Time**
   - Initial response: Within 48 hours
   - Status update: Within 7 days
   - Fix timeline: Depends on severity

3. **Disclosure Timeline**
   - We aim to patch critical vulnerabilities within 30 days
   - Public disclosure after patch is available
   - Credit given to reporter (unless requested otherwise)

### Vulnerability Report Template

```markdown
**Vulnerability Type:** [e.g., SQL Injection, XSS, Authentication Bypass]

**Affected Component:** [e.g., Auth Module, Task API]

**Severity:** [Critical / High / Medium / Low]

**Description:**
[Detailed description of the vulnerability]

**Steps to Reproduce:**
1. Step 1
2. Step 2
3. Step 3

**Impact:**
[What can an attacker do? What data is at risk?]

**Proof of Concept:**
[Code snippet, screenshots, or video if applicable]

**Suggested Fix:**
[If you have ideas on how to fix it]

**Reporter Information:**
- Name: [Your name or alias]
- Contact: [Email or other contact method]
- Credit preference: [Public credit / Anonymous]
```

---

## ??? Security Features

### Authentication & Authorization

**JWT Token Security:**
- ? Token expiration: 15 minutes (access token)
- ? Refresh token: 7 days
- ? Secure token storage (HttpOnly cookies recommended)
- ? Token blacklisting on logout
- ? Rate limiting on auth endpoints

**Password Requirements:**
- ? Minimum 8 characters
- ? At least 1 uppercase letter
- ? At least 1 lowercase letter
- ? At least 1 number
- ? At least 1 special character
- ? Passwords hashed with bcrypt (cost factor: 12)

**Authorization:**
- ? Role-based access control (RBAC)
- ? Permission-based authorization
- ? Resource-level permissions
- ? Global authorization filter

### Data Protection

**At Rest:**
- ? Database encryption (TDE for SQL Server)
- ? Sensitive data encrypted in database
- ? Secure key management (Azure Key Vault or similar)

**In Transit:**
- ? HTTPS/TLS 1.3 enforced
- ? HSTS headers enabled
- ? Certificate pinning recommended

**PII Protection:**
- ? Email addresses masked in logs
- ? Password never logged
- ? Token blacklisting
- ? GDPR compliance features

### API Security

**Rate Limiting:**
```
Auth endpoints: 5 requests / minute
API endpoints: 100 requests / minute
GraphQL: 50 requests / minute
```

**Input Validation:**
- ? FluentValidation for all inputs
- ? SQL injection prevention (parameterized queries)
- ? XSS prevention (output encoding)
- ? CSRF protection
- ? Request size limits (50MB max)

**CORS:**
- ? Restricted origins in production
- ? Credentials allowed only for trusted origins
- ? Preflight caching

### Infrastructure Security

**Database:**
- ? Principle of least privilege
- ? Separate read/write credentials
- ? Connection string encryption
- ? Query timeout limits

**Logging:**
- ? Structured logging with Serilog
- ? Sensitive data filtering
- ? Correlation IDs for tracing
- ? Log retention policies

**Dependencies:**
- ? Regular NuGet package updates
- ? Automated vulnerability scanning
- ? Dependabot alerts enabled

---

## ?? Security Best Practices

### For Developers

**When Contributing Code:**

1. **Never Commit Secrets**
   - ? API keys
   - ? Connection strings
   - ? Passwords
   - ? JWT secrets
   - ? Use environment variables or secret management

2. **Validate All Inputs**
   ```csharp
   // ? GOOD
   public class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
   {
       public CreateTaskCommandValidator()
       {
           RuleFor(x => x.Title)
               .NotEmpty()
               .MaximumLength(200)
               .Must(BeValidTitle);
       }
   }
   
   // ? BAD
   public async Task<Result> Handle(CreateTaskCommand request)
   {
       // No validation!
       var task = TaskEntity.Create(request.Title);
   }
   ```

3. **Use Parameterized Queries**
   ```csharp
   // ? GOOD (EF Core uses parameterized queries)
   var task = await _context.Tasks
       .Where(t => t.Id == taskId)
       .FirstOrDefaultAsync();
   
   // ? BAD
   var query = $"SELECT * FROM Tasks WHERE Id = '{taskId}'";
   var task = await _context.Database.SqlQueryRaw<Task>(query);
   ```

4. **Implement Proper Error Handling**
   ```csharp
   // ? GOOD
   try
   {
       // Operation
   }
   catch (Exception ex)
   {
       _logger.LogError(ex, "Failed to process task {TaskId}", taskId);
       return Result.Failure(Error.Internal("Task.ProcessingFailed", "Failed to process task"));
   }
   
   // ? BAD
   catch (Exception ex)
   {
       return Result.Failure(Error.Internal("Error", ex.Message)); // Leaks implementation details!
   }
   ```

5. **Sanitize Output**
   ```csharp
   // GraphQL/API responses should use DTOs, not domain entities
   // ? GOOD
   public record TaskDto(Guid Id, string Title, string Description);
   
   // ? BAD
   public TaskEntity // Exposes internal properties
   ```

### For Deployers

**Production Checklist:**

- [ ] HTTPS enforced (no HTTP)
- [ ] Environment variables for secrets
- [ ] Database encryption enabled
- [ ] JWT secret is strong (min 256 bits)
- [ ] CORS restricted to allowed origins
- [ ] Rate limiting enabled
- [ ] Monitoring and alerting configured
- [ ] Regular backups scheduled
- [ ] Firewall rules configured
- [ ] Least privilege database access

**appsettings.Production.json:**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Warning"
    }
  },
  "Jwt": {
    "SecretKey": "USE_ENVIRONMENT_VARIABLE",
    "Issuer": "WorkHub",
    "Audience": "WorkHub.Users",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  },
  "AllowedHosts": "api.workhub.com",
  "Cors": {
    "AllowedOrigins": ["https://app.workhub.com"]
  }
}
```

---

## ?? Known Security Considerations

### Current Limitations

1. **Multi-Factor Authentication (MFA)**
   - Status: Not yet implemented
   - Planned: Version 4.0
   - Workaround: Use strong passwords + password rotation

2. **OAuth 2.0 / OpenID Connect**
   - Status: Not yet implemented
   - Planned: Version 4.0
   - Current: JWT-based authentication only

3. **Account Lockout**
   - Status: Basic implementation
   - Improvement needed: Configurable lockout thresholds

### Mitigations

While the above features are in development:
- ? Strong password policy enforced
- ? Rate limiting on auth endpoints
- ? Token expiration and blacklisting
- ? Audit logging of auth attempts

---

## ?? Security Audit History

| Date | Type | Findings | Status |
|------|------|----------|--------|
| 2026-02 | Internal Review | 3 Medium, 5 Low | ? Fixed |
| 2026-01 | Dependency Scan | 0 Critical, 2 High | ? Fixed |
| 2025-12 | Penetration Test | 1 High, 4 Medium | ? Fixed |

---

## ?? Security Testing

### Automated Scans

We use:
- **Dependabot** - Dependency vulnerability scanning
- **SonarCloud** - Static code analysis
- **OWASP Dependency-Check** - Known vulnerabilities

### Manual Testing

Regular security testing includes:
- SQL injection testing
- XSS testing
- Authentication bypass attempts
- Authorization testing
- Rate limiting verification

---

## ?? Security Contacts

**Security Team:**
- Email: `security@workhub.com`
- PGP Key: [Link to public key]

**Response Times:**
- Critical: 24 hours
- High: 48 hours
- Medium: 7 days
- Low: 30 days

---

## ?? Hall of Fame

We recognize security researchers who responsibly disclose vulnerabilities:

| Researcher | Date | Severity | Summary |
|------------|------|----------|---------|
| _To be added_ | - | - | - |

---

## ?? References

- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
- [OWASP API Security Top 10](https://owasp.org/www-project-api-security/)
- [CWE Top 25](https://cwe.mitre.org/top25/)
- [NIST Cybersecurity Framework](https://www.nist.gov/cyberframework)

---

## ? Security Checklist for Contributors

Before submitting code:

- [ ] No secrets in code
- [ ] All inputs validated
- [ ] Parameterized queries used
- [ ] Error messages don't leak information
- [ ] Proper authorization checks
- [ ] Sensitive data encrypted
- [ ] No SQL injection vulnerabilities
- [ ] No XSS vulnerabilities
- [ ] Rate limiting considered
- [ ] Security tests included

---

*Last Updated: February 2026 | Version 3.2.0*

**Remember:** Security is everyone's responsibility. If you see something, say something!
