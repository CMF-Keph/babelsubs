using System.Security.Claims;
using Babelsubs.Application.Authentication;
using Microsoft.Identity.Web;

namespace Babelsubs.Api.Auth;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        httpContextAccessor.HttpContext?.User ??
        throw new UnauthorizedAccessException();

    public Guid ObjectId =>
        Guid.TryParse(Principal.GetObjectId(), out var id) 
            ? id
            : throw new UnauthorizedAccessException();
    
    public Guid TenantId =>
        Guid.TryParse(Principal.GetTenantId(), out var id) 
            ? id 
            : throw new UnauthorizedAccessException();

    public string? DisplayName => 
        Principal.FindFirst("name")?.Value ??
        Principal.Identity?.Name;
}