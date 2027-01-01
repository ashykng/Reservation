using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

public partial class SalonBookingSetting
{
    [Key]
    public Guid salon_id { get; set; }

    [StringLength(3)]
    public string currency { get; set; } = null!;

    public bool allow_online_booking { get; set; }

    public bool auto_confirm_without_deposit { get; set; }

    [Precision(12, 2)]
    public decimal deposit_value { get; set; }

    public int min_advance_minutes { get; set; }

    public int max_advance_days { get; set; }

    public int cancellation_cutoff_minutes { get; set; }

    public int pending_payment_ttl_minutes { get; set; }

    public bool allow_customer_cancellation { get; set; }

    public DateTime updated_at { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("salon_booking_setting")]
    public virtual Salon salon { get; set; } = null!;
}
