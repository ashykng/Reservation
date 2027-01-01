# Reservation — Salon Appointment Booking Platform

**Reservation** (product name: **نوبت‌بان / Nobatban**) is a full-stack salon appointment platform. It helps customers discover salons, browse services, check appointment availability, and book or cancel appointments. Salon owners, managers, and staff use authenticated tools to manage salon details, services, schedules, closures, time off, bookings, and manually recorded deposits.

The repository contains a Persian, right-to-left web application, a .NET backend, and Kotlin Multiplatform mobile shells for Android and iOS.

---

## Contents

- [Highlights](#highlights)
- [Technology stack](#technology-stack)
- [System architecture](#system-architecture)
- [Repository layout](#repository-layout)
- [How booking works](#how-booking-works)
- [Local development](#local-development)
- [Configuration and secrets](#configuration-and-secrets)
- [API overview](#api-overview)
- [Running tests](#running-tests)
- [Mobile applications](#mobile-applications)
- [Docker deployment](#docker-deployment)
- [Kubernetes deployment](#kubernetes-deployment)
- [Operational notes](#operational-notes)
- [Contributing](#contributing)
- [License](#license)

## Highlights

### Customer booking experience

- Discover active salons that accept online bookings.
- Search salons by name and city, with paginated results.
- Browse a salon's public service catalog, including available staff options, service durations, and prices.
- Check the earliest available appointment before booking.
- Book one or more services in sequence.
- Let the scheduler choose eligible staff, or request a specific eligible staff member.
- Receive a booking code and use it with the customer's phone number to cancel a booking.
- Browse and book without creating a customer account.

### Salon and staff management

- Register and sign in to access protected management features.
- Create a salon and configure its timezone, currency, business hours, and booking/deposit settings.
- Add registered users as salon staff and assign roles or management permissions.
- Create and maintain salon services, prices, durations, buffers, and eligible staff assignments.
- Let staff maintain their own working hours and service-specific prices or durations.
- View confirmed appointments over a date range, with manager and staff access scoped to their permissions.
- Manage salon closures and staff time off.
- Record deposits that have been confirmed outside the application and view payment receipts/history.

### Scheduling and platform capabilities

- Availability checks account for salon hours, staff working hours, time off, salon closures, service buffers, and confirmed bookings with active deposit deadlines.
- Multiple services in one booking are scheduled sequentially in the order submitted.
- Reference data such as provinces, cities, weekdays, and booking statuses is provided by the backend.
- Redis caches reference-data reads for five minutes, with cache invalidation when relevant data changes.
- A YARP reverse-proxy gateway provides the public API entry point.
- An optional Telegram bot supports public booking actions: salon/service selection, finding an available time, creating a booking, and cancellation.

## Technology stack

| Area | Technologies |
| --- | --- |
| Backend | .NET 10, C#, ASP.NET Core, Entity Framework Core, ASP.NET Core Identity |
| API gateway | YARP (Yet Another Reverse Proxy) |
| Backend orchestration | .NET Aspire |
| Frontend | Next.js 14, React 18, TypeScript 5 |
| UI and styling | Tailwind CSS 3, Radix UI, Lucide React |
| Frontend testing | Vitest |
| Observability | Sentry for the Next.js application; Serilog rolling file logs for the gateway |
| Database | PostgreSQL |
| Cache | Redis |
| Containers and routing | Docker, Docker Compose, Caddy |
| Orchestration manifests | Kubernetes, NGINX Ingress |
| Mobile shells | Kotlin Multiplatform, Compose Multiplatform, Android WebView, iOS WKWebView |

## System architecture

```text
                         ┌──────────────────────────┐
                         │      Customer / Staff     │
                         └────────────┬─────────────┘
                                      │
                         ┌────────────▼─────────────┐
                         │   Next.js Web Frontend   │
                         │     Persian / RTL UI     │
                         └────────────┬─────────────┘
                                      │
                         ┌────────────▼─────────────┐
                         │       YARP Gateway       │
                         └────────────┬─────────────┘
                                      │
                         ┌────────────▼─────────────┐
                         │      ASP.NET Core API    │
                         │   Application Services   │
                         └───────┬───────────┬──────┘
                                 │           │
                       ┌─────────▼───┐   ┌───▼────────┐
                       │ PostgreSQL  │   │   Redis    │
                       └─────────────┘   └────────────┘

                Android app ── WebView ──┐
                                        ├── Next.js Web Frontend
                   iOS app ── WKWebView ┘
```

### Main components

- **Web frontend:** A Next.js App Router application. It serves the Persian RTL customer discovery and booking experience as well as authenticated salon and staff pages.
- **Web API:** The ASP.NET Core application contains the backend application and infrastructure layers, identity, booking, salon, staff, scheduling, and reference-data operations.
- **Gateway:** A YARP reverse proxy exposes the API routes and forwards them to the internal Web API using service discovery in Aspire environments.
- **AppHost:** The .NET Aspire AppHost orchestrates the API, gateway, frontend, PostgreSQL, and local Redis resource. It passes service URLs and connection strings directly to the services; a checked-in `.env` file is not part of the local Aspire workflow.
- **Mobile:** The Android and iOS projects are native WebView containers for the existing web frontend. They reuse the web application rather than implementing a separate native booking interface.

## Repository layout

```text
.
├── Mobile/                   # Kotlin Multiplatform Android/iOS WebView clients
│   └── README.md             # Mobile setup and build instructions
├── backend/
│   ├── src/
│   │   ├── AppHost/          # .NET Aspire application orchestrator
│   │   ├── Web/              # ASP.NET Core Web API
│   │   ├── Gateway/          # YARP API gateway
│   │   ├── Application/      # Application/use-case layer
│   │   ├── Infrastructure/   # Persistence and infrastructure integrations
│   │   ├── ServiceDefaults/  # Shared Aspire service defaults
│   │   └── Shared/           # Shared service names and constants
│   └── README.md             # Backend setup and API documentation
├── db/                       # Database-related project files
├── frontend/
│   ├── app/                  # Next.js routes and UI
│   ├── src/api/              # Frontend API client, reference data, and types
│   └── package.json
├── k8s/                      # Kubernetes manifests
├── Caddyfile                 # Public HTTP/HTTPS routing
├── Dockerfile                # Root/container build configuration
└── docker-compose.yml        # Full-stack Docker Compose deployment
```

For more detailed component-specific instructions, see [`backend/README.md`](backend/README.md) and [`Mobile/README.md`](Mobile/README.md).

## How booking works

1. A customer searches the public salon directory by salon name and/or city.
2. The customer opens a salon catalog and chooses one or more services, with an optional staff preference.
3. The frontend requests availability from the API. The scheduler checks the salon and staff calendars, closures, time off, service buffers, and existing confirmed bookings.
4. The customer submits their contact details and creates the booking.
5. The API returns the booking details, including its booking code, selected service/staff information, appointment time, total, deposit amount, and payment deadline where applicable.
6. A customer can cancel through the public cancellation flow using the booking ID, booking code, phone number, and an optional reason.

Customers do not need an account for public discovery, availability checks, booking, or the documented cancellation flow. Salon setup and management operations require an authenticated account and the appropriate salon permissions.

## Local development

### Prerequisites

Install the following before starting the full application:

- **.NET SDK 10.0.100 or later compatible with the repository's `global.json`.**
- **Node.js LTS** and npm. The frontend Dockerfile currently uses Node.js 20.
- **Docker Desktop** or **Podman** to run the PostgreSQL and Redis containers used by local development.
- **.NET Aspire CLI** is recommended, but the AppHost can also be launched with the .NET CLI.

### Start the full application with Aspire

Run the following command from the repository root:

```bash
dotnet run --project backend/src/AppHost
```

Alternatively, when working from the `backend` directory, use the Aspire CLI:

```bash
aspire run
```

The AppHost starts and connects the local resources, then launches the Web API, API gateway, and Next.js frontend. Aspire injects the PostgreSQL and Redis connection strings and provides the gateway URL to the frontend through `BACKEND_API_URL`.

Use the Aspire dashboard to inspect service URLs, resource status, and logs. The gateway also exposes the Scalar API reference at `/scalar` on its HTTP endpoint.

### Build the backend

From the repository root:

```bash
cd backend
dotnet restore backend.slnx
dotnet build backend.slnx
```

### Run the frontend separately (optional)

The normal local workflow is to run the frontend through Aspire so that `BACKEND_API_URL` is provided automatically. To run the frontend process separately, configure `BACKEND_API_URL` in the process environment to point to a reachable gateway URL, then run:

```bash
cd frontend
npm ci
npm run dev
```

The Next.js development server uses its standard local development port, `3000`.

## Configuration and secrets

### Local Aspire configuration

The Aspire AppHost supplies service discovery URLs and resource connection strings directly to each process. **You do not need to create a `.env` file for the standard local Aspire workflow.**

Optional Telegram credentials can be added to AppHost user-secrets from the repository root:

```bash
dotnet user-secrets set "Telegram:BotToken" "<BOT-TOKEN>" \
  --project backend/src/AppHost/AppHost.csproj

dotnet user-secrets set "Telegram:WebhookSecret" "<WEBHOOK-SECRET>" \
  --project backend/src/AppHost/AppHost.csproj
```

Do not commit bot tokens, webhook secrets, database passwords, access tokens, or other credentials.

### Docker Compose environment variables

For a Compose deployment, provide configuration through your shell, CI/CD environment, or secret manager. The Compose file expects `POSTGRES_PASSWORD`; `PUBLIC_DOMAIN` and Telegram settings are optional at the Compose level:

| Variable | Required | Purpose |
| --- | --- | --- |
| `POSTGRES_PASSWORD` | Yes | PostgreSQL password |
| `PUBLIC_DOMAIN` | No | Public hostname served by Caddy; defaults to `localhost` |
| `TELEGRAM_BOT_TOKEN` | No | Telegram bot token when the bot is enabled |
| `TELEGRAM_WEBHOOK_SECRET` | No | Secret used to validate Telegram webhook requests |

Example shell configuration:

```bash
export POSTGRES_PASSWORD='<LONG-RANDOM-PASSWORD>'
export PUBLIC_DOMAIN='reservation.example.com'
export TELEGRAM_BOT_TOKEN=''
export TELEGRAM_WEBHOOK_SECRET=''
```

Use strong unique secrets in real deployments. Never paste production values into source files or commit them to Git.

## API overview

The YARP gateway is the public entry point for backend API requests. It preserves API paths such as `/api/bookings` and forwards them to the internal Web API.

### Public customer endpoints

| Method | Endpoint | Purpose |
| --- | --- | --- |
| `GET` | `/api/salons?searchTerm={text}&city={city}&page=1&pageSize=20` | Search bookable salons |
| `GET` | `/api/salons/{salonId}/catalog` | Get a salon's public service catalog and eligible staff options |
| `POST` | `/api/bookings/availability` | Find the earliest available slot and calculate booking totals |
| `POST` | `/api/bookings` | Create a customer booking |
| `POST` | `/api/bookings/{bookingId}/cancel` | Cancel a booking using its booking code and customer phone |

Availability request example:

```json
{
  "salonId": "00000000-0000-0000-0000-000000000001",
  "services": [
    {
      "serviceId": "00000000-0000-0000-0000-000000000002",
      "staffMembershipId": null
    }
  ]
}
```

Set `staffMembershipId` to `null` or omit it to let the scheduler select an eligible staff member. For multiple services, the scheduler processes them sequentially in the order supplied.

To create a booking, submit the availability request fields together with `customerName`, `customerPhone`, and optionally `customerEmail` and `customerNote`. The response includes a booking code and the calculated booking details.

### Identity and salon management endpoints

Salon management requires authentication. Register and sign in through the Identity API, then send the returned access token in the request header:

```http
Authorization: Bearer <ACCESS-TOKEN>
```

| Method | Endpoint | Purpose |
| --- | --- | --- |
| `POST` | `/api/identity/register` | Register an account |
| `POST` | `/api/identity/login` | Sign in and obtain a bearer token |
| `POST` | `/api/salons` | Create a salon for the signed-in owner |
| `GET`, `PUT` | `/api/salons/{salonId}` | Read or update salon configuration |
| `POST` | `/api/salons/{salonId}/staff` | Add an existing registered user as staff |
| `POST` | `/api/salons/{salonId}/services` | Create a salon service and staff assignments |
| `GET` | `/api/salons/{salonId}/bookings` | Read confirmed appointments in a UTC date range |
| `PUT` | `/api/salons/{salonId}/staff/me/schedule` | Update the signed-in staff member's schedule and service settings |

Additional management routes cover staff membership, service updates, salon closures, staff time off, and reference data. Access is restricted according to the user's role and salon membership.

### Deposit records

Authenticated salon members can record a deposit after confirming that the payment was received through an external method:

- `POST /api/bookings/{bookingId}/payments` records a manually confirmed deposit.
- `GET /api/bookings/{bookingId}/payments?salonId={salonId}` reads payment history and receipts.

**These endpoints do not integrate with a payment gateway or process card payments.** They record payments confirmed outside the application. The API supports an idempotency key to help prevent duplicate receipt entries.

### API documentation and health check

- Scalar API reference: `/scalar` on the gateway endpoint.
- Health check: `/healthz` on the public application endpoint.

For the complete endpoint details and request notes, see [`backend/README.md`](backend/README.md).

## Running tests

### Backend

From the `backend` directory:

```bash
dotnet test
```

The backend solution includes unit, integration, and functional tests. Aspire supplies the required local infrastructure for tests that depend on PostgreSQL or Redis.

### Frontend

From the `frontend` directory:

```bash
npm ci
npm test
```

Run the frontend test suite once with coverage using:

```bash
npm run coverage
```

The frontend package uses Vitest. The `npm test` script starts Vitest in its default interactive mode.

## Mobile applications

The `Mobile/` directory contains a Kotlin Multiplatform project with a shared Compose Multiplatform UI. The Android app displays the existing web frontend in an Android `WebView`; the iOS app displays it in a `WKWebView`. These are WebView clients, not separate native implementations of the booking workflows.

### Android

- Android Studio
- JDK 17 or later
- Android SDK 36
- Gradle 8.14.3 (configured by the project)

Start Aspire from the repository root, then open `Mobile/` in Android Studio and run the `androidApp` configuration on an emulator. The default emulator frontend URL is `http://10.0.2.2:3000`.

To install the debug app from the `Mobile` directory with a running emulator:

```bash
gradle :androidApp:installDebug
```

### iOS

- macOS
- Xcode
- A Gradle installation available to Xcode's build phase

Open `Mobile/iosApp/iosApp.xcodeproj` in Xcode and run the `iosApp` scheme on an iOS simulator. The simulator uses `http://localhost:3000` by default.

For physical devices and release builds, configure the mobile apps to use a network-accessible or deployed HTTPS frontend URL. Do not ship emulator or development URLs in a release build.

See [`Mobile/README.md`](Mobile/README.md) for the full platform-specific setup notes.

## Docker deployment

The root `docker-compose.yml` provides a multi-container deployment containing:

- PostgreSQL with persistent storage
- Redis with persistent storage
- ASP.NET Core Web API
- YARP API gateway
- Next.js frontend
- Caddy reverse proxy for HTTP/HTTPS routing

### Deploy with Docker Compose

On a Linux server with Docker Engine and Docker Compose installed, configure the required environment variables and start the stack from the repository root:

```bash
export POSTGRES_PASSWORD='<LONG-RANDOM-PASSWORD>'
export PUBLIC_DOMAIN='reservation.example.com'

# Optional Telegram integration
export TELEGRAM_BOT_TOKEN=''
export TELEGRAM_WEBHOOK_SECRET=''

docker compose up -d --build
```

Check container status and logs:

```bash
docker compose ps
docker compose logs -f web
```

Caddy routes `/api/*` to the gateway and all other paths to the Next.js frontend. It automatically obtains HTTPS certificates for a valid public domain.

Before deploying, ensure that:

- The domain's DNS A/AAAA records point to the server.
- TCP ports `80` and `443`, and UDP port `443`, are open in the firewall.
- Production secrets are supplied through a secure environment or secret store.

Useful maintenance commands:

```bash
# Stop containers and preserve named volumes
docker compose down

# Follow logs for all application-facing services
docker compose logs -f web gateway frontend caddy

# WARNING: also deletes PostgreSQL and Redis data volumes
docker compose down -v
```

## Kubernetes deployment

The `k8s/` directory contains manifests for deploying the Web API, gateway, frontend, PostgreSQL, Redis, configuration, and ingress resources.

The deployment configuration includes:

- NGINX Ingress routing `/api` to the gateway and `/` to Next.js.
- Multiple replicas for the Web API, gateway, and frontend, with horizontal pod autoscaling configuration.
- Persistent volumes for PostgreSQL and Redis.
- Redis-backed shared ASP.NET Core Data Protection keys so bearer tokens can be handled across API replicas.
- Readiness, liveness, and startup probes, plus PodDisruptionBudgets.
- Kubernetes Secrets for database credentials and optional Telegram credentials.

A cluster must provide a working `LoadBalancer` implementation for the NGINX Ingress controller, such as a cloud-provider load balancer or MetalLB on bare metal. A persistent-volume-capable StorageClass is also required.

### Build container images

From the repository root:

```bash
docker build -t <REGISTRY>/reservation-web:<TAG> --target web ./backend
docker build -t <REGISTRY>/reservation-gateway:<TAG> --target gateway ./backend
docker build -t <REGISTRY>/reservation-frontend:<TAG> ./frontend

docker push <REGISTRY>/reservation-web:<TAG>
docker push <REGISTRY>/reservation-gateway:<TAG>
docker push <REGISTRY>/reservation-frontend:<TAG>
```

Update the image references in the deployment manifests (or patch the deployments after applying the manifests), configure the domain and TLS secret, create the database Secret, and then deploy:

```bash
kubectl apply -k k8s
kubectl get all,pvc,ingress,hpa -n reservation
```

Check rollout status:

```bash
kubectl rollout status deployment/web -n reservation
kubectl rollout status deployment/gateway -n reservation
kubectl rollout status deployment/frontend -n reservation
```

Review and customize the manifests in `k8s/` for your registry, domain, storage class, TLS configuration, and cluster environment before applying them. Do not commit real credentials, TLS private keys, or production configuration to the repository.

## Optional Telegram booking bot

The optional Telegram integration supports public booking actions: selecting a salon and service, finding the earliest available slot, creating a booking, and cancelling an existing booking using the required booking details.

Configure `Telegram:BotToken` and `Telegram:WebhookSecret` through Aspire user-secrets for local development, or through the deployment secret store for production. The public gateway must expose:

```text
POST /api/telegram/webhook
```

After the application is reachable over HTTPS, configure the Telegram webhook with the Bot API `setWebhook` method and the same webhook secret. Never commit the bot token or webhook secret. Detailed commands are available in [`backend/README.md`](backend/README.md).

## Operational notes

- **No checked-in `.env` is required** for the normal Aspire workflow. Compose deployment values are read from the environment.
- Public discovery and booking endpoints do not require a customer account; salon administration requires authenticated permissions.
- The payment-recording endpoints document manually confirmed deposits; they are not a payment processor integration.
- The mobile apps load the shared web frontend inside native web views.
- The Kubernetes manifests run PostgreSQL and Redis as single-instance workloads with persistent storage. This is not, by itself, a highly available database/cache architecture; consider managed services or database operators and define backup/restore procedures for production.
- Each API pod currently runs the booking-expiration worker, and API startup includes database migration/seeding behavior. Review those behaviors before increasing API replica counts in a production environment.

## Contributing

Contributions, bug reports, and suggestions are welcome.

1. Fork the repository.
2. Create a focused feature branch.
3. Make your changes and add or update tests where appropriate.
4. Run the relevant backend and frontend test suites.
5. Open a pull request with a clear description of the change and any relevant screenshots or API notes.

Please avoid committing secrets, generated build output, local database files, or machine-specific configuration.

## License

A license has not yet been specified in this repository. Unless a license is added, reuse and redistribution are not granted by default.
