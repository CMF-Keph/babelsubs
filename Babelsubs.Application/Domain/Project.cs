using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Domain;

public class Project
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime Deadline { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public User Creator { get; private set; }
    public List<User> Translators { get; private set; }
    public List<User> Reviewers { get; private set; }
    
    public Project(string name, string description, DateTime deadline, User creator, List<User> translators, List<User> reviewers)
    {
        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        Deadline = deadline;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        Creator = creator;
        Translators = translators;
        Reviewers = reviewers;
    }
}

public static class ProjectExtensions
{
    public static ProjectSheet ToSheet(this Project project)
    {
        return new ProjectSheet(
            project.Id, 
            project.Name,
            project.Description,
            project.Deadline,
            project.CreatedAt,
            project.UpdatedAt,
            project.Creator,
            project.Translators,
            project.Reviewers);
    }
}