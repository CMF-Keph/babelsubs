using Babelsubs.Application.Common;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Projects;

public interface IProjectService
{
    Task<Result<ProjectSheet>> Create(NewProject newProject);

    Task<Result<ProjectSheet>> Get(Guid id, CancellationToken cancellationToken);

    Task<Result<ProjectSheet>> Update(Guid id, UpdateProject update, CancellationToken cancellationToken);

    Task<Result<Guid>> Delete(Guid id, CancellationToken cancellationToken);

    Task<Result<ProjectMemberSummary>> AddMember(Guid id, AddProjectMember addition, CancellationToken cancellationToken);

    Task<Result<Guid>> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<ProjectSummary>>> GetForCurrentUser(CancellationToken cancellationToken);
}
