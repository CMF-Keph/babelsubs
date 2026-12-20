using Babelsubs.Application.Common;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Users;

public interface IUserService
{
    Task<Result<UserProfile>> EnsureCurrentUser();
    Task<Result<UserProfile?>> GetCurrentUser();
}