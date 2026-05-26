# CALENDAR MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Calendar and scheduling management  
**Schema:** `calendar`  
**Aggregate Roots:** CalendarEvent  
**Dependencies:** Users module

---

## Domain Model

### CalendarEvent Aggregate

- **ID:** CalendarEventId (strongly-typed)
- **Properties:**
  - CreatorId (Guid)
  - Title (EventTitle value object, max 200)
  - Description (string, optional)
  - TimeRange (DateTimeRange value object)
  - EventType (EventType enum)
  - Location (string, optional)
  - IsAllDay (bool)
  - Attendees (collection of EventAttendee entities)

**Business Rules:**

1. EndTime must be > StartTime
2. No overlapping events for same user
3. Cannot add attendees to past events
4. Cannot remove attendees after event starts
5. Creator not added as attendee (implicitly owner)

---

## Features

### 1. Create Event

**Endpoint:** `POST /api/v1/calendar/events`

- Title, Description?, StartTime, EndTime, EventType, Location?, IsAllDay, AttendeeIds?
- Validates no overlaps for creator
- Event: `CalendarEventCreatedDomainEvent`

### 2. Update Event

**Endpoint:** `PUT /api/v1/calendar/events/{id}`

- Creator only
- Check overlaps with new time
- Notify attendees of changes
- Event: `CalendarEventUpdatedDomainEvent`

### 3. Delete Event

**Endpoint:** `DELETE /api/v1/calendar/events/{id}`

- Creator only
- Soft delete
- Notify attendees
- Event: `CalendarEventDeletedDomainEvent`

### 4. Add Attendee

**Endpoint:** `POST /api/v1/calendar/events/{id}/attendees`

- Before event start only
- User not already attendee
- Cannot add creator
- Event: `AttendeeAddedDomainEvent`

### 5. Remove Attendee

**Endpoint:** `DELETE /api/v1/calendar/events/{id}/attendees/{userId}`

- Creator only
- Before event start only
- Event: `AttendeeRemovedDomainEvent`

### 6. Get Calendar (User's Events)

**Endpoint:** `GET /api/v1/calendar`

- Query: UserId, StartDate, EndDate (max 3 months)
- Returns creator's events + events where user is attendee
- No pagination (limited by date range)

### 7. Get Event Details

**Endpoint:** `GET /api/v1/calendar/events/{id}`

- Creator or Attendee only
- Include attendees list with response status

### 8. Suggest Meeting Times

**Endpoint:** `GET /api/v1/calendar/suggest-times`

- Query: AttendeeIds[], Duration (minutes), DateRange
- Find free slots where all attendees available
- Returns list of TimeSlot suggestions

### 9. Mark Leave

**Endpoint:** `POST /api/v1/calendar/leave`

- StartDate, EndDate, LeaveType
- Blocks calendar with EventType = LEAVE
- Future: Validate leave balance
- Event: `LeaveMarkedDomainEvent`

### 10. Respond to Event (RSVP)

**Command:** `RespondToEventCommand`
**Endpoint:** `PUT /api/v1/calendar/events/{id}/respond`

**Input:**

- EventId (Guid)
- UserId (from authentication)
- Response (AttendeeResponseStatus: Accepted, Declined, Tentative)

**Business Rules:**

- User must be an attendee (not creator)
- Can respond before event ends
- Updates ResponseStatus in EventAttendee
- Sets RespondedAt timestamp
- Can change response multiple times

**Output:** Result (success/failure)

**Domain Events:**

- `AttendeeRespondedDomainEvent`

**Side Effects:**

- Notifies event creator of response
- Updates attendee count in event details

**Validation:**

- Response must be valid enum value
- User cannot respond to own events (creator implied accepted)

---

### 11. Get Event Attendees

**Query:** `GetEventAttendeesQuery`
**Endpoint:** `GET /api/v1/calendar/events/{id}/attendees`

**Input:**

- EventId (Guid)

**Business Rules:**

- Creator or Attendee only
- Returns list of attendees with response status

**Output:** List\<EventAttendeeDto\>

- UserId, UserName, Email
- ResponseStatus, RespondedAt

---

## Value Objects

### EventTitle

- Max 200 characters
- Required

### DateTimeRange

- StartTime, EndTime
- Validation: EndTime > StartTime
- Overlap detection logic

---

## Enums

```csharp
public enum EventType 
{ 
    Meeting = 0, 
    Personal = 1, 
    Leave = 2, 
    TaskDeadline = 3 
}

public enum AttendeeResponseStatus 
{ 
    Pending = 0, 
    Accepted = 1, 
    Declined = 2, 
    Tentative = 3 
}

public enum LeaveType 
{ 
    Annual = 0, 
    Sick = 1, 
    Unpaid = 2 
}
```

---

## Database Schema

```sql
CREATE TABLE calendar.CalendarEvents (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    CreatorId UNIQUEIDENTIFIER NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(2000) NULL,
    StartTime DATETIME2 NOT NULL,
    EndTime DATETIME2 NOT NULL,
    EventType NVARCHAR(20) NOT NULL,
    Location NVARCHAR(200) NULL,
    IsAllDay BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_CalendarEvents_CreatorId (CreatorId),
    INDEX IX_CalendarEvents_StartTime (StartTime),
    INDEX IX_CalendarEvents_EndTime (EndTime),
    INDEX IX_CalendarEvents_EventType (EventType)
);

CREATE TABLE calendar.EventAttendees (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    EventId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    ResponseStatus NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    AddedAt DATETIME2 NOT NULL,
    RespondedAt DATETIME2 NULL,
    
    FOREIGN KEY (EventId) REFERENCES calendar.CalendarEvents(Id) ON DELETE CASCADE,
    INDEX IX_EventAttendees_EventId (EventId),
    INDEX IX_EventAttendees_UserId (UserId),
    UNIQUE (EventId, UserId)
);
```

---

## Integration Points

**Dependencies:**

- Users: Validate attendees exist and active

**Outgoing Events:**

- `CalendarEventCreatedDomainEvent` ? Notifications, AuditLog
- `CalendarEventUpdatedDomainEvent` ? Notifications (attendees), AuditLog
- `CalendarEventDeletedDomainEvent` ? Notifications (attendees), AuditLog
- `AttendeeAddedDomainEvent` ? Notifications, AuditLog
- `AttendeeRemovedDomainEvent` ? Notifications, AuditLog
- `LeaveMarkedDomainEvent` ? Notifications, AuditLog

**Consumed By:**

- Meetings: Creates calendar events when meeting scheduled
- Tasks: Optional deadline reminders

---

## Business Logic Highlights

### Overlap Detection

```csharp
// Checks if two time ranges overlap
public bool HasOverlapWith(DateTimeRange otherRange)
{
    return TimeRange.OverlapsWith(otherRange);
}
```

### Suggest Meeting Times Algorithm

1. Get all attendees' calendar events in date range
2. Identify busy slots for each attendee
3. Find free slots where all are available
4. Return top N suggestions

---

## Error Codes

- `CalendarEvent.NotFound` (404)
- `CalendarEvent.EventStarted` (400)
- `CalendarEvent.InvalidTimeRange` (400)
- `CalendarEvent.OverlapDetected` (409)
- `CalendarEvent.AttendeeAlreadyExists` (400)
- `CalendarEvent.AttendeeNotFound` (404)
- `CalendarEvent.CreatorAsAttendee` (400)
- `CalendarEvent.Forbidden` (403)

---

**Last Updated:** February 2026  
**Status:** Production Ready
