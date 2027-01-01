using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Domain.Entities;

public partial class SalonClosure
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public DateTime starts_at { get; set; }

    public DateTime ends_at { get; set; }

    public string? reason { get; set; }

    public DateTime created_at { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("salon_closures")]
    public virtual Salon salon { get; set; } = null!;
}
