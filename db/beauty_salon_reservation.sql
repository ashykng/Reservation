-- ============================================================================
-- Beauty Salon Reservation Database (PostgreSQL 13+)
-- Schema: beauty_reservation
--
-- Notes:
--   * All timestamps are stored as timestamptz; each salon has an IANA timezone.
--   * Customer/service prices and durations are snapshotted on booking_items.
--   * A booking may contain multiple sequential services, each assigned to a
--     specific staff member.
--   * A GiST exclusion constraint prevents overlapping active work for staff.
--   * The slot functions suggest availability; the final INSERT is still
--     protected by the exclusion constraint against concurrent booking races.
-- ============================================================================

BEGIN;

CREATE EXTENSION IF NOT EXISTS btree_gist;
CREATE SCHEMA IF NOT EXISTS beauty_reservation;
SET search_path = beauty_reservation, public;

-- ---------------------------------------------------------------------------
-- ENUMS
-- ---------------------------------------------------------------------------

CREATE TYPE access_role AS ENUM (
    'owner',
    'manager',
    'staff',
    'receptionist'
);

CREATE TYPE booking_status AS ENUM (
    'pending_payment',
    'confirmed',
    'checked_in',
    'in_service',
    'completed',
    'cancelled',
    'no_show',
    'expired'
);

CREATE TYPE deposit_mode AS ENUM (
    'none',
    'fixed',
    'percentage'
);

CREATE TYPE payment_status AS ENUM (
    'initiated',
    'pending',
    'succeeded',
    'failed',
    'cancelled',
    'refunded',
    'partially_refunded'
);

CREATE TYPE payment_kind AS ENUM (
    'deposit',
    'balance',
    'refund'
);

-- ---------------------------------------------------------------------------
-- CORE: SALONS AND USERS
-- ---------------------------------------------------------------------------

CREATE TABLE salons (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name            varchar(160) NOT NULL,
    slug            varchar(120) NOT NULL UNIQUE,
    phone           varchar(32),
    email           varchar(254),
    country_code    char(2),
    city            varchar(100),
    address         text,
    postal_code     varchar(24),
    timezone        text NOT NULL DEFAULT 'Asia/Tehran',
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE users (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name       varchar(160) NOT NULL,
    phone           varchar(32) UNIQUE,
    email           varchar(254),
    password_hash   text,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT users_phone_or_email_chk
        CHECK (phone IS NOT NULL OR email IS NOT NULL)
);

CREATE UNIQUE INDEX users_email_lower_uq
    ON users (lower(email))
    WHERE email IS NOT NULL;

-- ---------------------------------------------------------------------------
-- SALON MEMBERSHIP, ACCESS ROLES, AND JOB POSITIONS
-- ---------------------------------------------------------------------------

CREATE TABLE salon_positions (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    name            varchar(120) NOT NULL,
    description     text,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id)
);

CREATE UNIQUE INDEX salon_positions_name_lower_uq
    ON salon_positions (salon_id, lower(name));

CREATE TABLE salon_memberships (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    user_id         uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    access_role     access_role NOT NULL DEFAULT 'staff',
    position_id     uuid,
    is_active       boolean NOT NULL DEFAULT true,
    joined_at       timestamptz NOT NULL DEFAULT now(),
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id),
    UNIQUE (salon_id, user_id),
    CONSTRAINT membership_position_fk
        FOREIGN KEY (salon_id, position_id)
        REFERENCES salon_positions (salon_id, id)
        ON DELETE RESTRICT
);

CREATE TABLE staff_profiles (
    membership_id       uuid PRIMARY KEY,
    salon_id            uuid NOT NULL,
    public_name         varchar(160),
    biography           text,
    is_bookable         boolean NOT NULL DEFAULT true,
    accepts_online      boolean NOT NULL DEFAULT true,
    display_color       varchar(16),
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, membership_id),
    CONSTRAINT staff_profile_membership_fk
        FOREIGN KEY (salon_id, membership_id)
        REFERENCES salon_memberships (salon_id, id)
        ON DELETE CASCADE
);

-- ---------------------------------------------------------------------------
-- SERVICE CATALOGUE AND STAFF-SPECIFIC OFFERINGS
-- ---------------------------------------------------------------------------

CREATE TABLE service_categories (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    name            varchar(120) NOT NULL,
    description     text,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    UNIQUE (salon_id, id)
);

CREATE UNIQUE INDEX service_categories_name_lower_uq
    ON service_categories (salon_id, lower(name));

CREATE TABLE services (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id                uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    category_id             uuid,
    name                    varchar(160) NOT NULL,
    description             text,
    default_duration_minutes integer NOT NULL CHECK (default_duration_minutes > 0),
    default_price_amount    numeric(12,2) NOT NULL DEFAULT 0 CHECK (default_price_amount >= 0),
    -- NULL means use the salon's default deposit policy.
    deposit_mode            deposit_mode,
    deposit_value           numeric(12,2),
    sort_order              integer NOT NULL DEFAULT 0,
    is_active               boolean NOT NULL DEFAULT true,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id),
    CONSTRAINT service_category_fk
        FOREIGN KEY (salon_id, category_id)
        REFERENCES service_categories (salon_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT service_deposit_value_chk CHECK (
        (deposit_mode IS NULL AND deposit_value IS NULL)
        OR (deposit_mode = 'none' AND coalesce(deposit_value, 0) = 0)
        OR (deposit_mode = 'fixed' AND deposit_value IS NOT NULL AND deposit_value >= 0)
        OR (deposit_mode = 'percentage' AND deposit_value IS NOT NULL AND deposit_value BETWEEN 0 AND 100)
    )
);

CREATE UNIQUE INDEX services_name_lower_uq
    ON services (salon_id, lower(name));

CREATE TABLE staff_services (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id                uuid NOT NULL,
    staff_membership_id     uuid NOT NULL,
    service_id              uuid NOT NULL,
    duration_minutes        integer NOT NULL CHECK (duration_minutes > 0),
    price_amount            numeric(12,2) NOT NULL CHECK (price_amount >= 0),
    buffer_before_minutes   integer NOT NULL DEFAULT 0 CHECK (buffer_before_minutes >= 0),
    buffer_after_minutes    integer NOT NULL DEFAULT 0 CHECK (buffer_after_minutes >= 0),
    is_active               boolean NOT NULL DEFAULT true,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, staff_membership_id, service_id),
    CONSTRAINT staff_services_staff_fk
        FOREIGN KEY (salon_id, staff_membership_id)
        REFERENCES staff_profiles (salon_id, membership_id)
        ON DELETE CASCADE,
    CONSTRAINT staff_services_service_fk
        FOREIGN KEY (salon_id, service_id)
        REFERENCES services (salon_id, id)
        ON DELETE CASCADE
);

CREATE INDEX staff_services_service_idx
    ON staff_services (salon_id, service_id, is_active);

-- ---------------------------------------------------------------------------
-- SALON BOOKING POLICIES AND OPENING HOURS
-- ---------------------------------------------------------------------------

CREATE TABLE salon_booking_settings (
    salon_id                    uuid PRIMARY KEY REFERENCES salons(id) ON DELETE CASCADE,
    currency                    char(3) NOT NULL DEFAULT 'IRR',
    allow_online_booking        boolean NOT NULL DEFAULT true,
    auto_confirm_without_deposit boolean NOT NULL DEFAULT true,
    deposit_mode                deposit_mode NOT NULL DEFAULT 'none',
    deposit_value               numeric(12,2) NOT NULL DEFAULT 0,
    min_advance_minutes         integer NOT NULL DEFAULT 60 CHECK (min_advance_minutes >= 0),
    max_advance_days            integer NOT NULL DEFAULT 60 CHECK (max_advance_days > 0),
    cancellation_cutoff_minutes integer NOT NULL DEFAULT 1440 CHECK (cancellation_cutoff_minutes >= 0),
    pending_payment_ttl_minutes integer NOT NULL DEFAULT 10 CHECK (pending_payment_ttl_minutes > 0),
    allow_customer_cancellation boolean NOT NULL DEFAULT true,
    updated_at                  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT salon_deposit_value_chk CHECK (
        (deposit_mode = 'none' AND deposit_value = 0)
        OR (deposit_mode = 'fixed' AND deposit_value IS NOT NULL AND deposit_value >= 0)
        OR (deposit_mode = 'percentage' AND deposit_value IS NOT NULL AND deposit_value BETWEEN 0 AND 100)
    )
);

-- weekday: 0 = Sunday ... 6 = Saturday (PostgreSQL EXTRACT(DOW)).
-- Add multiple rows for split shifts on the same day.
CREATE TABLE salon_business_hours (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    weekday         smallint NOT NULL CHECK (weekday BETWEEN 0 AND 6),
    opens_at        time NOT NULL,
    closes_at       time NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CHECK (opens_at < closes_at),
    UNIQUE (salon_id, weekday, opens_at)
);

CREATE INDEX salon_business_hours_lookup_idx
    ON salon_business_hours (salon_id, weekday, opens_at);

CREATE TABLE salon_closures (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    starts_at       timestamptz NOT NULL,
    ends_at         timestamptz NOT NULL,
    reason          text,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CHECK (ends_at > starts_at)
);

CREATE INDEX salon_closures_period_gist
    ON salon_closures USING gist (salon_id, tstzrange(starts_at, ends_at, '[)'));

-- ---------------------------------------------------------------------------
-- STAFF WEEKLY SCHEDULES AND TIME OFF
-- ---------------------------------------------------------------------------

CREATE TABLE staff_working_hours (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id            uuid NOT NULL,
    staff_membership_id uuid NOT NULL,
    weekday             smallint NOT NULL CHECK (weekday BETWEEN 0 AND 6),
    starts_at           time NOT NULL,
    ends_at             time NOT NULL,
    created_at          timestamptz NOT NULL DEFAULT now(),
    CHECK (starts_at < ends_at),
    UNIQUE (staff_membership_id, weekday, starts_at),
    CONSTRAINT staff_hours_profile_fk
        FOREIGN KEY (salon_id, staff_membership_id)
        REFERENCES staff_profiles (salon_id, membership_id)
        ON DELETE CASCADE
);

CREATE INDEX staff_working_hours_lookup_idx
    ON staff_working_hours (salon_id, staff_membership_id, weekday, starts_at);

CREATE TABLE staff_time_off (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id            uuid NOT NULL,
    staff_membership_id uuid NOT NULL,
    starts_at           timestamptz NOT NULL,
    ends_at             timestamptz NOT NULL,
    reason              text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    CHECK (ends_at > starts_at),
    CONSTRAINT staff_time_off_profile_fk
        FOREIGN KEY (salon_id, staff_membership_id)
        REFERENCES staff_profiles (salon_id, membership_id)
        ON DELETE CASCADE
);

CREATE INDEX staff_time_off_period_gist
    ON staff_time_off USING gist
       (staff_membership_id, tstzrange(starts_at, ends_at, '[)'));

-- ---------------------------------------------------------------------------
-- CUSTOMERS AND BOOKINGS
-- ---------------------------------------------------------------------------

CREATE TABLE salon_customers (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id        uuid NOT NULL REFERENCES salons(id) ON DELETE CASCADE,
    user_id         uuid REFERENCES users(id) ON DELETE SET NULL,
    full_name       varchar(160) NOT NULL,
    phone           varchar(32) NOT NULL,
    email           varchar(254),
    notes           text,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id),
    UNIQUE (salon_id, phone)
);

CREATE TABLE bookings (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id            uuid NOT NULL,
    customer_id         uuid NOT NULL,
    booking_code        varchar(32) NOT NULL,
    status              booking_status NOT NULL DEFAULT 'pending_payment',
    source              varchar(24) NOT NULL DEFAULT 'online'
                            CHECK (source IN ('online', 'staff', 'phone', 'walk_in')),
    currency            char(3) NOT NULL DEFAULT 'IRR',
    total_price_amount  numeric(12,2) NOT NULL DEFAULT 0 CHECK (total_price_amount >= 0),
    deposit_amount_due  numeric(12,2) NOT NULL DEFAULT 0 CHECK (deposit_amount_due >= 0),
    customer_note       text,
    internal_note       text,
    cancellation_reason text,
    created_by_user_id  uuid REFERENCES users(id) ON DELETE SET NULL,
    hold_expires_at     timestamptz,
    confirmed_at        timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id),
    UNIQUE (salon_id, booking_code),
    CONSTRAINT booking_customer_fk
        FOREIGN KEY (salon_id, customer_id)
        REFERENCES salon_customers (salon_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT booking_deposit_not_over_total_chk
        CHECK (deposit_amount_due <= total_price_amount)
);

-- Keep the booking currency aligned with salon settings and automatically
-- create/release a payment hold deadline.
CREATE OR REPLACE FUNCTION apply_booking_defaults()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_currency char(3);
    v_hold_ttl integer;
BEGIN
    SELECT currency, pending_payment_ttl_minutes
      INTO v_currency, v_hold_ttl
      FROM salon_booking_settings
     WHERE salon_id = NEW.salon_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Create salon_booking_settings before creating bookings';
    END IF;

    NEW.currency := v_currency;

    IF NEW.status = 'pending_payment' THEN
        IF NEW.hold_expires_at IS NULL THEN
            NEW.hold_expires_at := now() + make_interval(mins => v_hold_ttl);
        END IF;
    ELSE
        NEW.hold_expires_at := NULL;
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER bookings_apply_defaults
BEFORE INSERT OR UPDATE OF salon_id, status, hold_expires_at ON bookings
FOR EACH ROW EXECUTE FUNCTION apply_booking_defaults();

CREATE INDEX bookings_salon_status_created_idx
    ON bookings (salon_id, status, created_at DESC);

CREATE INDEX bookings_customer_created_idx
    ON bookings (salon_id, customer_id, created_at DESC);

CREATE TABLE booking_items (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id                uuid NOT NULL,
    booking_id              uuid NOT NULL,
    service_id              uuid NOT NULL,
    staff_membership_id     uuid NOT NULL,
    sequence_no             smallint NOT NULL CHECK (sequence_no > 0),
    service_name_snapshot   varchar(160) NOT NULL,
    duration_minutes        integer NOT NULL CHECK (duration_minutes > 0),
    price_amount            numeric(12,2) NOT NULL CHECK (price_amount >= 0),
    buffer_before_minutes   integer NOT NULL DEFAULT 0 CHECK (buffer_before_minutes >= 0),
    buffer_after_minutes    integer NOT NULL DEFAULT 0 CHECK (buffer_after_minutes >= 0),
    starts_at               timestamptz NOT NULL,
    -- The busy range includes preparation and cleanup buffers.
    -- Maintained by a BEFORE trigger rather than a generated column.
    -- PostgreSQL treats timestamptz +/- interval as non-IMMUTABLE, so it
    -- cannot be used in a stored generated expression.
    busy_period             tstzrange NOT NULL,
    is_blocking             boolean NOT NULL DEFAULT true,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    UNIQUE (salon_id, id),
    UNIQUE (booking_id, sequence_no),
    CONSTRAINT booking_item_booking_fk
        FOREIGN KEY (salon_id, booking_id)
        REFERENCES bookings (salon_id, id)
        ON DELETE CASCADE,
    CONSTRAINT booking_item_service_fk
        FOREIGN KEY (salon_id, service_id)
        REFERENCES services (salon_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT booking_item_staff_service_fk
        FOREIGN KEY (salon_id, staff_membership_id, service_id)
        REFERENCES staff_services (salon_id, staff_membership_id, service_id)
        ON DELETE RESTRICT,
    -- Even two simultaneous API requests cannot book the same worker twice.
    CONSTRAINT booking_items_no_staff_overlap
        EXCLUDE USING gist (
            staff_membership_id WITH =,
            busy_period WITH &&
        ) WHERE (is_blocking)
        DEFERRABLE INITIALLY IMMEDIATE
);

-- Keep the exclusion range in sync with the service time and buffers.
-- This avoids PostgreSQL's generated-column IMMUTABLE restriction for
-- timestamptz arithmetic while preserving the same overlap protection.
CREATE OR REPLACE FUNCTION set_booking_item_busy_period()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
BEGIN
    NEW.busy_period := tstzrange(
        NEW.starts_at - make_interval(mins => NEW.buffer_before_minutes),
        NEW.starts_at + make_interval(
            mins => NEW.duration_minutes + NEW.buffer_after_minutes
        ),
        '[)'
    );
    RETURN NEW;
END;
$$;

CREATE TRIGGER booking_items_set_busy_period
BEFORE INSERT OR UPDATE ON booking_items
FOR EACH ROW EXECUTE FUNCTION set_booking_item_busy_period();

CREATE INDEX booking_items_booking_sequence_idx
    ON booking_items (booking_id, sequence_no);

CREATE INDEX booking_items_staff_start_idx
    ON booking_items (staff_membership_id, starts_at)
    WHERE is_blocking;

-- ---------------------------------------------------------------------------
-- PAYMENTS
-- ---------------------------------------------------------------------------

CREATE TABLE payments (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    salon_id            uuid NOT NULL,
    booking_id          uuid NOT NULL,
    kind                payment_kind NOT NULL,
    status              payment_status NOT NULL DEFAULT 'initiated',
    provider            varchar(40) NOT NULL,
    provider_reference  varchar(180),
    idempotency_key     varchar(120),
    amount              numeric(12,2) NOT NULL CHECK (amount > 0),
    currency            char(3) NOT NULL,
    paid_at             timestamptz,
    metadata            jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT payment_booking_fk
        FOREIGN KEY (salon_id, booking_id)
        REFERENCES bookings (salon_id, id)
        ON DELETE RESTRICT
);

CREATE UNIQUE INDEX payments_provider_reference_uq
    ON payments (provider, provider_reference)
    WHERE provider_reference IS NOT NULL;

CREATE UNIQUE INDEX payments_idempotency_uq
    ON payments (salon_id, idempotency_key)
    WHERE idempotency_key IS NOT NULL;

CREATE INDEX payments_booking_created_idx
    ON payments (salon_id, booking_id, created_at DESC);

-- ---------------------------------------------------------------------------
-- UPDATED_AT TRIGGER
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

CREATE TRIGGER salons_set_updated_at
BEFORE UPDATE ON salons
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER users_set_updated_at
BEFORE UPDATE ON users
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER memberships_set_updated_at
BEFORE UPDATE ON salon_memberships
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER staff_profiles_set_updated_at
BEFORE UPDATE ON staff_profiles
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER services_set_updated_at
BEFORE UPDATE ON services
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER staff_services_set_updated_at
BEFORE UPDATE ON staff_services
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER bookings_set_updated_at
BEFORE UPDATE ON bookings
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER booking_items_set_updated_at
BEFORE UPDATE ON booking_items
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER customers_set_updated_at
BEFORE UPDATE ON salon_customers
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER payments_set_updated_at
BEFORE UPDATE ON payments
FOR EACH ROW EXECUTE FUNCTION set_updated_at();

-- ---------------------------------------------------------------------------
-- KEEP BOOKING ITEM CALENDAR BLOCKS IN SYNC WITH BOOKING STATUS
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION set_booking_item_blocking_from_parent()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_status booking_status;
BEGIN
    SELECT b.status
      INTO v_status
      FROM bookings b
     WHERE b.id = NEW.booking_id
       AND b.salon_id = NEW.salon_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Booking % was not found in salon %', NEW.booking_id, NEW.salon_id;
    END IF;

    NEW.is_blocking := v_status IN (
        'pending_payment', 'confirmed', 'checked_in', 'in_service'
    );
    RETURN NEW;
END;
$$;

CREATE TRIGGER booking_items_set_blocking
BEFORE INSERT OR UPDATE OF booking_id, salon_id ON booking_items
FOR EACH ROW EXECUTE FUNCTION set_booking_item_blocking_from_parent();

CREATE OR REPLACE FUNCTION sync_booking_items_blocking()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_should_block boolean;
BEGIN
    v_should_block := NEW.status IN (
        'pending_payment', 'confirmed', 'checked_in', 'in_service'
    );

    UPDATE booking_items
       SET is_blocking = v_should_block
     WHERE booking_id = NEW.id
       AND is_blocking IS DISTINCT FROM v_should_block;

    RETURN NEW;
END;
$$;

CREATE TRIGGER bookings_sync_item_blocks
AFTER UPDATE OF status ON bookings
FOR EACH ROW
WHEN (OLD.status IS DISTINCT FROM NEW.status)
EXECUTE FUNCTION sync_booking_items_blocking();

-- ---------------------------------------------------------------------------
-- VALIDATE THAT A BOOKED SERVICE IS OFFERED AND FITS THE WORKING HOURS
-- This validates the staff shift, salon opening hours, staff leave, and
-- salon closure. The exclusion constraint separately checks staff collisions.
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION validate_booking_item_schedule()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_timezone          text;
    v_membership_active boolean;
    v_staff_bookable    boolean;
    v_offer_active      boolean;
    v_offer_duration    integer;
    v_offer_before      integer;
    v_offer_after       integer;
    v_busy_start        timestamptz;
    v_busy_end          timestamptz;
    v_local_start       timestamp;
    v_local_end         timestamp;
    v_local_date        date;
    v_local_end_date    date;
    v_weekday           smallint;
BEGIN
    SELECT s.timezone,
           m.is_active,
           sp.is_bookable
      INTO v_timezone, v_membership_active, v_staff_bookable
      FROM salons s
      JOIN salon_memberships m
        ON m.salon_id = s.id
      JOIN staff_profiles sp
        ON sp.salon_id = m.salon_id
       AND sp.membership_id = m.id
     WHERE s.id = NEW.salon_id
       AND m.id = NEW.staff_membership_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Staff member % does not belong to salon %',
            NEW.staff_membership_id, NEW.salon_id;
    END IF;

    IF NOT v_membership_active OR NOT v_staff_bookable THEN
        RAISE EXCEPTION 'Staff member % is not currently bookable',
            NEW.staff_membership_id;
    END IF;

    SELECT (ss.is_active AND sv.is_active),
           ss.duration_minutes,
           ss.buffer_before_minutes,
           ss.buffer_after_minutes
      INTO v_offer_active, v_offer_duration, v_offer_before, v_offer_after
      FROM staff_services ss
      JOIN services sv
        ON sv.salon_id = ss.salon_id
       AND sv.id = ss.service_id
     WHERE ss.salon_id = NEW.salon_id
       AND ss.staff_membership_id = NEW.staff_membership_id
       AND ss.service_id = NEW.service_id;

    -- Validate the current catalogue values when creating/changing a service
    -- line. Later rescheduling keeps the already-booked snapshot intact.
    IF TG_OP = 'INSERT'
       OR NEW.service_id IS DISTINCT FROM OLD.service_id
       OR NEW.staff_membership_id IS DISTINCT FROM OLD.staff_membership_id
       OR NEW.duration_minutes IS DISTINCT FROM OLD.duration_minutes
       OR NEW.buffer_before_minutes IS DISTINCT FROM OLD.buffer_before_minutes
       OR NEW.buffer_after_minutes IS DISTINCT FROM OLD.buffer_after_minutes THEN
        IF NOT FOUND OR NOT v_offer_active THEN
            RAISE EXCEPTION 'This staff member does not currently offer the selected service';
        END IF;

        IF NEW.duration_minutes <> v_offer_duration
           OR NEW.buffer_before_minutes <> v_offer_before
           OR NEW.buffer_after_minutes <> v_offer_after THEN
            RAISE EXCEPTION 'Booking item duration/buffers must match the staff service offering';
        END IF;
    END IF;

    v_busy_start := NEW.starts_at - make_interval(mins => NEW.buffer_before_minutes);
    v_busy_end := NEW.starts_at + make_interval(
        mins => NEW.duration_minutes + NEW.buffer_after_minutes
    );

    v_local_start := v_busy_start AT TIME ZONE v_timezone;
    v_local_end := v_busy_end AT TIME ZONE v_timezone;
    v_local_date := v_local_start::date;
    v_local_end_date := v_local_end::date;
    v_weekday := extract(dow FROM v_local_date)::smallint;

    -- This version intentionally requires each individual service block to
    -- fit in one local calendar day and one configured shift.
    IF v_local_date <> v_local_end_date THEN
        RAISE EXCEPTION 'A service booking block cannot cross local midnight';
    END IF;

    IF NOT EXISTS (
        SELECT 1
          FROM staff_working_hours wh
          JOIN salon_business_hours bh
            ON bh.salon_id = wh.salon_id
           AND bh.weekday = wh.weekday
         WHERE wh.salon_id = NEW.salon_id
           AND wh.staff_membership_id = NEW.staff_membership_id
           AND wh.weekday = v_weekday
           AND wh.starts_at <= v_local_start::time
           AND wh.ends_at >= v_local_end::time
           AND bh.opens_at <= v_local_start::time
           AND bh.closes_at >= v_local_end::time
    ) THEN
        RAISE EXCEPTION 'The selected time is outside the staff or salon working hours';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM staff_time_off t
         WHERE t.salon_id = NEW.salon_id
           AND t.staff_membership_id = NEW.staff_membership_id
           AND tstzrange(t.starts_at, t.ends_at, '[)')
               && tstzrange(v_busy_start, v_busy_end, '[)')
    ) THEN
        RAISE EXCEPTION 'The staff member is unavailable during the selected time';
    END IF;

    IF EXISTS (
        SELECT 1
          FROM salon_closures c
         WHERE c.salon_id = NEW.salon_id
           AND tstzrange(c.starts_at, c.ends_at, '[)')
               && tstzrange(v_busy_start, v_busy_end, '[)')
    ) THEN
        RAISE EXCEPTION 'The salon is closed during the selected time';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER booking_items_validate_schedule
BEFORE INSERT OR UPDATE OF
    salon_id,
    service_id,
    staff_membership_id,
    duration_minutes,
    buffer_before_minutes,
    buffer_after_minutes,
    starts_at
ON booking_items
FOR EACH ROW EXECUTE FUNCTION validate_booking_item_schedule();

-- ---------------------------------------------------------------------------
-- ENSURE ONE CUSTOMER'S SERVICES ARE SEQUENTIAL BY sequence_no
-- The first version assumes a customer receives one service after another.
-- If later you support genuinely parallel treatments, replace this rule with
-- an explicit per-item dependency/parallelism model.
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION validate_booking_item_order()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_previous_end timestamptz;
    v_next_start   timestamptz;
    v_this_end     timestamptz;
BEGIN
    v_this_end := NEW.starts_at + make_interval(mins => NEW.duration_minutes);

    SELECT max(bi.starts_at + make_interval(mins => bi.duration_minutes))
      INTO v_previous_end
      FROM booking_items bi
     WHERE bi.booking_id = NEW.booking_id
       AND bi.sequence_no < NEW.sequence_no
       AND bi.id IS DISTINCT FROM NEW.id;

    IF v_previous_end IS NOT NULL AND NEW.starts_at < v_previous_end THEN
        RAISE EXCEPTION 'Services in one booking must follow sequence_no without overlapping';
    END IF;

    SELECT min(bi.starts_at)
      INTO v_next_start
      FROM booking_items bi
     WHERE bi.booking_id = NEW.booking_id
       AND bi.sequence_no > NEW.sequence_no
       AND bi.id IS DISTINCT FROM NEW.id;

    IF v_next_start IS NOT NULL AND v_this_end > v_next_start THEN
        RAISE EXCEPTION 'Services in one booking must follow sequence_no without overlapping';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER booking_items_validate_order
BEFORE INSERT OR UPDATE OF booking_id, sequence_no, starts_at, duration_minutes
ON booking_items
FOR EACH ROW EXECUTE FUNCTION validate_booking_item_order();

-- ---------------------------------------------------------------------------
-- FIND THE NEXT AVAILABLE SLOT FOR ONE STAFF MEMBER
-- Returns the earliest possible service start, not including the before-buffer.
-- Returns NULL when no slot exists within p_horizon_days.
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION find_next_staff_slot(
    p_staff_membership_id uuid,
    p_after                timestamptz,
    p_duration_minutes     integer,
    p_buffer_before_minutes integer DEFAULT 0,
    p_buffer_after_minutes  integer DEFAULT 0,
    p_horizon_days          integer DEFAULT 30
)
RETURNS timestamptz
LANGUAGE plpgsql
VOLATILE
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_salon_id          uuid;
    v_timezone          text;
    v_day               date;
    v_shift             record;
    v_base              timestamptz;
    v_candidate         timestamptz;
    v_found             timestamptz;
    v_proposed_range    tstzrange;
BEGIN
    IF p_after IS NULL OR p_duration_minutes <= 0
       OR p_buffer_before_minutes < 0 OR p_buffer_after_minutes < 0
       OR p_horizon_days < 0 THEN
        RAISE EXCEPTION 'Invalid parameters passed to find_next_staff_slot';
    END IF;

    SELECT sp.salon_id, s.timezone
      INTO v_salon_id, v_timezone
      FROM staff_profiles sp
      JOIN salons s ON s.id = sp.salon_id
      JOIN salon_memberships m
        ON m.salon_id = sp.salon_id
       AND m.id = sp.membership_id
     WHERE sp.membership_id = p_staff_membership_id
       AND sp.is_bookable
       AND m.is_active
       AND s.is_active;

    IF NOT FOUND THEN
        RETURN NULL;
    END IF;

    FOR v_day IN
        SELECT gs::date
          FROM generate_series(
              (p_after AT TIME ZONE v_timezone)::date,
              (p_after AT TIME ZONE v_timezone)::date + p_horizon_days,
              interval '1 day'
          ) AS gs
    LOOP
        -- Intersect the staff shift with salon opening hours.
        FOR v_shift IN
            SELECT
                greatest(
                    (v_day + wh.starts_at) AT TIME ZONE v_timezone,
                    (v_day + bh.opens_at) AT TIME ZONE v_timezone
                ) AS shift_start,
                least(
                    (v_day + wh.ends_at) AT TIME ZONE v_timezone,
                    (v_day + bh.closes_at) AT TIME ZONE v_timezone
                ) AS shift_end
              FROM staff_working_hours wh
              JOIN salon_business_hours bh
                ON bh.salon_id = wh.salon_id
               AND bh.weekday = wh.weekday
             WHERE wh.salon_id = v_salon_id
               AND wh.staff_membership_id = p_staff_membership_id
               AND wh.weekday = extract(dow FROM v_day)::smallint
               AND bh.weekday = extract(dow FROM v_day)::smallint
             ORDER BY 1
        LOOP
            IF v_shift.shift_end <= v_shift.shift_start THEN
                CONTINUE;
            END IF;

            v_base := greatest(
                v_shift.shift_start + make_interval(mins => p_buffer_before_minutes),
                p_after
            );

            -- Candidate starts consist of the first possible moment and the
            -- ends of existing blockers plus the requested before-buffer.
            SELECT min(c.candidate)
              INTO v_found
              FROM (
                    SELECT v_base AS candidate
                    UNION ALL
                    SELECT upper(b.busy_period) + make_interval(mins => p_buffer_before_minutes)
                      FROM booking_items b
                     WHERE b.staff_membership_id = p_staff_membership_id
                       AND b.is_blocking
                       AND b.busy_period && tstzrange(
                           v_base - make_interval(mins => p_buffer_before_minutes),
                           v_shift.shift_end,
                           '[)'
                       )
                    UNION ALL
                    SELECT t.ends_at + make_interval(mins => p_buffer_before_minutes)
                      FROM staff_time_off t
                     WHERE t.staff_membership_id = p_staff_membership_id
                       AND tstzrange(t.starts_at, t.ends_at, '[)') && tstzrange(
                           v_base - make_interval(mins => p_buffer_before_minutes),
                           v_shift.shift_end,
                           '[)'
                       )
                    UNION ALL
                    SELECT c.ends_at + make_interval(mins => p_buffer_before_minutes)
                      FROM salon_closures c
                     WHERE c.salon_id = v_salon_id
                       AND tstzrange(c.starts_at, c.ends_at, '[)') && tstzrange(
                           v_base - make_interval(mins => p_buffer_before_minutes),
                           v_shift.shift_end,
                           '[)'
                       )
              ) AS c
             WHERE c.candidate >= v_base
               AND c.candidate - make_interval(mins => p_buffer_before_minutes)
                   >= v_shift.shift_start
               AND c.candidate + make_interval(
                       mins => p_duration_minutes + p_buffer_after_minutes
                   ) <= v_shift.shift_end
               AND NOT EXISTS (
                    SELECT 1
                      FROM booking_items b
                     WHERE b.staff_membership_id = p_staff_membership_id
                       AND b.is_blocking
                       AND b.busy_period && tstzrange(
                           c.candidate - make_interval(mins => p_buffer_before_minutes),
                           c.candidate + make_interval(
                               mins => p_duration_minutes + p_buffer_after_minutes
                           ),
                           '[)'
                       )
               )
               AND NOT EXISTS (
                    SELECT 1
                      FROM staff_time_off t
                     WHERE t.staff_membership_id = p_staff_membership_id
                       AND tstzrange(t.starts_at, t.ends_at, '[)') && tstzrange(
                           c.candidate - make_interval(mins => p_buffer_before_minutes),
                           c.candidate + make_interval(
                               mins => p_duration_minutes + p_buffer_after_minutes
                           ),
                           '[)'
                       )
               )
               AND NOT EXISTS (
                    SELECT 1
                      FROM salon_closures sc
                     WHERE sc.salon_id = v_salon_id
                       AND tstzrange(sc.starts_at, sc.ends_at, '[)') && tstzrange(
                           c.candidate - make_interval(mins => p_buffer_before_minutes),
                           c.candidate + make_interval(
                               mins => p_duration_minutes + p_buffer_after_minutes
                           ),
                           '[)'
                       )
               );

            IF v_found IS NOT NULL THEN
                RETURN v_found;
            END IF;
        END LOOP;
    END LOOP;

    RETURN NULL;
END;
$$;

-- Return the earliest available option for every worker who offers a service.
CREATE OR REPLACE FUNCTION find_next_service_slots(
    p_salon_id       uuid,
    p_service_id     uuid,
    p_after          timestamptz,
    p_horizon_days   integer DEFAULT 30
)
RETURNS TABLE (
    staff_membership_id uuid,
    slot_start          timestamptz,
    slot_end            timestamptz,
    price_amount        numeric(12,2)
)
LANGUAGE sql
VOLATILE
SET search_path = beauty_reservation, public
AS $$
    SELECT
        ss.staff_membership_id,
        slot.slot_start,
        slot.slot_start + make_interval(mins => ss.duration_minutes) AS slot_end,
        ss.price_amount
    FROM staff_services ss
    JOIN staff_profiles sp
      ON sp.salon_id = ss.salon_id
     AND sp.membership_id = ss.staff_membership_id
    CROSS JOIN LATERAL (
        SELECT find_next_staff_slot(
            ss.staff_membership_id,
            p_after,
            ss.duration_minutes,
            ss.buffer_before_minutes,
            ss.buffer_after_minutes,
            p_horizon_days
        ) AS slot_start
    ) slot
    WHERE ss.salon_id = p_salon_id
      AND ss.service_id = p_service_id
      AND ss.is_active
      AND sp.is_bookable
      AND sp.accepts_online
      AND slot.slot_start IS NOT NULL
    ORDER BY slot.slot_start, ss.price_amount;
$$;

-- ---------------------------------------------------------------------------
-- CALCULATE AND SNAPSHOT THE DEPOSIT FOR A BOOKING
-- Service-level policy overrides salon policy:
--   * service fixed deposit: charged per booking item, capped at item price;
--   * service percentage: calculated from that item's price;
--   * service 'none': no deposit for that item;
--   * NULL service policy: inherits salon policy. A salon fixed deposit is
--     charged once per booking (capped at the inherited items' total).
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION calculate_booking_deposit(p_booking_id uuid)
RETURNS numeric(12,2)
LANGUAGE plpgsql
STABLE
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_salon_id                uuid;
    v_default_mode            deposit_mode;
    v_default_value           numeric(12,2);
    v_override_due            numeric(12,2) := 0;
    v_inherited_amount        numeric(12,2) := 0;
    v_inherited_item_count    integer := 0;
    v_default_due             numeric(12,2) := 0;
BEGIN
    SELECT salon_id
      INTO v_salon_id
      FROM bookings
     WHERE id = p_booking_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Booking % does not exist', p_booking_id;
    END IF;

    SELECT deposit_mode, deposit_value
      INTO v_default_mode, v_default_value
      FROM salon_booking_settings
     WHERE salon_id = v_salon_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Booking settings are missing for salon %', v_salon_id;
    END IF;

    SELECT
        coalesce(sum(
            CASE
                WHEN sv.deposit_mode = 'none' THEN 0
                WHEN sv.deposit_mode = 'fixed'
                    THEN least(bi.price_amount, sv.deposit_value)
                WHEN sv.deposit_mode = 'percentage'
                    THEN bi.price_amount * sv.deposit_value / 100.0
                ELSE 0
            END
        ), 0)::numeric(12,2),
        coalesce(sum(bi.price_amount) FILTER (WHERE sv.deposit_mode IS NULL), 0)::numeric(12,2),
        count(*) FILTER (WHERE sv.deposit_mode IS NULL)::integer
      INTO v_override_due, v_inherited_amount, v_inherited_item_count
      FROM booking_items bi
      JOIN services sv
        ON sv.salon_id = bi.salon_id
       AND sv.id = bi.service_id
     WHERE bi.booking_id = p_booking_id;

    IF v_inherited_item_count > 0 THEN
        CASE v_default_mode
            WHEN 'none' THEN
                v_default_due := 0;
            WHEN 'fixed' THEN
                v_default_due := least(v_inherited_amount, v_default_value);
            WHEN 'percentage' THEN
                v_default_due := v_inherited_amount * v_default_value / 100.0;
        END CASE;
    END IF;

    RETURN round(v_override_due + v_default_due, 2);
END;
$$;

-- Call this once all booking_items have been inserted, before payment/confirmation.
-- It persists totals and the deposit quote so future policy changes do not
-- silently alter an already-created booking.
CREATE OR REPLACE FUNCTION refresh_booking_quote(p_booking_id uuid)
RETURNS void
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_total       numeric(12,2);
    v_deposit     numeric(12,2);
    v_currency    char(3);
BEGIN
    SELECT coalesce(sum(bi.price_amount), 0)::numeric(12,2)
      INTO v_total
      FROM booking_items bi
     WHERE bi.booking_id = p_booking_id;

    v_deposit := calculate_booking_deposit(p_booking_id);

    SELECT s.currency
      INTO v_currency
      FROM bookings b
      JOIN salon_booking_settings s ON s.salon_id = b.salon_id
     WHERE b.id = p_booking_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Booking settings are missing for booking %', p_booking_id;
    END IF;

    UPDATE bookings
       SET total_price_amount = v_total,
           deposit_amount_due = least(v_total, v_deposit),
           currency = v_currency
     WHERE id = p_booking_id;
END;
$$;

-- ---------------------------------------------------------------------------
-- AUTOMATICALLY EXPIRE UNPAID BOOKING HOLDS
-- Call from a scheduler (e.g. pg_cron) or periodically from the backend.
-- ---------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION expire_stale_booking_holds()
RETURNS integer
LANGUAGE plpgsql
SET search_path = beauty_reservation, public
AS $$
DECLARE
    v_count integer;
BEGIN
    UPDATE bookings
       SET status = 'expired'
     WHERE status = 'pending_payment'
       AND hold_expires_at IS NOT NULL
       AND hold_expires_at <= now();

    GET DIAGNOSTICS v_count = ROW_COUNT;
    RETURN v_count;
END;
$$;

-- ---------------------------------------------------------------------------
-- READ MODEL: BOOKING SUMMARY
-- total_service_minutes is the sum of service durations.
-- elapsed_minutes includes any gaps/waiting between sequential services.
-- ---------------------------------------------------------------------------

CREATE OR REPLACE VIEW v_booking_summary AS
SELECT
    b.id AS booking_id,
    b.salon_id,
    b.customer_id,
    b.booking_code,
    b.status,
    min(bi.starts_at) AS scheduled_start_at,
    max(bi.starts_at + make_interval(mins => bi.duration_minutes)) AS estimated_end_at,
    coalesce(sum(bi.duration_minutes), 0)::integer AS total_service_minutes,
    coalesce(sum(bi.price_amount), 0)::numeric(12,2) AS calculated_total_price,
    CASE
        WHEN count(bi.id) = 0 THEN 0
        ELSE ceil(extract(epoch FROM (
            max(bi.starts_at + make_interval(mins => bi.duration_minutes)) - min(bi.starts_at)
        )) / 60.0)::integer
    END AS elapsed_minutes
FROM bookings b
LEFT JOIN booking_items bi
  ON bi.booking_id = b.id
GROUP BY b.id, b.salon_id, b.customer_id, b.booking_code, b.status;

COMMIT;

-- ============================================================================
-- QUICK START EXAMPLES (run after inserting your salon/staff/service data)
-- ============================================================================
-- 1) Find the next available slots for a service:
-- SELECT *
-- FROM beauty_reservation.find_next_service_slots(
--     'SALON_UUID', 'SERVICE_UUID', now(), 30
-- );
--
-- 2) Find the next available time for a particular worker:
-- SELECT beauty_reservation.find_next_staff_slot(
--     'STAFF_MEMBERSHIP_UUID', now(), 90, 5, 10, 30
-- );
--
-- 3) After all service lines have been inserted, snapshot the total/deposit:
-- SELECT beauty_reservation.refresh_booking_quote('BOOKING_UUID');
--
-- 4) Release expired unpaid reservations:
-- SELECT beauty_reservation.expire_stale_booking_holds();
--
-- 5) Get a booking's computed summary:
-- SELECT * FROM beauty_reservation.v_booking_summary
-- WHERE booking_id = 'BOOKING_UUID';
-- ============================================================================
