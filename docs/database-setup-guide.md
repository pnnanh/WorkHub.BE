# Database Setup Guide - SQL Server Required

## ?? Issue Detected: SQL Server Not Running

The migration script failed because SQL Server is not accessible at `localhost`.

---

## ? Solution Options

### Option 1: Install SQL Server LocalDB (Recommended for Development)

**SQL Server LocalDB** is a lightweight version perfect for development.

#### Step 1: Download & Install
```powershell
# Download SQL Server Express with LocalDB
# URL: https://go.microsoft.com/fwlink/?linkid=866658

# Or install via Chocolatey
choco install sql-server-express

# Or via winget
winget install Microsoft.SQLServer.2022.Express
```

#### Step 2: Verify Installation
```powershell
# Check if LocalDB is installed
sqllocaldb info

# Should show: MSSQLLocalDB
```

#### Step 3: Start LocalDB
```powershell
# Start LocalDB instance
sqllocaldb start MSSQLLocalDB

# Create instance if doesn't exist
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

#### Step 4: Update Connection String
**File:** `src/WebApi/appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True"
  }
}
```

#### Step 5: Run Migrations Again
```powershell
.\tools\apply-all-migrations.ps1
```

---

### Option 2: Install Full SQL Server Express

#### Step 1: Download & Install
Download from: https://www.microsoft.com/en-us/sql-server/sql-server-downloads

Choose: **SQL Server 2022 Express Edition**

During installation:
- ? Install Database Engine Services
- ? Use Windows Authentication (or set SQL Server authentication)
- ? Remember the instance name (usually: `localhost` or `localhost\SQLEXPRESS`)

#### Step 2: Enable TCP/IP (if needed)
```powershell
# Open SQL Server Configuration Manager
# Navigate to: SQL Server Network Configuration > Protocols for SQLEXPRESS
# Enable: TCP/IP
# Restart SQL Server Service
```

#### Step 3: Update Connection String
**File:** `src/WebApi/appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True"
  }
}
```

#### Step 4: Run Migrations
```powershell
.\tools\apply-all-migrations.ps1
```

---

### Option 3: Use Docker SQL Server (Cross-platform)

#### Step 1: Pull SQL Server Docker Image
```bash
docker pull mcr.microsoft.com/mssql/server:2022-latest
```

#### Step 2: Run SQL Server Container
```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Passw0rd" \
   -p 1433:1433 --name sql-server-workhub \
   -d mcr.microsoft.com/mssql/server:2022-latest
```

#### Step 3: Update Connection String
**File:** `src/WebApi/appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=WorkHub;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True"
  }
}
```

#### Step 4: Run Migrations
```powershell
.\tools\apply-all-migrations.ps1
```

---

### Option 4: Use Azure SQL Database (Cloud)

#### Step 1: Create Azure SQL Database
1. Go to Azure Portal
2. Create SQL Database
3. Note connection string

#### Step 2: Update Connection String
**File:** `src/WebApi/appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=tcp:yourserver.database.windows.net,1433;Database=WorkHub;User ID=yourusername;Password=yourpassword;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
  }
}
```

#### Step 3: Run Migrations
```powershell
.\tools\apply-all-migrations.ps1
```

---

## ?? Recommended Choice for You

**Option 1: SQL Server LocalDB** (Easiest for local development)

### Quick Install Steps:

1. **Install SQL Server Express:**
   ```powershell
   # Using winget (Windows Package Manager)
   winget install Microsoft.SQLServer.2022.Express
   
   # OR download from:
   # https://go.microsoft.com/fwlink/?linkid=866658
   ```

2. **Wait for installation to complete** (~5 minutes)

3. **Verify LocalDB:**
   ```powershell
   sqllocaldb info
   # Should show: MSSQLLocalDB
   ```

4. **Update appsettings.Development.json:**
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True"
     }
   }
   ```

5. **Run migrations:**
   ```powershell
   .\tools\apply-all-migrations.ps1
   ```

---

## ? After SQL Server is Running

Once SQL Server is accessible:

1. ? Run migration script successfully
2. ? Verify database created
3. ? Test API endpoints
4. ? Continue with Phase 1

---

## ?? Troubleshooting

### Check if SQL Server is Running

```powershell
# For LocalDB
sqllocaldb info MSSQLLocalDB

# For SQL Server Express
Get-Service -Name "MSSQL$SQLEXPRESS"

# Should show: Running
```

### Test Connection

```powershell
# Using sqlcmd
sqlcmd -S (localdb)\MSSQLLocalDB -Q "SELECT @@VERSION"

# OR for SQL Server Express
sqlcmd -S localhost\SQLEXPRESS -Q "SELECT @@VERSION"
```

### Common Issues

**Issue 1:** "LocalDB is not installed"
- **Solution:** Install SQL Server Express with LocalDB

**Issue 2:** "Server not found"
- **Solution:** Check connection string matches your SQL Server instance name

**Issue 3:** "Login failed"
- **Solution:** Verify authentication mode (Windows vs SQL Server)

**Issue 4:** "Named Pipes error"
- **Solution:** Enable TCP/IP in SQL Server Configuration Manager

---

## ?? Next Steps After Database Setup

1. ? SQL Server installed and running
2. ? Connection string updated
3. ? Migrations applied successfully
4. ? Database verified in SQL Server Management Studio (optional)
5. ? Ready to test authentication!

---

## ?? Fast Track (If you have SQL Server installed)

If you already have SQL Server installed, just:

1. **Update connection string** in `appsettings.Development.json`
2. **Run:** `.\tools\apply-all-migrations.ps1`
3. **Verify:** Check for "All migrations applied successfully!"

---

**Document Status:** BLOCKING ISSUE  
**Priority:** CRITICAL  
**Estimated Time:** 10-30 minutes (installation + configuration)
