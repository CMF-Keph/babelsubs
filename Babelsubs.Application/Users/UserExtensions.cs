using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Users;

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
    
    public static UserSummary ToSummary(this User user)
    {
        return new UserSummary(
            user.Id,
            user.DisplayName
        );
    }
}
