# ADR-005: Identity Linking and Salon Management

## Status

Accepted

## Date

2026-12-23

## Context

Salon owners and staff authenticate through ASP.NET Core Identity, while salon memberships and profiles belong to the application domain. The application needs to associate authenticated accounts with salon owners and staff, let salon managers maintain salon setup, and allow each staff member to manage their own working hours and service offerings.

## Decision

- Expose ASP.NET Core Identity API endpoints for registration and token-based login.
- Store the Identity account ID in a nullable, unique `User.identity_user_id` column instead of assuming that an Identity key and a domain user key are the same value.
- Create the salon owner as an active membership with a management-enabled position. Management authorization uses the position's explicit `can_manage` permission, not its localized display name.
- Require active salon membership for staff payment recording; require a management-enabled membership for salon-wide setup, staff onboarding, and service creation.
- Let staff update their own working hours and active salon-service offerings. Preserve `StaffService` rows referenced by historical booking items by deactivating removed offerings instead of deleting them.

## Rationale

Identity persistence and application domain persistence have different responsibilities and key lifecycles, so their relationship must be explicit. A stable identity identifier avoids key-shape assumptions and supports one user joining multiple salons. A separate permission flag keeps role labels localizable and allows salon-specific job titles. Preserving service-assignment records protects booking history and composite foreign-key relationships.

## Consequences

**Easier:**
- A signed-in account can be linked unambiguously to one domain user and multiple salon memberships.
- Salon managers and staff have distinct authorization boundaries.
- Job titles can be entered in Persian or another language without changing authorization behavior.

**Harder:**
- New Identity accounts need to be explicitly associated with a salon by a manager.
- Changing a position's management permission is a deliberate role-management operation rather than a side effect of changing its display name.