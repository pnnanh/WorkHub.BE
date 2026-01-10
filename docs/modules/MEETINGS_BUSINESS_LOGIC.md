# MEETINGS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Meeting management with agenda, attendees, and minutes  
**Schema:** `meetings`  
**Aggregate Roots:** Meeting  
**Dependencies:** Calendar module, Users module

---

## Domain Model

### Meeting Aggregate
- **ID:** MeetingId (strongly-typed)
- **Properties:**
  - OrganizerId, Title, Description
  - StartTime, EndTime, ActualStartTime?, ActualEndTime?
  - Status (MeetingStatus enum)
  - Location?, MeetingUrl?
  - Minutes (string, optional)
  - Attendees (collection of MeetingAttendee entities)
  - AgendaItems (collection of AgendaItem entities)
  - ActionItems (collection of ActionItem entities)

**Business Rules:**
1. At least 1 attendee required
2. Can start ±5 minutes from scheduled time
3. Only organizer can start/end meeting
4. Minutes can be added during or after meeting
5. Syncs with Calendar module

---

## Features

### 1. Create Meeting
**Endpoint:** `POST /api/v1/meetings`
- Title, Description?, StartTime, EndTime, Location?, MeetingUrl?, AttendeeIds[], RequiredAttendees
- Auto-creates Calendar event
- Event: `MeetingCreatedDomainEvent`

### 2. Add Attendee
**Endpoint:** `POST /api/v1/meetings/{id}/attendees`
- Before start time
- Notify attendee
- Event: `AttendeeAddedDomainEvent`

### 3. Reschedule
**Endpoint:** `PUT /api/v1/meetings/{id}/reschedule`
- Organizer only
- Check conflicts with attendees
- Update calendar event
- Event: `MeetingRescheduledDomainEvent`

### 4. Add Agenda Item
**Endpoint:** `POST /api/v1/meetings/{id}/agenda`
- Organizer only
- Before start
- Event: `AgendaItemAddedDomainEvent`

### 5. Start Meeting
**Endpoint:** `POST /api/v1/meetings/{id}/start`
- ±5 minute window
- Status ? IN_PROGRESS
- Event: `MeetingStartedDomainEvent`

### 6. End Meeting
**Endpoint:** `POST /api/v1/meetings/{id}/end`
- Organizer only
- Sets ActualEndTime
- Status ? COMPLETED
- Event: `MeetingEndedDomainEvent`

### 7. Add Minutes
**Endpoint:** `POST /api/v1/meetings/{id}/minutes`
- During or after meeting
- Include action items
- Event: `MinutesAddedDomainEvent`

### 8. Get Details
**Endpoint:** `GET /api/v1/meetings/{id}`
- Attendees only
- Include: Agenda, Attendees, Minutes, ActionItems

### 9. List Meetings
**Endpoint:** `GET /api/v1/meetings`
- Filter: StartDateRange, Status
- Paginated

---

## Child Entities

### MeetingAttendee
- UserId, IsRequired, ResponseStatus, JoinedAt?, LeftAt?

### AgendaItem
- Id, Title, Description?, DurationMinutes, Order

### ActionItem
- Id, Description, AssignedToId?, DueDate?, Status, CompletedAt?

---

## Enums

```csharp
public enum MeetingStatus 
{ 
    Scheduled = 0, 
    InProgress = 1, 
    Completed = 2, 
    Cancelled = 3 
}

public enum ActionItemStatus 
{ 
    Open = 0, 
    InProgress = 1, 
    Completed = 2 
}
```

---

## Database Schema

```sql
CREATE TABLE meetings.Meetings (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizerId UNIQUEIDENTIFIER NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(2000) NULL,
    StartTime DATETIME2 NOT NULL,
    EndTime DATETIME2 NOT NULL,
    ActualStartTime DATETIME2 NULL,
    ActualEndTime DATETIME2 NULL,
    Status NVARCHAR(20) NOT NULL,
    Location NVARCHAR(200) NULL,
    MeetingUrl NVARCHAR(500) NULL,
    Minutes NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Meetings_OrganizerId (OrganizerId),
    INDEX IX_Meetings_StartTime (StartTime),
    INDEX IX_Meetings_Status (Status)
);

CREATE TABLE meetings.MeetingAttendees (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    IsRequired BIT NOT NULL DEFAULT 0,
    ResponseStatus NVARCHAR(20) NOT NULL,
    JoinedAt DATETIME2 NULL,
    LeftAt DATETIME2 NULL,
    
    FOREIGN KEY (MeetingId) REFERENCES meetings.Meetings(Id) ON DELETE CASCADE,
    UNIQUE (MeetingId, UserId)
);

CREATE TABLE meetings.AgendaItems (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000) NULL,
    DurationMinutes INT NOT NULL,
    [Order] INT NOT NULL,
    
    FOREIGN KEY (MeetingId) REFERENCES meetings.Meetings(Id) ON DELETE CASCADE
);

CREATE TABLE meetings.ActionItems (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    Description NVARCHAR(500) NOT NULL,
    AssignedToId UNIQUEIDENTIFIER NULL,
    DueDate DATETIME2 NULL,
    Status NVARCHAR(20) NOT NULL,
    CompletedAt DATETIME2 NULL,
    
    FOREIGN KEY (MeetingId) REFERENCES meetings.Meetings(Id) ON DELETE CASCADE
);
```

---

## Integration Points

**Dependencies:**
- Calendar: Creates/updates calendar events
- Users: Validates attendees

**Outgoing Events:**
- `MeetingCreatedDomainEvent` ? Calendar, Notifications, AuditLog
- `MeetingRescheduledDomainEvent` ? Calendar, Notifications, AuditLog
- `MeetingStartedDomainEvent` ? Notifications, AuditLog
- `MeetingEndedDomainEvent` ? Notifications, AuditLog
- `MinutesAddedDomainEvent` ? Notifications (attendees), AuditLog

---

**Last Updated:** January 2026  
**Status:** Production Ready
