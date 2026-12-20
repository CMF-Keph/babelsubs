using Babelsubs.Application.Common;

namespace Babelsubs.Application.Users;

public static class UserErrors
{
    public static readonly Error NotFound = new(
        "User.NotFound",
        "User not found.",
        ErrorType.NotFound
    );
    
    public static readonly Error AccountUnavailable = new(
        "User.AccountUnavailable",
        "The account is not available.",
        ErrorType.Forbidden
    );
}