# Deployment Guide

**Production deployment guide for WorkHub Backend**

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [Deployment Checklist](#deployment-checklist)
2. [Environment Setup](#environment-setup)
3. [Database Deployment](#database-deployment)
4. [Application Deployment](#application-deployment)
5. [Background Services](#background-services)
6. [Monitoring & Health Checks](#monitoring--health-checks)
7. [Rollback Procedures](#rollback-procedures)

---

## ? Deployment Checklist

### Pre-Deployment

- [ ] All tests pass (`dotnet test`)
- [ ] Code review completed and approved
- [ ] Database migration scripts generated
- [ ] Configuration reviewed
- [ ] Secrets configured in environment
- [ ] Backup created
- [ ] Rollback plan prepared
- [ ] Stakeholders notified
- [ ] Maintenance window scheduled (if needed)

### Post-Deployment

- [ ] Health checks passing
- [ ] Smoke tests completed
- [ ] Monitoring dashboards checked
- [ ] No critical errors in logs
- [ ] Database migration successful
- [ ] Background services running
- [ ] API endpoints responding
- [ ] GraphQL playground accessible
- [ ] Performance metrics normal

---

## ?? Environment Setup

### Environment Types

| Environment | Purpose | URL |
|-------------|---------|-----|
| **Development** | Local development | `https://localhost:7117` |
| **Staging** | Pre-production testing | `https://staging-api.workhub.com` |
| **Production** | Live system | `https://api.workhub.com` |

### Environment Variables

**Required for ALL environments:**

```bash
# Database
ConnectionStrings__DefaultConnection="Server=...;Database=WorkHub;..."

# Redis
Redis__ConnectionString="redis-server:6379,password=..."

# JWT
Jwt__SecretKey="your-super-secret-key-min-256-bits"
Jwt__Issuer="WorkHub"
Jwt__Audience="WorkHub.Users"

# Logging
Serilog__MinimumLevel__Default="Information"

# CORS
Cors__AllowedOrigins__0="https://app.workhub.com"
```

**Production-specific:**

```bash
# Application
ASPNETCORE_ENVIRONMENT="Production"
ASPNETCORE_URLS="https://+:443;http://+:80"

# Certificates
ASPNETCORE_Kestrel__Certificates__Default__Path="/app/cert.pfx"
ASPNETCORE_Kestrel__Certificates__Default__Password="cert-password"

# Email (if using SMTP)
Email__SmtpServer="smtp.sendgrid.net"
Email__SmtpPort="587"
Email__SmtpUsername="apikey"
Email__SmtpPassword="your-api-key"

# File Storage (if using Azure Blob)
FileStorage__ConnectionString="DefaultEndpointsProtocol=https;..."
FileStorage__ContainerName="workhub-files"

# Monitoring
ApplicationInsights__InstrumentationKey="your-key"
```

### Configuration Priority

1. Environment variables (highest priority)
2. appsettings.{Environment}.json
3. appsettings.json
4. Default values (lowest priority)

---

## ??? Database Deployment

### Migration Strategy

**For Production:**
- ? Use migration scripts (not auto-migration)
- ? Test migrations in staging first
- ? Create database backup before migration
- ? Use transactional migrations where possible

### Generate Migration Scripts

```bash
# Generate SQL scripts for all modules
dotnet ef migrations script \
    --project src/Modules/Auth/Auth.Infrastructure \
    --startup-project src/WebApi \
    --idempotent \
    --output scripts/auth_migration.sql

# Repeat for each module:
# - Users
# - Organization
# - Teams
# - Tasks
# - Calendar
# - Meetings
# - Chat
# - Notifications
# - FileStorage
# - AuditLog
```

### Apply Migrations Manually

```sql
-- 1. Create backup
BACKUP DATABASE WorkHub 
TO DISK = '/backups/WorkHub_backup_20260209.bak';

-- 2. Apply migration (example for Auth module)
BEGIN TRANSACTION;

-- Run migration script
-- (contents of auth_migration.sql)

-- Verify migration
IF NOT EXISTS (SELECT * FROM auth.__EFMigrationsHistory WHERE MigrationId = '20260209_AddRefreshToken')
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR('Migration verification failed', 16, 1);
END
ELSE
BEGIN
    COMMIT TRANSACTION;
END
```

### Database Connection String

**Production (with connection pooling):**
```
Server=prod-sql-server.database.windows.net;
Database=WorkHub;
User Id=workhub_app;
Password=your-password;
Encrypt=True;
TrustServerCertificate=False;
Connection Timeout=30;
Min Pool Size=5;
Max Pool Size=100;
```

---

## ?? Application Deployment

### Option 1: Azure App Service

**1. Build the Application**

```bash
# Publish the application
dotnet publish src/WebApi/WebApi.csproj \
    --configuration Release \
    --output ./publish \
    --runtime linux-x64 \
    --self-contained false
```

**2. Deploy to Azure**

```bash
# Using Azure CLI
az webapp deployment source config-zip \
    --resource-group WorkHub-RG \
    --name workhub-api \
    --src publish.zip
```

**3. Configure App Service**

```bash
# Set environment variables
az webapp config appsettings set \
    --resource-group WorkHub-RG \
    --name workhub-api \
    --settings \
        ASPNETCORE_ENVIRONMENT=Production \
        ConnectionStrings__DefaultConnection="Server=..." \
        Jwt__SecretKey="@Microsoft.KeyVault(SecretUri=...)"
```

### Option 2: Docker Deployment

**1. Create Dockerfile**

```dockerfile
# Already exists: Dockerfile in root

# Build image
docker build -t workhub-api:3.2.0 .

# Tag for registry
docker tag workhub-api:3.2.0 registry.azurecr.io/workhub-api:3.2.0

# Push to registry
docker push registry.azurecr.io/workhub-api:3.2.0
```

**2. Run Container**

```bash
docker run -d \
    --name workhub-api \
    --restart unless-stopped \
    -p 443:443 \
    -p 80:80 \
    -e ASPNETCORE_ENVIRONMENT=Production \
    -e ConnectionStrings__DefaultConnection="Server=..." \
    -e Jwt__SecretKey="..." \
    -v /app/certs:/https:ro \
    registry.azurecr.io/workhub-api:3.2.0
```

**3. Docker Compose (Production)**

```yaml
version: '3.8'

services:
  api:
    image: registry.azurecr.io/workhub-api:3.2.0
    ports:
      - "443:443"
      - "80:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=${DB_CONNECTION}
      - Redis__ConnectionString=${REDIS_CONNECTION}
    volumes:
      - ./certs:/https:ro
    restart: unless-stopped
    depends_on:
      - redis

  worker:
    image: registry.azurecr.io/workhub-worker:3.2.0
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=${DB_CONNECTION}
      - Redis__ConnectionString=${REDIS_CONNECTION}
    restart: unless-stopped
    depends_on:
      - api

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redis-data:/data
    restart: unless-stopped

volumes:
  redis-data:
```

### Option 3: Kubernetes Deployment

**deployment.yaml:**

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: workhub-api
spec:
  replicas: 3
  selector:
    matchLabels:
      app: workhub-api
  template:
    metadata:
      labels:
        app: workhub-api
    spec:
      containers:
      - name: api
        image: registry.azurecr.io/workhub-api:3.2.0
        ports:
        - containerPort: 80
        - containerPort: 443
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: ConnectionStrings__DefaultConnection
          valueFrom:
            secretKeyRef:
              name: workhub-secrets
              key: db-connection
        resources:
          requests:
            memory: "256Mi"
            cpu: "250m"
          limits:
            memory: "512Mi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /health/ready
            port: 80
          initialDelaySeconds: 10
          periodSeconds: 5
---
apiVersion: v1
kind: Service
metadata:
  name: workhub-api
spec:
  type: LoadBalancer
  ports:
  - port: 443
    targetPort: 443
    name: https
  - port: 80
    targetPort: 80
    name: http
  selector:
    app: workhub-api
```

---

## ?? Background Services

### WorkHub.OutboxWorker Deployment

**1. Publish Worker**

```bash
dotnet publish src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj \
    --configuration Release \
    --output ./publish/worker \
    --runtime linux-x64
```

**2. Deploy Worker (Systemd Service)**

```ini
# /etc/systemd/system/workhub-worker.service
[Unit]
Description=WorkHub Outbox Worker
After=network.target

[Service]
Type=notify
WorkingDirectory=/app/worker
ExecStart=/usr/bin/dotnet /app/worker/WorkHub.OutboxWorker.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ConnectionStrings__DefaultConnection=Server=...
User=workhub
Group=workhub

[Install]
WantedBy=multi-user.target
```

```bash
# Enable and start service
sudo systemctl enable workhub-worker
sudo systemctl start workhub-worker

# Check status
sudo systemctl status workhub-worker
```

**3. Deploy Worker (Docker)**

```bash
docker run -d \
    --name workhub-worker \
    --restart unless-stopped \
    -e ASPNETCORE_ENVIRONMENT=Production \
    -e ConnectionStrings__DefaultConnection="..." \
    registry.azurecr.io/workhub-worker:3.2.0
```

---

## ?? Monitoring & Health Checks

### Health Check Endpoints

| Endpoint | Purpose | Expected Response |
|----------|---------|-------------------|
| `/health` | Overall health | 200 OK |
| `/health/ready` | Readiness probe | 200 OK when ready |
| `/health/live` | Liveness probe | 200 OK if alive |

### Configure Health Checks

```csharp
// Already configured in Program.cs
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>()
    .AddRedis(configuration["Redis:ConnectionString"])
    .AddCheck<OutboxHealthCheck>("outbox");
```

### Monitoring Tools

**Application Insights (Azure):**

```bash
# Install package (already included)
dotnet add package Microsoft.ApplicationInsights.AspNetCore

# Configure in appsettings.Production.json
{
  "ApplicationInsights": {
    "InstrumentationKey": "your-key-here"
  }
}
```

**Prometheus Metrics:**

```bash
# Metrics endpoint
GET https://api.workhub.com/metrics

# Common metrics:
# - http_requests_total
# - http_request_duration_seconds
# - dotnet_gc_collection_count_total
```

---

## ?? Rollback Procedures

### Application Rollback

**Azure App Service:**

```bash
# List deployment slots
az webapp deployment slot list \
    --resource-group WorkHub-RG \
    --name workhub-api

# Swap back to previous slot
az webapp deployment slot swap \
    --resource-group WorkHub-RG \
    --name workhub-api \
    --slot staging \
    --target-slot production
```

**Docker:**

```bash
# Deploy previous version
docker pull registry.azurecr.io/workhub-api:3.1.0
docker stop workhub-api
docker rm workhub-api
docker run -d --name workhub-api registry.azurecr.io/workhub-api:3.1.0
```

**Kubernetes:**

```bash
# Rollback to previous revision
kubectl rollout undo deployment/workhub-api

# Rollback to specific revision
kubectl rollout undo deployment/workhub-api --to-revision=2

# Check rollout status
kubectl rollout status deployment/workhub-api
```

### Database Rollback

**Restore from Backup:**

```sql
-- 1. Stop the application
-- 2. Restore database
RESTORE DATABASE WorkHub 
FROM DISK = '/backups/WorkHub_backup_20260209.bak'
WITH REPLACE;

-- 3. Verify restore
SELECT TOP 10 * FROM auth.Users;

-- 4. Restart application with previous version
```

---

## ?? Blue-Green Deployment

### Setup

1. **Create two environments:**
   - Blue (current production)
   - Green (new version)

2. **Deploy to Green:**
   ```bash
   # Deploy new version to green environment
   az webapp deployment source config-zip \
       --resource-group WorkHub-RG \
       --name workhub-api-green \
       --src publish.zip
   ```

3. **Test Green:**
   - Run smoke tests
   - Verify health checks
   - Check logs

4. **Switch Traffic:**
   ```bash
   # Swap slots
   az webapp deployment slot swap \
       --resource-group WorkHub-RG \
       --name workhub-api \
       --slot green
   ```

5. **Monitor:**
   - Watch metrics
   - Check error rates
   - Ready to rollback if needed

---

## ?? Deployment Runbook

### Standard Deployment (Low Risk)

```bash
# 1. Pre-deployment
- Create backup
- Generate migration scripts
- Review configuration

# 2. Deployment
- Apply database migrations
- Deploy application (new version)
- Deploy background worker
- Restart services

# 3. Verification
- Check health endpoints
- Run smoke tests
- Monitor logs (30 minutes)
- Verify metrics

# 4. Post-deployment
- Update documentation
- Notify stakeholders
- Monitor for 24 hours
```

### Hot-fix Deployment (Critical)

```bash
# 1. Rapid testing
- Reproduce issue
- Apply fix
- Test fix locally
- Run critical tests only

# 2. Fast-track deployment
- Create backup (essential)
- Deploy directly to production
- No staging verification (time-critical)

# 3. Immediate monitoring
- Watch error rates closely
- Be ready to rollback
- Communicate status every 15 minutes
```

---

*Last Updated: February 2026 | Version 3.2.0*
