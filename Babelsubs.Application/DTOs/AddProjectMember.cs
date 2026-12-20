using System.ComponentModel.DataAnnotations;

namespace Babelsubs.Application.DTOs;

public class AddProjectMember
{
    public required Guid UserId { get; set; }

    [Required]
    public string Role { get; set; } = string.Empty;
}
