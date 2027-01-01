using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "booking_id", "created_at", Name = "payments_booking_created_idx", IsDescending = new[] { false, false, true })]
[Index("salon_id", "idempotency_key", Name = "payments_salon_idempotency_key", IsUnique = true)]
public partial class Payment
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid booking_id { get; set; }

    [StringLength(40)]
    public string provider { get; set; } = null!;

    [StringLength(180)]
    public string? provider_reference { get; set; }

    [StringLength(120)]
    public string? idempotency_key { get; set; }

    [Precision(12, 2)]
    public decimal amount { get; set; }

    [StringLength(3)]
    public string currency { get; set; } = null!;

    public DateTime? paid_at { get; set; }

    [Column(TypeName = "jsonb")]
    public string metadata { get; set; } = null!;

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [ForeignKey("salon_id, booking_id")]
    [InverseProperty("payments")]
    public virtual Booking booking { get; set; } = null!;
}
