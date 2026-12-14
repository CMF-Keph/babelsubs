using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Users;

public interface IUserService
{
    Task<UserProfile> EnsureCurrentUser();
    Task<UserProfile?> GetCurrentUser();
}