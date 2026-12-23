using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "id", Name = "salon_positions_salon_id_id_key", IsUnique = true)]
public partial class SalonPosition
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    [StringLength(120)]
    public string name { get; set; } = null!;

    public string? description { get; set; }

    public bool is_active { get; set; }

    public DateTime created_at { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("salon_positions")]
    public virtual Salon salon { get; set; } = null!;

    [InverseProperty("salon_position")]
    public virtual ICollection<SalonMembership> salon_memberships { get; set; } = new List<SalonMembership>();
}
