namespace Babelsubs.Application.Domain;

public class ProjectMember
{
    public Guid ProjectId { get; private set; }

    public Guid UserId { get; private set; }

    public ProjectRole Role { get; private set; }

    public DateTime JoinedAt { get; private set; }

    
    // Navigation properties
    public Project Project { get; private set; } = null!;

    public User User { get; private set; } = null!;

    private ProjectMember() { }

    public ProjectMember(
        Guid projectId,
        Guid userId,
        ProjectRole role)
    {
        ProjectId = projectId;
        UserId = userId;
        Role = role;
        JoinedAt = DateTime.UtcNow;
    }
}