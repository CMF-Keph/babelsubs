using Babelsubs.Application.Domain;

namespace Babelsubs.Application.Repositories;

public interface IProjectRepository
{
    Task<Project> Create(Project project);
}