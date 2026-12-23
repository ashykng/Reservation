using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("slug", Name = "salons_slug_key", IsUnique = true)]
public partial class Salon
{
    [Key]
    public Guid id { get; set; }

    [StringLength(160)]
    public string name { get; set; } = null!;

    [StringLength(120)]
    public string slug { get; set; } = null!;

    [StringLength(32)]
    public string? phone { get; set; }

    [StringLength(254)]
    public string? email { get; set; }

    [StringLength(2)]
    public string? country_code { get; set; }

    [StringLength(100)]
    public string? city { get; set; }

    public string? address { get; set; }

    [StringLength(24)]
    public string? postal_code { get; set; }

    public string timezone { get; set; } = null!;

    public bool is_active { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("salon")]
    public virtual SalonBookingSetting? salon_booking_setting { get; set; }

    [InverseProperty("salon")]
    public virtual ICollection<SalonBusinessHour> salon_business_hours { get; set; } = new List<SalonBusinessHour>();

    [InverseProperty("salon")]
    public virtual ICollection<SalonClosure> salon_closures { get; set; } = new List<SalonClosure>();

    [InverseProperty("salon")]
    public virtual ICollection<SalonCustomer> salon_customers { get; set; } = new List<SalonCustomer>();

    [InverseProperty("salon")]
    public virtual ICollection<SalonMembership> salon_memberships { get; set; } = new List<SalonMembership>();

    [InverseProperty("salon")]
    public virtual ICollection<SalonPosition> salon_positions { get; set; } = new List<SalonPosition>();

    [InverseProperty("salon")]
    public virtual ICollection<ServiceCategory> service_categories { get; set; } = new List<ServiceCategory>();

    [InverseProperty("salon")]
    public virtual ICollection<Service> services { get; set; } = new List<Service>();
}
