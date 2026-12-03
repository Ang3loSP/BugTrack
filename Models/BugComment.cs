using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BugTrack.Models;

public class BugComment
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int BugId { get; set; }

    [ForeignKey("BugId")]
    public virtual Bug? Bug { get; set; }

    [Required]
    [StringLength(2000)]
    public string Comment { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
