using Babelsubs.Application.Domain;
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

    public async Task<Project?> Get(Guid id)
    {
        return await context.Projects
            .Include(p => p.Creator)
            .Include(p => p.Members)
            .ThenInclude(m => m.User)
            .SingleOrDefaultAsync(
                p => p.Id == id
            );
    }
}