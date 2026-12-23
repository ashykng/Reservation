using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "membership_id", Name = "staff_profiles_salon_id_membership_id_key", IsUnique = true)]
public partial class StaffProfile
{
    [Key]
    public Guid membership_id { get; set; }

    public Guid salon_id { get; set; }

    [StringLength(160)]
    public string? public_name { get; set; }

    public string? biography { get; set; }

    public bool is_bookable { get; set; }

    public bool accepts_online { get; set; }

    [StringLength(16)]
    public string? display_color { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [ForeignKey("salon_id, membership_id")]
    [InverseProperty("staff_profile")]
    public virtual SalonMembership salon_membership { get; set; } = null!;

    [InverseProperty("staff_profile")]
    public virtual ICollection<StaffService> staff_services { get; set; } = new List<StaffService>();

    [InverseProperty("staff_profile")]
    public virtual ICollection<StaffTimeOff> staff_time_offs { get; set; } = new List<StaffTimeOff>();

    [InverseProperty("staff_profile")]
    public virtual ICollection<StaffWorkingHour> staff_working_hours { get; set; } = new List<StaffWorkingHour>();
}
