# DriveFlow Defense Outline

## 1. Business Domain and Problem

DriveFlow solves car rental inventory and booking coordination. The main problem is preventing double-booking while keeping services separated and independently deployable.

## 2. Technology Justification

- ASP.NET Core 8 for Web API services.
- EF Core Code First with PostgreSQL for relational data and transactional writes.
- RabbitMQ with MassTransit for asynchronous service integration.
- Redis for catalog query and car detail caching.
- JWT for stateless authentication and role-based authorization.
- YARP for one external API Gateway entry point.
- Docker Compose for reproducible local infrastructure.

## 3. Microservice Interaction

```mermaid
sequenceDiagram
    participant U as User
    participant G as Gateway
    participant B as Booking Service
    participant R as RabbitMQ
    participant F as Fleet Service

    U->>G: POST /api/bookings
    G->>B: Create booking
    B->>B: Validate dates, calculate price, save Pending
    B->>R: BookingCreated
    R->>F: BookingCreated
    F->>F: Check date overlap and create reservation
    F->>R: CarReserved or CarReservationFailed
    R->>B: Reservation result
    B->>B: Confirm or reject booking
```

## 4. Key Entities

- `AppUser`: email, password hash, full name, role.
- `Car`: make, model, category, rate, location, status.
- `CarReservation`: booking id, car id, pickup date, return date, status.
- `Booking`: user id, car id, dates, daily rate, total price, status.

## 5. Events

- `BookingCreatedIntegrationEvent`
- `BookingCancelledIntegrationEvent`
- `CarReservedIntegrationEvent`
- `CarReservationFailedIntegrationEvent`

## 6. Docker Structure

Each runnable service has a multi-stage Dockerfile:

- `aspnet:8.0` runtime image
- `sdk:8.0` build image
- restore by project file
- publish Release output
- run the service on port `8080`

`docker-compose.yml` starts:

- gateway
- identity API + identity PostgreSQL
- fleet API + fleet PostgreSQL + Redis
- booking API + booking PostgreSQL
- RabbitMQ management container

## 7. Unit Tests

Application-layer tests cover:

- reservation overlap rejection
- successful reservation creation
- catalog availability filtering
- booking price calculation
- booking event publishing
- rejection workflow after failed reservation

## 8. Technical Hurdles

- Eventual consistency: solved by explicit booking states `Pending`, `Confirmed`, `Rejected`, `Cancelled`.
- Double-booking: checked in both Booking and Fleet services using date-range overlap rules.
- Cache invalidation: Fleet service uses Redis cache with versioned search keys and invalidates search cache after changes.
- Service isolation: each service has its own database and accesses other services only through HTTP read model or RabbitMQ events.
