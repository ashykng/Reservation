using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Table("province")]
[Index(nameof(code), Name = "province_code_key", IsUnique = true)]
public class Province
{
    [Key]
    public Guid id { get; set; }

    [StringLength(16)]
    public string code { get; set; } = null!;

    [StringLength(100)]
    public string name { get; set; } = null!;

    public bool is_active { get; set; }

    [InverseProperty("province")]
    public virtual ICollection<City> cities { get; set; } = new List<City>();
}