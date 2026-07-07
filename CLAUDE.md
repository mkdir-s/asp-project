# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

DriveFlow — a car rental inventory and booking system built as ASP.NET Core 8 microservices. The core problem it solves is preventing double-booking of a car while keeping the Booking and Fleet services independently deployable, coordinating through events rather than shared state.

## Commands

### Build / test (.NET)

```bash
dotnet build DriveFlow.sln                                    # build everything
dotnet test DriveFlow.sln                                     # run all tests
dotnet test tests/DriveFlow.Fleet.Application.Tests           # run one test project
dotnet test --filter "FullyQualifiedName~ReservationOverlap"  # run a single test by name
```

Test projects are xUnit + Moq, one per service's Application layer:
`tests/DriveFlow.Fleet.Application.Tests`, `tests/DriveFlow.Booking.Application.Tests`.

### Frontend (`frontend/`)

```bash
npm install
npm run dev       # Vite dev server, http://localhost:3000 in docker / default Vite port locally
npm run build      # tsc -b && vite build
npm run preview
```

### Full stack via Docker Compose

```bash
docker compose up -d
```

Brings up all services + their own Postgres databases + RabbitMQ + Redis:

| Service | URL |
|---|---|
| Frontend | http://localhost:3000 |
| Gateway | http://localhost:8080 |
| Identity Swagger | http://localhost:5003/swagger |
| Fleet Swagger | http://localhost:5001/swagger |
| Booking Swagger | http://localhost:5002/swagger |
| RabbitMQ Management UI | http://localhost:15672 |

Seeded admin login: `admin@driveflow.local` / `Admin123!`. Hidden admin self-registration exists at frontend route `/admin-registration/driveflow-admin-setup-2026`, backend `POST /api/auth/admin-registration/{setupKey}` (setup key configured via `AdminRegistration__SetupKey`).

## Architecture

Three independently-deployable services, each following Clean Architecture (Domain → Application → Infrastructure → Api), plus a Gateway and a static frontend:

```
src/
├── Gateway/DriveFlow.Gateway/          # YARP reverse proxy, single external entry point
├── Services/
│   ├── Identity/   (Domain, Application, Infrastructure, Api)  # auth, users, JWT issuing
│   ├── Fleet/      (Domain, Application, Infrastructure, Api)  # car catalog, reservations, availability
│   └── Booking/    (Domain, Application, Infrastructure, Api)  # bookings, pricing, booking state machine
└── Shared/DriveFlow.Shared.Contracts/  # integration event contracts shared across services
```

Within a service, dependency direction is `Api → Infrastructure → Application → Domain`; `Api` wires everything up in `Program.cs` (controllers, Swagger, JWT bearer auth, MassTransit/RabbitMQ, `AddXxxInfrastructure(configuration)` from that service's `Infrastructure/DependencyInjection.cs`). `Application` defines interfaces (`Abstractions/`) that `Infrastructure` implements (EF Core repositories, Redis cache, unit of work). Each service owns its own Postgres database — there is no shared schema or cross-service DB access.

**Each Api project self-migrates on startup**: `Program.cs` calls `dbContext.Database.EnsureCreatedAsync()` and seeds data (e.g. `FleetSeedData.SeedAsync`) rather than using EF migrations — keep that in mind when changing entity shapes.

### Gateway routing (`src/Gateway/DriveFlow.Gateway/appsettings.json`)

YARP routes by path prefix, no path rewriting:
- `/api/auth/**` → identity-api
- `/api/cars`, `/api/cars/**` → fleet-api
- `/api/bookings`, `/api/bookings/**` → booking-api

All three downstream services validate the same JWT (shared `Jwt:Issuer`/`Jwt:Audience`/`Jwt:Secret` config, set via `Jwt__*` env vars in `docker-compose.yml`) — auth is stateless and checked independently in each service, not centrally at the gateway.

### Cross-service communication (MassTransit + RabbitMQ)

Services talk to each other via integration events (defined in `DriveFlow.Shared.Contracts`) over RabbitMQ, consumed by `Consumers/` classes registered in each service's `Program.cs` via `AddMassTransit`. The core booking flow (see `docs/defense-outline.md` for the full sequence diagram):

1. `POST /api/bookings` → Booking service validates dates, calculates price, saves booking as `Pending`, publishes `BookingCreatedIntegrationEvent`.
2. Fleet service's `BookingCreatedConsumer` checks date-range overlap against existing `CarReservation`s and either creates a reservation or rejects it, publishing `CarReservedIntegrationEvent` or `CarReservationFailedIntegrationEvent`.
3. Booking service's `CarReservedConsumer` / `CarReservationFailedConsumer` confirm or reject the booking accordingly.

Booking cancellation mirrors this with `BookingCancelledIntegrationEvent` → Fleet's `BookingCancelledConsumer` releases the reservation. Because confirmation is eventually consistent, booking status is an explicit state machine: `Pending → Confirmed | Rejected`, plus `Cancelled`. When touching this flow, double-booking protection is enforced independently in **both** Booking and Fleet (date-range overlap checks) — don't remove either check on the assumption the other suffices.

### Fleet service specifics

- Redis (`RedisCarCache`, behind `ICarCache`) caches car search/detail results with versioned keys; the cache is invalidated after car mutations. If you change car search or mutation logic, check whether cache invalidation needs updating too (`Infrastructure/Caching/RedisCarCache.cs`).
- `CarReservationRepository` / date-overlap logic in `Fleet.Infrastructure/Persistence` is what backs the double-booking check described above.

### Frontend (`frontend/src/`)

Small, non-router single-page app: `App.tsx`, `api.ts` (fetch-based client hitting `/api/...` paths, meant to be reverse-proxied by the Gateway or a dev proxy), `types.ts`. No component/hook subdirectories yet — new frontend work will likely need to introduce that structure rather than assume it exists.
