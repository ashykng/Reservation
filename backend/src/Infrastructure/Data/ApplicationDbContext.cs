using System.Reflection;
using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using backend.Infrastructure.Data.Configurations;
using backend.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public virtual DbSet<Booking> bookings { get; set; }

    public virtual DbSet<BookingItem> booking_items { get; set; }

    public virtual DbSet<Payment> payments { get; set; }

    public virtual DbSet<Salon> salons { get; set; }

    public virtual DbSet<SalonBookingSetting> salon_booking_settings { get; set; }

    public virtual DbSet<SalonBusinessHour> salon_business_hours { get; set; }

    public virtual DbSet<SalonClosure> salon_closures { get; set; }

    public virtual DbSet<SalonCustomer> salon_customers { get; set; }

    public virtual DbSet<SalonMembership> salon_memberships { get; set; }

    public virtual DbSet<SalonPosition> salon_positions { get; set; }

    public virtual DbSet<Service> services { get; set; }

    public virtual DbSet<ServiceCategory> service_categories { get; set; }

    public virtual DbSet<StaffProfile> staff_profiles { get; set; }

    public virtual DbSet<StaffService> staff_services { get; set; }

    public virtual DbSet<StaffTimeOff> staff_time_offs { get; set; }

    public virtual DbSet<StaffWorkingHour> staff_working_hours { get; set; }

    public virtual DbSet<User> users { get; set; }

    public virtual DbSet<VBookingSummary> v_booking_summaries { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        CompositeForeignKeyConfiguration.Configure(builder);
        builder.Entity<Booking>()
            .Property(booking => booking.status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(BookingStatus.Confirmed);
        builder.Entity<Booking>()
            .ToTable(table => table.HasCheckConstraint(
                "bookings_status_check",
                "status IN ('Confirmed', 'Cancelled', 'Expired')"));
        builder.Entity<User>()
            .HasIndex(user => user.identity_user_id)
            .IsUnique();
    }
}
