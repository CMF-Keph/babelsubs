using System.ComponentModel.DataAnnotations;

namespace Babelsubs.Application.DTOs;

public class UpdateProject
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public required DateOnly? Deadline { get; set; }
}
