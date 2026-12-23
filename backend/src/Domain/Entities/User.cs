using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Index("phone", Name = "users_phone_key", IsUnique = true)]
public partial class User
{
    [Key]
    public Guid id { get; set; }

    [StringLength(160)]
    public string full_name { get; set; } = null!;

    [StringLength(32)]
    public string? phone { get; set; }

    [StringLength(254)]
    public string? email { get; set; }

    [StringLength(450)]
    public string? identity_user_id { get; set; }

    public string? password_hash { get; set; }

    public bool is_active { get; set; }

    public DateTime created_at { get; set; }

    public DateTime updated_at { get; set; }

    [InverseProperty("created_by_user")]
    public virtual ICollection<Booking> bookings { get; set; } = new List<Booking>();

    [InverseProperty("user")]
    public virtual ICollection<SalonCustomer> salon_customers { get; set; } = new List<SalonCustomer>();

    [InverseProperty("user")]
    public virtual ICollection<SalonMembership> salon_memberships { get; set; } = new List<SalonMembership>();
}
