using Babelsubs.Application.Domain;
using Babelsubs.Application.Projects;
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

    [Fact]
    public void UpdateTheMetadataAndKeepTheExistingOwnership()
    {
        var creatorId = Guid.NewGuid();
        var project = new Project("Episode 1", "English subtitles", new DateOnly(2027, 1, 31), creatorId);
        var createdAt = project.CreatedAt;
        var owner = Assert.Single(project.Members);
        var before = DateTime.UtcNow;

        var changed = project.UpdateDetails("Revised episode", "Revised subtitles", null);

        Assert.True(changed);
        Assert.Equal("Revised episode", project.Name);
        Assert.Equal("Revised subtitles", project.Description);
        Assert.Null(project.Deadline);
        Assert.Equal(createdAt, project.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, project.UpdatedAt.Kind);
        Assert.InRange(project.UpdatedAt, before, DateTime.UtcNow);
        Assert.Equal(creatorId, project.CreatorId);
        Assert.Same(owner, Assert.Single(project.Members));
    }

    [Fact]
    public void KeepTheTimestampWhenTheMetadataIsUnchanged()
    {
        var project = new Project("Episode 1", "English subtitles", null, Guid.NewGuid());
        var updatedAt = project.UpdatedAt;

        var changed = project.UpdateDetails(project.Name, project.Description, project.Deadline);

        Assert.False(changed);
        Assert.Equal(updatedAt, project.UpdatedAt);
    }

    [Theory]
    [InlineData(ProjectRole.Translator)]
    [InlineData(ProjectRole.Reviewer)]
    public void AddAMemberWithAnAssignableRole(ProjectRole role)
    {
        var project = new Project("Episode 1", "English subtitles", null, Guid.NewGuid());
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var result = project.AddMember(userId, role);

        var member = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        Assert.Equal(project.Id, member.ProjectId);
        Assert.Equal(userId, member.UserId);
        Assert.Equal(role, member.Role);
        Assert.Equal(DateTimeKind.Utc, member.JoinedAt.Kind);
        Assert.InRange(member.JoinedAt, before, DateTime.UtcNow);
        Assert.Contains(member, project.Members);
    }

    [Fact]
    public void RejectAddingAnotherOwner()
    {
        var project = new Project("Episode 1", "English subtitles", null, Guid.NewGuid());

        var result = project.AddMember(Guid.NewGuid(), ProjectRole.Owner);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.MemberRoleNotAllowed, error);
        Assert.Single(project.Members);
    }

    [Fact]
    public void RejectAddingTheSameUserWithADifferentRole()
    {
        var project = new Project("Episode 1", "English subtitles", null, Guid.NewGuid());
        var userId = Guid.NewGuid();
        project.AddMember(userId, ProjectRole.Translator);

        var result = project.AddMember(userId, ProjectRole.Reviewer);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.MemberAlreadyExists, error);
        Assert.Equal(ProjectRole.Translator, Assert.Single(project.Members, member => member.UserId == userId).Role);
    }

    [Theory]
    [InlineData(ProjectRole.Translator)]
    [InlineData(ProjectRole.Reviewer)]
    public void RemoveAMembershipWithARemovableRole(ProjectRole role)
    {
        var ownerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var project = new Project("Episode 1", "English subtitles", null, ownerId);
        project.AddMember(userId, role);

        var result = project.RemoveMember(userId);

        var removed = result.Match(member => member, error => throw new InvalidOperationException(error.Code));
        Assert.Equal(userId, removed.UserId);
        Assert.Equal(role, removed.Role);
        Assert.Equal(ownerId, Assert.Single(project.Members).UserId);
    }

    [Fact]
    public void ProtectTheOwnerMembershipFromRemoval()
    {
        var ownerId = Guid.NewGuid();
        var project = new Project("Episode 1", "English subtitles", null, ownerId);

        var result = project.RemoveMember(ownerId);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.MemberRoleNotRemovable, error);
        Assert.True(project.IsOwnedBy(ownerId));
    }
}
