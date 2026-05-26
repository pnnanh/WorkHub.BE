# FILE STORAGE MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Secure file management and storage  
**Schema:** `filestorage`  
**Aggregate Roots:** FileRecord  
**Dependencies:** Users module (for ownership/access)

---

## Domain Model

### FileRecord Aggregate

- **ID:** FileId (strongly-typed)
- **Properties:**
  - FileName (string, max 255)
  - OriginalName (string, max 255)
  - ContentType (string, max 100)
  - Size (long, bytes)
  - StoragePath (string, internal path)
  - EntityType (FileEntityType enum)
  - EntityId (Guid, reference to owning entity)
  - UploadedById (Guid)
  - UploadedAt (DateTime)
  - Status (FileStatus enum)
  - Hash (string, SHA-256 for integrity)

**Business Rules:**

1. Max file size: 50MB
2. Supported file types only (whitelist)
3. Files must be associated with an entity
4. Soft delete logic (retain record, remove physical file after grace period)
5. Secure access verification (owner or entity member)

---

## Features

### 1. Upload File

**Endpoint:** `POST /api/v1/files/upload`

- File (FormFile), EntityType, EntityId
- Validate size (<50MB)
- Validate extensions (whitelist)
- Virus scan (optional/future)
- Generate unique internal path
- Event: `FileUploadedDomainEvent`

### 2. Download File

**Endpoint:** `GET /api/v1/files/{id}/download`

- Access control check (owner or related entity access)
- Returns file stream
- Supports range requests (for video/audio)

### 3. Get File Metadata

**Endpoint:** `GET /api/v1/files/{id}`

- Returns FileMetadataDto
- Size, type, owner, upload date

### 4. Delete File

**Endpoint:** `DELETE /api/v1/files/{id}`

- Owner or Admin only
- Soft delete initially
- Schedule physical deletion (7 days)
- Event: `FileDeletedDomainEvent`

### 5. List Files

**Endpoint:** `GET /api/v1/files`

- Filter: EntityType, EntityId
- Paginated
- Sort by UploadedAt DESC

### 6. Get File URL (Temporary)

**Endpoint:** `GET /api/v1/files/{id}/url`

- Returns pre-signed URL (if using S3/Blob)
- Expiry (default 60 mins)

---

## Enums

```csharp
public enum FileEntityType
{
    UserAvatar = 0,
    TaskAttachment = 1,
    CommentAttachment = 2,
    OrganizationLogo = 3,
    ChatMessage = 4
}

public enum FileStatus
{
    Uploading = 0,
    Available = 1,
    Deleted = 2,
    Quarantined = 3
}
```

---

## Database Schema

```sql
CREATE TABLE filestorage.FileRecords (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    FileName NVARCHAR(255) NOT NULL,
    OriginalName NVARCHAR(255) NOT NULL,
    ContentType NVARCHAR(100) NOT NULL,
    Size BIGINT NOT NULL,
    StoragePath NVARCHAR(500) NOT NULL,
    EntityType NVARCHAR(50) NOT NULL,
    EntityId UNIQUEIDENTIFIER NOT NULL,
    UploadedById UNIQUEIDENTIFIER NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    Hash NVARCHAR(100) NULL,
    UploadedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    INDEX IX_FileRecords_Entity (EntityType, EntityId),
    INDEX IX_FileRecords_UploadedBy (UploadedById)
);
```

---

## Storage Strategy

**Local Development:**

- Path: `App_Data/Uploads/{EntityType}/{Date}/{Guid}_{FileName}`

**Production (Azure Blob / S3):**

- Container: `uploads`
- Path: `{EntityType}/{Guid}/{FileName}`

---

## Integration Points

**Dependencies:**

- Users: Access control validation

**Outgoing Events:**

- `FileUploadedDomainEvent` ? Notifications, AuditLog
- `FileDeletedDomainEvent` ? Notifications, AuditLog

---

## Access Control Logic

**Entity-Based Access:**

- **UserAvatar:** Public (read), Owner/Admin (write)
- **OrganizationLogo:** Public (read), Admin (write)
- **TaskAttachment:** Team Member (read/write)
- **ChatMessage:** Room Member (read), Sender (write)

---

## Error Codes

- `File.NotFound` (404)
- `File.TooLarge` (400) - Max 50MB
- `File.InvalidType` (400) - Unsupported extension
- `File.AccessDenied` (403)
- `File.VirusDetected` (400)

---

**Last Updated:** February 2026  
**Status:** Production Ready
