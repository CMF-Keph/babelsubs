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
}
