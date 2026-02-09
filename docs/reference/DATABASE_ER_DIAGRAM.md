# WorkHub Database - Entity Relationship Diagram

This document contains visual representations of the database schema and relationships.

---

## ?? Complete ER Diagram (Mermaid)

```mermaid
erDiagram
    %% USERS MODULE
    Users {
        uniqueidentifier Id PK
        nvarchar Email UK
        nvarchar FirstName
        nvarchar LastName
        nvarchar PasswordHash
        nvarchar Status
        nvarchar PhoneNumber
        nvarchar Avatar
        nvarchar Bio
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    %% AUTH MODULE
    RefreshTokens {
        uniqueidentifier Id PK
        nvarchar Token UK
        uniqueidentifier UserId
        datetime2 ExpiresAt
        bit IsRevoked
        datetime2 CreatedAt
    }

    %% ORGANIZATION MODULE
    Organizations {
        uniqueidentifier Id PK
        nvarchar Name UK
        nvarchar Description
        nvarchar Industry
        nvarchar LogoUrl
        nvarchar Status
        uniqueidentifier CreatorId
        datetime2 CreatedAt
    }

    OrganizationMembers {
        uniqueidentifier Id PK
        uniqueidentifier OrganizationId FK
        uniqueidentifier UserId
        nvarchar Role
        datetime2 JoinedAt
    }

    %% TEAMS MODULE
    Teams {
        uniqueidentifier Id PK
        uniqueidentifier OrganizationId
        nvarchar Name
        nvarchar Description
        uniqueidentifier LeadId
        nvarchar Status
        datetime2 CreatedAt
    }

    TeamMembers {
        uniqueidentifier Id PK
        uniqueidentifier TeamId FK
        uniqueidentifier UserId
        nvarchar Role
        datetime2 JoinedAt
    }

    %% TASKS MODULE
    Tasks {
        uniqueidentifier Id PK
        uniqueidentifier OrganizationId
        uniqueidentifier TeamId
        nvarchar Title
        nvarchar Description
        nvarchar Status
        nvarchar Priority
        uniqueidentifier CreatorId
        uniqueidentifier AssigneeId
        datetime2 DueDate
        datetime2 CreatedAt
    }

    ChecklistItems {
        uniqueidentifier Id PK
        uniqueidentifier TaskId FK
        nvarchar Description
        bit IsCompleted
        int Order
        datetime2 CreatedAt
    }

    TaskComments {
        uniqueidentifier Id PK
        uniqueidentifier TaskId FK
        uniqueidentifier UserId
        nvarchar Content
        datetime2 CreatedAt
    }

    %% CALENDAR MODULE
    CalendarEvents {
        uniqueidentifier Id PK
        uniqueidentifier CreatorId
        nvarchar Title
        nvarchar Description
        datetime2 StartTime
        datetime2 EndTime
        nvarchar EventType
        nvarchar Location
        bit IsAllDay
        datetime2 CreatedAt
    }

    EventAttendees {
        uniqueidentifier Id PK
        uniqueidentifier EventId FK
        uniqueidentifier UserId
        nvarchar ResponseStatus
        datetime2 AddedAt
    }

    %% MEETINGS MODULE
    Meetings {
        uniqueidentifier Id PK
        uniqueidentifier OrganizerId
        nvarchar Title
        nvarchar Description
        datetime2 StartTime
        datetime2 EndTime
        nvarchar Status
        nvarchar Location
        nvarchar MeetingUrl
        nvarchar Minutes
        datetime2 CreatedAt
    }

    MeetingAttendees {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        uniqueidentifier UserId
        bit IsRequired
        nvarchar ResponseStatus
        datetime2 RespondedAt
    }

    AgendaItems {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        nvarchar Title
        nvarchar Description
        int DurationMinutes
        int Order
        datetime2 CreatedAt
    }

    ActionItems {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        nvarchar Description
        uniqueidentifier AssignedToId
        datetime2 DueDate
        datetime2 CreatedAt
    }

    %% CHAT MODULE
    ChatRooms {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Type
        uniqueidentifier CreatorId
        datetime2 CreatedAt
    }

    RoomMembers {
        uniqueidentifier Id PK
        uniqueidentifier ChatRoomId FK
        uniqueidentifier UserId
        nvarchar Role
        datetime2 JoinedAt
        uniqueidentifier LastReadMessageId
    }

    Messages {
        uniqueidentifier Id PK
        uniqueidentifier ChatRoomId FK
        uniqueidentifier SenderId
        nvarchar Content
        datetime2 SentAt
        bit IsEdited
        bit IsDeleted
    }

    MessageReactions {
        uniqueidentifier Id PK
        uniqueidentifier MessageId FK
        uniqueidentifier UserId
        nvarchar Reaction
        datetime2 CreatedAt
    }

    %% NOTIFICATIONS MODULE
    Notifications {
        uniqueidentifier Id PK
        uniqueidentifier UserId
        nvarchar Title
        nvarchar Message
        nvarchar Type
        nvarchar Priority
        uniqueidentifier SourceEntityId
        bit IsRead
        datetime2 CreatedAt
    }

    %% FILE STORAGE MODULE
    FileMetadata {
        uniqueidentifier Id PK
        nvarchar FileName
        nvarchar OriginalFileName
        nvarchar ContentType
        bigint Size
        nvarchar StoragePath
        uniqueidentifier UploadedBy
        nvarchar RelatedEntityType
        uniqueidentifier RelatedEntityId
        nvarchar AccessControl
        datetime2 UploadedAt
    }

    %% AUDIT LOG MODULE
    AuditLogs {
        uniqueidentifier Id PK
        uniqueidentifier UserId
        nvarchar EntityType
        uniqueidentifier EntityId
        nvarchar Action
        datetime2 Timestamp
        nvarchar Changes
        nvarchar IPAddress
    }

    %% RELATIONSHIPS

    %% Users as central hub (logical references)
    Users ||--o{ RefreshTokens : "has"
    Users ||--o{ Organizations : "creates"
    Users ||--o{ OrganizationMembers : "member of"
    Users ||--o{ Teams : "leads"
    Users ||--o{ TeamMembers : "member of"
    Users ||--o{ Tasks : "creates/assigned"
    Users ||--o{ TaskComments : "writes"
    Users ||--o{ CalendarEvents : "creates"
    Users ||--o{ EventAttendees : "attends"
    Users ||--o{ Meetings : "organizes"
    Users ||--o{ MeetingAttendees : "attends"
    Users ||--o{ ActionItems : "assigned"
    Users ||--o{ ChatRooms : "creates"
    Users ||--o{ RoomMembers : "member of"
    Users ||--o{ Messages : "sends"
    Users ||--o{ MessageReactions : "reacts"
    Users ||--o{ Notifications : "receives"
    Users ||--o{ FileMetadata : "uploads"
    Users ||--o{ AuditLogs : "performs actions"

    %% Organization hierarchy
    Organizations ||--o{ OrganizationMembers : "contains"
    Organizations ||--o{ Teams : "contains"

    %% Teams hierarchy
    Teams ||--o{ TeamMembers : "contains"
    Teams ||--o{ Tasks : "owns"

    %% Tasks aggregates
    Tasks ||--o{ ChecklistItems : "contains"
    Tasks ||--o{ TaskComments : "has"

    %% Calendar aggregates
    CalendarEvents ||--o{ EventAttendees : "has"

    %% Meetings aggregates
    Meetings ||--o{ MeetingAttendees : "has"
    Meetings ||--o{ AgendaItems : "has"
    Meetings ||--o{ ActionItems : "generates"

    %% Chat aggregates
    ChatRooms ||--o{ RoomMembers : "contains"
    ChatRooms ||--o{ Messages : "contains"
    Messages ||--o{ MessageReactions : "has"
```

---

## ??? Schema Architecture Diagram

```mermaid
graph TB
    subgraph "Core Identity"
        Users[users.Users<br/>Central User Registry]
        Auth[auth.RefreshTokens<br/>JWT Token Management]
    end

    subgraph "Organization Structure"
        Orgs[organization.Organizations<br/>Company Entities]
        OrgMembers[organization.OrganizationMembers<br/>Membership & Roles]
        Teams[teams.Teams<br/>Team Entities]
        TeamMembers[teams.TeamMembers<br/>Team Membership]
    end

    subgraph "Work Management"
        Tasks[tasks.Tasks<br/>Work Items]
        Checklist[tasks.ChecklistItems<br/>Subtasks]
        Comments[tasks.TaskComments<br/>Discussions]
    end

    subgraph "Scheduling"
        Calendar[calendar.CalendarEvents<br/>Events & Leave]
        CalAttendees[calendar.EventAttendees<br/>Event Participants]
        Meetings[meetings.Meetings<br/>Formal Meetings]
        MeetAttendees[meetings.MeetingAttendees<br/>Meeting Participants]
        Agenda[meetings.AgendaItems<br/>Meeting Structure]
        Actions[meetings.ActionItems<br/>Follow-ups]
    end

    subgraph "Communication"
        ChatRooms[chat.ChatRooms<br/>Conversation Spaces]
        RoomMembers[chat.RoomMembers<br/>Room Membership]
        Messages[chat.Messages<br/>Chat Messages]
        Reactions[chat.MessageReactions<br/>Message Reactions]
    end

    subgraph "Cross-Cutting"
        Notifications[notifications.Notifications<br/>User Alerts]
        Files[filestorage.FileMetadata<br/>File References]
        Audit[auditlog.AuditLogs<br/>Audit Trail]
    end

    %% Core connections
    Users --> Auth
    Users --> Orgs
    Users --> Notifications
    Users --> Files
    Users --> Audit

    %% Organization hierarchy
    Orgs --> OrgMembers
    Orgs --> Teams
    Teams --> TeamMembers
    Teams --> Tasks

    %% Work management
    Tasks --> Checklist
    Tasks --> Comments
    Users --> Tasks

    %% Scheduling
    Users --> Calendar
    Calendar --> CalAttendees
    Users --> Meetings
    Meetings --> MeetAttendees
    Meetings --> Agenda
    Meetings --> Actions

    %% Communication
    Users --> ChatRooms
    ChatRooms --> RoomMembers
    ChatRooms --> Messages
    Messages --> Reactions

    style Users fill:#4CAF50
    style Orgs fill:#2196F3
    style Teams fill:#2196F3
    style Tasks fill:#FF9800
    style Meetings fill:#9C27B0
    style ChatRooms fill:#F44336
    style Notifications fill:#FFC107
```

---

## ?? Data Flow Diagram

```mermaid
flowchart TD
    subgraph User_Actions["?? User Actions"]
        Login[Login/Authentication]
        CreateTask[Create Task]
        SendMsg[Send Message]
        ScheduleMeet[Schedule Meeting]
    end

    subgraph Core_Tables["?? Core Tables"]
        Users_DB[(users.Users)]
        Tokens_DB[(auth.RefreshTokens)]
    end

    subgraph Work_Flow["?? Work Management Flow"]
        Tasks_DB[(tasks.Tasks)]
        Checklist_DB[(tasks.ChecklistItems)]
        Comments_DB[(tasks.TaskComments)]
    end

    subgraph Communication_Flow["?? Communication Flow"]
        Rooms_DB[(chat.ChatRooms)]
        Messages_DB[(chat.Messages)]
        Reactions_DB[(chat.MessageReactions)]
    end

    subgraph Meeting_Flow["?? Meeting Flow"]
        Meetings_DB[(meetings.Meetings)]
        Attendees_DB[(meetings.MeetingAttendees)]
        Agenda_DB[(meetings.AgendaItems)]
    end

    subgraph Cross_Cutting["?? Cross-Cutting Concerns"]
        Notifications_DB[(notifications.Notifications)]
        Audit_DB[(auditlog.AuditLogs)]
        Files_DB[(filestorage.FileMetadata)]
    end

    %% Flows
    Login --> Users_DB
    Login --> Tokens_DB
    Login --> Audit_DB

    CreateTask --> Tasks_DB
    Tasks_DB --> Checklist_DB
    Tasks_DB --> Comments_DB
    CreateTask --> Notifications_DB
    CreateTask --> Audit_DB

    SendMsg --> Rooms_DB
    Rooms_DB --> Messages_DB
    Messages_DB --> Reactions_DB
    SendMsg --> Notifications_DB
    SendMsg --> Audit_DB

    ScheduleMeet --> Meetings_DB
    Meetings_DB --> Attendees_DB
    Meetings_DB --> Agenda_DB
    ScheduleMeet --> Notifications_DB
    ScheduleMeet --> Audit_DB

    Users_DB -.-> Work_Flow
    Users_DB -.-> Communication_Flow
    Users_DB -.-> Meeting_Flow
```

---

## ?? Module Dependency Graph

```mermaid
graph LR
    subgraph External["External Dependencies"]
        User[User Browser]
        API[WebAPI Gateway]
    end

    subgraph Core["Core Modules"]
        Users_M[Users Module]
        Auth_M[Auth Module]
    end

    subgraph Business["Business Modules"]
        Org_M[Organization Module]
        Teams_M[Teams Module]
        Tasks_M[Tasks Module]
        Calendar_M[Calendar Module]
        Meetings_M[Meetings Module]
        Chat_M[Chat Module]
    end

    subgraph Support["Support Modules"]
        Notif_M[Notifications Module]
        Files_M[FileStorage Module]
        Audit_M[AuditLog Module]
    end

    User --> API
    API --> Auth_M
    Auth_M --> Users_M

    Users_M --> Org_M
    Org_M --> Teams_M
    Teams_M --> Tasks_M

    Users_M --> Calendar_M
    Calendar_M --> Meetings_M

    Users_M --> Chat_M

    Tasks_M --> Notif_M
    Meetings_M --> Notif_M
    Chat_M --> Notif_M

    Tasks_M --> Files_M
    Meetings_M --> Files_M
    Chat_M --> Files_M

    Org_M --> Audit_M
    Teams_M --> Audit_M
    Tasks_M --> Audit_M
    Meetings_M --> Audit_M

    style Users_M fill:#4CAF50
    style Auth_M fill:#4CAF50
    style Org_M fill:#2196F3
    style Teams_M fill:#2196F3
    style Tasks_M fill:#FF9800
    style Meetings_M fill:#9C27B0
    style Chat_M fill:#F44336
    style Notif_M fill:#FFC107
    style Files_M fill:#00BCD4
    style Audit_M fill:#9E9E9E
```

---

## ?? Table Access Patterns

### High Frequency (Hot Tables)
```mermaid
graph TD
    subgraph Hot["?? Hot Tables - High Transaction Rate"]
        H1[chat.Messages<br/>Millions/day]
        H2[notifications.Notifications<br/>Thousands/hour]
        H3[auditlog.AuditLogs<br/>Thousands/hour]
        H4[auth.RefreshTokens<br/>Hundreds/minute]
    end

    style H1 fill:#ff5252
    style H2 fill:#ff7043
    style H3 fill:#ff8a65
    style H4 fill:#ffab91
```

### Medium Frequency (Warm Tables)
```mermaid
graph TD
    subgraph Warm["??? Warm Tables - Regular Updates"]
        W1[tasks.Tasks<br/>Hundreds/hour]
        W2[tasks.TaskComments<br/>Dozens/hour]
        W3[meetings.Meetings<br/>Dozens/hour]
        W4[calendar.CalendarEvents<br/>Dozens/hour]
    end

    style W1 fill:#ffd54f
    style W2 fill:#ffee58
    style W3 fill:#fff176
    style W4 fill:#fff59d
```

### Low Frequency (Cold Tables)
```mermaid
graph TD
    subgraph Cold["?? Cold Tables - Infrequent Updates"]
        C1[users.Users<br/>Few/day]
        C2[organization.Organizations<br/>Rare]
        C3[teams.Teams<br/>Few/week]
    end

    style C1 fill:#81c784
    style C2 fill:#a5d6a7
    style C3 fill:#c8e6c9
```

---

## ?? Security & Access Control

```mermaid
flowchart TB
    Request[Incoming Request]
    Auth{Authenticated?}
    RoleCheck{Check Roles}
    PermCheck{Check Permissions}
    OrgCheck{Org Member?}
    TeamCheck{Team Member?}
    ResourceAccess[Access Resource]
    Denied[403 Forbidden]

    Request --> Auth
    Auth -->|No| Denied
    Auth -->|Yes| RoleCheck
    RoleCheck -->|Admin| ResourceAccess
    RoleCheck -->|User| PermCheck
    PermCheck -->|Has Permission| OrgCheck
    PermCheck -->|No Permission| Denied
    OrgCheck -->|Yes| TeamCheck
    OrgCheck -->|No| Denied
    TeamCheck -->|Required & Yes| ResourceAccess
    TeamCheck -->|Not Required| ResourceAccess
    TeamCheck -->|Required & No| Denied

    style ResourceAccess fill:#4CAF50
    style Denied fill:#F44336
```

---

**Last Updated:** February 2026  
**Diagram Version:** 3.1.0  
**Tool:** Mermaid.js
