using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "staff_membership_id", "weekday", "starts_at", Name = "staff_working_hours_lookup_idx")]
[Index("staff_membership_id", "weekday", "starts_at", Name = "staff_working_hours_staff_membership_id_weekday_starts_at_key", IsUnique = true)]
public partial class StaffWorkingHour
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid staff_membership_id { get; set; }

    public short weekday { get; set; }

    public TimeOnly starts_at { get; set; }

    public TimeOnly ends_at { get; set; }

    public DateTime created_at { get; set; }

    [ForeignKey("salon_id, staff_membership_id")]
    [InverseProperty("staff_working_hours")]
    public virtual StaffProfile staff_profile { get; set; } = null!;
}
