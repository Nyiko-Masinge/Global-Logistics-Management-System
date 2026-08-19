# Technical Reflection Report: Decoupling GLMS into Service-Oriented Architecture (SOA)

**Student Name:** Nyiko Masinge  
**Student Number:** ST10434307  
**Module Code:** PROG7311 (Advanced Web Development)  
**Project Part:** Part 3 (SOA Refactoring, JWT Security, Containerisation & Integration Testing)

---

## 1. Monolith vs. Decoupled Service-Oriented Architecture (SOA)
The Global Logistics Management System (GLMS) was successfully refactored from a monolithic ASP.NET Core MVC application into a decoupled Service-Oriented Architecture (SOA) comprised of two main components:
1. **The Backend Web API (`GLMS.API`):** Exposes high-performance, stateless REST endpoints for CRUD operations (Clients, Contracts, Service Requests) and security. It directly communicates with the database using EF Core.
2. **The Frontend MVC Client (`Global Logistics Management System`):** Acts as a pure user interface. It has no direct database access; instead, it consumes the Backend Web API through an HTTP-based typed client (`GlmsApiClient`).

### Benefits of the Decoupled SOA Architecture
* **Technological Independence & Maintainability:** The user interface is separated from business logic. We can rewrite the frontend in a modern SPA framework (Angular, React, Vue) or build mobile apps without touching database schemas or business rules.
* **Independent Scalability:** In cloud environments, traffic demands on the database/API typically differ from the web frontend. With SOA, we can spin up multiple container instances of the API behind a load balancer while running a single instance of the web client.
* **Separation of Concerns:** Developers can work on API optimizations and business rules (e.g., exchange rate providers, notifications) without affecting the UI layout and controllers.
* **Security Boundaries:** By exposing only REST endpoints secured with JSON Web Tokens (JWT), the database is shielded from direct external access.

---

## 2. Security Architecture: JWT Authentication & Cookie Federation
Securing a decoupled architecture requires a robust authentication and authorization mechanism:

```
[ Browser / MVC Client ]  ---(1. POST Credentials)---> [ AuthApiController ]
                         <---(2. Issues JWT Token)---- [ (Web API) ]
                         
[ Browser / MVC Client ]  ---(3. Store Token in Cookie)
                         ---(4. Attach Token as Bearer)--> [ ContractsApiController ]
                                                            [ (Protected Web API) ]
```

### Implementation Details:
1. **Authentication Token (JWT):** The Web API manages users via ASP.NET Core Identity. Upon successful login at `/api/authapi/login`, the API returns a JWT token containing:
   * Subject / Username (Email)
   * Role Claim (`Admin` or `Client`)
   * Custom claims (`ClientId` to map users to their logistics profiles)
2. **Federated Cookie Auth (MVC Client):** When the MVC frontend receives the JWT from the API, it issues a local, secure ASP.NET Core Cookie Session. The JWT token is securely embedded as a claim inside this cookie.
3. **API Request Authorization:** Every request from the MVC client to the Web API uses the `GlmsApiClient` which intercepts active claims, retrieves the JWT token, and attaches it dynamically in the `Authorization: Bearer <JWT>` HTTP header.
4. **Role-Based Security & Data Isolation:**
   * **Admin Role:** Has full access to write, edit, approve, and delete clients/contracts/requests.
   * **Client Role:** Restricted to viewing and editing their own logistics information. The API intercepts the client user's `ClientId` claim and automatically filters database queries (`Where(c => c.ClientId == clientId)`). This ensures strict multitenancy and prevents unauthorized data leaks.

---

## 3. Containerisation & Multi-Container Orchestration (Docker)
To achieve a "Cloud-Native" ready setup, the entire ecosystem was containerised using Docker and orchestrated using Docker Compose.

### Dockerfiles
* **`GLMS.API/Dockerfile`:** A multi-stage Dockerfile built on `mcr.microsoft.com/dotnet/aspnet:9.0` (for runtime) and `mcr.microsoft.com/dotnet/sdk:9.0` (for building).
* **`Global Logistics Management System/Dockerfile`:** A multi-stage Dockerfile that copies and restores both the MVC project and the Web API dependency, producing a light runtime container.

### Docker Compose Orchestration (`docker-compose.yml`)
The orchestration manages three services:
1. **`db` (SQL Server 2022):** Runs an MS SQL container. It features a healthcheck command to verify the server is fully ready to accept connections before starting dependent containers.
2. **`glms-api` (Web API):** Connects to the database container using internal Docker DNS names (`Server=db;...`). It depends on the database being healthy.
3. **`glms-web` (MVC Frontend):** Connects to the API container using the service name URL (`http://glms-api:8080`).

### Automated Database Seeding & Migrations on Startup
Since database servers inside containers take several seconds to boot, a robust retry loop was implemented in the API's `Program.cs`. During startup, the API attempts to run Entity Framework migrations:
* It checks if the database is relational (`db.Database.IsRelational()`).
* If SQL Server is still booting, it catches the database connection exception, waits 5 seconds, and retries (up to 10 times) before failing. This ensures seamless deployments where containers boot concurrently.

---

## 4. Integration Test Suite Design
Testing a decoupled architecture requires verifying both code contracts and HTTP integrations.

### Integration Tests with `WebApplicationFactory`
Inside the `GLMS.Tests` project, we implemented `ApiIntegrationTests.cs` using the ASP.NET Core testing library.
* **InMemory Database Override:** The tests set the host environment to `Testing`. In `Program.cs`, we detect this environment and swap out the SQL Server provider for EF Core's InMemory provider (`options.UseInMemoryDatabase("GLMSTestDb")`).
* **Test Flow Coverage:**
  1. **Anonymous Request Protection:** Verifies that requesting contracts without a bearer token returns `401 Unauthorized`.
  2. **Identity Integration:** Registers and logs in both an Admin and a Client, validating that JWT tokens are generated successfully.
  3. **Admin Controls:** Uses the Admin token to post a Client and a Contract.
  4. **Status Patching:** Sends a `PATCH` request to the status endpoint to approve the contract, confirming it updates to `Active`.
  5. **Role-Based Isolation:** Verifies that a client user receives a `403 Forbidden` if they attempt to create a contract or access data belonging to another client.
  6. **Business Logic Integration:** Tests the creation of a Service Request by a client under their approved contract, validating the cost estimation and currency conversions.

### Execution Results
All unit and integration tests execute successfully:
* **Total Tests:** 7
* **Passed:** 7
* **Failed:** 0
* **Duration:** ~5 seconds

---

## 5. Architectural Diagram

```mermaid
graph TD
    User([End User / Browser])
    
    subgraph Frontend Container [glms-web]
        MVC[MVC Razor Frontend]
        Client[GlmsApiClient HttpClient]
        Cookie[Cookie Authentication Handler]
    end
    
    subgraph Backend Container [glms-api]
        API[Web API Controllers]
        Identity[ASP.NET Identity / JWT Generator]
        Services[Business Logic & Exchange Rates]
        EF[Entity Framework Core / DbContext]
    end
    
    subgraph Database Container [glms-db]
        SQL[(SQL Server 2022)]
    end

    User -- HTTP / Cookies --> MVC
    MVC -- Session Claims --> Cookie
    MVC -- Call Service --> Client
    Client -- HTTP / JWT Bearer --> API
    API -- User Validation --> Identity
    API -- Business Rules --> Services
    Services --> EF
    EF -- SQL Queries --> SQL
```
