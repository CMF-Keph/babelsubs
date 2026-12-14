using Babelsubs.Application.Domain;
using Babelsubs.Application.Repositories;
using Babelsubs.Infrastucture.Db;
using Microsoft.EntityFrameworkCore;

namespace Babelsubs.Infrastucture.Repositories;

public class UserRepository(AppDbContext context)
    : IUserRepository
{
    public Task<User?> GetByIdentity(
        Guid tenantId,
        Guid objectId)
    {
        return context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.TenantId == tenantId
                     && x.ObjectId == objectId);
    }

    public async Task<User> GetOrCreate(
        User user)
    {
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
             INSERT INTO users (
                 id,
                 entra_object_id,
                 entra_tenant_id,
                 display_name,
                 is_active,
                 created_at
             )
             VALUES (
                 {user.Id},
                 {user.ObjectId},
                 {user.TenantId},
                 {user.DisplayName},
                 {user.IsActive},
                 {user.CreatedAt}
             )
             ON CONFLICT (
                 entra_tenant_id,
                 entra_object_id
             )
             DO NOTHING
             """);

        return await GetByIdentity(
                   user.TenantId,
                   user.ObjectId)
               ?? throw new InvalidOperationException(
                   "Could not provision user");
    }
}