# CHAT MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Real-time messaging and collaboration  
**Schema:** `chat`  
**Aggregate Roots:** ChatRoom, Message  
**Dependencies:** Users module, Teams module

---

## Domain Model

### ChatRoom Aggregate

- **ID:** ChatRoomId (strongly-typed)
- **Properties:**
  - Name (string, required for GROUP)
  - Type (ChatRoomType: DIRECT, GROUP, CHANNEL)
  - CreatorId (Guid)
  - Members (collection of RoomMember entities)

**Business Rules:**

1. DIRECT: Exactly 2 members
2. GROUP: ?2 members, name required
3. CHANNEL: ?2 members, public visibility
4. Creator is admin
5. Cannot remove creator

### Message Aggregate

- **ID:** MessageId (strongly-typed)
- **Properties:**
  - RoomId, SenderId
  - Content (MessageContent value object, max 5000)
  - SentAt, IsEdited, EditedAt?, IsDeleted
  - Reactions (collection of MessageReaction entities)

**Business Rules:**

1. Sender must be room member
2. Edit within 1 hour only
3. Delete within 24 hours only
4. Soft delete (show "deleted" placeholder)
5. Content or attachment required

---

## Features

### 1. Create Room

**Endpoint:** `POST /api/v1/chat/rooms`

- Name?, Type, CreatorId, MemberIds[]
- Creator auto-added as admin
- Event: `ChatRoomCreatedDomainEvent`

### 2. Send Message

**Endpoint:** `POST /api/v1/chat/rooms/{roomId}/messages`

- Content, AttachmentIds?
- Max 5000 chars
- Real-time via SignalR
- Supports threaded replies via `ParentMessageId`
- Parent message must exist and belong to the same room
- Supports `@{userId}` mention parsing for room members
- Event: `MessageSentDomainEvent`

### 3. Edit Message

**Endpoint:** `PUT /api/v1/chat/messages/{id}`

- Sender only
- Within 1 hour
- Mark as edited
- Event: `MessageEditedDomainEvent`

### 4. Delete Message

**Endpoint:** `DELETE /api/v1/chat/messages/{id}`

- Sender only
- Within 24 hours
- Soft delete
- Event: `MessageDeletedDomainEvent`

### 5. React to Message

**Endpoint:** `POST /api/v1/chat/messages/{id}/react`

- Room member only
- Toggle reaction (add/remove)
- Event: `MessageReactedDomainEvent`
- Remove reaction also requires room membership validation

### 6. Add Member (GROUP only)

**Endpoint:** `POST /api/v1/chat/rooms/{id}/members`

- Admin/Creator only
- User not already member
- Event: `RoomMemberAddedDomainEvent`

### 7. Remove Member (GROUP only)

**Endpoint:** `DELETE /api/v1/chat/rooms/{id}/members/{userId}`

- Admin/Creator only
- Cannot remove creator
- Event: `RoomMemberRemovedDomainEvent`

### 8. Leave Room

**Endpoint:** `POST /api/v1/chat/rooms/{id}/leave`

- Cannot leave if creator (transfer first)
- Event: `MemberLeftRoomDomainEvent`

### 9. Get Message History

**Endpoint:** `GET /api/v1/chat/rooms/{roomId}/messages`

- Cursor-based pagination (BeforeMessageId)
- Reverse chronological
- Members only

### 10. Get Thread Replies

**Endpoint:** `GET /api/v1/chat/rooms/{roomId}/messages/{parentMessageId}/replies`

- Cursor-based pagination for reply chain
- Returns replies for a specific parent message

### 11. Pin Message

**Endpoint:** `POST /api/v1/chat/messages/{id}/pin`

- Adds pin metadata to message
- Requesting user must be a room member
- Event: `MessagePinnedDomainEvent`

### 12. Unpin Message

**Endpoint:** `DELETE /api/v1/chat/messages/{id}/pin`

- Clears pin metadata
- Requesting user must be a room member
- Event: `MessageUnpinnedDomainEvent`

### 13. Get Pinned Messages

**Endpoint:** `GET /api/v1/chat/rooms/{roomId}/pinned`

- Returns pinned non-deleted messages ordered by `PinnedAt`

### 14. Delete Room

**Endpoint:** `DELETE /api/v1/chat/rooms/{roomId}`

- Creator only
- Not allowed for direct chats
- Event: `ChatRoomDeletedDomainEvent`

### 15. Mute Room

**Endpoint:** `POST /api/v1/chat/rooms/{roomId}/mute`

- Per-user mute state
- Optional `MutedUntil`
- Event: `RoomMutedDomainEvent`

### 16. Unmute Room

**Endpoint:** `DELETE /api/v1/chat/rooms/{roomId}/mute`

- Clears per-user mute state
- Event: `RoomUnmutedDomainEvent`

### 17. Mention Notifications

- `@{userId}` in message content raises `UsersMentionedDomainEvent`

- Mentioned users receive targeted SignalR notification

### 18. Get Rooms

**Endpoint:** `GET /api/v1/chat/rooms`

- User's rooms only
- Include: Last message, unread count
- Paginated

### 19. Search Messages

**Endpoint:** `GET /api/v1/chat/rooms/{roomId}/search`

- Full-text search in room
- Paginated

### 20. Mark Read

**Endpoint:** `PUT /api/v1/chat/rooms/{id}/read`

- Update LastReadMessageId
- Event: `MessagesReadDomainEvent`

### 13. Transfer Room Creator

**Command:** `TransferRoomCreatorCommand`
**Endpoint:** `PUT /api/v1/chat/rooms/{id}/transfer-creator`

**Input:**

- RoomId (Guid)
- NewCreatorId (Guid)

**Business Rules:**

- Current Creator only
- GROUP or CHANNEL rooms only (not DIRECT)
- New creator must be room member
- New creator role changes to CREATOR
- Current creator role changes to ADMIN
- Cannot transfer to self

**Output:** Result (success/failure)

**Domain Events:**

- `RoomCreatorTransferredDomainEvent`

**Side Effects:**

- Notification sent to new creator
- AuditLog entry created

---

### 14. Promote/Demote Member

**Command:** `ChangeMemberRoleCommand`
**Endpoint:** `PUT /api/v1/chat/rooms/{id}/members/{userId}/role`

**Input:**

- RoomId, UserId
- NewRole (ADMIN or MEMBER)

**Business Rules:**

- Creator only
- Cannot change creator's role
- Cannot demote last admin (if creator absent)

**Output:** Result (success/failure)

**Domain Events:**

- `MemberRoleChangedDomainEvent`

---

## Child Entities

### RoomMember

- UserId, Role (CREATOR, ADMIN, MEMBER)
- JoinedAt, LastReadMessageId?, IsMuted, MutedUntil?

### MessageReaction

- UserId, Reaction (THUMBS_UP, HEART, LAUGH, etc.)
- CreatedAt

---

## Enums

```csharp
public enum ChatRoomType 
{ 
    Direct = 0, 
    Group = 1, 
    Channel = 2 
}

public enum RoomMemberRole 
{ 
    Creator = 0, 
    Admin = 1, 
    Member = 2 
}

public enum Reaction 
{ 
    ThumbsUp = 0, 
    Heart = 1, 
    Laugh = 2, 
    Wow = 3, 
    Sad = 4, 
    Angry = 5 
}
```

---

## Database Schema

```sql
CREATE TABLE chat.ChatRooms (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(100) NULL,
    Type NVARCHAR(20) NOT NULL,
    CreatorId UNIQUEIDENTIFIER NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    
    INDEX IX_ChatRooms_CreatorId (CreatorId),
    INDEX IX_ChatRooms_Type (Type)
);

CREATE TABLE chat.Messages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    RoomId UNIQUEIDENTIFIER NOT NULL,
    SenderId UNIQUEIDENTIFIER NOT NULL,
    Content NVARCHAR(5000) NOT NULL,
    SentAt DATETIME2 NOT NULL,
    IsEdited BIT NOT NULL DEFAULT 0,
    EditedAt DATETIME2 NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    DeletedAt DATETIME2 NULL,
    ParentMessageId UNIQUEIDENTIFIER NULL,
    ReplyCount INT NOT NULL DEFAULT 0,
    IsPinned BIT NOT NULL DEFAULT 0,
    PinnedById UNIQUEIDENTIFIER NULL,
    PinnedAt DATETIME2 NULL,
    
    FOREIGN KEY (RoomId) REFERENCES chat.ChatRooms(Id) ON DELETE CASCADE,
    INDEX IX_Messages_RoomId_SentAt (RoomId, SentAt DESC),
    INDEX IX_Messages_SenderId (SenderId)
);

CREATE TABLE chat.RoomMembers (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    RoomId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    JoinedAt DATETIME2 NOT NULL,
    LastReadMessageId UNIQUEIDENTIFIER NULL,
    IsMuted BIT NOT NULL DEFAULT 0,
    MutedUntil DATETIME2 NULL,
    
    FOREIGN KEY (RoomId) REFERENCES chat.ChatRooms(Id) ON DELETE CASCADE,
    UNIQUE (RoomId, UserId)
);

CREATE TABLE chat.MessageReactions (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    MessageId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Reaction NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    
    FOREIGN KEY (MessageId) REFERENCES chat.Messages(Id) ON DELETE CASCADE,
    UNIQUE (MessageId, UserId, Reaction)
);
```

---

## Real-Time (SignalR)

### Hub: ChatHub (`/hubs/chat`)

**Methods:**

- `SendMessage(roomId, content)` ? Broadcast to room members
- `TypingIndicator(roomId, isTyping)` ? Notify typing status
- `JoinRoom(roomId)` ? Subscribe to room updates
- `LeaveRoom(roomId)` ? Unsubscribe

**Events:**

- `ReceiveMessage` - New message broadcast
- `MessageEdited` - Edit notification
- `MessageDeleted` - Delete notification
- `UserTyping` - Typing indicator
- `MessageReaction` - New reaction

---

## Integration Points

**Outgoing Events:**

- `MessageSentDomainEvent` ? Notifications (if mentioned), AuditLog
- `MessageEditedDomainEvent` ? AuditLog
- `MessageDeletedDomainEvent` ? AuditLog
- `RoomMemberAddedDomainEvent` ? Notifications, AuditLog

---

## Access Control

| Action | Creator | Admin | Member | Non-Member |
| ------ | ------- | ----- | ------ | ---------- |
| Send Message | ? | ? | ? | ? |
| Edit Own Message | ? | ? | ? | ? |
| Delete Own Message | ? | ? | ? | ? |
| Add Member | ? | ? | ? | ? |
| Remove Member | ? | ? | ? | ? |
| View History | ? | ? | ? | ? |

---

## Error Codes

- `ChatRoom.NotFound` (404)
- `Message.NotFound` (404)
- `Chat.NotMember` (403)
- `Chat.EditTimeExpired` (400)
- `Chat.DeleteTimeExpired` (400)
- `Chat.MemberAlreadyExists` (400)
- `Chat.CannotRemoveCreator` (400)
- `Chat.CannotLeaveAsCreator` (400)

---

**Last Updated:** February 2026  
**Status:** Production Ready
