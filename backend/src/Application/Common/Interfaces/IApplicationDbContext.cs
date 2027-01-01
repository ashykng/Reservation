using backend.Domain.Entities;

namespace backend.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade Database { get; }

    DbSet<Booking> bookings { get; }

    DbSet<BaseInfo> baseinfos { get; }

    DbSet<CatStatus> catstatuses { get; }

    DbSet<City> cities { get; }

    DbSet<BookingItem> booking_items { get; }

    DbSet<Payment> payments { get; }

    DbSet<Province> provinces { get; }

    DbSet<Salon> salons { get; }

    DbSet<SalonBookingSetting> salon_booking_settings { get; }

    DbSet<SalonBusinessHour> salon_business_hours { get; }

    DbSet<SalonClosure> salon_closures { get; }

    DbSet<SalonCustomer> salon_customers { get; }

    DbSet<SalonMembership> salon_memberships { get; }

    DbSet<SalonPosition> salon_positions { get; }

    DbSet<Service> services { get; }

    DbSet<ServiceCategory> service_categories { get; }

    DbSet<StaffProfile> staff_profiles { get; }

    DbSet<StaffService> staff_services { get; }

    DbSet<StaffTimeOff> staff_time_offs { get; }

    DbSet<StaffWorkingHour> staff_working_hours { get; }

    DbSet<TelegramBookingSession> telegram_booking_sessions { get; }

    DbSet<User> users { get; }

    DbSet<VBookingSummary> v_booking_summaries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
