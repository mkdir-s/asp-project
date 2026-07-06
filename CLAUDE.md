# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

DriveFlow is a car rental booking system built as an ASP.NET Core 8 microservices solution (`DriveFlow.sln`), with a YARP API gateway and a React frontend.

## Commands

Build / test (from repo root):
```bash
dotnet build DriveFlow.sln
dotnet test
```
Run a single test project:
```bash
dotnet test tests/DriveFlow.Booking.Application.Tests/DriveFlow.Booking.Application.Tests.csproj
dotnet test tests/DriveFlow.Fleet.Application.Tests/DriveFlow.Fleet.Application.Tests.csproj
```
Run a single test (xUnit `[Fact]`):
```bash
dotnet test --filter "FullyQualifiedName~BookingServiceTests.CreateAsync_CalculatesPriceAndPublishesBookingCreatedEvent"
```
There is no Identity test project.

Run a single service locally:
```bash
dotnet run --project src/Services/Booking/DriveFlow.Booking.Api
dotnet run --project src/Services/Fleet/DriveFlow.Fleet.Api
dotnet run --project src/Services/Identity/DriveFlow.Identity.Api
dotnet run --project src/Gateway/DriveFlow.Gateway
```

Full stack via Docker (from repo root):
```bash
docker compose up --build
```

Frontend (`frontend/`):
```bash
npm run dev       # vite --host 0.0.0.0
npm run build     # tsc -b && vite build
npm run preview
```

No lint config exists at the repo root or in `frontend/`.

### Local URLs (docker-compose)

- Frontend: `http://localhost:3000`
- Gateway: `http://localhost:8080`
- Identity Swagger: `http://localhost:5003/swagger`
- Fleet Swagger: `http://localhost:5001/swagger`
- Booking Swagger: `http://localhost:5002/swagger`
- RabbitMQ Management UI: `http://localhost:15672`

Seeded admin: `admin@driveflow.local` / `Admin123!`. Hidden admin registration: frontend `http://localhost:3000/admin-registration/driveflow-admin-setup-2026`, backend `POST /api/auth/admin-registration/{setupKey}`.

## Architecture

**Services**, each following a layered Domain/Application/Infrastructure/Api split (`DriveFlow.<Service>.<Layer>`):

- `src/Services/Identity/` — auth, JWT issuance, `AppUser` entity, admin seeding.
- `src/Services/Fleet/` — `Car`/`CarReservation` entities; Infrastructure has both `Persistence/` (EF Core) and `Caching/` (Redis, versioned keys for catalog data).
- `src/Services/Booking/` — `Booking` entity with states `Pending`/`Confirmed`/`Rejected`/`Cancelled`; Infrastructure has `Persistence/`, `Messaging/`, and `External/` (calls Fleet over HTTP).
- `src/Gateway/DriveFlow.Gateway` — YARP reverse proxy. Route config in `appsettings.json`: `/api/auth/**` → identity-api, `/api/cars**` → fleet-api, `/api/bookings**` → booking-api.
- `src/Shared/DriveFlow.Shared.Contracts` — integration event contracts (`BookingCreatedIntegrationEvent`, `CarReservedIntegrationEvent`, etc.) shared across services.

Each service uses repository + unit-of-work (e.g. `BookingRepository`/`BookingUnitOfWork`, `FleetUnitOfWork`), plain constructor-based DI — no MediatR/CQRS library. Infrastructure is wired up via `AddXInfrastructure(configuration)` extension methods called from each service's `Program.cs`.

**Persistence**: EF Core 8 + Npgsql, one Postgres database per service (data isolation between services is deliberate — see `docs/defense-outline.md`). There are **no EF Core migrations**; schema is created via `dbContext.Database.EnsureCreatedAsync()` at startup in each Api's `Program.cs`. Don't add a `dotnet ef migrations` workflow without checking this is still the intended approach.

**Async messaging**: MassTransit + RabbitMQ. Booking publishes `BookingCreated`/`BookingCancelled`; Fleet consumes them and publishes back `CarReserved`/`CarReservationFailed`, which Booking consumes via `CarReservedConsumer`/`CarReservationFailedConsumer` (`src/Services/Booking/DriveFlow.Booking.Api/Consumers/`). This eventual-consistency flow (and double-booking prevention via date-overlap checks in both Fleet and Booking) is documented with a sequence diagram in `docs/defense-outline.md`.

**Auth**: JWT (symmetric key, `Jwt:Secret`/`Jwt:Issuer`/`Jwt:Audience`), issued by Identity and validated by each downstream Api. Swagger with Bearer auth is enabled on every Api.

**Frontend** (`frontend/src/{main.tsx,App.tsx,api.ts,types.ts,styles.css}`): plain fetch calls in `api.ts` against relative `/api/...` paths, expecting to sit behind the same origin as the Gateway (nginx in front of the built app in Docker). Auth token/user are stored in `localStorage`.

**docker-compose.yml services**: `frontend` (nginx), `gateway` (YARP), `identity-api` + `identity-db`, `fleet-api` + `fleet-db` + `redis`, `booking-api` + `booking-db`, `rabbitmq`. Booking calls Fleet via the `FleetService__BaseUrl` env var rather than through the gateway. Each Api Dockerfile is a multi-stage `sdk:8.0` → `aspnet:8.0` build with the repo root as build context.

See `docs/defense-outline.md` for a fuller write-up of the domain, tech choices, and the trickier problems (eventual consistency, double-booking prevention, cache invalidation, per-service DB isolation).
