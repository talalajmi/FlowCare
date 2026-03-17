# FlowCare — Queue & Appointment Booking System

> **Rihal CodeStacker 2026 Backend Challenge**

A production-grade backend API for managing multi-branch appointment scheduling, queue management, and staff coordination across FlowCare's service network in Oman.

---

## Tech Stack

| Technology | Purpose |
|---|---|
| ASP.NET Core 10 (.NET 10) | API Framework |
| PostgreSQL 16 | Relational Database |
| Entity Framework Core 10 | ORM + Migrations |
| MinIO | S3-compatible Object Storage |
| MediatR | CQRS / Mediator Pattern |
| FluentValidation | Request Validation |
| Quartz.NET | Background Job Scheduling |
| BCrypt | Password Hashing |
| Serilog | Structured Logging |
| Docker | Containerization |

---

## Architecture

Clean Architecture with 4 layers:

```
FlowCare.API            → Controllers, Middleware, Filters
FlowCare.Application    → CQRS Handlers, Validators, Interfaces
FlowCare.Infrastructure → EF Core, MinIO, Quartz Jobs, Seeding
FlowCare.Domain         → Entities, Enums (zero dependencies)
```

---

## Quick Start

### Prerequisites

- Docker & Docker Compose

### Run with Docker (recommended)

```bash
git clone <your-repo-url>
cd FlowCare
cp .env.example .env    # or use the defaults
docker compose up --build
```

The API will be available at **http://localhost:5002**.
MinIO Console at **http://localhost:9001**.

On first startup, the app automatically:
1. Runs all pending EF Core database migrations
2. Seeds reference data (branches, users, services, slots, appointments, audit logs)

### Run locally

1. Install [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. Start PostgreSQL and MinIO (or use Docker for just these):
```bash
docker run -d -p 5432:5432 -e POSTGRES_DB=flowcare -e POSTGRES_USER=flowcare -e POSTGRES_PASSWORD=flowcare123 --name flowcare-db postgres:16-alpine
docker run -d -p 9000:9000 -p 9001:9001 -e MINIO_ROOT_USER=flowcare -e MINIO_ROOT_PASSWORD=flowcare123 --name flowcare-minio minio/minio server /data --console-address ":9001"
```
3. Run the API:
```bash
cd src/FlowCare.API
dotnet run
```

### Verify

```bash
curl http://localhost:5002/health
# → {"status":"healthy","timestamp":"2026-03-12T00:00:00Z"}
```

---

## Secrets Management

All secrets are stored in a `.env` file at the project root (not committed to source control). Docker Compose reads variables automatically from this file.

Copy the example and adjust values as needed:

```bash
cp .env.example .env
```

See [.env.example](.env.example) for all available variables.

---

## Services

| Service | URL | Description |
|---|---|---|
| API | http://localhost:5002 | REST API |
| Scalar Docs | http://localhost:5002/scalar/v1 | Interactive API documentation |
| OpenAPI Spec | http://localhost:5002/openapi/v1.json | Raw OpenAPI JSON |
| MinIO Console | http://localhost:9001 | File storage UI |
| PostgreSQL | localhost:5432 | Database |
| Health Check | http://localhost:5002/health | Liveness probe |

---

## Authentication

All protected endpoints use **HTTP Basic Authentication**.

```bash
# Encode credentials
echo -n "admin:Admin@123" | base64
# → YWRtaW46QWRtaW5AMTIz

# Use in request
curl -H "Authorization: Basic YWRtaW46QWRtaW5AMTIz" http://localhost:5002/api/v1/appointments
```

In Scalar docs, use the **Security** section to enter credentials — it handles encoding automatically.

---

## Seed Credentials

| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Branch Manager (Muscat) | `mgr_muscat` | `Manager@123` |
| Branch Manager (Suhar) | `mgr_suhar` | `Manager@123` |
| Staff (Muscat) | `staff_muscat_1` | `Staff@123` |
| Staff (Muscat) | `staff_muscat_2` | `Staff@123` |
| Staff (Suhar) | `staff_suhar_1` | `Staff@123` |
| Staff (Suhar) | `staff_suhar_2` | `Staff@123` |
| Customer | `cust_ahmed` | `Customer@123` |
| Customer | `cust_fatima` | `Customer@123` |
| Customer | `cust_khalid` | `Customer@123` |

### Seeded Data Summary
- 2 Branches (Muscat, Suhar)
- 6 Service Types (3 per branch)
- 14 Slots
- 2 Pre-booked Appointments
- 6 Staff-Service Assignments

Seeding is **idempotent** — running the app multiple times will not duplicate data.

---

## API Endpoints

### Public (No Authentication)

| Method | Endpoint | Description |
|---|---|---|
| GET | `/health` | Health check |
| GET | `/api/v1/branches` | List all branches |
| GET | `/api/v1/branches/{id}/services` | List services by branch |
| GET | `/api/v1/branches/{id}/slots` | List available slots (filter: `?serviceTypeId=&date=`) |
| GET | `/api/v1/queue/{branchId}` | Live queue position |

### Authentication

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/v1/auth/register` | Register customer (multipart: username, password, fullName, email, phone, idImage) |
| POST | `/api/v1/auth/login` | Login (Basic Auth → returns user info) |

### Customer

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/v1/appointments` | Book appointment (multipart: slotId, attachment?) |
| GET | `/api/v1/appointments/mine` | List my appointments |
| GET | `/api/v1/appointments/{id}` | Get appointment details |
| PUT | `/api/v1/appointments/{id}/cancel` | Cancel my appointment |
| PUT | `/api/v1/appointments/{id}/reschedule` | Reschedule (body: `{"newSlotId": "..."}`) |

### Staff / Manager / Admin

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/v1/appointments` | List appointments (role-scoped) |
| PUT | `/api/v1/appointments/{id}/status` | Update status (body: `{"status": "CHECKED_IN"}`) |
| GET | `/api/v1/appointments/{id}/attachment` | Download attachment |

### Manager / Admin

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/v1/slots` | Create slot(s) |
| PUT | `/api/v1/slots/{id}` | Update slot |
| DELETE | `/api/v1/slots/{id}` | Soft-delete slot |
| GET | `/api/v1/staff` | List staff (role-scoped) |
| POST | `/api/v1/staff/{id}/assign` | Assign staff to services |
| GET | `/api/v1/customers` | List customers |
| GET | `/api/v1/customers/{id}` | Get customer details |
| GET | `/api/v1/customers/{id}/id-image` | Download customer ID image (Admin only) |

### Admin Only

| Method | Endpoint | Description |
|---|---|---|
| PUT | `/api/v1/admin/config/retention` | Set retention period (body: `{"days": 30}`) |
| POST | `/api/v1/admin/cleanup` | Hard-delete expired soft-deleted slots |
| GET | `/api/v1/audit-logs` | View audit logs (Admin: all, Manager: branch) |
| GET | `/api/v1/audit-logs/export` | Export audit logs as CSV |

### Pagination & Search

All listing endpoints support:
```
?page=1&size=20&term=searchtext
```

Response format:
```json
{
  "success": true,
  "data": {
    "results": [],
    "total": 125,
    "page": 1,
    "size": 20
  },
  "traceId": "...",
  "timestamp": "..."
}
```

---

## Postman Collection

Import `FlowCare.postman_collection.json` into Postman for pre-configured requests with correct authentication per role. Every endpoint is included with the right HTTP method, body, and credentials.

Just change the `baseUrl` variable if your API runs on a different port (default: `http://localhost:5002`).

---

## API Versioning

All endpoints are versioned under `/api/v1/`. This allows future breaking changes to be introduced under `/api/v2/` without disrupting existing clients.

---

## API Usage Examples

### Register a new customer
```bash
curl -X POST http://localhost:5002/api/v1/auth/register \
  -F "username=new_customer" \
  -F "password=NewCust@123" \
  -F "fullName=New Customer" \
  -F "email=new@example.com" \
  -F "phone=+96899999999" \
  -F "idImage=@./id-photo.jpg"
```

### Book an appointment
```bash
curl -X POST http://localhost:5002/api/v1/appointments \
  -H "Authorization: Basic Y3VzdF9haG1lZDpDdXN0b21lckAxMjM=" \
  -F "slotId=slot_mus_002"
```

### Create slots (as manager)
```bash
curl -X POST http://localhost:5002/api/v1/slots \
  -H "Authorization: Basic bWdyX211c2NhdDpNYW5hZ2VyQDEyMw==" \
  -H "Content-Type: application/json" \
  -d '{
    "slots": [{
      "branchId": "br_muscat_001",
      "serviceTypeId": "svc_mus_001",
      "staffId": "usr_staff_001",
      "startAt": "2026-03-15T09:00:00+04:00",
      "endAt": "2026-03-15T09:15:00+04:00",
      "capacity": 1
    }]
  }'
```

### Check-in a customer (as staff)
```bash
curl -X PUT http://localhost:5002/api/v1/appointments/appt_001/status \
  -H "Authorization: Basic c3RhZmZfbXVzY2F0XzE6U3RhZmZAMTIz" \
  -H "Content-Type: application/json" \
  -d '{"status": "CHECKED_IN"}'
```

### Export audit logs (admin)
```bash
curl -H "Authorization: Basic YWRtaW46QWRtaW5AMTIz" \
  http://localhost:5002/api/v1/audit-logs/export -o audit-logs.csv
```

---

## Response Envelope

Every response is wrapped in a consistent envelope:

```json
{
  "success": true,
  "message": "Optional message",
  "data": { },
  "errors": [],
  "traceId": "0HN...",
  "timestamp": "2026-03-08T10:00:00Z"
}
```

On validation failure (`400`):
```json
{
  "success": false,
  "message": "Validation failed",
  "errors": [
    { "field": "Email", "message": "Invalid email format" }
  ]
}
```

---

## Bonus Features Implemented

| # | Feature | Description |
|---|---|---|
| 1 | **Pagination & Search** | All listing endpoints support `?page=&size=&term=` |
| 2 | **Queue Position** | Live queue status per branch via `GET /api/v1/queue/{branchId}` |
| 3 | **Rate Limiting** | 3 bookings/day per customer, 2 reschedules/appointment |
| 4 | **Background Scheduling** | Quartz.NET auto-cleanup of expired slots daily at 2 AM |
| 5 | **Dockerized** | `docker compose up --build` → API + PostgreSQL + MinIO |

---

## Key Design Decisions

### Role-Based Access Control
Custom `IAuthorizationFilter` (`AuthorizeRoleAttribute`) — not ASP.NET Core Identity. Roles: `ADMIN`, `BRANCH_MANAGER`, `STAFF`, `CUSTOMER`. Branch managers and staff are automatically scoped to their own branch via `BranchAccessGuard`.

### Appointment Status Transitions
Valid transitions enforced server-side:
```
BOOKED → CHECKED_IN
CHECKED_IN → COMPLETED | NO_SHOW
BOOKED → CANCELLED (by customer only)
```

### Rate Limiting (Application-Level)
Implemented at the handler level (not middleware) because these are business rules:
- **Booking**: Count non-cancelled appointments for the customer today in the database
- **Rescheduling**: Count `APPOINTMENT_RESCHEDULED` audit log entries for the appointment

### Slot Soft-Delete
Slots are soft-deleted via `DeletedAt` timestamp. A global EF Core query filter hides them from all queries. Hard-deletion happens via manual admin endpoint or automated Quartz.NET background job (daily at 2 AM). Hard deletion nullifies `SlotId` on linked appointments to preserve booking history.

### Background Scheduling
Quartz.NET `SoftDeleteCleanupJob` runs daily at 2:00 AM. It reads the configurable retention period, finds expired soft-deleted slots, creates audit logs with `SYSTEM` as actor, and hard-deletes them. The `[DisallowConcurrentExecution]` attribute prevents overlapping runs.

### File Storage
- Customer ID images → `customer-ids` MinIO bucket
- Appointment attachments → `appointment-attachments` MinIO bucket
- Buckets are created automatically if they don't exist

### Audit Logging
Every significant action is logged to the `AuditLogs` table with actor, entity, branch, and a `jsonb` metadata payload. Branch managers see only their own branch's logs.

### All Timestamps in UTC
All `DateTimeOffset` values are stored in UTC in PostgreSQL.

---

## Database Schema

### Entity Relationships
```
Branch ─┬─ ServiceTypes
        ├─ Slots ──── Appointments
        ├─ Users (Staff/Managers)
        └─ AuditLogs

User ──┬─ StaffServiceTypes ── ServiceType
       ├─ Appointments (as Customer)
       └─ Appointments (as Staff)
```

---

## Project Structure

```
FlowCare/
├── docker-compose.yml
├── .env.example
├── .gitignore
├── README.md
├── FlowCare.postman_collection.json
├── src/
│   ├── FlowCare.Domain/          # Entities, Enums, zero dependencies
│   ├── FlowCare.Application/     # CQRS Handlers, Validators, Interfaces
│   ├── FlowCare.Infrastructure/  # EF Core, MinIO, Quartz, Seeding
│   │   └── Jobs/                 # SoftDeleteCleanupJob (Quartz.NET)
│   └── FlowCare.API/             # Controllers, Middleware, Filters
│       └── Dockerfile
└── tests/
    └── FlowCare.Tests/           # xUnit + NSubstitute + EF InMemory (31 tests)
```

---

## Testing

### Run Tests

```bash
dotnet test
```

### Test Coverage — 31 Tests

| Test File | Tests | What's Covered |
|---|---|---|
| `BranchAccessGuardTests` | 5 | Admin passes, manager own branch OK, manager other branch → 403, GetBranchFilter |
| `BookAppointmentTests` | 4 | Happy path, slot not found, double booking → 409, rate limit after 3 → 429 |
| `AppointmentLifecycleTests` | 9 | Cancel own/other/already-cancelled, status transitions (BOOKED→CHECKED_IN→COMPLETED), invalid transitions, terminal states |
| `SlotOverlapTests` | 3 | Overlapping same-staff → 409, non-overlapping succeeds, no-staff skips check |
| `SoftDeleteLifecycleTests` | 4 | Soft-delete filters slot, IgnoreQueryFilters reveals, hard-delete nullifies appointment, idempotent cleanup |
| `ValidationTests` | 6 | RegisterCustomer, BookAppointment, ConfigureRetention, RescheduleAppointment validators |

### Behavioral Notes

- **Customer registration requires an ID image.** `POST /api/v1/auth/register` will return a validation error if no image file is provided.
- **Staff service assignment is a full replace.** Sending an empty `serviceTypeIds` array removes all assignments.
- **Cleanup only affects expired soft-deletes.** Hard-deletes slots where `DeletedAt < now - retentionDays`.
- **Branch managers are branch-scoped.** Any attempt to modify another branch's data returns `403 Forbidden`.
- **Slots with confirmed appointments are protected.** Updating time fields on a slot that has a `BOOKED` or `CHECKED_IN` appointment is rejected.
- **Queue numbers are per-branch per-day.** Each customer gets a sequential position for that day's queue at their branch.

---

## License

Built for the Rihal CodeStacker 2026 Challenge.
