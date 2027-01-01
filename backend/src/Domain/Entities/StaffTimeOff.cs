using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Domain.Entities;

[Table("staff_time_off")]
public partial class StaffTimeOff
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid staff_membership_id { get; set; }

    public DateTime starts_at { get; set; }

    public DateTime ends_at { get; set; }

    public string? reason { get; set; }

    public DateTime created_at { get; set; }

    [ForeignKey("salon_id, staff_membership_id")]
    [InverseProperty("staff_time_offs")]
    public virtual StaffProfile staff_profile { get; set; } = null!;
}
