using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "customer_id", "created_at", Name = "bookings_customer_created_idx", IsDescending = new[] { false, false, true })]
[Index("salon_id", "booking_code", Name = "bookings_salon_id_booking_code_key", IsUnique = true)]
[Index("salon_id", "status_id", "hold_expires_at", Name = "bookings_status_expiry_idx")]
public partial class Booking
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid customer_id { get; set; }

    [StringLength(32)]
    public string booking_code { get; set; } = null!;

    public Guid status_id { get; set; }

    [NotMapped]
    public BookingStatus status
    {
        get => BookingStatusLookup.FromId(status_id);
        set => status_id = BookingStatusLookup.ToId(value);
    }

    [StringLength(24)]
    public string source { get; set; } = null!;

    [StringLength(3)]
    public string currency { get; set; } = null!;

    [Precision(12, 2)]
    public decimal total_price_amount { get; set; }

    [Precision(12, 2)]
    public decimal deposit_amount_due { get; set; }

    public string? customer_note { get; set; }

    public string? internal_note { get; set; }

    public string? cancellation_reason { get; set; }

    public Guid? created_by_user_id { get; set; }

    public DateTime? hold_expires_at { get; set; }

    public DateTime? confirmed_at { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("booking")]
    public virtual ICollection<BookingItem> booking_items { get; set; } = new List<BookingItem>();

    [ForeignKey("created_by_user_id")]
    [InverseProperty("bookings")]
    public virtual User? created_by_user { get; set; }

    [InverseProperty("booking")]
    public virtual ICollection<Payment> payments { get; set; } = new List<Payment>();

    [ForeignKey("status_id")]
    [InverseProperty("bookings")]
    public virtual BaseInfo status_info { get; set; } = null!;

    [ForeignKey("salon_id, customer_id")]
    [InverseProperty("bookings")]
    public virtual SalonCustomer salon_customer { get; set; } = null!;
}
