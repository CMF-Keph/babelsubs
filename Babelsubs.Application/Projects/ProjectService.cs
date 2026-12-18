using Babelsubs.Application.Auth;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;

namespace Babelsubs.Application.Projects;

public class ProjectService(ICurrentAppUser currentAppUser, IProjectRepository projectRepository) : IProjectService
{
    public async Task<ProjectSheet> Create(NewProject newProject)
    {
        var user = await currentAppUser.Get();

        if (user is null)
        {
            throw new InvalidOperationException("Could not retrieve user.");
        }
         
        var projectToCreate = new Project(newProject.Name, newProject.Description, newProject.Deadline, user.Id);

        await projectRepository.Create(projectToCreate);

        var project = await projectRepository.Get(projectToCreate.Id);

        if (project is null)
        {
            throw new InvalidOperationException("Failed to retrieve created project.");
        }
        
        return project.ToSheet();
    }
}