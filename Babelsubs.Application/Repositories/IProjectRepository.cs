using Babelsubs.Application.Domain;

namespace Babelsubs.Application.Repositories;

public interface IProjectRepository
{
    Task Create(Project project);
    
    Task<Project?> Get(Guid id);
}