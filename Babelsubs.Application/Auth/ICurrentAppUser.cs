using Babelsubs.Application.Domain;

namespace Babelsubs.Application.Auth;

public interface ICurrentAppUser
{
    Task<User?> Get();
}