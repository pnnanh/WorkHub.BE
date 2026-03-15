# WorkHub Backend â€” Code Review & Optimization Plan

> **NgÃ y láº­p:** 2025  
> **Branch:** `dev`  
> **Pháº¡m vi:** ToÃ n bá»™ solution (.NET 10, Modular Monolith)  
> **Tráº¡ng thÃ¡i:** Chá» implement â€” KHÃ”NG chá»‰nh sá»­a code trÆ°á»›c khi tá»«ng task Ä‘Æ°á»£c Ä‘Ã¡nh dáº¥u âœ…

---

## Má»¥c lá»¥c

1. [Tá»•ng quan kiáº¿n trÃºc](#1-tá»•ng-quan-kiáº¿n-trÃºc)
2. [Danh má»¥c váº¥n Ä‘á»](#2-danh-má»¥c-váº¥n-Ä‘á»)
   - [ðŸ”´ CRITICAL â€” Báº£o máº­t](#21-ðŸ”´-critical--báº£o-máº­t)
   - [ðŸ”´ CRITICAL â€” Correctness & Data Integrity](#22-ðŸ”´-critical--correctness--data-integrity)
   - [ðŸŸ  HIGH â€” Performance](#23-ðŸŸ -high--performance)
   - [ðŸŸ¡ MEDIUM â€” Kiáº¿n trÃºc & Maintainability](#24-ðŸŸ¡-medium--kiáº¿n-trÃºc--maintainability)
   - [ðŸ”µ LOW â€” Code Quality](#25-ðŸ”µ-low--code-quality)
3. [Káº¿ hoáº¡ch implement â€” 3 giai Ä‘oáº¡n](#3-káº¿-hoáº¡ch-implement--3-giai-Ä‘oáº¡n)
4. [Dependency map giá»¯a cÃ¡c fix](#4-dependency-map-giá»¯a-cÃ¡c-fix)
5. [Checklist theo file](#5-checklist-theo-file)

---

## 1. Tá»•ng quan kiáº¿n trÃºc

| Layer | Project | Pattern |
|---|---|---|
| API Gateway | `WebApi` | ASP.NET Core 10, Minimal Hosting |
| Module API | `*.API` (11 modules) | MVC Controllers + Module registration |
| Application | `*.Application` | CQRS (MediatR), FluentValidation |
| Domain | `*.Domain` | DDD â€” Aggregate, Entity, Value Object, Domain Event |
| Infrastructure | `*.Infrastructure` + `Infrastructure` | EF Core 10, Redis, RabbitMQ, S3 |
| Cross-cutting | `BuildingBlocks`, `SharedKernel` | Outbox, Idempotency, Result, CQRS base |
| Worker | `WorkHub.OutboxWorker` | BackgroundService, Outbox Processor |

**Kiáº¿n trÃºc tá»•ng thá»ƒ: tá»‘t.** Ãp dá»¥ng Ä‘Ãºng Modular Monolith + DDD + Transactional Outbox.  
CÃ¡c váº¥n Ä‘á» náº±m á»Ÿ **implementation details**, khÃ´ng pháº£i á»Ÿ kiáº¿n trÃºc tá»•ng thá»ƒ.

---

## 2. Danh má»¥c váº¥n Ä‘á»

### 2.1 ðŸ”´ CRITICAL â€” Báº£o máº­t

#### BUG-SEC-01 Â· JWT Secret key hardcoded trong `appsettings.json`
- **File:** `src/WebApi/appsettings.json` line 53
- **Chi tiáº¿t:**
  ```json
  "SecretKey": "YourSuperSecretKeyForJWTTokenGeneration12345678901234567890"
  ```
  Secret key commit vÃ o Git â†’ báº¥t ká»³ ai cÃ³ quyá»n Ä‘á»c repo Ä‘á»u cÃ³ thá»ƒ forge token.
- **Fix:** Chuyá»ƒn sang environment variable hoáº·c Azure Key Vault / AWS Secrets Manager.
  ```csharp
  // Program.cs â€” Ä‘á»c tá»« env var, throw sá»›m náº¿u thiáº¿u
  var secretKey = builder.Configuration["Jwt:SecretKey"]
      ?? throw new InvalidOperationException(
          "JWT SecretKey must be set via environment variable JWT__SecretKey");
  ```
  XoÃ¡ giÃ¡ trá»‹ máº·c Ä‘á»‹nh trong `appsettings.json`, chá»‰ giá»¯ `appsettings.Development.json`.
- **Priority:** Deploy blocker â€” fix ngay.

#### BUG-SEC-02 Â· Content-Security-Policy quÃ¡ lá»ng
- **File:** `src/WebApi/Middlewares/SecurityHeadersMiddleware.cs` line 28â€“29
- **Chi tiáº¿t:**
  ```
  script-src 'self' 'unsafe-inline' 'unsafe-eval'
  style-src  'self' 'unsafe-inline'
  ```
  `'unsafe-inline'` vÃ  `'unsafe-eval'` vÃ´ hiá»‡u hoÃ¡ CSP chá»‘ng XSS.
- **Fix:** Sá»­ dá»¥ng nonce-based CSP hoáº·c hash cho inline scripts. Náº¿u SPA gá»i API (khÃ´ng render HTML) thÃ¬ chá»‰ cáº§n default-src 'none'.

#### BUG-SEC-03 Â· CORS production dÃ¹ng placeholder domain
- **File:** `src/WebApi/Program.cs` lines 133â€“145
- **Chi tiáº¿t:**
  ```csharp
  .WithOrigins("https://workhub.example.com", ...)
  ```
  `example.com` lÃ  domain placeholder. Náº¿u deploy production sáº½ bá»‹ misconfigured CORS.
- **Fix:** Äá»c allowed origins tá»« configuration (khÃ´ng hardcode), thÃªm validation khi khá»Ÿi Ä‘á»™ng:
  ```csharp
  var allowedOrigins = builder.Configuration
      .GetSection("Cors:AllowedOrigins").Get<string[]>()
      ?? throw new InvalidOperationException("Cors:AllowedOrigins must be configured");
  ```

---

### 2.2 ðŸ”´ CRITICAL â€” Correctness & Data Integrity

#### BUG-COR-01 Â· Duplicate exception handler â€” hai handler xá»­ lÃ½ lá»—i song song
- **Files:** `src/WebApi/Filters/GlobalExceptionFilter.cs` + `src/WebApi/Middlewares/GlobalExceptionHandler.cs`
- **Chi tiáº¿t:**
  - `GlobalExceptionFilter` (`IAsyncExceptionFilter`) â€” Ä‘Äƒng kÃ½ qua `options.Filters.Add<GlobalExceptionFilter>()`
  - `GlobalExceptionHandler` (`IExceptionHandler`) â€” Ä‘Äƒng kÃ½ qua `services.AddExceptionHandler<GlobalExceptionHandler>()`
  - Cáº£ hai Ä‘ang active cÃ¹ng lÃºc. Vá»›i MVC controller exceptions, `GlobalExceptionFilter` cháº¡y trÆ°á»›c vÃ  set `ExceptionHandled = true`, nghÄ©a lÃ  `GlobalExceptionHandler` khÃ´ng bao giá» cháº¡y. Vá»›i non-MVC paths (GraphQL, minimal API), chá»‰ cÃ³ middleware cháº¡y.
  - **Káº¿t quáº£:** Response format khÃ´ng nháº¥t quÃ¡n; traceId logic bá»‹ láº·p; khÃ³ debug.
- **Fix:** Chá»n 1 strategy duy nháº¥t:
  - **Recommended:** Giá»¯ `GlobalExceptionHandler` (middleware, cover táº¥t cáº£ paths ká»ƒ cáº£ GraphQL). XoÃ¡ `GlobalExceptionFilter` khá»i `AddControllers`.

#### BUG-COR-02 Â· Race condition trong `MetricsService.RecordRequest`
- **File:** `src/Infrastructure/Observability/MetricsService.cs`
- **Chi tiáº¿t:**
  ```csharp
  var currentAvg = Interlocked.Read(ref metrics.AverageDurationMs);
  var count      = Interlocked.Read(ref metrics.RequestCount);     // count Ä‘Ã£ tÄƒng á»Ÿ trÃªn
  var newAvg     = ((currentAvg * (count - 1)) + durationMs) / count;
  Interlocked.Exchange(ref metrics.AverageDurationMs, (long)newAvg); // lost update
  ```
  ÄÃ¢y lÃ  read-modify-write khÃ´ng atomic â†’ concurrent requests ghi Ä‘Ã¨ nhau â†’ average sai.
- **Fix:** Sá»­ dá»¥ng `System.Diagnostics.Metrics` (Meter API .NET 8+) thay tháº¿ custom implementation, hoáº·c Ã­t nháº¥t dÃ¹ng `lock` cho compound update, hoáº·c accumulate sum + count rá»“i tÃ­nh avg khi query.

#### BUG-COR-03 Â· `OutboxInterceptor`: khÃ´ng cÃ³ retry khi `outboxContext.SaveChangesAsync` fails
- **File:** `src/BuildingBlocks/Persistence/OutboxInterceptor.cs` lines 89â€“96
- **Chi tiáº¿t:**
  Náº¿u save outbox messages tháº¥t báº¡i (transient DB error), exception sáº½ bubble up vÃ  rollback toÃ n bá»™ transaction cá»§a module context. Domain entity khÃ´ng Ä‘Æ°á»£c lÆ°u. Message bá»‹ máº¥t hoÃ n toÃ n.
- **Fix:** ThÃªm Polly retry policy hoáº·c dÃ¹ng `EnableRetryOnFailure` trÃªn outbox context factory (Ä‘Ã£ cÃ³ trÃªn WebApi nhÆ°ng thiáº¿u trÃªn factory trong interceptor path).

#### BUG-COR-04 Â· Thiáº¿u optimistic concurrency control trÃªn Aggregate
- **Files:** Táº¥t cáº£ `Task.cs`, `Organization.cs`, `Meeting.cs`, v.v.
- **Chi tiáº¿t:**
  KhÃ´ng cÃ³ `[Timestamp]` / `RowVersion` property â†’ hai concurrent request cÃ¹ng update sáº½ dáº«n Ä‘áº¿n **lost update** (last write wins silently).
- **Fix:** ThÃªm `RowVersion` vÃ o `AggregateRoot<TId>` base class vÃ  map trong EF:
  ```csharp
  // AggregateRoot.cs
  public byte[] RowVersion { get; private set; } = null!;
  
  // EF config
  modelBuilder.Entity<Task>().Property(t => t.RowVersion).IsRowVersion();
  ```

---

### 2.3 ðŸŸ  HIGH â€” Performance

#### PERF-01 Â· `IdempotencyFilter` Ä‘á»c toÃ n bá»™ request body vÃ o memory
- **File:** `src/WebApi/Filters/IdempotencyFilter.cs` lines 95â€“107
- **Chi tiáº¿t:**
  - Ãp dá»¥ng cho **táº¥t cáº£** POST/PUT/DELETE, ká»ƒ cáº£ file upload (limit 100 MB).
  - `StreamReader.ReadToEndAsync()` load toÃ n bá»™ body vÃ o `string` â†’ memory spike lá»›n.
  - SHA256 hash toÃ n bá»™ body â†’ CPU overhead.
- **Fix:**
  1. Skip idempotency cho `multipart/form-data` (file upload).
  2. Chá»‰ hash tá»‘i Ä‘a 64 KB Ä‘áº§u cá»§a body (Ä‘á»§ Ä‘á»ƒ phÃ¢n biá»‡t duplicate).
  3. Æ¯u tiÃªn dÃ¹ng `Idempotency-Key` header (client-driven) náº¿u cÃ³.

#### PERF-02 Â· `RedisCacheService.RemoveByPrefixAsync` â€” sequential delete thay vÃ¬ pipeline
- **File:** `src/Infrastructure/Caching/RedisCacheService.cs` lines 80â€“100
- **Chi tiáº¿t:**
  ```csharp
  foreach (var key in batch)
  {
      await RemoveAsync(key.ToString(), cancellationToken); // N network round-trips
  }
  ```
  Vá»›i 1000 keys: 1000 round-trips thay vÃ¬ 1 pipeline call.
- **Fix:** DÃ¹ng `IDatabase.KeyDeleteAsync(RedisKey[])` bulk delete:
  ```csharp
  var db = _connectionMultiplexer.GetDatabase();
  await db.KeyDeleteAsync(keys.ToArray());
  ```

#### PERF-03 Â· `TaskRepository.GetByIdAsync` â€” magic string Include & eager load unconditional
- **File:** `src/Modules/Tasks/Tasks.Infrastructure/Repositories/TaskRepository.cs` line 24
- **Chi tiáº¿t:**
  ```csharp
  .Include("_comments") // magic string, khÃ´ng compile-time safe
  ```
  - Má»i láº§n láº¥y task Ä‘á»u load toÃ n bá»™ comments (khÃ´ng pagination).
  - Magic string: typo khÃ´ng bá»‹ phÃ¡t hiá»‡n lÃºc compile, chá»‰ lá»—i lÃºc runtime.
- **Fix:** DÃ¹ng expression-based include; tÃ¡ch `GetByIdWithCommentsAsync` riÃªng khi cáº§n comments.

#### PERF-04 Â· `OutboxInterceptor` táº¡o new `DbContext` má»—i `SaveChanges`
- **File:** `src/BuildingBlocks/Persistence/OutboxInterceptor.cs`
- **Chi tiáº¿t:**
  Má»—i láº§n má»™t module context lÆ°u data â†’ táº¡o 1 `OutboxDbContext` má»›i qua factory â†’ má»Ÿ connection má»›i â†’ overhead khÃ´ng cáº§n thiáº¿t cho transactions nhá».
- **Ghi chÃº:** ÄÃ¢y lÃ  tradeoff cÃ³ chá»§ Ã½ Ä‘á»ƒ dÃ¹ng transaction chung. Cáº§n benchmark Ä‘á»ƒ quyáº¿t Ä‘á»‹nh cÃ³ optimize khÃ´ng.

#### PERF-05 Â· `await Task.CompletedTask` thá»«a cuá»‘i `RemoveByPrefixAsync`
- **File:** `src/Infrastructure/Caching/RedisCacheService.cs` line 100
- **Chi tiáº¿t:** `await Task.CompletedTask` á»Ÿ cuá»‘i method async lÃ  unnecessary overhead (táº¡o state machine thá»«a).
- **Fix:** XoÃ¡ dÃ²ng Ä‘Ã³; method Ä‘Ã£ lÃ  async.

---

### 2.4 ðŸŸ¡ MEDIUM â€” Kiáº¿n trÃºc & Maintainability

#### ARCH-01 Â· `Program.cs` â€” God file (480+ lines)
- **File:** `src/WebApi/Program.cs`
- **Chi tiáº¿t:**
  Má»™t file chá»©a: Kestrel config, Serilog, CORS, Auth, DB, Redis, SignalR, Rate Limiting, Session, Modules, GraphQL, Health Checks, Middleware pipeline â€” khÃ´ng thá»ƒ test tá»«ng pháº§n.
- **Fix:** TÃ¡ch thÃ nh extension methods theo nhÃ³m trÃ¡ch nhiá»‡m:
  ```
  src/WebApi/Extensions/
    â”œâ”€â”€ KestrelExtensions.cs
    â”œâ”€â”€ AuthenticationExtensions.cs
    â”œâ”€â”€ CorsExtensions.cs
    â”œâ”€â”€ DatabaseExtensions.cs
    â”œâ”€â”€ CachingExtensions.cs
    â”œâ”€â”€ GraphQLExtensions.cs
    â”œâ”€â”€ HealthCheckExtensions.cs
    â””â”€â”€ ModuleExtensions.cs
  ```

#### ARCH-02 Â· `Infrastructure.csproj` cÃ³ circular-style dependency tá»›i module Application layers
- **File:** `src/Infrastructure/Infrastructure.csproj`
- **Chi tiáº¿t:**
  ```xml
  <ProjectReference Include="..\Modules\Tasks\Tasks.Application\..." />
  <ProjectReference Include="..\Modules\Meetings\Meetings.Application\..." />
  ```
  Infrastructure (cross-cutting) khÃ´ng nÃªn biáº¿t vá» cá»¥ thá»ƒ tá»«ng module Application. ÄÃ¢y lÃ  ngÆ°á»£c dependency direction.
- **Fix:** Domain Event Handlers trong Infrastructure chá»‰ nÃªn depend vÃ o interface/abstraction tá»« `BuildingBlocks` hoáº·c `SharedKernel`, khÃ´ng pháº£i concrete application assembly.

#### ARCH-03 Â· `OutboxDbContext` Ä‘Äƒng kÃ½ hai láº§n trong `Program.cs`
- **File:** `src/WebApi/Program.cs` lines 164â€“180
- **Chi tiáº¿t:**
  ```csharp
  services.AddDbContextFactory<OutboxDbContext>(...); // Factory
  services.AddDbContext<OutboxDbContext>(...);         // Regular â€” khÃ´ng cÃ³ retry!
  ```
  - Regular DbContext thiáº¿u `EnableRetryOnFailure`.
  - Hai registrations gÃ¢y confusion vá» cÃ¡i nÃ o Ä‘Æ°á»£c inject.
  - Comment `// Also register regular DbContext for repositories` mÃ¢u thuáº«n vá»›i comment trong `InfrastructureModule.cs` nÃ³i ráº±ng OutboxDbContext Ä‘Æ°á»£c register á»Ÿ Program.cs.
- **Fix:** Chá»‰ giá»¯ Factory; táº¡o extension `AddOutboxDbContext()` Ä‘á»ƒ encapsulate.

#### ARCH-04 Â· `WorkHub.OutboxWorker` depend vÃ o táº¥t cáº£ 11 module Application assemblies
- **File:** `src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj`
- **Chi tiáº¿t:**
  Worker cáº§n load domain event handlers tá»« táº¥t cáº£ modules â†’ tight coupling. ThÃªm module má»›i pháº£i nhá»› cáº­p nháº­t Worker project.
- **Fix:** Táº¡o marker assembly scanning convention, hoáº·c dÃ¹ng plugin pattern Ä‘á»ƒ auto-discover handlers.

#### ARCH-05 Â· Duplicate service setup giá»¯a `WebApi/Program.cs` vÃ  `OutboxWorker/Program.cs`
- **Chi tiáº¿t:**
  Redis, Email, RabbitMQ Ä‘Æ°á»£c config Ä‘á»™c láº­p á»Ÿ cáº£ hai. Thay Ä‘á»•i á»Ÿ má»™t nÆ¡i dá»… quÃªn update nÆ¡i kia.
- **Fix:** TÃ¡ch shared infrastructure registration vÃ o `InfrastructureModule.AddWorkerServices()` vÃ  `InfrastructureModule.AddWebServices()` dÃ¹ng chung core logic.

---

### 2.5 ðŸ”µ LOW â€” Code Quality

#### QA-01 Â· `CachedQueryDecorator.ShouldCache()` dÃ¹ng Reflection
- **File:** `src/Infrastructure/Decorators/CachedQueryDecorator.cs`
- **Chi tiáº¿t:**
  ```csharp
  var isSuccessProperty = result.GetType().GetProperty("IsSuccess"); // Reflection má»—i request
  ```
- **Fix:** Táº¡o interface `IResult` vá»›i `bool IsSuccess` â†’ type-check khÃ´ng cáº§n reflection.

#### QA-02 Â· `TokenValidationMiddleware` parse JWT token thá»§ cÃ´ng
- **File:** `src/WebApi/Middlewares/TokenValidationMiddleware.cs`
- **Chi tiáº¿t:**
  JWT Ä‘Ã£ Ä‘Æ°á»£c parse bá»Ÿi `JwtBearer` middleware. `TokenValidationMiddleware` Ä‘á»c vÃ  parse láº¡i `JwtSecurityTokenHandler.ReadJwtToken(token)` â€” double parsing.
- **Fix:** Äá»c `iat` claim trá»±c tiáº¿p tá»« `context.User.Claims` thay vÃ¬ re-parse token.

#### QA-03 Â· `RedisCacheService.RemoveByPrefixAsync` swallow exception im láº·ng
- **File:** `src/Infrastructure/Caching/RedisCacheService.cs` lines 93â€“97
- **Chi tiáº¿t:**
  ```csharp
  catch (Exception)
  {
      // If Redis pattern deletion fails, continue without error
  }
  ```
  KhÃ´ng log, khÃ´ng metric â†’ cache inconsistency khÃ´ng bá»‹ phÃ¡t hiá»‡n.
- **Fix:** Ãt nháº¥t log warning vá»›i key count vÃ  exception type.

#### QA-04 Â· `OutboxInterceptor.GetCorrelationId()` luÃ´n táº¡o `Guid.NewGuid()`
- **File:** `src/BuildingBlocks/Persistence/OutboxInterceptor.cs` cuá»‘i file
- **Chi tiáº¿t:**
  ```csharp
  private static Guid? GetCorrelationId() => Guid.NewGuid(); // KhÃ´ng dÃ¹ng correlation tá»« request
  ```
  Correlation ID khÃ´ng Ä‘Æ°á»£c láº¥y tá»« HTTP context â†’ khÃ´ng trace Ä‘Æ°á»£c requestâ†’outbox message.
- **Fix:** Inject `IHttpContextAccessor` vÃ  Ä‘á»c `X-Correlation-ID` header tá»« request hiá»‡n táº¡i.

#### QA-05 Â· `GlobalExceptionFilter` map `UnauthorizedAccessException` â†’ 403 Forbidden thay vÃ¬ 401
- **File:** `src/WebApi/Filters/GlobalExceptionFilter.cs` line 38
- **Chi tiáº¿t:**
  ```csharp
  UnauthorizedAccessException ex => new ProblemDetails { Status = StatusCodes.Status403Forbidden, ...}
  ```
  `UnauthorizedAccessException` â†’ 403 (sai ngá»¯ nghÄ©a). 403 lÃ  Forbidden (authenticated nhÆ°ng khÃ´ng cÃ³ quyá»n), 401 lÃ  Unauthorized (chÆ°a authenticate). `UnauthorizedAccessException` thÆ°á»ng dÃ¹ng cho 401.
- **Fix:** Map rÃµ rÃ ng custom exception types (`ForbiddenException`, `UnauthorizedException`) thay vÃ¬ dÃ¹ng `UnauthorizedAccessException` cho cáº£ hai.

#### QA-06 Â· Missing `IDisposable` / health reconnection cho `IConnectionMultiplexer`
- **File:** `src/WebApi/Program.cs` lines 198â€“204
- **Chi tiáº¿t:**
  `ConnectionMultiplexer` Ä‘Æ°á»£c táº¡o synchronously trong DI factory; khÃ´ng cÃ³ `ConfigurationOptions.ReconnectRetryPolicy`.
- **Fix:** ThÃªm `ReconnectRetryPolicy` vÃ  handle `ConnectionFailed` event Ä‘á»ƒ log.

---

## 3. Káº¿ hoáº¡ch implement â€” 3 giai Ä‘oáº¡n

### NguyÃªn táº¯c thá»±c thi
- **Má»—i task = 1 PR riÃªng** (dá»… review, dá»… rollback).
- **KhÃ´ng implement task tiáº¿p theo** náº¿u task trÆ°á»›c chÆ°a pass CI.
- **Viáº¿t/cháº¡y test** sau má»—i fix Ä‘á»ƒ verify khÃ´ng regression.
- Thá»© tá»± Æ°u tiÃªn: Security â†’ Correctness â†’ Performance â†’ Architecture â†’ Quality.

---

### GIAI ÄOáº N 1: Critical Fixes (Tuáº§n 1â€“2)
> Má»¥c tiÃªu: Há»‡ thá»‘ng an toÃ n vÃ  Ä‘Ãºng trÆ°á»›c khi tá»‘i Æ°u.

| # | Task ID | MÃ´ táº£ | File(s) cáº§n sá»­a | Effort |
|---|---|---|---|---|
| 1.1 | BUG-SEC-01 | XoÃ¡ JWT secret khá»i appsettings, Ä‘á»c tá»« env var | `appsettings.json`, `Program.cs` | S |
| 1.2 | BUG-SEC-03 | Chuyá»ƒn CORS origins sang configuration vá»›i validation | `Program.cs` | S |
| 1.3 | BUG-COR-01 | XoÃ¡ `GlobalExceptionFilter`, chá»‰ dÃ¹ng `GlobalExceptionHandler` | `Program.cs`, xoÃ¡ `GlobalExceptionFilter.cs` | S |
| 1.4 | QA-05 | Fix `UnauthorizedAccessException` â†’ 403 sai | `GlobalExceptionFilter.cs` â†’ Ä‘Ã£ xoÃ¡ á»Ÿ 1.3; `GlobalExceptionHandler.cs` | XS |
| 1.5 | BUG-COR-02 | Fix race condition trong `MetricsService` | `MetricsService.cs` | M |
| 1.6 | BUG-COR-04 | ThÃªm `RowVersion` vÃ o `AggregateRoot` | `AggregateRoot.cs`, EF configs cá»§a má»—i module | L |

---

### GIAI ÄOáº N 2: Performance & Architecture (Tuáº§n 3â€“5)
> Má»¥c tiÃªu: Fix performance bugs vÃ  cáº£i thiá»‡n cáº¥u trÃºc.

| # | Task ID | MÃ´ táº£ | File(s) cáº§n sá»­a | Effort |
|---|---|---|---|---|
| 2.1 | PERF-01 | Fix `IdempotencyFilter`: skip multipart, limit hash size | `IdempotencyFilter.cs` | S |
| 2.2 | PERF-02 | Fix `RemoveByPrefixAsync`: dÃ¹ng bulk delete pipeline | `RedisCacheService.cs` | S |
| 2.3 | PERF-03 | Fix `TaskRepository.Include`: type-safe, split query | `TaskRepository.cs` | S |
| 2.4 | PERF-05 + QA-03 | XoÃ¡ `await Task.CompletedTask` thá»«a; thÃªm log cho swallowed exception | `RedisCacheService.cs` | XS |
| 2.5 | QA-04 | Fix `GetCorrelationId()` dÃ¹ng HTTP context | `OutboxInterceptor.cs` | S |
| 2.6 | QA-02 | Fix `TokenValidationMiddleware`: Ä‘á»c `iat` tá»« Claims thay vÃ¬ re-parse | `TokenValidationMiddleware.cs` | S |
| 2.7 | QA-01 | Fix `CachedQueryDecorator`: táº¡o `IResult` interface thay reflection | `CachedQueryDecorator.cs`, `BuildingBlocks/Result/` | M |
| 2.8 | ARCH-03 | Fix duplicate `OutboxDbContext` registration | `Program.cs` | S |
| 2.9 | ARCH-01 | TÃ¡ch `Program.cs` thÃ nh cÃ¡c extension method files | `Program.cs`, `Extensions/` (táº¡o má»›i) | L |

---

### GIAI ÄOáº N 3: Architecture & Observability (Tuáº§n 6â€“8)
> Má»¥c tiÃªu: Cáº£i thiá»‡n long-term maintainability.

| # | Task ID | MÃ´ táº£ | File(s) cáº§n sá»­a | Effort |
|---|---|---|---|---|
| 3.1 | BUG-COR-03 | ThÃªm retry policy cho OutboxInterceptor save | `OutboxInterceptor.cs` | M |
| 3.2 | BUG-SEC-02 | Tighten CSP header (nonce-based hoáº·c remove unsafe-*) | `SecurityHeadersMiddleware.cs` | M |
| 3.3 | ARCH-02 | Gá»¡ Infrastructure â†’ Module.Application circular dependency | `Infrastructure.csproj`, `InfrastructureModule.cs` | L |
| 3.4 | ARCH-04 | Auto-discover Outbox handlers (khÃ´ng liá»‡t kÃª thá»§ cÃ´ng) | `OutboxWorker/Program.cs` | M |
| 3.5 | ARCH-05 | TÃ¡ch shared infrastructure registration | `InfrastructureModule.cs`, `OutboxWorker/Program.cs` | M |
| 3.6 | QA-06 | ThÃªm Redis reconnection policy | `Program.cs` / `CachingExtensions.cs` | S |
| 3.7 | OBS-01 | ThÃªm OpenTelemetry (traces + metrics) thay tháº¿ custom MetricsService | `WebApi.csproj`, `Program.cs` | L |
| 3.8 | OBS-02 | ThÃªm missing Health Checks (read replica lag, circuit breaker) | `HealthChecks/` | M |

---

## 4. Dependency map giá»¯a cÃ¡c fix

```
BUG-SEC-01 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ [khÃ´ng dependency]
BUG-SEC-03 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ [khÃ´ng dependency]

BUG-COR-01 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â–º QA-05 (xá»­ lÃ½ cÃ¹ng lÃºc)

BUG-COR-04 (RowVersion)
    â””â”€â”€ cáº§n update EF migrations cá»§a má»—i module

ARCH-01 (tÃ¡ch Program.cs)
    â”œâ”€â”€ nÃªn lÃ m sau ARCH-03 (fix duplicate DB registration trÆ°á»›c)
    â””â”€â”€ nÃªn lÃ m sau BUG-SEC-03 (CORS config Ä‘Ãºng rá»“i má»›i tÃ¡ch)

ARCH-02 (Infrastructure circular dep)
    â””â”€â”€ áº£nh hÆ°á»Ÿng InfrastructureModule.cs â€” lÃ m sau ARCH-05

OBS-01 (OpenTelemetry)
    â””â”€â”€ thay tháº¿ MetricsService â†’ lÃ m sau BUG-COR-02 (fix race condition)
    â””â”€â”€ lÃ m sau ARCH-01 (Program.cs Ä‘Ã£ clean)
```

---

## 5. Checklist theo file

### `src/WebApi/Program.cs`
- [x] BUG-SEC-01: XoÃ¡ JWT secret hardcode
- [x] BUG-SEC-03: CORS origins tá»« config
- [x] BUG-COR-01: XoÃ¡ `GlobalExceptionFilter` registration
- [x] ARCH-03: Há»£p nháº¥t duplicate `OutboxDbContext` registration
- [x] ARCH-01: TÃ¡ch thÃ nh extension files

### `src/WebApi/Filters/GlobalExceptionFilter.cs`
- [x] BUG-COR-01: XoÃ¡ file (sau khi ARCH-01 hoÃ n thÃ nh)

### `src/WebApi/Middlewares/GlobalExceptionHandler.cs`
- [x] QA-05: Fix `UnauthorizedAccessException` â†’ 401, thÃªm `ForbiddenException` â†’ 403

### `src/WebApi/Middlewares/SecurityHeadersMiddleware.cs`
- [x] BUG-SEC-02: Tighten CSP

### `src/WebApi/Middlewares/TokenValidationMiddleware.cs`
- [x] QA-02: DÃ¹ng Claims thay vÃ¬ re-parse JWT

### `src/WebApi/Filters/IdempotencyFilter.cs`
- [x] PERF-01: Skip multipart, giá»›i háº¡n hash size

### `src/BuildingBlocks/Persistence/OutboxInterceptor.cs`
- [x] QA-04: Fix `GetCorrelationId()` dÃ¹ng `Activity.Current` (baggage)
- [x] BUG-COR-03: ThÃªm retry policy

### `src/BuildingBlocks/Domain/AggregateRoot.cs`
- [x] BUG-COR-04: ThÃªm `RowVersion` property

### `src/Infrastructure/Caching/RedisCacheService.cs`
- [x] PERF-02: Bulk delete thay sequential
- [x] PERF-05: XoÃ¡ `await Task.CompletedTask` thá»«a
- [x] QA-03: ThÃªm log cho swallowed exception

### `src/Infrastructure/Observability/MetricsService.cs`
- [x] BUG-COR-02: Fix race condition hoáº·c migrate sang Meter API

### `src/Infrastructure/Decorators/CachedQueryDecorator.cs`
- [x] QA-01: Thay reflection báº±ng interface

### `src/Infrastructure/InfrastructureModule.cs`
- [ ] ARCH-05: TÃ¡ch worker vs web registration

### `src/Infrastructure/Infrastructure.csproj`
- [ ] ARCH-02: Gá»¡ dependency tá»›i module Application projects

### `src/Modules/Tasks/Tasks.Infrastructure/Repositories/TaskRepository.cs`
- [x] PERF-03: Fix magic string Include, split query

### `src/WorkHub.OutboxWorker/Program.cs`
- [x] ARCH-04: Auto-discover handlers
- [ ] ARCH-05: DÃ¹ng shared infrastructure registration

### `src/WebApi/appsettings.json`
- [x] BUG-SEC-01: XoÃ¡ JWT SecretKey value
- [x] BUG-SEC-03: ThÃªm `Cors:AllowedOrigins` section

---

## Effort Legend

| Symbol | Ã nghÄ©a | Æ¯á»›c tÃ­nh thá»i gian |
|---|---|---|
| XS | Extra Small | < 30 phÃºt |
| S | Small | 30â€“90 phÃºt |
| M | Medium | 2â€“4 giá» |
| L | Large | 1â€“2 ngÃ y |

---

*File nÃ y lÃ  tÃ i liá»‡u sá»‘ng â€” cáº­p nháº­t checklist khi tá»«ng task hoÃ n thÃ nh.*

