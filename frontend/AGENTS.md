# AGENTS.md — Reservation Frontend

## Mission and Scope

This repository is the Persian, right-to-left salon-management frontend for a reservation platform. It is built with Next.js 14 App Router, React 18, TypeScript, Tailwind CSS, Radix UI/shadcn-style components, Vitest, and Sentry. It is a frontend-only client: do not connect application code directly to a database. All business data and mutations must go through the backend API.

## Essential Commands

Run commands from the repository root.

```sh
npm install
npm run dev
npm run build
npm run lint
npm test
npm run coverage
npx vitest run tests/unit/api/backend-client.test.ts
```

-   `npm run dev`: start the Next.js development server.
-   `npm run build`: perform a production build; use this for integration validation.
-   `npm run lint`: run the Next.js lint task. Do not substitute an unrelated formatter or linter unless necessary.
-   `npm test`: start Vitest in watch mode.
-   `npm run coverage`: run the full coverage suite once.

Before finishing a substantive change, run the narrowest relevant tests first, then `npm run lint` and, for routing/server/client integration changes, `npm run build`.

## Environment and Local Setup

-   Prefer running the frontend through the Aspire AppHost, which injects `BACKEND_API_URL`. For direct runs, provide it through the process environment; do not require a `.env.local` file.
-   `BACKEND_API_URL` is the backend origin only; do not include `/api`. The API client adds `/api/...` itself.
-   Do not commit environment files or secrets; use Aspire references, process environment, or a local secret store.
-   Backend development profile default: `http://localhost:5229`.
-   Sentry variables are optional local configuration. Never log auth tokens, refresh tokens, or personal customer data.

## Architecture Map

-   `app/`: Next.js App Router pages, layouts, server actions, and application UI.
-   `app/(auth)/`: sign-in and sign-up routes and authentication actions.
-   `app/_components/`: reusable client components, including the booking composer and shared form helper.
-   `app/_components/ui/`: base UI primitives.
-   `src/api/backend-client.ts`: backend contract types and the single HTTP integration layer.
-   `config.ts`: shared cookie names.
-   `middleware.ts`: access/refresh authentication enforcement and cookie refresh.
-   `tests/unit/`: Vitest unit tests, grouped by API and clean-architecture intent.
-   `app/globals.css`: Tailwind base styles and project-specific reusable component classes.
-   `tailwind.config.ts`: Tailwind theme and content configuration.
-   `next.config.mjs`: Next/Sentry wrapper configuration.

The repository name and test folders reference clean architecture, but the implementation currently mixes server actions and UI in the `app/` layer while keeping transport types and HTTP calls in `src/api/backend-client.ts`. Preserve clear boundaries rather than adding a second API abstraction without a concrete need.

## Backend Integration Rules

-   Make backend calls only through `src/api/backend-client.ts` or a server action that intentionally delegates to it.
-   Keep endpoint paths, HTTP methods, payloads, and backend DTO types aligned with that file.
-   Use `BackendApiError` for backend HTTP failures; preserve useful status codes and user-facing Persian messages.
-   `request<T>()` is the shared fetch wrapper. Use `cache: "no-store"`; do not accidentally add Next caching to authenticated or time-sensitive data.
-   Add bearer authorization through the client wrapper's `accessToken` parameter, not manually in components.
-   Do not accept or synthesize an API contract that is not implemented. Public salon discovery and catalog are available through anonymous backend routes; management operations remain membership-protected.
-   The availability API does not accept a preferred booking time. The backend computes the first available slot; UI changes must not imply manual time selection.
-   Public discovery/catalog endpoints do not exist in the current contract. This application remains an authenticated salon-management panel.
-   Payment registration is manual payment entry, not an online payment gateway.

## Authentication and Salon Context

-   Access and refresh tokens are stored in HttpOnly cookies.
-   Shared cookie names come from `config.ts`; never rename or duplicate these constants.
-   The selected salon ID is stored in `reservation_salon_id`.
-   Keep middleware access-token/refresh-token behavior intact.
-   Server actions must verify both session and selected-salon context before protected mutations.
-   Use `readSalonContext()` or an equivalent centralized check rather than repeating partial checks.
-   Preserve secure cookie behavior: HttpOnly, `sameSite: "lax"`, production `secure`, and deliberate max-age values.
-   Logout must clear access, refresh, and salon cookies.
-   Authentication redirects belong in server code and middleware; do not expose tokens to client components.

## Server/Client Boundary

-   Files in `app/` that start with `"use server"` are server actions, not routes or client helpers.
-   Components using hooks or browser APIs must start with `"use client"`.
-   Pass serializable props between server and client components only.
-   Keep secrets and access tokens in server modules/actions, never in browser state or client request code.
-   `ActionForm` is the shared mutation form wrapper. Reuse it for form mutations and preserve its pending/error/success behavior unless the task requires a deliberate UX change.
-   `BookingComposer` is client-side orchestration: availability and booking remain server-action calls, while UI state stays in the component.
-   Call `revalidatePath("/")` after successful mutations that change dashboard data.
-   Use `router.refresh()` for client action forms after successful server mutations.

## Forms, Validation, and Errors

-   Treat form inputs as untrusted. Trim text, validate required values, and convert numbers only with explicit checks.
-   Existing server actions return `{ error?: string; success?: string }`, availability data, or booking receipts. Preserve these result shapes for compatible forms.
-   Show errors through Persian UI copy and `role="alert"` or `role="status"` as appropriate.
-   Catch unknown errors safely and never expose raw secrets or stack traces.
-   Convert `datetime-local` values to ISO UTC in `ActionForm` before salon closure or staff time-off mutations.
-   Validate same-day/chronological ranges before submitting (for example, opening time before closing time).
-   Preserve the 1–8 service limit in booking workflows unless the backend contract changes.
-   Do not accept a customer-requested booking time: create-booking actions currently submit the chosen services only.

## UI and Localization

-   The application is Persian (`lang="fa"`) and RTL (`dir="rtl"`).
-   Use English identifiers for code and file symbols, but Persian text for user-facing labels, validation, success, and error messages.
-   Date/time display must respect the salon timezone. UTC values returned by the backend should be formatted locally for display.
-   Keep inputs that contain URLs, tokens, IDs, currency codes, email, phone, or clock values left-to-right with `dir="ltr"` and left-aligned text where appropriate.
-   Reuse Tailwind and the project classes in `app/globals.css`: `.field`, `.primary-button`, `.secondary-button`, `.danger-button`, `.panel-card`, `.section-title`, `.nav-item`, `.nav-chip`.
-   Base UI components belong in `app/_components/ui/`; feature components belong alongside app features or in `app/_components/`.
-   Use `cn()` from `app/_components/utils.ts` for conditional Tailwind class merging.
-   Preserve responsive behavior, RTL layout, and keyboard accessibility when editing dashboard sections.
-   Lucide is the project icon library. Continue using Radix or shadcn-style primitives where a new primitive already exists.

## TypeScript and Code Style

-   TypeScript strict mode is enabled. Do not weaken strictness or add `any` unless a third-party boundary genuinely requires it and the type is documented.
-   Prefer explicit exported types for API DTOs and component props.
-   Use the `@/*` alias for workspace imports, for example `@/src/api/backend-client` and `@/app/actions`.
-   Match surrounding formatting in the file: tabs are common in server/action/API modules, while older auth/UI files use mixed single quotes. Avoid unnecessary whole-file formatting.
-   Do not modify or depend on generated files such as `.next/**`, `next-env.d.ts`, `tsconfig.tsbuildinfo`, or `node_modules`.
-   Keep payload objects and form parsing close to the server action that sends them.
-   Do not add environment-dependent behavior directly to browser components.

## Testing

-   Vitest is configured in `vitest.config.ts` with the `@` alias and Istanbul coverage.
-   Unit tests live under `tests/unit/` and should use mocked `fetch` for backend-client behavior.
-   Stub environment values with `vi.stubEnv()` and globals with `vi.stubGlobal()`; restore them in `afterEach`.
-   Assert endpoint URLs, HTTP methods, request bodies, authorization headers, and `BackendApiError.status` where relevant.
-   Add tests for every change to endpoint contracts, URL construction, auth headers, error parsing, or action validation.
-   Test server-action behavior only where the Next.js environment and cookie mocks support it deterministically.
-   Keep tests independent and deterministic; no real backend or network calls.
-   Run `npx vitest run` for a complete single-pass test run before finalizing.

## Change Workflow

1. Inspect the relevant page/component, server action, backend client type, and existing test together.
2. Confirm whether the backend contract already supports the requested behavior.
3. Make the smallest coherent change across UI, action, client contract, and tests.
4. Preserve existing Persian copy and RTL conventions.
5. Run focused tests, lint, and then build when the change crosses server/client or routing boundaries.
6. Review the diff for accidental generated files, secrets, token logging, or unrelated formatting.

## Pre-Change and Review Checklist

-   Does the change call a real backend endpoint through `src/api/backend-client.ts`?
-   Are access tokens read only in server/middleware code?
-   Is the selected salon context present and authorized before mutations?
-   Are FormData values validated and normalized before API calls?
-   Is `revalidatePath("/")` used only after successful mutations?
-   Does the UI remain Persian and RTL, including date/time and currency presentation?
-   Are loading, success, empty, and error states handled?
-   Did tests cover the new or changed behavior?
-   Are environment files and secrets excluded from commits?
-   Did the change avoid `.next`, `node_modules`, IDE files, and build artifacts?

## Current Product Constraints to Preserve

-   Reservations are scheduled by the backend at the first available time, not by a customer-selected start time.
-   A customer may select up to eight services for availability and booking.
-   Every active salon service should have at least one assigned active, bookable staff member.
-   Staff must already exist in the Identity system before being invited to a salon.
-   Salon closures, staff time-off, and reservation times use timezone/UTC-sensitive values.
-   The dashboard is authenticated and salon-scoped. Public discovery/catalog and customer booking live under `/salons`; keep them separate from management routes.
