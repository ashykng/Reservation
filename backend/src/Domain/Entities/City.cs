using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Table("city")]
[Index(nameof(province_id), nameof(code), Name = "city_province_code_key", IsUnique = true)]
public class City
{
    [Key]
    public Guid id { get; set; }

    public Guid province_id { get; set; }

    [StringLength(16)]
    public string code { get; set; } = null!;

    [StringLength(100)]
    public string name { get; set; } = null!;

    public bool is_active { get; set; }

    [ForeignKey("province_id")]
    [InverseProperty("cities")]
    public virtual Province province { get; set; } = null!;
}