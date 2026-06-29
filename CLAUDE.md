# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

DriveFlow is a microservices-based car rental platform built with ASP.NET Core 8, React frontend, PostgreSQL, RabbitMQ, and Redis. The core problem it solves is preventing double-booking while keeping services independently deployable.

## Commands

### Full Stack (Docker Compose)
```bash
docker-compose up              # Start all services + infrastructure
docker-compose down            # Stop everything
docker-compose logs -f <svc>   # Tail a specific service
```

### .NET (from repo root)
```bash
dotnet build                   # Build entire solution
dotnet test                    # Run all xUnit tests
dotnet test --filter "FullyQualifiedName~CarServiceTests"   # Single test class
dotnet test tests/DriveFlow.Fleet.Application.Tests/        # Single test project
dotnet run --project src/Services/Fleet/DriveFlow.Fleet.Api # Run one service locally
```

### Frontend (from /frontend)
```bash
npm install
npm run dev                    # Vite dev server (port 3000)
npm run build                  # Production build
```

## Architecture

### Microservices

Each service follows **Clean Architecture**: Domain → Application → Infrastructure → Api.

- **Identity Service** (port 5003) — User registration/login, JWT generation, role-based auth (Admin/User). Seeded admin: `admin@driveflow.local` / `Admin123!`.
- **Fleet Service** (port 5001) — Car catalog CRUD, search with filtering/pagination/sorting, availability checks by date range. Uses Redis for search result caching with invalidation on mutations.
- **Booking Service** (port 5002) — Create/cancel bookings, price calculation with weekly discounts, booking state machine (Pending → Confirmed/Rejected → Cancelled).
- **API Gateway** (port 8080) — YARP reverse proxy. Routes: `/api/auth/*` → Identity, `/api/cars/*` → Fleet, `/api/bookings/*` → Booking.

### Event-Driven Booking Flow

Services communicate asynchronously via RabbitMQ (MassTransit):

1. User creates booking → Booking Service saves as **Pending**, publishes `BookingCreatedIntegrationEvent`
2. Fleet Service receives event → checks date overlap → creates `CarReservation`
3. Fleet publishes `CarReservedIntegrationEvent` or `CarReservationFailedIntegrationEvent`
4. Booking Service confirms or rejects the booking

Event contracts live in `src/Shared/DriveFlow.Shared.Contracts/IntegrationEvents.cs`.

### Key Design Decisions

- **One database per service** — Identity, Fleet, and Booking each have their own PostgreSQL instance. Cross-service communication is events-only.
- **Eventual consistency** — Booking states (Pending/Confirmed/Rejected/Cancelled) handle the async confirmation window.
- **Double-booking prevention** — Date overlap checked in both Booking and Fleet services.
- **Cache invalidation** — Fleet uses versioned Redis keys; search cache invalidated after car mutations.

### Frontend (React + TypeScript + Vite)

Single-page app in `/frontend`. `App.tsx` contains the main application (~800 lines). `api.ts` handles HTTP with Bearer token auth. All routes go through the Gateway at port 8080.

### Solution Structure

The `DriveFlow.sln` file references 14 projects. Each service has 4 layers:
- `*.Domain` — Entities, value objects, repository interfaces
- `*.Application` — Service classes, DTOs, business logic
- `*.Infrastructure` — EF Core DbContext, repository implementations, MassTransit consumers
- `*.Api` — Controllers, Program.cs startup, middleware

## Testing

xUnit + Moq with in-memory repository implementations. Two test projects:
- `tests/DriveFlow.Fleet.Application.Tests/` — Reservation overlap, availability filtering, catalog operations
- `tests/DriveFlow.Booking.Application.Tests/` — Price calculation, state transitions, event publishing

## Local Development Credentials

| Service | Credentials |
|---------|-------------|
| PostgreSQL (all 3) | `postgres` / `postgres` |
| RabbitMQ | `guest` / `guest` (management UI: `localhost:15672`) |
| JWT | Issuer: `DriveFlow.Identity`, Audience: `DriveFlow.Api` |
| Admin setup route | `POST /api/auth/admin-registration/driveflow-admin-setup-2026` |

## Service URLs (Docker)

| Service | URL |
|---------|-----|
| Frontend | `http://localhost:3000` |
| Gateway | `http://localhost:8080` |
| Identity Swagger | `http://localhost:5003/swagger` |
| Fleet Swagger | `http://localhost:5001/swagger` |
| Booking Swagger | `http://localhost:5002/swagger` |
