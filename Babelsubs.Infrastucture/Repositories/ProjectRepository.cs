using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;
using Babelsubs.Infrastucture.Db;
using Microsoft.EntityFrameworkCore;

namespace Babelsubs.Infrastucture.Repositories;

public class ProjectRepository(AppDbContext context) : IProjectRepository
{
    public async Task Create(Project project)
    {
        context.Projects.Add(project);

        await context.SaveChangesAsync();
    }

    public Task<Project?> Get(Guid id)
    {
        return ProjectsWithDetails().SingleOrDefaultAsync(project => project.Id == id);
    }

    public Task<Project?> GetForMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        return ProjectsWithDetails()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                project => project.Id == id && project.Members.Any(member => member.UserId == userId),
                cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectSummary>> GetByMember(Guid userId, CancellationToken cancellationToken)
    {
        return await context.ProjectMembers
            .Where(member => member.UserId == userId)
            .OrderByDescending(member => member.Project.UpdatedAt)
            .ThenBy(member => member.ProjectId)
            .Select(member => new ProjectSummary(
                member.ProjectId,
                member.Project.Name,
                member.Project.Deadline,
                member.Project.UpdatedAt,
                member.Role.ToString()))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Project> ProjectsWithDetails()
    {
        return context.Projects
            .Include(project => project.Creator)
            .Include(project => project.Members)
            .ThenInclude(member => member.User);
    }
}
