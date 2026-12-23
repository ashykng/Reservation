using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "id", Name = "services_salon_id_id_key", IsUnique = true)]
public partial class Service
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid? category_id { get; set; }

    [StringLength(160)]
    public string name { get; set; } = null!;

    public string? description { get; set; }

    public int default_duration_minutes { get; set; }

    [Precision(12, 2)]
    public decimal default_price_amount { get; set; }

    [Precision(12, 2)]
    public decimal? deposit_value { get; set; }

    public int sort_order { get; set; }

    public bool is_active { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("service")]
    public virtual ICollection<BookingItem> booking_items { get; set; } = new List<BookingItem>();

    [ForeignKey("salon_id")]
    [InverseProperty("services")]
    public virtual Salon salon { get; set; } = null!;

    [ForeignKey("salon_id, category_id")]
    [InverseProperty("services")]
    public virtual ServiceCategory? service_category { get; set; }

    [InverseProperty("service")]
    public virtual ICollection<StaffService> staff_services { get; set; } = new List<StaffService>();
}
