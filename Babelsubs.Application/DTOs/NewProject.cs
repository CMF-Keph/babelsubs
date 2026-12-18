using System.ComponentModel.DataAnnotations;

namespace Babelsubs.Application.DTOs;

public class NewProject
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;
    
    public DateOnly? Deadline { get; set; }   
}