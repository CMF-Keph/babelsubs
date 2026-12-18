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