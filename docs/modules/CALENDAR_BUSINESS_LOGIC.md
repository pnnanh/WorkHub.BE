# CALENDAR MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Calendar events and scheduling  
**Schema:** `calendar`  
**Aggregate Roots:** CalendarEvent  
**Dependencies:** Users

---

## Domain Model

### CalendarEvent Aggregate
- CalendarEventId, CreatorId, EventTitle, Description
- DateTimeRange (StartTime, EndTime with validation)
- EventType (MEETING, PERSONAL, LEAVE, TASK_DEADLINE)
- Location, IsAllDay
- Attendees: Collection of EventAttendee (UserId, ResponseStatus)

**Business Rules:**
1. EndTime must be > StartTime
2. No overlap for same user (optional enforcement)
3. Attendees receive notifications
4. Creator controls event modifications
5. Attendees can update their response status

---

## Features (9 Endpoints)

### 1. Create Event
- **POST** `/api/v1/calendar/events`
- Validates time range, attendees
- Event: `CalendarEventCreatedDomainEvent`

### 2. Update Event
- **PUT** `/api/v1/calendar/events/{id}`
- Creator only
- Notifies attendees of changes
- Event: `CalendarEventUpdatedDomainEvent`

### 3. Delete Event
- **DELETE** `/api/v1/calendar/events/{id}`
- Creator only
- Soft delete, notifies attendees
- Event: `CalendarEventDeletedDomainEvent`

### 4. Add Attendee
- **POST** `/api/v1/calendar/events/{id}/attendees`
- Before event start only
- User not already attendee
- Event: `AttendeeAddedDomainEvent`

### 5. Remove Attendee
- **DELETE** `/api/v1/calendar/events/{id}/attendees/{userId}`
- Creator only, before event start
- Event: `AttendeeRemovedDomainEvent`

### 6. Get Calendar
- **GET** `/api/v1/calendar`
- Query params: StartDate, EndDate (max 3 months range)
- Returns user's events

### 7. Get Event Details
- **GET** `/api/v1/calendar/events/{id}`
- Returns event + attendees list
- Attendees only

### 8. Suggest Meeting Times
- **GET** `/api/v1/calendar/suggest-times`
- Query params: AttendeeIds[], Duration, DateRange
- Finds free slots for all attendees
- (Future implementation)

### 9. Mark Leave
- **POST** `/api/v1/calendar/leave`
- Creates LEAVE type event
- Blocks calendar
- Validates leave balance (future)
- Event: `LeaveMarkedDomainEvent`

---

## Database Schema

```sql
calendar.CalendarEvents (Id, CreatorId, Title, Description, StartTime, EndTime, EventType, Location, IsAllDay, CreatedAt, UpdatedAt)
calendar.EventAttendees (Id, EventId, UserId, ResponseStatus, AddedAt, RespondedAt)

INDEX IX_CalendarEvents_CreatorId
INDEX IX_CalendarEvents_StartTime
INDEX IX_CalendarEvents_EventType
INDEX IX_EventAttendees_EventId
INDEX IX_EventAttendees_UserId
```

---

## Event Types
- **MEETING:** Regular meeting
- **PERSONAL:** Personal appointment
- **LEAVE:** Time off/vacation
- **TASK_DEADLINE:** Linked to task due date

---

## Attendee Response Status
- **PENDING:** Invited, no response
- **ACCEPTED:** Confirmed attendance
- **DECLINED:** Won't attend
- **TENTATIVE:** Maybe attending

---

## Authorization
- Create: Authenticated users
- Update/Delete: Creator only
- Add/Remove Attendee: Creator only
- View: Event attendees or creator

---

## Key Validations
- EventTitle: Required, max 200 chars
- StartTime < EndTime: Required
- DateRange: Max 3 months for calendar query
- Attendees: Must exist as users

---

## Integration
- Outgoing: CalendarEventCreatedDomainEvent ? Meetings, Notifications
- Outgoing: CalendarEventUpdatedDomainEvent ? Meetings, Notifications
- Incoming: MeetingCreatedDomainEvent (creates calendar event)

**Last Updated:** January 2026  
**Status:** Production Ready
