using Babelsubs.Api.Extensions;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Projects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace Babelsubs.Api.Controllers;

[ApiController]
[Route("Projects/{id:guid}/members")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
public class ProjectMembersController(IProjectService projectService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ProjectMemberSummary>> Add(
        Guid id, AddProjectMember addition, CancellationToken cancellationToken)
    {
        var result = await projectService.AddMember(id, addition, cancellationToken);

        return result.Match<ActionResult<ProjectMemberSummary>>(
            member => StatusCode(StatusCodes.Status201Created, member),
            error => error.ToProblemDetails(this));
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var result = await projectService.RemoveMember(id, userId, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToProblemDetails(this));
    }
}
