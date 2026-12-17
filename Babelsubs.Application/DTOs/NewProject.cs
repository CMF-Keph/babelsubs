namespace Babelsubs.Application.DTOs;

public class NewProject
{
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime Deadline { get; private set; }   
}