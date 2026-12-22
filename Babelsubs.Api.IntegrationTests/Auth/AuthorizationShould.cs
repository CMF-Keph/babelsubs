using System.Net;
using System.Net.Http.Json;
using Babelsubs.Application.DTOs;
using Xunit;

namespace Babelsubs.Api.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class AuthorizationShould(ApiFactory factory)
{
    [Theory]
    [InlineData("GET", "/api/users/me", false, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/api/users/me", false, HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/Projects", false, HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/Projects/00000000-0000-0000-0000-000000000000", false, HttpStatusCode.Unauthorized)]
    [InlineData("PUT", "/Projects/00000000-0000-0000-0000-000000000000", false, HttpStatusCode.Unauthorized)]
    [InlineData("DELETE", "/Projects/00000000-0000-0000-0000-000000000000", false, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/Projects", false, HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/api/users/me", true, HttpStatusCode.Forbidden)]
    [InlineData("POST", "/api/users/me", true, HttpStatusCode.Forbidden)]
    [InlineData("GET", "/Projects", true, HttpStatusCode.Forbidden)]
    [InlineData("POST", "/Projects", true, HttpStatusCode.Forbidden)]
    public async Task RequireAnAuthenticatedUserWithTheConfiguredScope(
        string method, string path, bool authenticated, HttpStatusCode expectedStatus)
    {
        using var client = authenticated
            ? factory.CreateAuthenticatedClient(Guid.NewGuid(), Guid.NewGuid(), scope: "unrelated_scope")
            : factory.CreateApiClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "POST" && path == "/Projects")
        {
            request.Content = JsonContent.Create(new NewProject { Name = "Episode 1", Description = "Subtitles" });
        }
        else if (method == "PUT")
        {
            request.Content = JsonContent.Create(new UpdateProject
            {
                Name = "Revised episode",
                Description = "Revised subtitles",
                Deadline = null
            });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }
}
