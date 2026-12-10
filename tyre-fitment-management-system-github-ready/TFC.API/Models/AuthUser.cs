using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TFC.API.Models;

[Table("AuthUsers")]
public class AuthUser
{
    [Key]
    public int PersonId { get; set; }

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public virtual Person? Person { get; set; }
}
