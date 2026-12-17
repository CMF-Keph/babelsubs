using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Projects;
using Babelsubs.Application.Repositories;
using Babelsubs.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace Babelsubs.Api.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey =  "AzureAd:Scopes")]
public class ProjectsController(IProjectService projectService, IUserService userService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult<ProjectSheet>> Create(NewProject newProject)
    {
        var user = await userService.GetCurrentUser();

        if (user is null)
        {
            return BadRequest();
        }

        var project = await projectService.Create(user, newProject);

        return Created(project);
    }
    
}