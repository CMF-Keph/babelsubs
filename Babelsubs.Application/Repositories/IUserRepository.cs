using Babelsubs.Application.Domain;

namespace Babelsubs.Application.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdentity(Guid tenantId, Guid objectId);
    Task<User> GetOrCreate(User user);
}