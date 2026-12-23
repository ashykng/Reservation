using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "staff_membership_id", "service_id", Name = "staff_services_salon_id_staff_membership_id_service_id_key", IsUnique = true)]
[Index("salon_id", "service_id", "is_active", Name = "staff_services_service_idx")]
public partial class StaffService
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid staff_membership_id { get; set; }

    public Guid service_id { get; set; }

    public int duration_minutes { get; set; }

    [Precision(12, 2)]
    public decimal price_amount { get; set; }

    public int buffer_before_minutes { get; set; }

    public int buffer_after_minutes { get; set; }

    public bool is_active { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("staff_service")]
    public virtual ICollection<BookingItem> booking_items { get; set; } = new List<BookingItem>();

    [ForeignKey("salon_id, service_id")]
    [InverseProperty("staff_services")]
    public virtual Service service { get; set; } = null!;

    [ForeignKey("salon_id, staff_membership_id")]
    [InverseProperty("staff_services")]
    public virtual StaffProfile staff_profile { get; set; } = null!;
}
