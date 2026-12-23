using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Keyless]
public partial class VBookingSummary
{
    public Guid? booking_id { get; set; }

    public Guid? salon_id { get; set; }

    public Guid? customer_id { get; set; }

    [StringLength(32)]
    public string? booking_code { get; set; }

    public DateTime? scheduled_start_at { get; set; }

    public DateTime? estimated_end_at { get; set; }

    public int? total_service_minutes { get; set; }

    [Precision(12, 2)]
    public decimal? calculated_total_price { get; set; }

    public int? elapsed_minutes { get; set; }
}
