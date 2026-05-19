URLs:

- Frontend: `http://localhost:3000`
- Gateway: `http://localhost:8080`
- Identity Swagger: `http://localhost:5003/swagger`
- Fleet Swagger: `http://localhost:5001/swagger`
- Booking Swagger: `http://localhost:5002/swagger`
- RabbitMQ Management UI: `http://localhost:15672`

Seeded admin:

- email: `admin@driveflow.local`
- password: `Admin123!`

Hidden admin registration:

- frontend path: `http://localhost:3000/admin-registration/driveflow-admin-setup-2026`
- backend route: `POST /api/auth/admin-registration/{setupKey}`