using Babelsubs.Application.Common;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Projects;

public interface IProjectService
{
    Task<Result<ProjectSheet>> Create(NewProject newProject);

    Task<Result<ProjectSheet>> Get(Guid id, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<ProjectSummary>>> GetForCurrentUser(CancellationToken cancellationToken);
}
