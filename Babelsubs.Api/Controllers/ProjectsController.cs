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