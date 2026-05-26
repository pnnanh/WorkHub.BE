# AUDIT LOG MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Comprehensive system activity tracking and compliance  
**Schema:** `auditlog`  
**Aggregate Roots:** AuditLogEntry  
**Dependencies:** ALL modules (events)

---

## Domain Model

### AuditLogEntry Aggregate

- **ID:** AuditLogId (strongly-typed)
- **Properties:**
  - UserId (Guid, who performed action)
  - UserEmail (string, snapshot)
  - Action (AuditAction enum)
  - EntityType (string)
  - EntityId (Guid)
  - OldValues (JSON string, optional)
  - NewValues (JSON string, optional)
  - IpAddress (string, optional)
  - UserAgent (string, optional)
  - Timestamp (DateTime)
  - AdditionalData (JSON string, optional)

**Business Rules:**

1. Records are immutable (App-level only, DB permissions recommended)
2. All critical actions must be logged
3. Sensitive data (passwords) must be redacted before logging
4. Retention policy: 1 year (configurable)

---

## Features

### 1. Log Action (Internal)

**Command:** `LogActionCommand`
**Endpoint:** `POST /api/audit` (Internal/Admin)

- Triggered by Domain Events from other modules
- Captures state changes (Old/New values)

### 2. Get Entity Audit

**Endpoint:** `GET /api/v1/audit/entities/{type}/{id}`

- Admin only
- Returns change history for specific entity
- Paginated

### 3. Get User Activity

**Endpoint:** `GET /api/v1/audit/users/{userId}/activity`

- Admin only
- Track all actions by specific user
- Date range filter

### 4. Search Audit Logs

**Endpoint:** `GET /api/v1/audit/search`

- Admin only
- Advanced filtering: User, Entity, Action, DateRange
- Export capability (CSV/JSON) - Future

---

## Enums

```csharp
public enum AuditAction
{
    Create = 0,
    Update = 1,
    Delete = 2,
    Login = 3,
    Logout = 4,
    Assign = 5,
    Remove = 6,
    Archive = 7,
    Restore = 8,
    StatusChange = 9,
    PasswordChange = 10,
    RoleChange = 11
}
```

---

## Database Schema

```sql
CREATE TABLE auditlog.AuditLogs (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    UserEmail NVARCHAR(255) NOT NULL,
    Action NVARCHAR(50) NOT NULL,
    EntityType NVARCHAR(100) NOT NULL,
    EntityId UNIQUEIDENTIFIER NOT NULL,
    OldValues NVARCHAR(MAX) NULL,
    NewValues NVARCHAR(MAX) NULL,
    IpAddress NVARCHAR(45) NULL,
    UserAgent NVARCHAR(500) NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    AdditionalData NVARCHAR(MAX) NULL,
    
    INDEX IX_AuditLogs_Entity (EntityType, EntityId),
    INDEX IX_AuditLogs_UserId (UserId),
    INDEX IX_AuditLogs_Timestamp (Timestamp),
    INDEX IX_AuditLogs_Action (Action)
);
```

---

## Integration Points

**Incoming Events (Subscribed):**

- System-wide Domain Events trigger logs
- Examples:

  - `UserRegistered` ? Create Log
  - `TaskUpdated` ? Update Log (with diff)
  - `FileDeleted` ? Delete Log

---

## Performance Strategy

- **Write-Heavy:** Async logging (Fire & Forget or Queue-based recommended)
- **Read:** Heavy indexing on query fields
- **Partitions:** Monthly partitioning for large datasets (DB level)

---

## Security Considerations

- **Access:** Strictly limited to Admin role
- **Tamper-Proofing:** DB-level permissions should prevent UPDATE/DELETE
- **PII:** Redact passwords, tokens, and sensitive personal info

---

**Last Updated:** February 2026  
**Status:** Production Ready
