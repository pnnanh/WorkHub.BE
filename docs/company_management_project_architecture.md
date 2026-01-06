# Company Management Software (WorkHub)

## Project Architecture Document

---

## 1. Project Overview

**Objective**  
Build a comprehensive company management system that integrates:
- User
- Organization
- Team
- Task
- Calendar
- Meeting
- Chat
- Notification
- File Storage
- Audit & Support utilities

---

## 2. Architecture

- **Architecture Style:** Modular Monolith
  - Independent modules
  - Easy to expand and later decouple into microservices

- **Design Principles:**
  - Clean Architecture
  - Domain-Driven Design (DDD)

---

## 3. Key Implementation Decisions (MVP)

| Area | Decision |
|---|---|
| Database | SQL Server (schema-per-module, DB-per-service ready) |
| Authentication | JWT (MVP) → IdentityServer (OAuth2/OIDC) |
| Authorization | Role-based (MVP), permission-based pre-designed |
| Mobile | React Native + Expo |
| Containerization | Docker |
| CI/CD | GitHub Actions |
| Caching | Redis |
| Communication | Domain Events |

---

## 4. MVP Module List

- Shared Kernel (Core)
- Auth Module
- User Module
- Organization Module
- Team Module
- Task Module
- Calendar Module
- Meeting Module
- Notification Module
- File Storage Module
- Chat Module
- Audit Log Module

---

## 5. Modular Structure

- Each module is a standalone class library
- Shared Kernel contains:
  - Base entities
  - Interfaces
  - Domain event base
- Modules communicate **only via interfaces and domain events**

---

## 6. Data Strategy

- **MVP:** Single SQL Server database
- Schema separated by domain module
- Ready for database-per-service migration

---

## 7. Cross-Module Communication

- Domain Events
- Outbox Pattern for consistency

**Example:**  
`TaskCreatedEvent` → Notification Module + Calendar Module

---

## 8. Caching Strategy

- Redis used for:
  - User sessions
  - Permission data
  - Organization structure
- Distributed caching for high-frequency reads

---

## 9. Module Responsibilities

### User Module
- Registration & Login (JWT)
- Profile management
- Password change
- Avatar
- User status

### Organization Module
- Company & department management
- Employee-to-department mapping

### Team Module
- Create teams
- Invite/remove members
- Team roles

### Task Module
- CRUD tasks
- Assignment & status
- Checklist
- Comments
- Attachments
- Reminders

### Calendar Module
- Personal & group calendars
- Leave blocks
- Events
- Task & meeting synchronization

### Meeting Module
- Create meetings
- Invitations
- Agenda & minutes
- Notifications

### Notification Module
- In-app notifications (SignalR)
- Email notifications (SMTP)

### File Storage Module
- Metadata in database
- Storage: Azure Blob / AWS S3 / Local

### Chat Module
- Real-time chat
- Team/project channels
- Message history
- Attachments

### Audit Log Module
- Track critical actions
- Who did what & when

---

## 10. Core & Supporting Modules

- Shared Kernel
- Permission Module (future RBAC foundation)

---

## 11. Technology Stack

- **Backend:** .NET 10, ASP.NET Core Web API
- **ORM:** EF Core + Migrations
- **Database:** SQL Server, Redis
- **Frontend (Web):** React + TypeScript
- **Mobile:** React Native + Expo
- **Real-time:** SignalR
- **Logging:** Serilog (File / Seq / ELK)
- **Monitoring:** Application Insights / Prometheus + Grafana
- **Storage:** Azure Blob / AWS S3 / Local
- **Messaging:** In-memory (MVP) → RabbitMQ / Azure Service Bus

---

## 12. Deployment & Infrastructure

### Environments
- **Development:** Docker Compose
- **Staging:** Azure Container Instances / Kubernetes
- **Production:** Kubernetes Cluster

### CI/CD Pipeline

```text
Build → Test → Security Scan → Dockerize → Deploy Staging → Approval → Deploy Production
```

### Secrets Management
- Azure Key Vault
- GitHub Secrets

---

## 13. Security

- Enforce HTTPS
- Secure JWT secrets & rotate refresh tokens
- Password hashing: Argon2id / Bcrypt
- FluentValidation for input validation
- Least Privilege Principle for DB access

---

## 14. Authentication & Authorization

### Authentication
- JWT with refresh token rotation
- Ready for OIDC / IdentityServer integration

### Authorization
- Role → Permission mapping
- Fine-grained permission-based authorization
- Claims Transformation

---

## 15. System Usage Scenario

### Project Lifecycle Example

**Characters:**
- Anna – Project Manager
- Bob – Team Lead
- Charlie – Developer
- David – QA Tester

#### Flow Overview
1. Project creation & team assignment
2. Task planning & reminders
3. Development & collaboration
4. Meetings & synchronization
5. Testing & completion
6. Reporting & audit trail

**Result:**
- Unified platform
- Transparent progress
- Seamless communication
- Full auditability

---

## 16. Clean Architecture Layers

1. **Presentation Layer**
   - React Web
   - React Native Mobile
   - REST APIs
   - SignalR Hubs

2. **Application Layer**
   - Use cases
   - DTOs & Commands (CQRS)
   - Domain event handlers

3. **Domain Layer**
   - Entities & Aggregates
   - Domain services
   - Domain events
   - Repository interfaces

4. **Infrastructure Layer**
   - EF Core & SQL Server
   - Redis
   - External services
   - Repository implementations

5. **Shared Kernel**
   - Common utilities
   - Base abstractions

**Dependency Rule:**

```
Presentation → Application → Domain ← Infrastructure
```


