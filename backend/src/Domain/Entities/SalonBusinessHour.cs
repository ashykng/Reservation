using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "weekday", "opens_at", Name = "salon_business_hours_lookup_idx")]
[Index("salon_id", "weekday", "opens_at", Name = "salon_business_hours_salon_id_weekday_opens_at_key", IsUnique = true)]
public partial class SalonBusinessHour
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public short weekday { get; set; }

    public TimeOnly opens_at { get; set; }

    public TimeOnly closes_at { get; set; }

    public DateTime created_at { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("salon_business_hours")]
    public virtual Salon salon { get; set; } = null!;
}
