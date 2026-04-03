# 🐳 Hướng Dẫn Chạy WorkHub Backend với Docker

Hướng dẫn chi tiết từng bước cho người mới bắt đầu.

---

## 📋 Bước 0: Kiểm Tra Điều Kiện Tiên Quyết

Trước khi bắt đầu, bạn cần cài đặt:

### 1️⃣ Docker Desktop
- **Tải về**: https://www.docker.com/products/docker-desktop
- **Cài đặt**: Chọn "Install" và làm theo hướng dẫn
- **Khởi động**: Sau khi cài xong, mở Docker Desktop (từ Start Menu)
- **Chờ khởi động**: Docker Desktop mất khoảng 1-2 phút để khởi động. Chờ icon trên taskbar không còn loading

**Kiểm tra Docker đã cài thành công:**
```powershell
docker --version
docker run hello-world
```

Nếu thấy dòng "Hello from Docker!" → Cài đặt thành công ✅

### 2️⃣ .NET 10 SDK
- **Tải về**: https://dotnet.microsoft.com/download/dotnet/10.0
- **Cài đặt**: Chọn "Run" hoặc cài offline

**Kiểm tra .NET đã cài:**
```powershell
dotnet --version
```

Phải thấy `10.0.x` trở lên

### 3️⃣ Visual Studio Code hoặc IDE khác (tùy chọn)
- Dùng để xem logs, chỉnh sửa config nếu cần

### 4️⃣ mkcert (khuyến nghị cho profile HTTPS local)
- Cài `mkcert` để tạo certificate local tin cậy cho trình duyệt.
- Windows (Chocolatey):

```powershell
choco install mkcert
```

- Tạo cert local tại thư mục project:

```powershell
cd C:\MyProject\WorkHub\WorkHub.BE
mkcert -install
mkcert -cert-file .\certs\localhost.pem -key-file .\certs\localhost-key.pem localhost 127.0.0.1 ::1
```

---

## 🔐 Chế Độ Prod-like HTTPS (Reverse Proxy + Local Cert)

Project đã có sẵn profile `docker-compose.prodlike.yml` dùng Nginx reverse proxy để expose HTTPS cổng `443`.

### Chạy profile HTTPS

```powershell
cd C:\MyProject\WorkHub\WorkHub.BE
docker compose -f docker-compose.yml -f docker-compose.prodlike.yml up -d --build webapi reverse-proxy
```

### Kiểm tra

```powershell
docker compose -f docker-compose.yml -f docker-compose.prodlike.yml ps
```

### URL dùng cho FE khi chạy prod-like

```text
https://localhost
```

Ví dụ login endpoint:

```text
https://localhost/api/v1/auth/login
```

Lưu ý: endpoint login là `POST` (không mở trực tiếp trên browser như trang web).

---

## 🚀 Bước 1: Mở Terminal và Di Chuyển Vào Thư Mục Project

```powershell
# Mở PowerShell
# (Nhấn tổ hợp Win + X, chọn "Windows PowerShell")

# Chuyển vào thư mục project
cd C:\MyProject\WorkHub\WorkHub.BE

# Kiểm tra xem đã vào đúng thư mục chưa
# (Phải thấy file "docker-compose.yml" và thư mục "src")
ls | grep docker-compose.yml
ls | grep src
```

**Kết quả mong muốn:**
```
Mode                 LastWriteTime         Length Name
----                 -------                ----- ----
-a----         3/29/2026   10:00 AM           5000 docker-compose.yml
d----          3/29/2026   10:00 AM              src
```

---

## 🔧 Bước 2: Khởi Động Các Services (Database, Cache, Message Broker)

Lệnh này sẽ tải hình ảnh Docker và khởi động tất cả các services cần thiết:
- SQL Server (Database)
- Redis (Cache)
- RabbitMQ (Message Broker)
- Elasticsearch (Search - tùy chọn)
- Redis Commander (UI quản lý Redis)
- Adminer (UI quản lý Database)

```powershell
docker compose up -d
```

**Giải thích:**
- `up` = khởi động các services
- `-d` = chạy ở chế độ background (không chiếm Terminal)

**Kết quả mong muốn:**
```
[+] Building 0.1s (0/0)
[+] Creating network workhub-network
[+] Creating workhub-sqlserver   ... done
[+] Creating workhub-redis       ... done
[+] Creating workhub-rabbitmq    ... done
[+] Creating workhub-elasticsearch ... done
[+] Creating workhub-redis-ui    ... done
[+] Creating workhub-adminer     ... done
```

---

## ⏳ Bước 3: Chờ Database Khởi Động Hoàn Toàn

Sau khi chạy `docker compose up -d`, các containers bắt đầu khởi động. **SQL Server mất khoảng 30-40 giây** để sẵn sàng.

**Kiểm tra status:**
```powershell
docker compose ps
```

**Kết quả mong muốn:**
```
NAME                    IMAGE                              COMMAND                  SERVICE             STATUS          PORTS
workhub-sqlserver       mcr.microsoft.com/mssql/server     "/opt/mssql/bin/non-..."  sqlserver           Up 35s (healthy)   0.0.0.0:1433->1433/tcp
workhub-redis           redis:7-alpine                     "redis-server --appe..."  redis               Up 35s (healthy)   0.0.0.0:6379->6379/tcp
workhub-rabbitmq        rabbitmq:3-management-alpine       "rabbitmq-server"        rabbitmq            Up 35s (healthy)   0.0.0.0:5672->5672/tcp, 0.0.0.0:15672->15672/tcp
workhub-elasticsearch   docker.elastic.co/elasticsearch... "/bin/tini -- /usr/l..."  elasticsearch       Up 35s (healthy)   0.0.0.0:9200->9200/tcp, 0.0.0.0:9300:9300
workhub-redis-ui        rediscommander/redis-commander    "node /redis-command..."  redis-commander     Up 35s             0.0.0.0:8081->8081/tcp
workhub-adminer         adminer:latest                     "entrypoint.sh apache2..."  adminer             Up 35s             0.0.0.0:8080->8080/tcp
```

**Chờ cho đến khi tất cả `STATUS` hiển thị `Up ... (healthy)`**

---

## 🔨 Bước 4: Build Docker Images cho WebApi và OutboxWorker

Bây giờ sẽ build hình ảnh Docker cho ứng dụng .NET:

```powershell
docker compose build
```

**Giải thích:**
- Lệnh này sẽ đọc `Dockerfile` và xây dựng 2 images:
  - `webapi` - ứng dụng chính
  - `outbox-worker` - service xử lý background

**Expect: Mất khoảng 3-5 phút** (tùy vào tốc độ mạng và CPU máy)

**Kết quả mong muốn:**
```
[+] Building 180.5s (95/95) FINISHED
 => => writing image sha256:abc123...
 => => naming to workhub-webapi:latest
 => => writing image sha256:def456...
 => => naming to workhub-outbox-worker:latest
```

---

## 🚀 Bước 5: Khởi Động WebApi và OutboxWorker

Sau khi build xong, khởi động 2 services này:

```powershell
docker compose up -d webapi outbox-worker
```

**Chờ 10-15 giây** để các services khởi động.

**Kiểm tra:**
```powershell
docker compose ps
```

**Kết quả mong muốn:**
```
NAME                    STATUS
workhub-sqlserver       Up 2 minutes (healthy)
workhub-redis           Up 2 minutes (healthy)
workhub-rabbitmq        Up 2 minutes (healthy)
workhub-webapi          Up 45s (healthy)          0.0.0.0:5000->5000/tcp
workhub-outbox-worker   Up 45s
```

**Chú ý:** `webapi` phải show `(healthy)` với port `5000` visible.

---

## ✅ Bước 6: Chạy Database Migrations

Ứng dụng cần tạo các bảng trong database. Do container `workhub-webapi` là image runtime nên **không có .NET SDK** và **không chạy được `dotnet ef` bên trong container**.

Hãy chạy migrations từ máy host bằng script có sẵn:

```powershell
.\tools\apply-all-migrations.ps1
```

**Giải thích:**

- Script này chạy `dotnet ef` trên máy của bạn
- Database vẫn là SQL Server trong Docker tại `localhost:1433`
- Script sẽ apply migrations cho tất cả modules

**Nếu máy báo chưa có `dotnet ef`:**

```powershell
dotnet tool install --global dotnet-ef
```

Sau đó đóng mở lại PowerShell rồi chạy lại:

```powershell
.\tools\apply-all-migrations.ps1
```

**Kết quả mong muốn:**

```
Build started...
Build succeeded.
Done. 0 migrations pending.
```

Hoặc nếu có migrations chưa được apply:
```
Build started...
Build succeeded.
Applying migration '202501010000000_Initial'.
...
Done. 3 migrations pending applied.
```

---

## 🎉 Bước 7: Kiểm Tra API Đã Chạy

Mở trình duyệt và truy cập các URLs sau:

### 1. Health Check
```
http://localhost:5000/health
```

**Kết quả mong muốn:**
```json
{
  "status": "Healthy",
  "timestamp": "2026-03-29T10:00:00Z"
}
```

### 2. API Docs (Swagger)
```
http://localhost:5000/swagger
```

**Kết quả mong muốn (hiện tại):** Có thể trả `404` vì Swagger chỉ bật ở Development mode.

Nếu cần bật Swagger khi chạy Docker local, đổi biến môi trường của service `webapi` trong [docker-compose.yml](docker-compose.yml):

```yaml
ASPNETCORE_ENVIRONMENT=Development
```

Rồi chạy lại:

```powershell
docker compose up -d --build webapi
```

### 3. GraphQL Playground (tùy chọn)
```
http://localhost:5000/graphql
```

**Kết quả mong muốn (hiện tại):** Có thể trả `401` vì endpoint GraphQL yêu cầu đăng nhập (`RequireAuthorization`).

Điều này là bình thường. Để test GraphQL, cần lấy JWT token trước rồi gửi header:

```http
Authorization: Bearer <your-token>
```

---

## 📊 Bước 8: Truy Cập Các UI Management Tools (Tùy Chọn)

Các tools này giúp bạn quản lý dữ liệu:

### 1. Adminer (Quản lý SQL Server)
```
http://localhost:8080

Server: workhub-sqlserver
Username: sa
Password: ChangeMe_Secure_Password_Here!  (hoặc xem .env.production)
Database: WorkHub
```

### 2. Redis Commander (Quản lý Redis Cache)
```
http://localhost:8081
```

### 3. RabbitMQ Management (Quản lý Message Broker)
```
http://localhost:15672

Username: workhub
Password: ChangeMe_Secure_Password_Here!  (hoặc xem .env.production)
```

---

## 🔍 Bước 9: Xem Logs (Debug nếu có lỗi)

### Xem logs WebApi:
```powershell
docker compose logs -f webapi
```

### Xem logs OutboxWorker:
```powershell
docker compose logs webapi outbox-worker
```

### Xem logs tất cả services:
```powershell
docker compose logs -f
```

**Giải thích:**
- `-f` = follow mode (liên tục cập nhật logs mới)
- Nhấn `Ctrl + C` để thoát

---

## 🛑 Bước 10: Dừng Tất Cả Services

Khi muốn dừng chương trình:

```powershell
# Dừng mà giữ lại dữ liệu
docker compose down

# Dừng và xóa tất cả (bao gồm dữ liệu volumes)
docker compose down -v
```

---

## 📝 Các Lệnh Thường Dùng

```powershell
# Khởi động tất cả
docker compose up -d

# Xem trạng thái
docker compose ps

# Xem logs
docker compose logs -f webapi

# Vào terminal container (debug)
docker exec -it workhub-webapi bash

# Chạy một lệnh trong container
docker exec workhub-webapi dotnet user-secrets list

# Dừng tất cả
docker compose down

# Xóa tất cả (bao gồm dữ liệu)
docker compose down -v

# Build lại (nếu code thay đổi)
docker compose build

# Khởi động lại một service
docker compose restart webapi
```

---

## ⚠️ Xử Lý Sự Cố Thường Gặp

### 1. "Docker daemon is not running"
**Giải pháp:**
- Mở Docker Desktop từ Start Menu
- Chờ icon Docker trên taskbar không còn loading

### 2. "Port 5000 is already in use"
**Giải pháp:**
```powershell
# Tìm process dùng port 5000
netstat -ano | findstr :5000

# Kill process (thay PID là số hiện lên)
taskkill /PID <PID> /F

# Hoặc chỉnh port trong docker-compose.yml
# Thay "5000:5000" thành "5001:5000"
```

### 3. "SQL Server is not responding"
**Giải pháp:**
```powershell
# Chờ thêm thời gian
docker compose ps
# Chờ cho đến khi status = "healthy"

# Hoặc khởi động lại
docker compose restart sqlserver
```

### 4. "Build failed"
**Giải pháp:**
```powershell
# Xóa cache build cũ
docker compose build --no-cache

# Hoặc xem logs chi tiết
docker compose build 2>&1 | tail -50
```

### 5. Migrations không chạy
**Giải pháp:**
```powershell
# Kiểm tra container đang chạy
docker compose ps

# Chạy migration thủ công
docker exec workhub-webapi dotnet ef database update --verbose

# Hoặc vào container bash
docker exec -it workhub-webapi bash
cd /app
dotnet ef database update
```

---

## 🎯 Tóm Tắt Quy Trình

```
1. Mở Terminal → cd C:\MyProject\WorkHub\WorkHub.BE
2. docker compose up -d                    # Khởi động infrastructure
3. Chờ 30-40 giây                          # SQL Server khởi động
4. docker compose build                     # Build WebApi + OutboxWorker
5. docker compose up -d webapi outbox-worker  # Khởi động app
6. .\tools\apply-all-migrations.ps1        # Tạo tables từ máy host
7. Truy cập http://localhost:5000/health  # Kiểm tra API
8. Truy cập http://localhost:5000/swagger # Xem API docs
```

Thế là xong! 🎉

---

## 📞 Cần Giúp Đỡ?

- Xem logs: `docker compose logs -f webapi`
- Kiểm tra container: `docker compose ps`
- Đọc full DEVELOPMENT.md: `/docs/DEVELOPMENT.md`
