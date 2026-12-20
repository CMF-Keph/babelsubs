using Babelsubs.Application.Domain;
using Xunit;

namespace Babelsubs.Application.Tests.Domain;

public class ProjectShould
{
    [Fact]
    public void InitializeItsMetadataAndUtcTimestamps()
    {
        var creatorId = Guid.NewGuid();
        var deadline = new DateOnly(2027, 1, 31);
        var before = DateTime.UtcNow;

        var project = new Project("Episode 1", "English subtitles", deadline, creatorId);

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal("Episode 1", project.Name);
        Assert.Equal("English subtitles", project.Description);
        Assert.Equal(deadline, project.Deadline);
        Assert.Equal(creatorId, project.CreatorId);
        Assert.Equal(DateTimeKind.Utc, project.CreatedAt.Kind);
        Assert.InRange(project.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, project.UpdatedAt.Kind);
        Assert.Equal(project.CreatedAt, project.UpdatedAt);
    }

    [Fact]
    public void AddExactlyOneOwnerMembershipForItsCreator()
    {
        var creatorId = Guid.NewGuid();

        var project = new Project("Episode 1", "English subtitles", null, creatorId);

        var membership = Assert.Single(project.Members);
        Assert.Equal(project.Id, membership.ProjectId);
        Assert.Equal(creatorId, membership.UserId);
        Assert.Equal(ProjectRole.Owner, membership.Role);
        Assert.Equal(DateTimeKind.Utc, membership.JoinedAt.Kind);
        Assert.InRange(membership.JoinedAt, project.CreatedAt, DateTime.UtcNow);
        Assert.Null(project.Deadline);
    }
}
