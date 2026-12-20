using Babelsubs.Application.Auth;
using Babelsubs.Application.Common;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;

namespace Babelsubs.Application.Users;

public class UserService(IUserRepository userRepository, ICurrentUser currentUser) : IUserService
{
    public async Task<Result<UserProfile>> EnsureCurrentUser()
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

        return Result<UserProfile>.Ok(user.ToProfile());
    }

    public async Task<Result<UserProfile>> GetCurrentUser()
    {
        var user = await userRepository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId);

        if (user is null)
        {
            return Result<UserProfile>.Fail(UserErrors.NotFound);
        }

        if (!user.IsActive)
        {
            return Result<UserProfile>.Fail(UserErrors.AccountUnavailable);
        }
        
        return Result<UserProfile>.Ok(user.ToProfile());
    }
}