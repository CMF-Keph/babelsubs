namespace Babelsubs.Application.Domain;

public class Project
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateOnly? Deadline { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public Guid CreatorId { get; private set; }
    public IReadOnlyCollection<ProjectMember> Members => members.AsReadOnly(); 
    

    // Navigation properties
    public User Creator { get; private set; } = null!;

    private readonly List<ProjectMember> members = [];
    

    private Project()
    {
        
    }
    
    public Project(string name, string description, DateOnly deadline, Guid creatorId)
    {
        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        Deadline = deadline;
        CreatorId = creatorId;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
        
        members.Add(new ProjectMember(Id, creatorId, ProjectRole.Owner));
    }
}