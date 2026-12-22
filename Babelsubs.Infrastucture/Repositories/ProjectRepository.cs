using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;
using Babelsubs.Infrastucture.Db;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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

    public async Task UpdateDetails(Project project, CancellationToken cancellationToken)
    {
        var entry = context.Entry(project);
        entry.Property(value => value.Name).IsModified = true;
        entry.Property(value => value.Description).IsModified = true;
        entry.Property(value => value.Deadline).IsModified = true;
        entry.Property(value => value.UpdatedAt).IsModified = true;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryDelete(Project project, CancellationToken cancellationToken)
    {
        // Track only the project so PostgreSQL cascades the membership deletion.
        var entry = context.Entry(project);
        entry.State = EntityState.Deleted;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException exception) when (
            exception.Entries.Count == 1 && ReferenceEquals(exception.Entries[0].Entity, project))
        {
            entry.State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> TryAddMember(ProjectMember member, CancellationToken cancellationToken)
    {
        var entry = context.ProjectMembers.Add(member);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "PK_project_members"
        })
        {
            entry.State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> TryRemoveMember(ProjectMember member, CancellationToken cancellationToken)
    {
        var entry = context.Entry(member);
        entry.State = EntityState.Deleted;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException exception) when (
            exception.Entries.Count == 1 && ReferenceEquals(exception.Entries[0].Entity, member))
        {
            entry.State = EntityState.Detached;
            return false;
        }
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
