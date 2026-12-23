using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Data.Configurations;

internal static class CompositeForeignKeyConfiguration
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Booking>()
            .HasAlternateKey(booking => new { booking.salon_id, booking.id })
            .HasName("bookings_salon_id_id_key");
        builder.Entity<SalonCustomer>()
            .HasAlternateKey(customer => new { customer.salon_id, customer.id })
            .HasName("salon_customers_salon_id_id_key");
        builder.Entity<SalonMembership>()
            .HasAlternateKey(membership => new { membership.salon_id, membership.id })
            .HasName("salon_memberships_salon_id_id_key");
        builder.Entity<SalonPosition>()
            .HasAlternateKey(position => new { position.salon_id, position.id })
            .HasName("salon_positions_salon_id_id_key");
        builder.Entity<Service>()
            .HasAlternateKey(service => new { service.salon_id, service.id })
            .HasName("services_salon_id_id_key");
        builder.Entity<ServiceCategory>()
            .HasAlternateKey(category => new { category.salon_id, category.id })
            .HasName("service_categories_salon_id_id_key");
        builder.Entity<StaffProfile>()
            .HasAlternateKey(profile => new { profile.salon_id, profile.membership_id })
            .HasName("staff_profiles_salon_id_membership_id_key");
        builder.Entity<StaffService>()
            .HasAlternateKey(staffService => new
            {
                staffService.salon_id,
                staffService.staff_membership_id,
                staffService.service_id
            })
            .HasName("staff_services_salon_id_staff_membership_id_service_id_key");

        builder.Entity<Booking>()
            .HasOne(booking => booking.salon_customer)
            .WithMany(customer => customer.bookings)
            .HasForeignKey(booking => new { booking.salon_id, booking.customer_id })
            .HasPrincipalKey(customer => new { customer.salon_id, customer.id });
        builder.Entity<BookingItem>()
            .HasOne(bookingItem => bookingItem.booking)
            .WithMany(booking => booking.booking_items)
            .HasForeignKey(bookingItem => new { bookingItem.salon_id, bookingItem.booking_id })
            .HasPrincipalKey(booking => new { booking.salon_id, booking.id });
        builder.Entity<BookingItem>()
            .HasOne(bookingItem => bookingItem.service)
            .WithMany(service => service.booking_items)
            .HasForeignKey(bookingItem => new { bookingItem.salon_id, bookingItem.service_id })
            .HasPrincipalKey(service => new { service.salon_id, service.id });
        builder.Entity<BookingItem>()
            .HasOne(bookingItem => bookingItem.staff_service)
            .WithMany(staffService => staffService.booking_items)
            .HasForeignKey(bookingItem => new
            {
                bookingItem.salon_id,
                bookingItem.staff_membership_id,
                bookingItem.service_id
            })
            .HasPrincipalKey(staffService => new
            {
                staffService.salon_id,
                staffService.staff_membership_id,
                staffService.service_id
            });
        builder.Entity<Payment>()
            .HasOne(payment => payment.booking)
            .WithMany(booking => booking.payments)
            .HasForeignKey(payment => new { payment.salon_id, payment.booking_id })
            .HasPrincipalKey(booking => new { booking.salon_id, booking.id });
        builder.Entity<SalonMembership>()
            .HasOne(membership => membership.salon_position)
            .WithMany(position => position.salon_memberships)
            .HasForeignKey(membership => new { membership.salon_id, membership.position_id })
            .HasPrincipalKey(position => new { position.salon_id, position.id });
        builder.Entity<Service>()
            .HasOne(service => service.service_category)
            .WithMany(category => category.services)
            .HasForeignKey(service => new { service.salon_id, service.category_id })
            .HasPrincipalKey(category => new { category.salon_id, category.id });
        builder.Entity<StaffProfile>()
            .HasOne(profile => profile.salon_membership)
            .WithOne(membership => membership.staff_profile)
            .HasForeignKey<StaffProfile>(profile => new { profile.salon_id, profile.membership_id })
            .HasPrincipalKey<SalonMembership>(membership => new { membership.salon_id, membership.id });
        builder.Entity<StaffService>()
            .HasOne(staffService => staffService.service)
            .WithMany(service => service.staff_services)
            .HasForeignKey(staffService => new { staffService.salon_id, staffService.service_id })
            .HasPrincipalKey(service => new { service.salon_id, service.id });
        builder.Entity<StaffService>()
            .HasOne(staffService => staffService.staff_profile)
            .WithMany(profile => profile.staff_services)
            .HasForeignKey(staffService => new { staffService.salon_id, staffService.staff_membership_id })
            .HasPrincipalKey(profile => new { profile.salon_id, profile.membership_id });
        builder.Entity<StaffTimeOff>()
            .HasOne(timeOff => timeOff.staff_profile)
            .WithMany(profile => profile.staff_time_offs)
            .HasForeignKey(timeOff => new { timeOff.salon_id, timeOff.staff_membership_id })
            .HasPrincipalKey(profile => new { profile.salon_id, profile.membership_id });
        builder.Entity<StaffWorkingHour>()
            .HasOne(workingHour => workingHour.staff_profile)
            .WithMany(profile => profile.staff_working_hours)
            .HasForeignKey(workingHour => new { workingHour.salon_id, workingHour.staff_membership_id })
            .HasPrincipalKey(profile => new { profile.salon_id, profile.membership_id });
    }
}