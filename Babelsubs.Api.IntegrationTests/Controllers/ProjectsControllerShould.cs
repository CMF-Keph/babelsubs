using System.Net;
using System.Net.Http.Json;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Infrastucture.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Babelsubs.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class ProjectsControllerShould(ApiFactory factory)
{
    [Fact]
    public async Task ReturnCreatedAndPersistTheAuthenticatedAppUserAsTheOnlyOwner()
    {
        var creator = new User(Guid.NewGuid(), Guid.NewGuid(), "Creator");
        var otherUser = new User(Guid.NewGuid(), creator.TenantId, "Other user");
        await using (var seed = factory.CreateDbContext())
        {
            seed.Users.AddRange(creator, otherUser);
            await seed.SaveChangesAsync();
        }

        using var client = factory.CreateAuthenticatedClient(creator.TenantId, creator.ObjectId);
        var deadline = new DateOnly(2027, 1, 31);

        using var response = await client.PostAsJsonAsync("/Projects", new
        {
            name = "Episode 1",
            description = "English subtitles",
            deadline,
            creatorId = otherUser.Id
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sheet = Assert.IsType<ProjectSheet>(await response.Content.ReadFromJsonAsync<ProjectSheet>());
        Assert.Equal($"/Projects/{sheet.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Episode 1", sheet.Name);
        Assert.Equal("English subtitles", sheet.Description);
        Assert.Equal(deadline, sheet.Deadline);
        Assert.Equal(new UserSummary(creator.Id, "Creator"), sheet.Creator);
        var owner = Assert.Single(sheet.Members);
        Assert.Equal(sheet.Creator, owner.User);
        Assert.Equal("Owner", owner.Role);

        await using var database = factory.CreateDbContext();
        var project = Assert.IsType<Project>(await new ProjectRepository(database).Get(sheet.Id));
        Assert.Equal(creator.Id, project.Creator.Id);
        var persistedOwner = Assert.Single(project.Members);
        Assert.Equal(sheet.Id, persistedOwner.ProjectId);
        Assert.Equal(creator.Id, persistedOwner.User.Id);
        Assert.Equal(ProjectRole.Owner, persistedOwner.Role);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReturnAccountUnavailableForAMissingOrInactiveAppUser(bool inactive)
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Unavailable user");
        await using var database = factory.CreateDbContext();
        if (inactive)
        {
            database.Users.Add(user);
            await database.SaveChangesAsync();
            await database.Users.Where(candidate => candidate.Id == user.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsActive, false));
        }

        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);
        var name = $"Episode {Guid.NewGuid()}";

        using var response = await client.PostAsJsonAsync("/Projects", new NewProject
        {
            Name = name,
            Description = "English subtitles"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(403, problem.Status);
        Assert.Equal("User.AccountUnavailable", problem.Extensions["code"]?.ToString());
        Assert.False(await database.Projects.AnyAsync(project => project.Name == name));
        Assert.Equal(inactive, await database.Users.AnyAsync(candidate =>
            candidate.TenantId == user.TenantId && candidate.ObjectId == user.ObjectId));
    }

    [Theory]
    [InlineData(0, 1001)]
    [InlineData(151, 0)]
    public async Task RejectInvalidProjectMetadata(int nameLength, int descriptionLength)
    {
        using var client = factory.CreateAuthenticatedClient(Guid.NewGuid(), Guid.NewGuid());

        using var response = await client.PostAsJsonAsync("/Projects", new NewProject
        {
            Name = new string('N', nameLength),
            Description = new string('D', descriptionLength)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(
            await response.Content.ReadFromJsonAsync<ValidationProblemDetails>());
        Assert.Contains("Name", problem.Errors.Keys);
        Assert.Contains("Description", problem.Errors.Keys);
    }

    [Fact]
    public async Task ListOnlyProjectsWhereTheCurrentUserIsAMemberWithTheirRoleInEach()
    {
        var tenantId = Guid.NewGuid();
        var user = new User(Guid.NewGuid(), tenantId, "Member");
        var otherUser = new User(Guid.NewGuid(), tenantId, "Another owner");
        var deadline = new DateOnly(2027, 1, 31);
        var updatedAt = new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        var owned = new Project("Owned project", "Subtitles", deadline, user.Id);
        var translated = new Project("Translation project", "Subtitles", null, otherUser.Id);
        var reviewed = new Project("Review project", "Subtitles", null, otherUser.Id);
        var unrelated = new Project("Another user's project", "Subtitles", null, otherUser.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.AddRange(user, otherUser);
            database.Projects.AddRange(owned, translated, reviewed, unrelated);
            database.Entry(owned).Property(project => project.UpdatedAt).CurrentValue = updatedAt;
            database.Entry(translated).Property(project => project.UpdatedAt).CurrentValue = updatedAt.AddDays(-1);
            database.Entry(reviewed).Property(project => project.UpdatedAt).CurrentValue = updatedAt.AddDays(-2);
            database.ProjectMembers.AddRange(
                new ProjectMember(translated.Id, user.Id, ProjectRole.Translator),
                new ProjectMember(reviewed.Id, user.Id, ProjectRole.Reviewer));
            await database.SaveChangesAsync();
        }
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await client.GetAsync("/Projects");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var projects = Assert.IsType<ProjectSummary[]>(await response.Content.ReadFromJsonAsync<ProjectSummary[]>());
        ProjectSummary[] expected =
        [
            new(owned.Id, "Owned project", deadline, updatedAt, "Owner"),
            new(translated.Id, "Translation project", null, updatedAt.AddDays(-1), "Translator"),
            new(reviewed.Id, "Review project", null, updatedAt.AddDays(-2), "Reviewer")
        ];
        Assert.Equal(expected, projects);
    }

    [Fact]
    public async Task ReturnAnEmptyListWhenTheCurrentUserHasNoMemberships()
    {
        var tenantId = Guid.NewGuid();
        var user = new User(Guid.NewGuid(), tenantId, "New user");
        var owner = new User(Guid.NewGuid(), tenantId, "Owner");
        await using (var database = factory.CreateDbContext())
        {
            database.Users.AddRange(user, owner);
            database.Projects.Add(new Project("Another user's project", "Subtitles", null, owner.Id));
            await database.SaveChangesAsync();
        }
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await client.GetAsync($"/Projects?userId={owner.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(Assert.IsType<ProjectSummary[]>(await response.Content.ReadFromJsonAsync<ProjectSummary[]>()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefuseToListProjectsForAMissingOrInactiveAppUser(bool inactive)
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Unavailable user");
        if (inactive)
        {
            await using var database = factory.CreateDbContext();
            database.Users.Add(user);
            database.Projects.Add(new Project("Owned project", "Subtitles", null, user.Id));
            await database.SaveChangesAsync();
            await database.Users.Where(candidate => candidate.Id == user.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsActive, false));
        }
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await client.GetAsync("/Projects");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(403, problem.Status);
        Assert.Equal("User.AccountUnavailable", problem.Extensions["code"]?.ToString());
    }

    [Theory]
    [InlineData(ProjectRole.Owner)]
    [InlineData(ProjectRole.Translator)]
    [InlineData(ProjectRole.Reviewer)]
    public async Task ReturnTheProjectSheetToAMemberWithAnyProjectRole(ProjectRole role)
    {
        var tenantId = Guid.NewGuid();
        var owner = new User(Guid.NewGuid(), tenantId, "Owner");
        var translator = new User(Guid.NewGuid(), tenantId, "Translator");
        var reviewer = new User(Guid.NewGuid(), tenantId, "Reviewer");
        var deadline = new DateOnly(2027, 1, 31);
        var project = new Project("Episode 1", "English subtitles", deadline, owner.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.AddRange(owner, translator, reviewer);
            database.Projects.Add(project);
            database.ProjectMembers.AddRange(
                new ProjectMember(project.Id, translator.Id, ProjectRole.Translator),
                new ProjectMember(project.Id, reviewer.Id, ProjectRole.Reviewer));
            await database.SaveChangesAsync();
        }

        var member = role switch
        {
            ProjectRole.Translator => translator,
            ProjectRole.Reviewer => reviewer,
            _ => owner
        };
        using var client = factory.CreateAuthenticatedClient(member.TenantId, member.ObjectId);

        using var response = await client.GetAsync($"/Projects/{project.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sheet = Assert.IsType<ProjectSheet>(await response.Content.ReadFromJsonAsync<ProjectSheet>());
        Assert.Equal(project.Id, sheet.Id);
        Assert.Equal(project.Name, sheet.Name);
        Assert.Equal(project.Description, sheet.Description);
        Assert.Equal(deadline, sheet.Deadline);
        Assert.Equal(new UserSummary(owner.Id, "Owner"), sheet.Creator);
        Assert.Equal(3, sheet.Members.Count);
        Assert.Contains(sheet.Members, entry => entry.User == sheet.Creator && entry.Role == "Owner");
        Assert.Contains(sheet.Members, entry => entry.User == new UserSummary(translator.Id, "Translator") &&
            entry.Role == "Translator");
        Assert.Contains(sheet.Members, entry => entry.User == new UserSummary(reviewer.Id, "Reviewer") &&
            entry.Role == "Reviewer");
    }

    [Fact]
    public async Task ReturnTheSameNotFoundForAnInaccessibleAndAMissingProject()
    {
        var tenantId = Guid.NewGuid();
        var owner = new User(Guid.NewGuid(), tenantId, "Owner");
        var outsider = new User(Guid.NewGuid(), tenantId, "Owner of another project");
        var project = new Project("Restricted project", "Subtitles", null, owner.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.AddRange(owner, outsider);
            database.Projects.AddRange(project, new Project("Another project", "Subtitles", null, outsider.Id));
            await database.SaveChangesAsync();
        }
        using var client = factory.CreateAuthenticatedClient(outsider.TenantId, outsider.ObjectId);

        using var inaccessible = await client.GetAsync($"/Projects/{project.Id}?userId={owner.Id}");
        using var missing = await client.GetAsync($"/Projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, inaccessible.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var deniedProblem = Assert.IsType<ProblemDetails>(
            await inaccessible.Content.ReadFromJsonAsync<ProblemDetails>());
        var missingProblem = Assert.IsType<ProblemDetails>(
            await missing.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(404, deniedProblem.Status);
        Assert.Equal(404, missingProblem.Status);
        Assert.Equal("Project.NotFound", deniedProblem.Extensions["code"]?.ToString());
        Assert.Equal("Project.NotFound", missingProblem.Extensions["code"]?.ToString());
        Assert.Equal(missingProblem.Detail, deniedProblem.Detail);
    }

    [Theory]
    [InlineData("GET", false, "unrelated_scope")]
    [InlineData("GET", true, "access_as_user")]
    [InlineData("PUT", false, "unrelated_scope")]
    [InlineData("PUT", true, "access_as_user")]
    [InlineData("DELETE", false, "unrelated_scope")]
    [InlineData("DELETE", true, "access_as_user")]
    public async Task RefuseProjectAccessToAMemberWithAnInactiveAccountOrWithoutTheRequiredScope(
        string method, bool inactive, string scope)
    {
        var owner = new User(Guid.NewGuid(), Guid.NewGuid(), "Owner");
        var project = new Project("Episode 1", "Subtitles", null, owner.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.Add(owner);
            database.Projects.Add(project);
            await database.SaveChangesAsync();
            if (inactive)
            {
                await database.Users.Where(candidate => candidate.Id == owner.Id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsActive, false));
            }
        }
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId, scope);
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/Projects/{project.Id}");
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new UpdateProject
            {
                Name = "Revised episode",
                Description = "Revised subtitles",
                Deadline = null
            });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        if (inactive)
        {
            var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
            Assert.Equal("User.AccountUnavailable", problem.Extensions["code"]?.ToString());
        }
    }

    [Fact]
    public async Task LetTheCurrentOwnerReplaceTheMetadataAndClearTheDeadline()
    {
        var creator = new User(Guid.NewGuid(), Guid.NewGuid(), "Creator");
        var owner = new User(Guid.NewGuid(), creator.TenantId, "Current owner");
        var project = new Project("Episode 1", "English subtitles", new DateOnly(2027, 1, 31), creator.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.AddRange(creator, owner);
            database.Projects.Add(project);
            database.ProjectMembers.Add(new ProjectMember(project.Id, owner.Id, ProjectRole.Owner));
            await database.SaveChangesAsync();
            await database.ProjectMembers.Where(member => member.ProjectId == project.Id && member.UserId == creator.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(member => member.Role, ProjectRole.Reviewer));
        }
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        var path = $"/Projects/{project.Id}";
        var original = Assert.IsType<ProjectSheet>(await client.GetFromJsonAsync<ProjectSheet>(path));
        var update = new
        {
            name = "Revised episode",
            description = "Revised subtitles",
            deadline = (DateOnly?)null,
            creatorId = owner.Id,
            members = Array.Empty<ProjectMemberSummary>()
        };

        using var response = await client.PutAsJsonAsync(path, update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = Assert.IsType<ProjectSheet>(await response.Content.ReadFromJsonAsync<ProjectSheet>());
        var persisted = Assert.IsType<ProjectSheet>(await client.GetFromJsonAsync<ProjectSheet>(path));
        Assert.Equal(project.Id, updated.Id);
        Assert.Equal(update.name, updated.Name);
        Assert.Equal(update.description, updated.Description);
        Assert.Null(updated.Deadline);
        Assert.Equal(updated.Name, persisted.Name);
        Assert.Equal(updated.Description, persisted.Description);
        Assert.Null(persisted.Deadline);
        Assert.True(persisted.UpdatedAt > original.UpdatedAt);
        Assert.Equal(original.CreatedAt, persisted.CreatedAt);
        Assert.Equal(original.Creator, persisted.Creator);
        Assert.Equal(original.Members.OrderBy(member => member.User.Id),
            persisted.Members.OrderBy(member => member.User.Id));

        using var repeat = await client.PutAsJsonAsync(path, update);

        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
        var repeated = Assert.IsType<ProjectSheet>(await repeat.Content.ReadFromJsonAsync<ProjectSheet>());
        Assert.Equal(persisted.UpdatedAt, repeated.UpdatedAt);
    }

    [Theory]
    [InlineData(ProjectRole.Translator, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(ProjectRole.Reviewer, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(null, HttpStatusCode.NotFound, "Project.NotFound")]
    public async Task RefuseToUpdateProjectMetadataForAnyoneOtherThanItsOwner(
        ProjectRole? role, HttpStatusCode status, string errorCode)
    {
        var owner = new User(Guid.NewGuid(), Guid.NewGuid(), "Owner");
        var user = new User(Guid.NewGuid(), owner.TenantId, "Owner of a different project");
        var project = new Project("Original title", "Original description", null, owner.Id);
        await using var database = factory.CreateDbContext();
        database.Users.AddRange(owner, user);
        database.Projects.AddRange(project, new Project("Another project", "Subtitles", null, user.Id));
        if (role is { } memberRole)
        {
            database.ProjectMembers.Add(new ProjectMember(project.Id, user.Id, memberRole));
        }
        await database.SaveChangesAsync();
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await client.PutAsJsonAsync($"/Projects/{project.Id}?userId={owner.Id}", new UpdateProject
        {
            Name = "Unauthorized change",
            Description = "Unauthorized change",
            Deadline = null
        });

        Assert.Equal(status, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal((int)status, problem.Status);
        Assert.Equal(errorCode, problem.Extensions["code"]?.ToString());
        var storedProject = await database.Projects.AsNoTracking().SingleAsync(value => value.Id == project.Id);
        Assert.Equal("Original title", storedProject.Name);
        Assert.Equal("Original description", storedProject.Description);
    }

    [Fact]
    public async Task ReturnNotFoundWhenUpdatingAMissingProject()
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "User");
        await using var database = factory.CreateDbContext();
        database.Users.Add(user);
        await database.SaveChangesAsync();
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await client.PutAsJsonAsync($"/Projects/{Guid.NewGuid()}", new UpdateProject
        {
            Name = "Revised episode",
            Description = "Revised subtitles",
            Deadline = null
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal("Project.NotFound", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task RequireAnExplicitDeadlineWhenReplacingProjectMetadata()
    {
        using var client = factory.CreateAuthenticatedClient(Guid.NewGuid(), Guid.NewGuid());

        using var response = await client.PutAsJsonAsync($"/Projects/{Guid.NewGuid()}", new
        {
            name = "Revised episode",
            description = "Revised subtitles"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AllowTheCurrentOwnerToDeleteTheProjectAndCascadeItsMemberships()
    {
        var creator = new User(Guid.NewGuid(), Guid.NewGuid(), "Creator");
        var owner = new User(Guid.NewGuid(), creator.TenantId, "Current owner");
        var translator = new User(Guid.NewGuid(), creator.TenantId, "Translator");
        var project = new Project("Episode 1", "English subtitles", null, creator.Id);
        var otherProject = new Project("Episode 2", "English subtitles", null, owner.Id);
        await using (var seed = factory.CreateDbContext())
        {
            seed.Users.AddRange(creator, owner, translator);
            seed.Projects.AddRange(project, otherProject);
            seed.ProjectMembers.AddRange(
                new ProjectMember(project.Id, owner.Id, ProjectRole.Owner),
                new ProjectMember(project.Id, translator.Id, ProjectRole.Translator),
                new ProjectMember(otherProject.Id, translator.Id, ProjectRole.Translator));
            await seed.SaveChangesAsync();
            await seed.ProjectMembers.Where(member => member.ProjectId == project.Id && member.UserId == creator.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(member => member.Role, ProjectRole.Reviewer));
        }
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);

        using var response = await client.DeleteAsync($"/Projects/{project.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var database = factory.CreateDbContext();
        Assert.False(await database.Projects.AnyAsync(candidate => candidate.Id == project.Id));
        Assert.False(await database.ProjectMembers.AnyAsync(member => member.ProjectId == project.Id));
        Assert.True(await database.Projects.AnyAsync(candidate => candidate.Id == otherProject.Id));
        Assert.Equal(2, await database.ProjectMembers.CountAsync(member => member.ProjectId == otherProject.Id));
        Guid[] userIds = [creator.Id, owner.Id, translator.Id];
        Assert.Equal(3, await database.Users.CountAsync(user => userIds.Contains(user.Id)));
    }

    [Theory]
    [InlineData(ProjectRole.Translator, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(ProjectRole.Reviewer, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(null, HttpStatusCode.NotFound, "Project.NotFound")]
    public async Task RequireOwnershipOfTheRequestedProjectToDeleteIt(
        ProjectRole? role, HttpStatusCode status, string code)
    {
        var owner = new User(Guid.NewGuid(), Guid.NewGuid(), "Owner");
        var actor = new User(Guid.NewGuid(), owner.TenantId, "Owner of another project");
        var project = new Project("Episode 1", "English subtitles", null, owner.Id);
        await using var database = factory.CreateDbContext();
        database.Users.AddRange(owner, actor);
        database.Projects.AddRange(project, new Project("Episode 2", "English subtitles", null, actor.Id));
        if (role is { } memberRole)
        {
            database.ProjectMembers.Add(new ProjectMember(project.Id, actor.Id, memberRole));
        }
        await database.SaveChangesAsync();
        using var client = factory.CreateAuthenticatedClient(actor.TenantId, actor.ObjectId);

        using var response = await client.DeleteAsync($"/Projects/{project.Id}?ownerId={owner.Id}");

        Assert.Equal(status, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
        Assert.True(await database.Projects.AnyAsync(candidate => candidate.Id == project.Id));
        Assert.Equal(role.HasValue ? 2 : 1,
            await database.ProjectMembers.CountAsync(member => member.ProjectId == project.Id));
    }

    [Fact]
    public async Task DeleteTheProjectOnceWhenTheOwnerSendsConcurrentRequests()
    {
        var owner = new User(Guid.NewGuid(), Guid.NewGuid(), "Owner");
        var project = new Project("Episode 1", "English subtitles", null, owner.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Users.Add(owner);
            database.Projects.Add(project);
            await database.SaveChangesAsync();
        }
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        var path = $"/Projects/{project.Id}";

        var requests = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await client.DeleteAsync(path);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var problem = Assert.IsType<ProblemDetails>(
                    await response.Content.ReadFromJsonAsync<ProblemDetails>());
                Assert.Equal("Project.NotFound", problem.Extensions["code"]?.ToString());
            }
            return response.StatusCode;
        });
        var statuses = await Task.WhenAll(requests);

        Assert.Single(statuses, status => status == HttpStatusCode.NoContent);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.NotFound));
    }
}
