# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

DriveFlow is a car-rental system: three independently deployable .NET 8 microservices (Identity, Fleet,
Booking), a YARP gateway, and a React/TypeScript frontend, orchestrated via Docker Compose. It's an
early-stage / coursework-style project (single git history, no CI) — see `docs/defense-outline.md` for
the design rationale and a Mermaid sequence diagram of the booking flow.

## Commands

### Run everything
```bash
docker compose up      # all 9 services: frontend, gateway, identity/fleet/booking apis + dbs, rabbitmq, redis
```
- Frontend `:3000`, Gateway `:8080`, Identity Swagger `:5003/swagger`, Fleet Swagger `:5001/swagger`,
  Booking Swagger `:5002/swagger`, RabbitMQ management UI `:15672`.
- Seeded admin login: `admin@driveflow.local` / `Admin123!`.
- Hidden admin-registration route (not in Swagger): frontend `/admin-registration/driveflow-admin-setup-2026`,
  backend `POST /api/auth/admin-registration/{setupKey}` — gated by the `AdminRegistration:SetupKey` config
  value, returns 404 on mismatch.

### Backend (.NET, `DriveFlow.sln`)
```bash
dotnet build
dotnet test                                                        # runs both xUnit test projects
dotnet test tests/DriveFlow.Booking.Application.Tests               # single project
dotnet test --filter FullyQualifiedName~CreateAsync_RejectsOverlappingActiveBooking  # single test
dotnet run --project src/Services/Fleet/DriveFlow.Fleet.Api         # run one service standalone
```
Only Booking and Fleet have test projects (`tests/DriveFlow.Booking.Application.Tests`,
`tests/DriveFlow.Fleet.Application.Tests`); there is no Identity test project. Tests are Application-layer
only (xUnit + Moq, in-memory fake repositories) — no Infrastructure/DB or e2e tests exist. Test naming:
`{Feature}ServiceTests.cs`, methods named `MethodName_ExpectedBehavior`.

**There are no EF Core migrations anywhere in the repo.** Each service calls
`dbContext.Database.EnsureCreatedAsync()` at startup instead of applying versioned migrations — don't
assume `dotnet ef migrations add` is the workflow; changing an entity just changes the schema `EnsureCreated`
produces next run.

### Frontend (`frontend/`)
```bash
npm install
npm run dev      # vite --host 0.0.0.0
npm run build     # tsc -b && vite build
```
No test runner configured. Local dev (outside docker compose) needs the gateway reachable at whatever
`api.ts` expects (`/api/...`, relative paths) — check `frontend/vite.config.ts` for the dev proxy target.

## Architecture

Three bounded-context services, each following the same Clean-Architecture layering, plus a Gateway and
a shared contracts library:

```
src/
  Gateway/DriveFlow.Gateway/                 # YARP reverse proxy only, no business logic
  Services/{Identity,Fleet,Booking}/
    DriveFlow.<X>.Domain/                    # entities + enums, zero dependencies
    DriveFlow.<X>.Application/               # Abstractions/, Models/ (DTOs), Services/ (impl+interface pairs)
    DriveFlow.<X>.Infrastructure/            # Persistence/, Security/, Caching/, External/, Messaging/
    DriveFlow.<X>.Api/                       # Controllers/, Consumers/, Program.cs, Dockerfile
  Shared/DriveFlow.Shared.Contracts/          # MassTransit integration event records
```
Dependency direction: `Api` → `Application` + `Infrastructure`; `Infrastructure` implements
`Application`'s abstractions; `Domain` depends on nothing. Domain entities (`Car`, `Booking`, `AppUser`)
use private constructors + static `Create(...)` factories + explicit state-transition methods
(`Confirm`, `Reject`, `Cancel`, ...) rather than public setters.

Each Infrastructure project exposes one `Add<X>Infrastructure(IServiceCollection, IConfiguration)`
extension in `DependencyInjection.cs`; `Program.cs` calls that plus registers its own Application service
and wires auth/Swagger/MassTransit inline (there's no matching `AddApplication()` extension — inconsistent
but intentional given the current scope).

**Gateway**: pure YARP reverse proxy (`appsettings.json` → `ReverseProxy` section) routing
`/api/auth/**` → identity-api, `/api/cars/**` → fleet-api, `/api/bookings/**` → booking-api. No auth logic
of its own.

**Identity**: `AuthController` (`api/auth`) — register/login/me/admins, plus the hidden admin-registration
route. Password hashing via `Pbkdf2PasswordHasher`; JWT via `JwtTokenGenerator`.

**Fleet**: car catalog/inventory (`CarsController`, `api/cars`). Consumes `BookingCreatedIntegrationEvent`
/`BookingCancelledIntegrationEvent` via MassTransit to create/cancel `CarReservation`s (checking date
overlap), then publishes `CarReservedIntegrationEvent`/`CarReservationFailedIntegrationEvent`. Caches
catalog search results in Redis (`RedisCarCache`, keys prefixed `driveflow:fleet:`).

**Booking**: booking workflow (`BookingsController`, `api/bookings`, all endpoints `[Authorize]`;
ownership/Admin-role checks are done in-controller, not via a policy). `Booking.CalculateTotalPrice`
applies a 10% discount for 7+ day rentals; max rental length is 30 days; no past pickup dates. Publishes
`BookingCreatedIntegrationEvent`/`BookingCancelledIntegrationEvent`; consumes
`CarReservedIntegrationEvent`/`CarReservationFailedIntegrationEvent` to confirm/reject bookings. Also
calls Fleet **synchronously over HTTP** (`ICarCatalogClient`/`FleetCatalogClient`, `FleetService:BaseUrl`)
for read-model/quote lookups — reads are sync HTTP, the reservation workflow itself is async via events.

**Cross-service communication summary**: sync REST (browser → Gateway → service; Booking → Fleet reads)
plus async RabbitMQ/MassTransit for the create/reserve/confirm booking workflow (see
`docs/defense-outline.md` for the full sequence diagram). Each service has its own PostgreSQL database
(db-per-service: Fleet, Booking, Identity) — never share a DbContext or query across service boundaries.

**Auth**: JWT bearer issued by Identity; the same shared secret (`Jwt:Secret`, e.g.
`driveflow-local-development-secret-change-before-production` in docker-compose) is duplicated in each
service's config and validated independently — there's no shared auth service to call at runtime. Roles
are `User`/`Admin`, checked via `[Authorize(Roles = "Admin")]` or `User.IsInRole("Admin")`.

**Frontend**: single large `App.tsx` containing the whole UI (sidebar nav: Catalog/Bookings/Admin), plus
`api.ts` (fetch wrapper storing the JWT under `driveflow.accessToken`/`driveflow.user` in `localStorage`)
and `types.ts` (TS types mirroring backend DTOs/enums). No router library — the hidden admin-registration
route is matched manually against `window.location.pathname`. No state library beyond
`useState`/`useEffect`/`useMemo`.

## Conventions

- Controllers are `sealed`, `[ApiController]`, explicit `[Route("api/...")]`, with XML doc comments on
  every action (also feeds Swagger). Exception→status mapping is consistent: `ArgumentException` → 400,
  `InvalidOperationException` → 409, `UnauthorizedAccessException` → 403 (`Forbid`), via `Problem(...)`.
- Repository + Unit-of-Work pattern per service (`I<X>Repository`, `I<X>UnitOfWork`), implemented in
  Infrastructure's `Persistence/` folder.
- `appsettings.json` holds localhost dev defaults with distinct DB ports per service (Fleet `5433`,
  Booking `5434`, Identity `5435` — note these differ from the API Swagger ports `5001`/`5002`/`5003`);
  docker-compose overrides via `Section__Key` env vars.
- No `.editorconfig`, no `Directory.Build.props`/`Directory.Packages.props` — each `.csproj` pins its own
  package versions individually.
