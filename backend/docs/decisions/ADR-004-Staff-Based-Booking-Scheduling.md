# ADR-004: Staff-Based Booking Scheduling and Deposit Expiration

## Status

Accepted

## Date

2026-12-23

## Context

Online bookings need to account for salon business hours, staff working hours, staff time off, salon closures, service duration, and existing reservations. A customer can select multiple services, but they must be scheduled sequentially; staff members may serve different customers concurrently. The domain already stores booking item snapshots, per-staff service duration and price, buffered busy ranges, and booking payment deadlines.

## Decision

- Find the earliest valid start time and choose eligible staff per service; honor an explicitly requested staff member when provided.
- Schedule services in request order without overlapping customer appointments. Treat busy ranges as half-open intervals and include each service's configured buffers.
- Persist service name, duration, price, staff assignment, and busy range on booking items as a booking-time snapshot.
- Make `Confirmed`, `Cancelled`, and `Expired` the only booking lifecycle states. A booking is confirmed when created; an unpaid deposit does not create a separate pending state.
- When a deposit is due, use a five-minute deadline if the first service starts in less than thirty minutes, otherwise thirty minutes. Keep the staff capacity occupied until the deadline, clear the deadline after the deposit is fully paid, and expire unpaid bookings asynchronously.
- Serialize booking creation, cancellation, payment registration, and expiration per salon using a PostgreSQL transaction-scoped advisory lock.

## Rationale

Per-staff schedules allow unrelated services to happen concurrently without double-booking a staff member. Sequential services provide a clear estimated visit duration and prevent overlapping services for one customer. Snapshots keep an existing booking stable if a service's current price or duration changes. Explicit lifecycle states make capacity release unambiguous. The salon lock prevents two concurrent requests from observing the same free capacity and both claiming it.

## Consequences

**Easier:**
- The availability query returns an actionable earliest slot and selected staff for each service.
- Cancellation and expiration release staff capacity without deleting booking history.
- Payment registration is idempotent and can safely be retried by a payment integration.

**Harder:**
- Booking write paths require PostgreSQL and a transaction that holds the salon advisory lock.
- Payment-provider integration must call the application payment-registration use case with a verified payment event and stable idempotency key.
- Expiration is processed by a hosted service on a periodic interval, so capacity is freed immediately in scheduling logic when a deadline passes and persisted as `Expired` on the next sweep.