[![Review Assignment Due Date](https://classroom.github.com/assets/deadline-readme-button-22041afd0340ce965d47ae6ef1cefeee28c7c493a6346c4f15d667ab976d596c.svg)](https://classroom.github.com/a/qfnb4WW0)

# Global Logistics Management System (GLMS)

##  Project Overview
The **Global Logistics Management System (GLMS)** is a centralized, enterprise-grade web application built with **ASP.NET Core MVC**. It is designed to streamline and automate the core administrative and operational processes of a modern logistics and freight company. 

The system provides a secure, role-based platform for logistics administrators and their corporate clients to seamlessly manage onboarding, contractual agreements, and day-to-day service operations.

---

## The Core Flow

The architecture of GLMS is built around a strict relational flow to ensure accountability and structured data management. The system revolves around three primary entities: **Clients**, **Contracts**, and **Service Requests**.

### 1. Onboarding (Clients)
Everything begins with a Client. 
* **Administrators** use the system to register and manage client profiles (e.g., retailers, manufacturers, or distributors) who require freight and logistics services.
* **Clients** can securely log into their dedicated dashboards to view their specific logistics data, creating a transparent relationship.

### 2. Agreements (Contracts)
No operational work can begin without a formal agreement.
* Admins create **Contracts** and bind them to specific Clients.
* These contracts dictate the scope of work, including the **Service Level** (e.g., Priority Air Freight, Standard Sea Freight), the valid **Date Ranges**, and the current **Status** (Active, Pending, Expired).
* The dashboard proactively alerts administrators when contracts are nearing their expiration dates, preventing disruptions in service.

### 3. Operations (Service Requests)
Once an active contract is in place, the actual logistics work is tracked via **Service Requests**.
* A Service Request represents a specific logistical job or shipment (e.g., "Transport 50 pallets of electronics from Harbor to Warehouse").
* **Crucially**, every Service Request MUST be linked to a valid Contract. This ensures that operations are always financially and legally backed by an agreement.
* Service Requests track execution details, including financial estimates (supporting dual currencies like USD and ZAR) and live operational statuses (Pending, Completed, Cancelled).

---

## The Daily Workflow Loop
1. **Admin** logs in and registers a new **Client**.
2. **Admin** drafts and activates a **Contract** for that Client to establish the rules of engagement.
3. As shipments need to move, **Service Requests** are generated and tethered to the active Contract.
4. **Admins and Clients** monitor the command center dashboards to track active shipments, review pending costs, and manage expiring contracts.

## Technology Stack
* **Framework:** ASP.NET Core MVC (.NET 9)
* **Frontend:** Razor Views, Bootstrap 5, Custom CSS Variables (SaaS Glassmorphism UI)
* **Database:** Entity Framework Core (SQL Server / SQLite)
* **CI/CD:** GitHub Actions (Automated build and testing pipelines)

## Running the application

Below are concise, copy-pasteable commands for running the API and frontend during development from the VS Code integrated PowerShell terminal, and for running the whole stack with Docker Compose.

### Prerequisites
- .NET 9 SDK installed
- Docker Desktop installed (if using Docker)
- Run commands from the repository root (where `docker-compose.yml` lives)

### 1) Run API locally (quick, PowerShell)

Open the VS Code integrated terminal (PowerShell) and run:

```powershell
# temporary environment variable for this terminal session
$env:Jwt__Key = 'SuperSecretKey12345678901234567890123456789012'
$env:ASPNETCORE_ENVIRONMENT = 'Development'

# run API
dotnet run --project "GLMS.API/GLMS.API.csproj"
```

If you prefer persistent local secrets (recommended):

```powershell
cd GLMS.API
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "SuperSecretKey12345678901234567890123456789012"
cd ..

dotnet run --project "GLMS.API/GLMS.API.csproj"
```

### 2) Run Razor Pages frontend locally (separate terminal)

In a new terminal window (still in repo root):

```powershell
dotnet run --project "Global Logistics Management System/Global Logistics Management System.csproj"
```

The frontend will call the API using the base URL from `Global Logistics Management System/appsettings.json` (or environment overrides).

### 3) Run full stack with Docker Compose

1. Copy `.env.example` to `.env` and edit secure values (do not commit `.env`):

```powershell
Copy-Item .env.example .env
# then open .env in VS Code and set SA_PASSWORD and JWT_KEY
```

2. Build and start containers:

```powershell
docker-compose up -d --build
```

3. View logs (combined):

```powershell
docker-compose logs -f
# or API only
docker-compose logs -f glms-backend-api
```

4. Stop and remove containers and volumes:

```powershell
docker-compose down -v
```

Default service endpoints (when using compose mapping):
- API Swagger: `http://localhost:8080/swagger`
- Frontend (Razor Pages): `http://localhost:8081`
- SQL Server (external tools): `localhost:1433` (use SA credentials from `.env`)

### 4) Troubleshooting common issues

- Build/file locked because a running process is using the output files
  - Find and stop locking processes:

```powershell
# list dotnet processes
Get-Process -Name dotnet | Format-Table Id,ProcessName,StartTime
# stop a specific PID
taskkill /PID <pid> /F
```

- API fails with "JWT signing key is not configured": set `Jwt__Key` env var (see step 1) or add the key via `dotnet user-secrets`.
- Database migrations failing on first startup inside Docker: the API includes a retry loop for migrations; check `glms-backend-api` logs until migrations succeed.

### 5) Run tests

```powershell
dotnet test
```

### 6) Notes and security
- Do not commit real secrets to source control. Use `.env` locally (excluded by .gitignore) and use a secrets manager (GitHub Actions secrets, Azure Key Vault, etc.) for CI/production.
- Swagger is enabled in Development for convenience; disable in production if required.

If you want, I can add a `scripts/start-dev.ps1` helper to automate setting env vars and launching API + frontend in separate terminals. Tell me if you want that helper created
