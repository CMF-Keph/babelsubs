using System.Net;
using System.Net.Http.Json;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Babelsubs.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class ProjectMembersControllerShould(ApiFactory factory)
{
    [Theory]
    [InlineData("Translator")]
    [InlineData("Reviewer")]
    public async Task AddAnActiveUserAndGrantAccessImmediately(string role)
    {
        var (project, owner, user) = await SeedProject();
        using var ownerClient = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        using var memberClient = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await ownerClient.PostAsJsonAsync($"/Projects/{project.Id}/members",
            new AddProjectMember { UserId = user.Id, Role = role });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var member = Assert.IsType<ProjectMemberSummary>(
            await response.Content.ReadFromJsonAsync<ProjectMemberSummary>());
        Assert.Equal(new UserSummary(user.Id, user.DisplayName), member.User);
        Assert.Equal(role, member.Role);
        Assert.Equal(DateTimeKind.Utc, member.JoinedAt.Kind);

        var sheet = Assert.IsType<ProjectSheet>(
            await memberClient.GetFromJsonAsync<ProjectSheet>($"/Projects/{project.Id}"));
        Assert.Contains(sheet.Members, entry => entry.User == member.User && entry.Role == role);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("2")]
    [InlineData("Other")]
    public async Task RejectRolesTheOwnerCannotAssign(string role)
    {
        var (project, owner, user) = await SeedProject();
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);

        using var response = await client.PostAsJsonAsync($"/Projects/{project.Id}/members",
            new AddProjectMember { UserId = user.Id, Role = role });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal("Project.MemberRoleNotAllowed", problem.Extensions["code"]?.ToString());
    }

    [Theory]
    [InlineData(ProjectRole.Translator, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(ProjectRole.Reviewer, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(null, HttpStatusCode.NotFound, "Project.NotFound")]
    public async Task RequireOwnershipOfTheRequestedProject(
        ProjectRole? role, HttpStatusCode status, string code)
    {
        var (project, owner, actor) = await SeedProject();
        await using var database = factory.CreateDbContext();
        database.Projects.Add(new Project("Another project", "Subtitles", null, actor.Id));
        if (role is { } memberRole)
        {
            database.ProjectMembers.Add(new ProjectMember(project.Id, actor.Id, memberRole));
        }
        await database.SaveChangesAsync();
        using var client = factory.CreateAuthenticatedClient(actor.TenantId, actor.ObjectId);

        using var response = await client.PostAsJsonAsync($"/Projects/{project.Id}/members?ownerId={owner.Id}",
            new AddProjectMember { UserId = Guid.NewGuid(), Role = "Reviewer" });

        Assert.Equal(status, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReturnNotFoundForAMissingOrInactiveTargetUser(bool inactive)
    {
        var (project, owner, user) = await SeedProject();
        if (inactive)
        {
            await using var database = factory.CreateDbContext();
            await database.Users.Where(candidate => candidate.Id == user.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsActive, false));
        }
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);

        using var response = await client.PostAsJsonAsync($"/Projects/{project.Id}/members",
            new AddProjectMember { UserId = inactive ? user.Id : Guid.NewGuid(), Role = "Translator" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal("User.NotFound", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task CreateOneMembershipWhenTheOwnerSendsConcurrentRequests()
    {
        var (project, owner, user) = await SeedProject();
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        var path = $"/Projects/{project.Id}/members";
        var addition = new AddProjectMember { UserId = user.Id, Role = "Translator" };

        var requests = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await client.PostAsJsonAsync(path, addition);
            return response.StatusCode;
        });
        var statuses = await Task.WhenAll(requests);

        Assert.Single(statuses, status => status == HttpStatusCode.Created);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.Conflict));

        using var conflict = await client.PostAsJsonAsync(path,
            new AddProjectMember { UserId = user.Id, Role = "Reviewer" });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await conflict.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal("Project.MemberAlreadyExists", problem.Extensions["code"]?.ToString());

        await using var database = factory.CreateDbContext();
        var member = await database.ProjectMembers.SingleAsync(candidate =>
            candidate.ProjectId == project.Id && candidate.UserId == user.Id);
        Assert.Equal(ProjectRole.Translator, member.Role);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task RequireAuthenticationWithTheConfiguredScope(bool authenticated, HttpStatusCode status)
    {
        var (project, owner, user) = await SeedProject();
        using var client = authenticated
            ? factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId, scope: "unrelated_scope")
            : factory.CreateApiClient();

        using var response = await client.PostAsJsonAsync($"/Projects/{project.Id}/members",
            new AddProjectMember { UserId = user.Id, Role = "Translator" });

        Assert.Equal(status, response.StatusCode);
    }

    [Theory]
    [InlineData(ProjectRole.Translator)]
    [InlineData(ProjectRole.Reviewer)]
    public async Task LetTheOwnerRemoveAMemberAndRevokeTheirAccessToThatProject(ProjectRole role)
    {
        var (project, owner, user) = await SeedProject(role);
        var otherProject = new Project("Episode 2", "English subtitles", null, owner.Id);
        await using (var database = factory.CreateDbContext())
        {
            database.Projects.Add(otherProject);
            database.ProjectMembers.Add(new ProjectMember(otherProject.Id, user.Id, ProjectRole.Reviewer));
            await database.SaveChangesAsync();
        }
        using var ownerClient = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        using var memberClient = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var response = await ownerClient.DeleteAsync($"/Projects/{project.Id}/members/{user.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var denied = await memberClient.GetAsync($"/Projects/{project.Id}");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var projects = Assert.IsType<ProjectSummary[]>(
            await memberClient.GetFromJsonAsync<ProjectSummary[]>("/Projects"));
        Assert.Equal(otherProject.Id, Assert.Single(projects).Id);
        var profile = Assert.IsType<UserProfile>(await memberClient.GetFromJsonAsync<UserProfile>("/api/users/me"));
        Assert.Equal(user.Id, profile.Id);
    }

    [Theory]
    [InlineData(ProjectRole.Translator, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(ProjectRole.Reviewer, HttpStatusCode.Forbidden, "Project.OwnerRequired")]
    [InlineData(null, HttpStatusCode.NotFound, "Project.NotFound")]
    public async Task RequireOwnershipOfTheProjectToRemoveAMember(
        ProjectRole? role, HttpStatusCode status, string code)
    {
        var (project, owner, user) = await SeedProject(ProjectRole.Translator);
        var actor = new User(Guid.NewGuid(), owner.TenantId, "Owner of another project");
        await using (var database = factory.CreateDbContext())
        {
            database.Users.Add(actor);
            database.Projects.Add(new Project("Another project", "Subtitles", null, actor.Id));
            if (role is { } memberRole)
            {
                database.ProjectMembers.Add(new ProjectMember(project.Id, actor.Id, memberRole));
            }
            await database.SaveChangesAsync();
        }
        using var client = factory.CreateAuthenticatedClient(actor.TenantId, actor.ObjectId);

        using var response = await client.DeleteAsync($"/Projects/{project.Id}/members/{user.Id}?ownerId={owner.Id}");

        Assert.Equal(status, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
        await using var stored = factory.CreateDbContext();
        Assert.True(await stored.ProjectMembers.AnyAsync(member =>
            member.ProjectId == project.Id && member.UserId == user.Id));
    }

    [Fact]
    public async Task RefuseToRemoveAnOwnerMembership()
    {
        var (project, owner, _) = await SeedProject();
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);

        using var response = await client.DeleteAsync($"/Projects/{project.Id}/members/{owner.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal("Project.MemberRoleNotRemovable", problem.Extensions["code"]?.ToString());
        var sheet = Assert.IsType<ProjectSheet>(
            await client.GetFromJsonAsync<ProjectSheet>($"/Projects/{project.Id}"));
        Assert.Equal("Owner", Assert.Single(sheet.Members).Role);
    }

    [Fact]
    public async Task RemoveTheMembershipOnceWhenTheOwnerSendsConcurrentRequests()
    {
        var (project, owner, user) = await SeedProject(ProjectRole.Translator);
        using var client = factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId);
        var path = $"/Projects/{project.Id}/members/{user.Id}";

        var requests = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await client.DeleteAsync(path);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var problem = Assert.IsType<ProblemDetails>(
                    await response.Content.ReadFromJsonAsync<ProblemDetails>());
                Assert.Equal("Project.MemberNotFound", problem.Extensions["code"]?.ToString());
            }
            return response.StatusCode;
        });
        var statuses = await Task.WhenAll(requests);

        Assert.Single(statuses, status => status == HttpStatusCode.NoContent);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.NotFound));
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task RequireAuthenticationWithTheConfiguredScopeToRemoveAMember(
        bool authenticated, HttpStatusCode status)
    {
        var (project, owner, user) = await SeedProject(ProjectRole.Reviewer);
        using var client = authenticated
            ? factory.CreateAuthenticatedClient(owner.TenantId, owner.ObjectId, scope: "unrelated_scope")
            : factory.CreateApiClient();

        using var response = await client.DeleteAsync($"/Projects/{project.Id}/members/{user.Id}");

        Assert.Equal(status, response.StatusCode);
    }

    private async Task<(Project Project, User Owner, User Target)> SeedProject(ProjectRole? targetRole = null)
    {
        var owner = new User(Guid.NewGuid(), Guid.NewGuid(), "Owner");
        var target = new User(Guid.NewGuid(), owner.TenantId, "New member");
        var project = new Project("Episode 1", "English subtitles", null, owner.Id);
        await using var database = factory.CreateDbContext();
        database.Users.AddRange(owner, target);
        database.Projects.Add(project);
        if (targetRole is { } role)
        {
            database.ProjectMembers.Add(new ProjectMember(project.Id, target.Id, role));
        }
        await database.SaveChangesAsync();
        return (project, owner, target);
    }
}
