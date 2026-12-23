using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("salon_id", "id", Name = "salon_customers_salon_id_id_key", IsUnique = true)]
[Index("salon_id", "phone", Name = "salon_customers_salon_id_phone_key", IsUnique = true)]
public partial class SalonCustomer
{
    [Key]
    public Guid id { get; set; }

    public Guid salon_id { get; set; }

    public Guid? user_id { get; set; }

    [StringLength(160)]
    public string full_name { get; set; } = null!;

    [StringLength(32)]
    public string phone { get; set; } = null!;

    [StringLength(254)]
    public string? email { get; set; }

    public string? notes { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("salon_customer")]
    public virtual ICollection<Booking> bookings { get; set; } = new List<Booking>();

    [ForeignKey("salon_id")]
    [InverseProperty("salon_customers")]
    public virtual Salon salon { get; set; } = null!;

    [ForeignKey("user_id")]
    [InverseProperty("salon_customers")]
    public virtual User? user { get; set; }
}
