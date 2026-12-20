using Babelsubs.Api.Extensions;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace Babelsubs.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey =  "AzureAd:Scopes")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpPost("me")]
    public async Task<ActionResult<UserProfile>> EnsureMe()
    {
        var result =
            await userService.EnsureCurrentUser();

        return result.Match<ActionResult<UserProfile>>(
            profile => Ok(profile),
            error => error.ToProblemDetails(this));
    }
    
    [HttpGet("me")]
    public async Task<ActionResult<UserProfile>> GetMe()
    {
        var result =
            await userService.GetCurrentUser();

        return result.Match<ActionResult<UserProfile>>(
            profile => Ok(profile),
            error => error.ToProblemDetails(this));
    }
}