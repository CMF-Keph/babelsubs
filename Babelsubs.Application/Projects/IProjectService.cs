using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;

namespace Babelsubs.Application.Projects;

public interface IProjectService
{
    Task<ProjectSheet> Create(User user, NewProject newProject);
}