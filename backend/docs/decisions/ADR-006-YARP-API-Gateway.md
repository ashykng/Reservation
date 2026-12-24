# ADR-006: YARP API Gateway as Public Entry Point

## Status

Accepted

## Date

2026-12-24

## Context

The application currently exposes its Web API directly to the frontend and external clients. Aspire already provides service discovery and orchestration, and the application may add backend services that should be reached through one stable API entry point.

## Decision

Add a dedicated ASP.NET Core gateway using YARP. Aspire exposes the gateway externally, keeps the Web API internal, and configures the frontend to send API requests to the gateway. The gateway resolves backend destinations through Aspire service discovery.

## Rationale

YARP integrates with ASP.NET Core and supports configurable routes and clusters without introducing another hosting platform. Using Aspire service discovery avoids hard-coded backend ports and lets additional services be routed through the same public entry point later. Direct frontend-to-Web-API access would retain a separate public backend address and bypass that boundary.

## Consequences

**Easier:**
- Frontend and external clients use one stable API endpoint.
- Backend service addresses remain managed by Aspire rather than gateway configuration.
- New backend routes can be introduced centrally.

**Harder:**
- Requests add a gateway hop and its availability must be monitored.
- Proxy routes and forwarded headers require care as new services and authentication flows are added.
- The Web API is no longer directly exposed by the main Aspire AppHost.