using Babelsubs.Application.Authentication;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;

namespace Babelsubs.Application.Users;

public class UserService(IUserRepository userRepository, ICurrentUser currentUser) : IUserService
{
    public async Task<UserProfile> EnsureCurrentUser()
    {
        var user = await userRepository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId);

        if (user is null)
        {
            var newUser = new User(
                currentUser.ObjectId,
                currentUser.TenantId,
                currentUser.DisplayName);

            user = await userRepository.GetOrCreate(newUser);
        }

        return user.ToProfile();
    }

    public async Task<UserProfile?> GetCurrentUser()
    {
        var user = await userRepository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId);
        
        return user?.ToProfile();
    }
}