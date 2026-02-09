# WorkHub Backend Documentation

**Welcome to WorkHub!** ??

**Version:** 3.2.0  
**Target Framework:** .NET 10  
**Architecture:** Modular Monolith | Clean Architecture | DDD  
**Last Updated:** February 2026

---

## ?? Start Here

### I'm a Complete Beginner
?? **[Quick Start Guide](./QUICK_START.md)** - Get running in 5 minutes!

### I'm a New Developer
?? **[Developer Guide](./DEVELOPER_GUIDE.md)** - Complete onboarding guide

### I'm Building a Frontend
?? **[API Reference](./API_REFERENCE.md)** - All REST & GraphQL endpoints

### I Want to Understand the Architecture
?? **[Architecture Overview](./architecture/OVERVIEW.md)** - Deep dive into design

---

## ?? Documentation Structure

```
docs/
??? ?? Essentials (Start Here)
?   ??? QUICK_START.md           # 5-minute setup
?   ??? DEVELOPER_GUIDE.md       # Complete dev guide
?   ??? API_REFERENCE.md         # All endpoints
?   ??? GETTING_STARTED.md       # Detailed setup
?   ??? CHANGELOG.md             # Version history
?
??? ??? architecture/
?   ??? OVERVIEW.md              # Architecture deep-dive
?   ??? PROJECT_STRUCTURE.md     # Complete folder structure  
?   ??? DECISIONS.md             # Architecture decisions (ADRs)
?
??? ?? guides/
?   ??? DEVELOPMENT.md           # Coding standards & patterns
?   ??? TESTING.md               # Testing strategy
?   ??? TROUBLESHOOTING.md       # Common issues & solutions
?   ??? AI_CODING.md             # AI-assisted development
?
??? ?? reference/
?   ??? CONFIGURATION.md         # All configuration options
?   ??? IMPLEMENTATION_STATUS.md # What's done, what's missing
?   ??? DATABASE.md              # Database schema & optimization
?   ??? GRAPHQL.md               # GraphQL implementation
?   ??? ADVANCED_FEATURES.md     # Outbox, caching, messaging
?
??? ?? modules/
    ??? AUTH_BUSINESS_LOGIC.md   # Authentication module
    ??? USERS_BUSINESS_LOGIC.md  # Users module
    ??? ... (9 more modules)
```

---

## ?? Learning Paths

### Path 1: Backend Developer (New to Project)
1. [Quick Start](./QUICK_START.md) - Get it running
2. [Developer Guide](./DEVELOPER_GUIDE.md) - Learn the basics
3. [Architecture Overview](./architecture/OVERVIEW.md) - Understand the design
4. [Development Guide](./guides/DEVELOPMENT.md) - Master the patterns
5. [Module Documentation](./modules/) - Dive into specific modules

### Path 2: Frontend Developer
1. [Quick Start](./QUICK_START.md) - Run the backend
2. [API Reference](./API_REFERENCE.md) - Explore endpoints
3. [GraphQL Guide](./reference/GRAPHQL.md) - Use GraphQL (optional)
4. [Module Documentation](./modules/) - Understand business logic

### Path 3: DevOps / Infrastructure
1. [Quick Start](./QUICK_START.md) - Basic setup
2. [Configuration Reference](./reference/CONFIGURATION.md) - All settings
3. [Database Guide](./reference/DATABASE.md) - Database setup & optimization
4. [Troubleshooting](./guides/TROUBLESHOOTING.md) - Common issues

### Path 4: AI-Assisted Development
1. [Developer Guide](./DEVELOPER_GUIDE.md) - Understand the codebase
2. [AI Coding Guide](./AI_AUTOCODING_GUIDE.md) - AI code generation rules
3. [Development Guide](./guides/DEVELOPMENT.md) - Patterns to follow

---

## ??? Quick Architecture Overview

```
???????????????????????????????????????????????????????????????
?                      WorkHub Backend                         ?
???????????????????????????????????????????????????????????????
?  WebApi (Host) + GraphQL + REST APIs                        ?
???????????????????????????????????????????????????????????????
?  11 Business Modules (Auth, Users, Org, Teams, Tasks, etc.) ?
???????????????????????????????????????????????????????????????
?  BuildingBlocks + SharedKernel + Infrastructure             ?
???????????????????????????????????????????????????????????????
?  WorkHub.OutboxWorker (Background Services)                 ?
???????????????????????????????????????????????????????????????
```

**Key Concepts:**
- **Modular Monolith** - Independent modules, single deployment
- **Clean Architecture** - Domain at the center, no framework dependencies
- **CQRS** - Separate read and write models
- **Event-Driven** - Modules communicate via domain events
- **GraphQL + REST** - Flexible and traditional APIs

---

## ?? Quick Start (TL;DR)

```bash
# 1. Clone
git clone https://github.com/pnnanh/WorkHub.git
cd WorkHub/WorkHub.BE

# 2. Restore
dotnet restore

# 3. Setup Database (SQL Server LocalDB)
sqllocaldb start MSSQLLocalDB
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi

# 4. Run
dotnet run --project src/WebApi

# 5. Open
# Swagger: https://localhost:7117/swagger
# GraphQL: https://localhost:7117/graphql
```

**Detailed setup:** See [Quick Start Guide](./QUICK_START.md)

---

## ?? API Endpoints

**Base URL:** `https://localhost:7117/api/v1`

| Module | Endpoints | Status |
|--------|-----------|--------|
| Auth | 8 | ? Complete |
| Users | 10 | ? Complete |
| Organizations | 12 | ?? 1 missing |
| Teams | 12 | ? Complete |
| Tasks | 25 | ?? 8 missing |
| Calendar | 12 | ?? 2 missing |
| Meetings | 20 | ?? 6 missing |
| Chat | 13 | ?? 6 missing |
| Notifications | 10 | ? Complete |
| FileStorage | 11 | ? Complete |
| AuditLog | 5 | ? Complete |

**Total:** 138 endpoints (~85% complete)

?? **Full details:** [API Reference](./API_REFERENCE.md)  
?? **Missing features:** [Implementation Status](./reference/IMPLEMENTATION_STATUS.md)

---

## ?? Need Help?

**Common Issues:**
- ?? [Troubleshooting Guide](./guides/TROUBLESHOOTING.md)
- ? [GitHub Issues](https://github.com/pnnanh/WorkHub/issues)

**Quick Links:**
- ?? [Configuration](./reference/CONFIGURATION.md)
- ??? [Database Setup](./reference/DATABASE.md)
- ?? [Testing](./guides/TESTING.md)

---

## ?? Project Stats

| Metric | Value |
|--------|-------|
| **Modules** | 11 business modules |
| **Endpoints** | 138 (REST + GraphQL) |
| **Architecture** | Clean Architecture + DDD |
| **Patterns** | CQRS, Outbox, Repository, Mediator |
| **Real-time** | SignalR (Chat, Notifications) |
| **Testing** | Unit, Integration, E2E |
| **Documentation** | 29 files (streamlined!) |

---

*Last Updated: February 2026 | Version 3.2.0*
