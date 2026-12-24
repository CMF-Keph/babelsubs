using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Repositories;

public interface IProjectRepository
{
    Task Create(Project project);
    
    Task<Project?> Get(Guid id);

    Task<Project?> GetForMember(Guid id, Guid userId, CancellationToken cancellationToken);

    Task UpdateDetails(Project project, CancellationToken cancellationToken);

    Task<bool> TryDelete(Project project, CancellationToken cancellationToken);

    Task<bool> TryAddMember(ProjectMember member, CancellationToken cancellationToken);

    Task<bool> TryRemoveMember(ProjectMember member, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProjectSummary>> GetByMember(Guid userId, CancellationToken cancellationToken);
}
