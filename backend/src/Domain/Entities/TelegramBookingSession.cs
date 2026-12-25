using System.ComponentModel.DataAnnotations;

namespace backend.Domain.Entities;

public partial class TelegramBookingSession
{
    [Key]
    public long chat_id { get; set; }

    [StringLength(32)]
    public string state { get; set; } = "Idle";

    public Guid? salon_id { get; set; }

    public Guid? service_id { get; set; }

    public Guid? staff_membership_id { get; set; }

    [StringLength(160)]
    public string? customer_name { get; set; }

    [StringLength(32)]
    public string? customer_phone { get; set; }

    [StringLength(32)]
    public string? booking_code { get; set; }

    public DateTime updated_at { get; set; }
}
