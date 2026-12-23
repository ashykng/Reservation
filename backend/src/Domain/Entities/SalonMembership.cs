using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "id", Name = "salon_memberships_salon_id_id_key", IsUnique = true)]
[Index("salon_id", "user_id", Name = "salon_memberships_salon_id_user_id_key", IsUnique = true)]
public partial class SalonMembership
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid user_id { get; set; }

    public Guid? position_id { get; set; }

    public bool is_active { get; set; }

    public DateTime joined_at { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("salon_memberships")]
    public virtual Salon salon { get; set; } = null!;

    [ForeignKey("salon_id, position_id")]
    [InverseProperty("salon_memberships")]
    public virtual SalonPosition? salon_position { get; set; }

    [InverseProperty("salon_membership")]
    public virtual StaffProfile? staff_profile { get; set; }

    [ForeignKey("user_id")]
    [InverseProperty("salon_memberships")]
    public virtual User user { get; set; } = null!;
}
