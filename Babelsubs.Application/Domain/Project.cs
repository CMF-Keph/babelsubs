using Babelsubs.Application.Common;
using Babelsubs.Application.Projects;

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
    

    private Project() { }
    
    public Project(string name, string description, DateOnly? deadline, Guid creatorId)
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

    public bool UpdateDetails(string name, string description, DateOnly? deadline)
    {
        if (Name == name && Description == description && Deadline == deadline)
        {
            return false;
        }

        Name = name;
        Description = description;
        Deadline = deadline;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }

    public bool IsOwnedBy(Guid userId)
    {
        return members.Any(member => member.UserId == userId && member.Role == ProjectRole.Owner);
    }

    public Result<ProjectMember> AddMember(Guid userId, ProjectRole role)
    {
        if (role is not (ProjectRole.Translator or ProjectRole.Reviewer))
        {
            return Result<ProjectMember>.Fail(ProjectErrors.MemberRoleNotAllowed);
        }

        if (members.Any(member => member.UserId == userId))
        {
            return Result<ProjectMember>.Fail(ProjectErrors.MemberAlreadyExists);
        }

        var member = new ProjectMember(Id, userId, role);
        members.Add(member);
        return Result<ProjectMember>.Ok(member);
    }

    public Result<ProjectMember> RemoveMember(Guid userId)
    {
        var member = members.Find(candidate => candidate.UserId == userId);

        if (member is null)
        {
            return Result<ProjectMember>.Fail(ProjectErrors.MemberNotFound);
        }

        if (member.Role is not (ProjectRole.Translator or ProjectRole.Reviewer))
        {
            return Result<ProjectMember>.Fail(ProjectErrors.MemberRoleNotRemovable);
        }

        members.Remove(member);
        return Result<ProjectMember>.Ok(member);
    }
}
