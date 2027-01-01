using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace backend.Domain.Entities;

[Table("catstatus")]
[Index(nameof(code), Name = "catstatus_code_key", IsUnique = true)]
public class CatStatus
{
    [Key]
    public Guid id { get; set; }

    [StringLength(50)]
    public string code { get; set; } = null!;

    [StringLength(120)]
    public string name { get; set; } = null!;

    public bool is_active { get; set; }

    [InverseProperty("cat_status")]
    public virtual ICollection<BaseInfo> base_infos { get; set; } = new List<BaseInfo>();
}