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
    public async Task<IActionResult> EnsureMe()
    {
        try
        {
            var profile =
                await userService.EnsureCurrentUser();

            return Ok(profile);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
    
    [HttpGet("me")]
    public async Task<ActionResult<UserProfile>> GetMe()
    {
        try
        {
            var profile =
                await userService.GetCurrentUser();

            if (profile is null)
            {
                return NotFound();
            }

            return Ok(profile);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}