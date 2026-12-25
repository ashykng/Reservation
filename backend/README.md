# backend

The project was generated using the [Clean.Architecture.Solution.Template](https://github.com/jasontaylordev/CleanArchitecture) version 11.0.0.

## Prerequisites

- The [.NET SDK](https://dotnet.microsoft.com/download) for `net10.0` (`global.json` sets the minimum version)
- [Node.js](https://nodejs.org/) (LTS), if the solution includes an Angular or React client
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or [Podman](https://podman.io/), if the solution uses SQL Server or PostgreSQL. Aspire runs the database and Redis in containers for local development and the functional tests.
- The [Aspire CLI](https://aspire.dev/get-started/install-cli/) (recommended)

Alternatively, open the solution in the included [Dev Container](#dev-container), which has everything installed.

## Build

Run `dotnet build` to build the solution.

## Run

To run the application:

Using the [Aspire CLI](https://aspire.dev/get-started/install-cli/) (recommended):

```bash
aspire run
```

Or using the .NET CLI:

```bash
dotnet run --project ./src/AppHost
```

The Aspire dashboard will open automatically, showing the application URLs and logs.

## API Gateway

Aspire runs a YARP-based API gateway as the public entry point for backend requests. The gateway forwards requests to the Web API using Aspire service discovery, preserving paths such as `/api/bookings` and `/scalar`. The frontend receives the gateway URL through `BACKEND_API_URL`; the Web API itself is kept internal to the Aspire application. Gateway errors and failed `5xx` responses are also written to daily rolling files under `src/Gateway/logs`, independently of Aspire's logs; files older than the 30 most recent daily files are removed automatically.

## Booking API

The public booking flow exposes the earliest available slot, creates a confirmed booking, and allows customers to cancel with their booking code and phone number.

Customers can discover salons and their online-bookable services without signing in:

```http
GET /api/salons?searchTerm={text}&city={city}&page=1&pageSize=20
GET /api/salons/{salonId}/catalog
```

The salon list includes active salons that accept online bookings and have at least one active service/staff offer. The public catalog returns each service with its eligible staff options, durations, and prices. Use the returned service and optional staff IDs with the availability endpoint to get the current earliest appointment, exact total, and deposit before creating the booking. Booking and availability requests do not require a customer account.

```http
POST /api/bookings/availability
```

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

Omit `staffMembershipId` or set it to `null` to let the scheduler choose eligible staff. Multiple services are scheduled sequentially in the order provided. Availability accounts for salon and staff working hours, staff time off, salon closures, service buffers, and confirmed bookings with active deposit deadlines.

Create a booking with `POST /api/bookings` using the availability request plus `customerName`, `customerPhone`, optional `customerEmail`, and optional `customerNote`. The response includes the booking code, selected staff/services, UTC start and estimated end, total price, deposit amount, and payment deadline. Cancel with `POST /api/bookings/{bookingId}/cancel`, providing `salonId`, `bookingCode`, `customerPhone`, and an optional `reason` in the request body.

An authenticated salon member can record a manually confirmed deposit through `POST /api/bookings/{bookingId}/payments`; this route does not call a payment gateway. The server records the payment time and returns its receipt. Read the full payment history with `GET /api/bookings/{bookingId}/payments?salonId={salonId}`. Both routes require a bearer token, and the request's idempotency key prevents duplicate receipt entries.

## Code Styles & Formatting

The template includes [EditorConfig](https://editorconfig.org/) support to help maintain consistent coding styles for multiple developers working on the same project across various editors and IDEs. The **.editorconfig** file defines the coding styles applicable to this solution.

## Code Scaffolding

The template includes support to scaffold new commands and queries.

Start in the `./src/Application/` folder.

Create a new command:

```
dotnet new ca-usecase --name CreateTodoList --feature-name TodoLists --usecase-type command --return-type int
```

Create a new query:

```
dotnet new ca-usecase -n GetTodos -fn TodoLists -ut query -rt TodosVm
```

If you encounter the error _"No templates or subcommands found matching: 'ca-usecase'."_, install the template and try again:

```bash
dotnet new install Clean.Architecture.Solution.Template::11.0.0
```

## Test

The solution contains unit, integration, and functional tests.

To run the tests:

```bash
dotnet test
```

## Dev Container

The `.devcontainer` folder configures a [Dev Container](https://containers.dev/) with the .NET SDK, the Aspire CLI, Docker and (for Angular or React solutions) Node.js. In VS Code, install the Dev Containers extension and select **Reopen in Container**, or open the repository in GitHub Codespaces. See [.devcontainer/README.md](.devcontainer/README.md) for details, including the certificate warning you may see in your browser.

## Deploy

To deploy the solution to Azure, see the [deployment guide](https://cleanarchitecture.jasontaylor.dev/docs/getting-started/deployment/).

## Architectural Decisions

Key design decisions are documented as [Architecture Decision Records](docs/decisions/).

## Help

To learn more about the template go to the [project website](https://cleanarchitecture.jasontaylor.dev). Here you can find additional guidance, request new features, report a bug, and discuss the template with other users.

## Salon Setup and Staff Onboarding

Register and sign in through the Identity API before using salon management routes:

- `POST /api/identity/register` creates an account.
- `POST /api/identity/login` returns a bearer token; send it as `Authorization: Bearer <token>`.
- `POST /api/salons` creates a salon and makes the signed-in user its owner. Include the salon timezone, currency, booking/deposit settings, and weekly business hours.
- `GET` and `PUT /api/salons/{salonId}` retrieve or update salon details and booking settings. These routes require an active manager membership.
- `GET /api/salons` and `GET /api/salons/{salonId}/catalog` are public customer discovery routes; management routes remain authenticated.
- `POST /api/salons/{salonId}/staff` adds a previously registered account by email, with a job title, optional management permission, staff profile, and initial working hours.
- `POST /api/salons/{salonId}/services` creates a salon service and its duration, price, buffers, and eligible staff assignments.
- `GET /api/salons/{salonId}/services` lists active service options for active salon members.
- `PUT /api/salons/{salonId}/staff/me/schedule` lets an authenticated staff member maintain their own working hours and service-specific duration/price. Inactive service assignments remain stored to preserve booking history.
- `GET /api/salons/{salonId}/bookings?from={utc}&to={utc}&staffMembershipId={id}` lists confirmed appointments in a UTC range of up to 31 days. Managers can optionally filter by staff; staff can only view their own appointments.
- Reference data is available through public `GET /api/catstatus` and `GET /api/catstatus/{id}`, `GET /api/baseinfo?catStatusId={id}` and `GET /api/baseinfo/{id}`, `GET /api/province` and `GET /api/province/{id}`, and `GET /api/city` and `GET /api/city/{id}` endpoints. Filter cities for one province with `GET /api/city/findallFilterByprovince/{provinceId}`.
- Reference-data reads use Redis with a five-minute TTL and cache invalidation after writes; category changes also invalidate base-info data, and province changes invalidate cities. Aspire starts Redis for local runs; provide a managed Redis-compatible endpoint through `ConnectionStrings:redis` for publishing or running the Web API outside Aspire.
- Administrators manage lookup categories and values with `POST`, `PUT /{id}`, and `DELETE /{id}` on `/api/catstatus` and `/api/baseinfo`; province and city data have the same routes under `/api/province` and `/api/city`. All write endpoints require an administrator bearer token. A province with cities, a category with values, and system booking statuses cannot be deleted.
- The `booking-status` category and its `Confirmed`, `Cancelled`, and `Expired` values are seeded. Booking rows reference these values by `status_id`; the reference-data migration preserves existing booking statuses while converting the schema.
- The `weekday` category is seeded with Persian names and numeric codes matching .NET `DayOfWeek` (`Sunday = 0` through `Saturday = 6`); display order starts with Saturday.
- The reference-data seed includes all 31 Iranian provinces and 1,481 cities from [sajaddp/list-of-cities-in-Iran](https://github.com/sajaddp/list-of-cities-in-Iran) version 3.1.2. The upstream dataset is licensed under GPL-3.0; see its repository for the license and data details.
- Managers can update/deactivate a staff member with `PUT /api/salons/{salonId}/staff/{staffMembershipId}` and update/deactivate a service with `PUT /api/salons/{salonId}/services/{serviceId}`. Historical booking snapshots are retained.
- Managers list, add, and remove salon closures with `GET`/`POST /api/salons/{salonId}/closures` and `DELETE /api/salons/{salonId}/closures/{closureId}`. Add closures with UTC `startsAt`, `endsAt`, and optional `reason`.
- Staff can view and manage their own time off; managers can manage any staff member's time off through `GET`/`POST /api/salons/{salonId}/staff/{staffMembershipId}/time-off` and `DELETE /api/salons/{salonId}/staff/{staffMembershipId}/time-off/{timeOffId}`. A closure or time-off range that overlaps an existing confirmed appointment is rejected.
- `POST /api/bookings/{bookingId}/payments` lets an authenticated salon member record a manually confirmed payment; `GET /api/bookings/{bookingId}/payments?salonId={salonId}` returns the payment history and receipts. These routes do not call a payment gateway.

Salon setup routes require a bearer token. Staff must register an Identity account before a manager can add them to a salon.

## Telegram Booking Bot

The Telegram bot is limited to public booking actions: choose a salon and service, find the earliest slot, create a booking, and cancel it by booking code and customer phone.

Configure the Web API from the environment; never commit the bot token:

```sh
export Telegram__BotToken='<new-bot-token-from-BotFather>'
export Telegram__WebhookSecret='<long-random-webhook-secret>'
dotnet run --project ./src/AppHost
```

The public AppHost/Gateway URL must expose `POST /api/telegram/webhook`. With an HTTPS tunnel or production gateway URL:

```text
https://<public-host>/api/telegram/webhook
```

Set the Telegram webhook with the same secret header and rotate the bot token after it has been exposed:

```http
POST https://api.telegram.org/bot<new-token>/setWebhook
Content-Type: application/json

{
  "url": "https://<public-host>/api/telegram/webhook",
  "secret_token": "<long-random-webhook-secret>",
  "allowed_updates": ["message", "callback_query"]
}
```
