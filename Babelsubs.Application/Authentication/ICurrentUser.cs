namespace Babelsubs.Application.Authentication;

public interface ICurrentUser
{
    Guid ObjectId { get; }
    Guid TenantId { get; }
    string? DisplayName { get; }
}