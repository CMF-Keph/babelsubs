using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Domain;

public class User
{
    public Guid Id { get; private set; }
    public Guid ObjectId { get; private set; }
    public Guid TenantId { get; private set; }
    public string? DisplayName { get; private set; }
    public bool IsActive  { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public User(
        Guid objectId,
        Guid tenantId,
        string? displayName)
    {
        Id = Guid.NewGuid();
        ObjectId = objectId;
        TenantId = tenantId;
        DisplayName = displayName;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }
}

public static class UserExtensions
{
    public static UserProfile ToProfile(this User user)
    {
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("User is not active");
        }

        return new UserProfile(user.Id, user.DisplayName, user.CreatedAt);
    }
}