using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Repositories;

public interface IProjectRepository
{
    Task Create(Project project);
    
    Task<Project?> Get(Guid id);

    Task<IReadOnlyList<ProjectSummary>> GetByMember(Guid userId, CancellationToken cancellationToken);
}
