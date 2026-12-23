using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "id", Name = "service_categories_salon_id_id_key", IsUnique = true)]
public partial class ServiceCategory
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    [StringLength(120)]
    public string name { get; set; } = null!;

    public string? description { get; set; }

    public int sort_order { get; set; }

    public bool is_active { get; set; }

    [ForeignKey("salon_id")]
    [InverseProperty("service_categories")]
    public virtual Salon salon { get; set; } = null!;

    [InverseProperty("service_category")]
    public virtual ICollection<Service> services { get; set; } = new List<Service>();
}
