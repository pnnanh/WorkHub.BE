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
2. Can start plus/minus 5 minutes from scheduled time
3. Only organizer can start/end meeting
4. Minutes can be added during or after meeting
5. Validates conflicts against Calendar and Meetings schedules before create/reschedule/add-attendee

---

## Features

### 1. Create Meeting

**Endpoint:** `POST /api/v1/meetings`

- Title, Description?, StartTime, EndTime, Location?, MeetingUrl?, AttendeeIds[], RequiredAttendees
- Validates organizer/attendee conflicts against Calendar and Meetings schedules
- Event: `MeetingCreatedDomainEvent`

### 2. Add Attendee

**Endpoint:** `POST /api/v1/meetings/{id}/attendees`

- Before start time
- Event: `AttendeeAddedDomainEvent`

### 3. Remove Attendee

**Endpoint:** `DELETE /api/v1/meetings/{id}/attendees/{userId}`

- Organizer only, before start time
- Event: `AttendeeRemovedDomainEvent`

### 4. Reschedule

**Endpoint:** `PUT /api/v1/meetings/{id}/reschedule`

- Organizer only
- Event: `MeetingRescheduledDomainEvent`

### 5. Cancel Meeting

**Endpoint:** `POST /api/v1/meetings/{id}/cancel`

- Organizer only, before start
- Status to CANCELLED
- Event: `MeetingCancelledDomainEvent`

### 6. Add Agenda Item

**Endpoint:** `POST /api/v1/meetings/{id}/agenda`

- Event: `AgendaItemAddedDomainEvent`

### 7. Update Agenda Item

**Endpoint:** `PUT /api/v1/meetings/{id}/agenda/{itemId}`

- Organizer only, before or during meeting
- Event: `AgendaItemUpdatedDomainEvent`

### 8. Delete Agenda Item

**Endpoint:** `DELETE /api/v1/meetings/{id}/agenda/{itemId}`

- Organizer only, before meeting start
- Event: `AgendaItemDeletedDomainEvent`

### 9. Start Meeting

**Endpoint:** `POST /api/v1/meetings/{id}/start`

- Status to IN_PROGRESS
- Event: `MeetingStartedDomainEvent`

### 10. End Meeting

**Endpoint:** `POST /api/v1/meetings/{id}/end`

- Status to COMPLETED
- Event: `MeetingEndedDomainEvent`

### 11. Add Minutes

**Endpoint:** `POST /api/v1/meetings/{id}/minutes`

- Event: `MinutesAddedDomainEvent`

### 12. Update Minutes

**Endpoint:** `PUT /api/v1/meetings/{id}/minutes`

- Event: `MinutesUpdatedDomainEvent`

### 13. Respond to Meeting

**Endpoint:** `PUT /api/v1/meetings/{id}/respond`

- Attendee only (not organizer)
- Response: Accepted, Declined, Tentative
- Event: `AttendeeRespondedDomainEvent`

### 14. Get Details

**Endpoint:** `GET /api/v1/meetings/{id}`

- Attendees only

### 15. List Meetings

**Endpoint:** `GET /api/v1/meetings`

- Filter: StartDateRange, Status
- Paginated

---

## Error Codes

- `Meeting.NotFound` (404)
- `Meeting.AlreadyStarted` (400)
- `Meeting.AlreadyCancelled` (400)
- `Meeting.Forbidden` (403)

---

**Last Updated:** February 2026
**Status:** Production Ready
