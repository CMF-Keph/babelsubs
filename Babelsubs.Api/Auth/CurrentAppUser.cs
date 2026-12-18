using Babelsubs.Application.Auth;
using Babelsubs.Application.Domain;
using Babelsubs.Application.Repositories;

namespace Babelsubs.Api.Auth;

public class CurrentAppUser(ICurrentUser currentUser, IUserRepository userRepository) : ICurrentAppUser
{
    private Task<User?>? cachedUser;
    
    public Task<User?> Get()
    {
        return cachedUser ??= Resolve();
    }

    private async Task<User?> Resolve()
    {
        var user = await userRepository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId);
        
        return user is { IsActive: true } ? user : null;
    }
}