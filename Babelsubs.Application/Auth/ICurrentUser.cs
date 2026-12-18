namespace Babelsubs.Application.Auth;

public interface ICurrentUser
{
    Guid ObjectId { get; }
    Guid TenantId { get; }
    string? DisplayName { get; }
}