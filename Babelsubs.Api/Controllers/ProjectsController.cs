using Babelsubs.Api.Extensions;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Projects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace Babelsubs.Api.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey =  "AzureAd:Scopes")]
public class ProjectsController(IProjectService projectService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectSummary>>> GetMine(CancellationToken cancellationToken)
    {
        var result = await projectService.GetForCurrentUser(cancellationToken);

        return result.Match<ActionResult<IReadOnlyList<ProjectSummary>>>(
            projects => Ok(projects),
            error => error.ToProblemDetails(this));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectSheet>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await projectService.Get(id, cancellationToken);

        return result.Match<ActionResult<ProjectSheet>>(
            project => Ok(project),
            error => error.ToProblemDetails(this));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectSheet>> Update(Guid id, UpdateProject update, CancellationToken cancellationToken)
    {
        var result = await projectService.Update(id, update, cancellationToken);

        return result.Match<ActionResult<ProjectSheet>>(
            project => Ok(project),
            error => error.ToProblemDetails(this));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await projectService.Delete(id, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToProblemDetails(this));
    }

    [HttpPost]
    public async Task<ActionResult<ProjectSheet>> Create(NewProject newProject)
    {
        var result = await projectService.Create(newProject);

        return result.Match<ActionResult<ProjectSheet>>(
            project => Created($"/Projects/{project.Id}", project),
            error => error.ToProblemDetails(this)
            );
    }
}
