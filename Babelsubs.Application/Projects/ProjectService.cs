using Babelsubs.Application.Auth;
using Babelsubs.Application.Common;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;
using Babelsubs.Application.Users;

namespace Babelsubs.Application.Projects;

public class ProjectService(ICurrentAppUser currentAppUser, IProjectRepository projectRepository) : IProjectService
{
    public async Task<Result<ProjectSheet>> Create(NewProject newProject)
    {
        var user = await currentAppUser.Get();

        if (user is null)
        {
            return Result<ProjectSheet>.Fail(UserErrors.AccountUnavailable);
        }
         
        var projectToCreate = new Project(newProject.Name, newProject.Description, newProject.Deadline, user.Id);

        await projectRepository.Create(projectToCreate);

        var project = await projectRepository.Get(projectToCreate.Id);

        if (project is null)
        {
            return Result<ProjectSheet>.Fail(ProjectErrors.NotFound);
        }
        
        return Result<ProjectSheet>.Ok(project.ToSheet());
    }

    public async Task<Result<ProjectSheet>> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = await currentAppUser.Get();

        if (user is null)
        {
            return Result<ProjectSheet>.Fail(UserErrors.AccountUnavailable);
        }

        var project = await projectRepository.GetForMember(id, user.Id, cancellationToken);

        return project is null
            ? Result<ProjectSheet>.Fail(ProjectErrors.NotFound)
            : Result<ProjectSheet>.Ok(project.ToSheet());
    }

    public async Task<Result<IReadOnlyList<ProjectSummary>>> GetForCurrentUser(CancellationToken cancellationToken)
    {
        var user = await currentAppUser.Get();

        if (user is null)
        {
            return Result<IReadOnlyList<ProjectSummary>>.Fail(UserErrors.AccountUnavailable);
        }

        var projects = await projectRepository.GetByMember(user.Id, cancellationToken);
        return Result<IReadOnlyList<ProjectSummary>>.Ok(projects);
    }
}
