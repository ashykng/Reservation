# Reservation frontend

Next.js frontend for the Reservation backend. Authentication and todo data are loaded through the backend HTTP API; this application does not connect directly to a database.

## Setup

1. Install dependencies with `npm install`.
2. Set `BACKEND_API_URL` in `.env.local`. A local file is included for the backend Web project's HTTP profile (`http://localhost:5229`); `.env.example` documents the same setting.
3. If running the backend through Aspire instead, replace the value with the Web API URL shown in the Aspire dashboard.
4. Start the frontend with `npm run dev`.

Next.js automatically loads `.env.local`; the API adapter reads `process.env.BACKEND_API_URL` and appends `/api` to it. Do not include `/api` in the configured origin. The frontend calls the backend's `/api/Users` Identity endpoints and `/api/TodoLists` and `/api/TodoItems` endpoints. Sign-in uses email/password and stores the backend access and refresh tokens in HttpOnly cookies. The backend must be reachable from the Next.js server and middleware runtime.

The API adapter lives in `src/api/backend-client.ts`. It centralizes the current backend contract and can later be replaced with or backed by an NSwag-generated client when one is added.
