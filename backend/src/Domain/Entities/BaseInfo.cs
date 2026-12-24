using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Table("baseinfo")]
[Index(nameof(cat_status_id), nameof(code), Name = "baseinfo_cat_status_code_key", IsUnique = true)]
public class BaseInfo
{
    [Key]
    public Guid id { get; set; }

    public Guid cat_status_id { get; set; }

    [StringLength(50)]
    public string code { get; set; } = null!;

    [StringLength(120)]
    public string name { get; set; } = null!;

    public int sort_order { get; set; }

    public bool is_active { get; set; }

    [ForeignKey("cat_status_id")]
    [InverseProperty("base_infos")]
    public virtual CatStatus cat_status { get; set; } = null!;

    [InverseProperty("status_info")]
    public virtual ICollection<Booking> bookings { get; set; } = new List<Booking>();
}