using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;

namespace Babelsubs.Application.Projects;

public class ProjectService(IProjectRepository projectRepository) : IProjectService
{
    public async Task<ProjectSheet> Create(User user, NewProject newProject)
    {
        var projectToCreate = new Project(newProject.Name, newProject.Description, newProject.Deadline, user, [], []);

        var project = await projectRepository.Create(projectToCreate);

        return project.ToSheet();
    }
}