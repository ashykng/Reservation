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

    public virtual DbSet<BaseInfo> baseinfos { get; set; }

    public virtual DbSet<CatStatus> catstatuses { get; set; }

    public virtual DbSet<City> cities { get; set; }

    public virtual DbSet<BookingItem> booking_items { get; set; }

    public virtual DbSet<Payment> payments { get; set; }

    public virtual DbSet<Province> provinces { get; set; }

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

    public virtual DbSet<TelegramBookingSession> telegram_booking_sessions { get; set; }

    public virtual DbSet<User> users { get; set; }

    public virtual DbSet<VBookingSummary> v_booking_summaries { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        CompositeForeignKeyConfiguration.Configure(builder);
        builder.Entity<Booking>()
            .Property(booking => booking.status_id)
            .HasDefaultValue(BookingStatusLookup.ConfirmedId);
        builder.Entity<Booking>()
            .HasOne(booking => booking.status_info)
            .WithMany(status => status.bookings)
            .HasForeignKey(booking => booking.status_id)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BaseInfo>()
            .HasOne(item => item.cat_status)
            .WithMany(category => category.base_infos)
            .HasForeignKey(item => item.cat_status_id)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<City>()
            .HasOne(item => item.province)
            .WithMany(province => province.cities)
            .HasForeignKey(item => item.province_id)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CatStatus>().HasData(new CatStatus
        {
            id = BookingStatusLookup.CategoryId,
            code = "booking-status",
            name = "Booking status",
            is_active = true
        });
        builder.Entity<BaseInfo>().HasData(
            new BaseInfo
            {
                id = BookingStatusLookup.ConfirmedId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Confirmed),
                name = "Confirmed",
                sort_order = 1,
                is_active = true
            },
            new BaseInfo
            {
                id = BookingStatusLookup.CancelledId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Cancelled),
                name = "Cancelled",
                sort_order = 2,
                is_active = true
            },
            new BaseInfo
            {
                id = BookingStatusLookup.ExpiredId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Expired),
                name = "Expired",
                sort_order = 3,
                is_active = true
            });
        builder.Entity<User>()
            .HasIndex(user => user.identity_user_id)
            .IsUnique();
    }
}
