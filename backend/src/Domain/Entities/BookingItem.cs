using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace backend.Domain.Entities;

[Index("booking_id", "sequence_no", Name = "booking_items_booking_id_sequence_no_key", IsUnique = true)]
[Index("booking_id", "sequence_no", Name = "booking_items_booking_sequence_idx")]
[Index("salon_id", "id", Name = "booking_items_salon_id_id_key", IsUnique = true)]
public partial class BookingItem
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid booking_id { get; set; }

    public Guid service_id { get; set; }

    public Guid staff_membership_id { get; set; }

    public short sequence_no { get; set; }

    [StringLength(160)]
    public string service_name_snapshot { get; set; } = null!;

    public int duration_minutes { get; set; }

    [Precision(12, 2)]
    public decimal price_amount { get; set; }

    public int buffer_before_minutes { get; set; }

    public int buffer_after_minutes { get; set; }

    public DateTime starts_at { get; set; }

    public NpgsqlRange<DateTime> busy_period { get; set; }

    public bool is_blocking { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [ForeignKey("salon_id, booking_id")]
    [InverseProperty("booking_items")]
    public virtual Booking booking { get; set; } = null!;

    [ForeignKey("salon_id, service_id")]
    [InverseProperty("booking_items")]
    public virtual Service service { get; set; } = null!;

    [ForeignKey("salon_id, staff_membership_id, service_id")]
    [InverseProperty("booking_items")]
    public virtual StaffService staff_service { get; set; } = null!;
}
