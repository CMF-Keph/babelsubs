using System.Net;
using System.Net.Http.Json;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Babelsubs.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class UsersControllerShould(ApiFactory factory)
{
    [Fact]
    public async Task ProvisionOneUserForConcurrentRequestsAndReturnTheSameProfile()
    {
        var tenantId = Guid.NewGuid();
        var objectId = Guid.NewGuid();
        using var client = factory.CreateAuthenticatedClient(tenantId, objectId);

        var requests = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await client.PostAsync("/api/users/me", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return Assert.IsType<UserProfile>(await response.Content.ReadFromJsonAsync<UserProfile>());
        });
        var profiles = await Task.WhenAll(requests);

        await using var database = factory.CreateDbContext();
        var user = await database.Users.SingleAsync(user => user.TenantId == tenantId && user.ObjectId == objectId);
        Assert.NotEqual(objectId, user.Id);
        Assert.True(user.IsActive);
        Assert.All(profiles, profile => Assert.Equal(new UserProfile(user.Id, "Test user", user.CreatedAt), profile));
        Assert.Equal(profiles[0], await client.GetFromJsonAsync<UserProfile>("/api/users/me"));
    }

    [Fact]
    public async Task ReturnNotFoundForAnUnprovisionedIdentityInAnotherTenant()
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "User in another tenant");
        await using var database = factory.CreateDbContext();
        database.Users.Add(user);
        await database.SaveChangesAsync();
        var otherTenant = Guid.NewGuid();
        using var client = factory.CreateAuthenticatedClient(otherTenant, user.ObjectId);

        using var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(404, problem.Status);
        Assert.Equal("User.NotFound", problem.Extensions["code"]?.ToString());
        Assert.False(await database.Users.AnyAsync(candidate =>
            candidate.TenantId == otherTenant && candidate.ObjectId == user.ObjectId));
    }

    [Fact]
    public async Task KeepAnInactiveUserUnavailableAfterEnsuringTheAccount()
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Inactive user");
        await using var database = factory.CreateDbContext();
        database.Users.Add(user);
        await database.SaveChangesAsync();
        await database.Users.Where(candidate => candidate.Id == user.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsActive, false));
        using var client = factory.CreateAuthenticatedClient(user.TenantId, user.ObjectId);

        using var provision = await client.PostAsync("/api/users/me", null);
        using var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, provision.StatusCode);
        var profile = Assert.IsType<UserProfile>(await provision.Content.ReadFromJsonAsync<UserProfile>());
        Assert.Equal(user.Id, profile.Id);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(await response.Content.ReadFromJsonAsync<ProblemDetails>());
        Assert.Equal(403, problem.Status);
        Assert.Equal("User.AccountUnavailable", problem.Extensions["code"]?.ToString());
        Assert.False(await database.Users.Where(candidate => candidate.Id == user.Id)
            .Select(candidate => candidate.IsActive)
            .SingleAsync());
    }
}
