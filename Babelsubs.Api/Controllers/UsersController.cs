using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.Resource;

namespace Babelsubs.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey =  "AzureAd:Scopes")]
public class UsersController : ControllerBase
{
    [HttpGet("me")]
    public IActionResult GetMe()
    {
        var objectId = User.GetObjectId();
        var tenantId = User.GetTenantId();

        if (string.IsNullOrWhiteSpace(objectId) ||
            string.IsNullOrWhiteSpace(tenantId))
        {
            return Unauthorized();
        }

        return Ok(new
        {
            objectId,
            tenantId,
            name = User.FindFirst("name")?.Value,
            isAuthenticated = true
        });
    }
}