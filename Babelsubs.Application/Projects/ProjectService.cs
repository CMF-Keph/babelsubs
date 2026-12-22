using Babelsubs.Application.Auth;
using Babelsubs.Application.Common;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;
using Babelsubs.Application.Users;

namespace Babelsubs.Application.Projects;

public class ProjectService(
    ICurrentAppUser currentAppUser,
    IProjectRepository projectRepository,
    IUserRepository userRepository) : IProjectService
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

    public async Task<Result<ProjectSheet>> Update(Guid id, UpdateProject update, CancellationToken cancellationToken)
    {
        var user = await currentAppUser.Get();

        if (user is null)
        {
            return Result<ProjectSheet>.Fail(UserErrors.AccountUnavailable);
        }

        var project = await projectRepository.GetForMember(id, user.Id, cancellationToken);

        if (project is null)
        {
            return Result<ProjectSheet>.Fail(ProjectErrors.NotFound);
        }

        if (!project.IsOwnedBy(user.Id))
        {
            return Result<ProjectSheet>.Fail(ProjectErrors.OwnerRequired);
        }

        if (project.UpdateDetails(update.Name, update.Description, update.Deadline))
        {
            await projectRepository.UpdateDetails(project, cancellationToken);
        }

        return Result<ProjectSheet>.Ok(project.ToSheet());
    }

    public async Task<Result<Guid>> Delete(Guid id, CancellationToken cancellationToken)
    {
        var actor = await currentAppUser.Get();

        if (actor is null)
        {
            return Result<Guid>.Fail(UserErrors.AccountUnavailable);
        }

        var project = await projectRepository.GetForMember(id, actor.Id, cancellationToken);

        if (project is null)
        {
            return Result<Guid>.Fail(ProjectErrors.NotFound);
        }

        if (!project.IsOwnedBy(actor.Id))
        {
            return Result<Guid>.Fail(ProjectErrors.OwnerRequired);
        }

        return await projectRepository.TryDelete(project, cancellationToken)
            ? Result<Guid>.Ok(project.Id)
            : Result<Guid>.Fail(ProjectErrors.NotFound);
    }

    public async Task<Result<ProjectMemberSummary>> AddMember(
        Guid id, AddProjectMember addition, CancellationToken cancellationToken)
    {
        var actor = await currentAppUser.Get();

        if (actor is null)
        {
            return Result<ProjectMemberSummary>.Fail(UserErrors.AccountUnavailable);
        }

        var project = await projectRepository.GetForMember(id, actor.Id, cancellationToken);

        if (project is null)
        {
            return Result<ProjectMemberSummary>.Fail(ProjectErrors.NotFound);
        }

        if (!project.IsOwnedBy(actor.Id))
        {
            return Result<ProjectMemberSummary>.Fail(ProjectErrors.OwnerRequired);
        }

        if (!Enum.TryParse<ProjectRole>(addition.Role, out var role) || addition.Role != role.ToString())
        {
            return Result<ProjectMemberSummary>.Fail(ProjectErrors.MemberRoleNotAllowed);
        }

        var result = project.AddMember(addition.UserId, role);

        return await result.Match(
            member => SaveNewMember(member, cancellationToken),
            error => Task.FromResult(Result<ProjectMemberSummary>.Fail(error)));
    }

    public async Task<Result<Guid>> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var actor = await currentAppUser.Get();

        if (actor is null)
        {
            return Result<Guid>.Fail(UserErrors.AccountUnavailable);
        }

        var project = await projectRepository.GetForMember(id, actor.Id, cancellationToken);

        if (project is null)
        {
            return Result<Guid>.Fail(ProjectErrors.NotFound);
        }

        if (!project.IsOwnedBy(actor.Id))
        {
            return Result<Guid>.Fail(ProjectErrors.OwnerRequired);
        }

        return await project.RemoveMember(userId).Match(
            async member => await projectRepository.TryRemoveMember(member, cancellationToken)
                ? Result<Guid>.Ok(member.UserId)
                : Result<Guid>.Fail(ProjectErrors.MemberNotFound),
            error => Task.FromResult(Result<Guid>.Fail(error)));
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

    private async Task<Result<ProjectMemberSummary>> SaveNewMember(
        ProjectMember member, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetById(member.UserId, cancellationToken);

        if (user is not { IsActive: true })
        {
            return Result<ProjectMemberSummary>.Fail(UserErrors.NotFound);
        }

        return await projectRepository.TryAddMember(member, cancellationToken)
            ? Result<ProjectMemberSummary>.Ok(member.ToSummary(user))
            : Result<ProjectMemberSummary>.Fail(ProjectErrors.MemberAlreadyExists);
    }
}
